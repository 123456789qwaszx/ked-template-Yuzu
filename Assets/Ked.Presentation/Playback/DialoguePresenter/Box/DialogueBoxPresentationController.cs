using System;
using Ked.Presentation.Core;
using TMPro;
using UnityEngine;

// 출력 대상은 줄 시작에 한 번 정한다. 이전 창이 보이는 것과 이 줄의 진행 권한은 별개다.
public sealed partial class DialogueBoxPresentationController : IDisposable
{
    private float FadeUpDuration => _layouts ? _layouts.FadeInDuration : DialogueSurfaceLayoutPresetDBSO.DefaultFadeIn;
    private float FadeDownDuration => _layouts ? _layouts.FadeOutDuration : DialogueSurfaceLayoutPresetDBSO.DefaultFadeOut;
    private readonly LineSurfaceTable _surfaces;
    private readonly DialogueSurfaceState _state;
    private readonly DialogueSpeakerPresentationPolicyDBSO _speakers;
    private readonly DialogueSurfaceLayoutPresetDBSO _layouts;
    private readonly IDisposable _choiceMotion;
    private readonly SeekState _seek;
    private bool _restore;
    private bool _previewHidden;
    internal int PreviewRevision { get; private set; }
    private string _pending;

    public DialogueBoxPresentationController(LineSurfaceTable surfaces, DialogueSurfaceState state,
        DialogueSpeakerPresentationPolicyDBSO speakers, DialogueSurfaceLayoutPresetDBSO layouts,
        IDisposable choiceMotion = null, SeekState seek = null)
    {
        _surfaces = surfaces;
        _state = state;
        _speakers = speakers;
        _layouts = layouts;
        _choiceMotion = choiceMotion;
        _seek = seek;
    }

    public string ActivePrinterId => _state.ActiveId;
    public string SectionPrinterId => _state.Section;
    public string LinkedPrinter(string speaker) => _state.LinkedPrinter(speaker);
    public System.Collections.Generic.IEnumerable<string> PrinterIds => _surfaces.Ids;

    public bool TryGetPrinter(string id, out PrinterSnapshot result)
    {
        result = default;
        if (!_surfaces.Contains(id)) return false;
        result = new PrinterSnapshot(id, _surfaces.DefinitionOf(id), _surfaces.IsDynamic(id), _state,
            _previewHidden && id == ActivePrinterId);
        return true;
    }
    public IPresentationLineSurface ActiveSurface => ActivePrinterId == null ? null : _surfaces.For(ActivePrinterId);
    public TMP_Text LineTextTarget => ActiveSurface?.LineTextTarget;
    public bool UsesTypewriter { get; private set; }
    public bool KeepsCharacterName { get; private set; }
    internal bool ShowsLine => _state.Active?.IsVisible == true;

    public void ReplaceActiveBody(string body) => _state.Active?.ReplaceBody(body);

    // 시크 통과와 실제 표시가 같은 화자·외형·출력기·누적 규칙을 거친다.
    private DialogueBoxCurrentState Prepare(DialogueBoxPresentationContext ctx, bool passThrough,
        out PrinterDirective route, out string id, out LineSurfaceTraits traits)
    {
        DialogueSpeakerPresentationPolicyDBSO.Entry policy = default;
        bool known = ctx.HasCharacterName && _speakers && _speakers.TryFind(ctx.CharacterName, out policy);
        route = new PrinterDirective(ctx.Metadata, _state.Section,
            known && policy.useBoxKindOverride ? policy.boxKind : null, _state.LinkedPrinter(ctx.CharacterName));
        id = _surfaces.Resolve(route.Id);
        var surface = _surfaces.For(id);
        var kind = surface.ResolveKind(route);
        var appearance = new LineAppearance(kind, _state.LayoutFor(id), route.Thought, route.Typewriter);
        traits = surface.TraitsOf(appearance);
        var line = new SurfaceRunLine(ctx.CharacterName, ctx.Text, ctx.FullText, ctx.Metadata);
        string name = known && !string.IsNullOrWhiteSpace(policy.fallbackDisplayName)
            ? policy.fallbackDisplayName : ctx.CharacterName;
        return _state.Prepare(id, appearance, line, name, ctx.HasCharacterName, traits.Accumulates,
            route.RetainHistory, route.Transition != DialogueBoxTransitionKind.Hide, passThrough);
    }

    public void ObservePassThroughLine(EpisodeLine line, string[] tags)
    {
        var ctx = new DialogueBoxPresentationContext(line, tags, null, true);
        var page = Prepare(ctx, true, out var route, out var id, out _);
        _state.Commit(id, page, route.KeepOthers);
        _restore = true;
    }

    public async Awaitable ShowLineAsync(DialogueBoxPresentationContext ctx)
    {
        if (!ctx.Run.IsValid) return;
        _previewHidden = false;
        var page = Prepare(ctx, false, out var route, out var id, out var traits);
        var incoming = _surfaces.For(id);
        bool same = id == ActivePrinterId;
        var transition = route.ResolveTransition(ctx.UseImmediateTransition, ShowsLine, same);
        bool alreadyVisible = !_restore && _state.Find(id)?.IsVisible == true;
        var leaving = same || !route.KeepOthers ? ActiveSurface : null;
        _pending = id;
        if (leaving != null && ShowsLine && !_restore && !ctx.UseImmediateTransition && FadeDownDuration > 0f &&
            transition is DialogueBoxTransitionKind.FadeOutIn or DialogueBoxTransitionKind.Hide)
        {
            await leaving.FadeOutAsync(FadeDownDuration, ctx.Run.VisualToken);
            if (!ctx.Run.IsValid) return;
        }

        foreach (string other in _surfaces.Ids)
        {
            if (other == id || _state.Find(other)?.IsVisible != true) continue;
            if (!route.KeepOthers) _surfaces.For(other).SetVisibleImmediate(false);
            else if (_restore) Restore(other);
        }

        incoming.ShowLine(page.Content(!ctx.UseImmediateTransition && page.IsVisible));
        if (route.ShouldFadeIn(transition, alreadyVisible) && FadeUpDuration > 0f)
        {
            incoming.PrepareHidden();
            await incoming.FadeInAsync(FadeUpDuration, ctx.Run.VisualToken);
            if (!ctx.Run.IsValid) return;
        }
        else incoming.SetVisibleImmediate(page.IsVisible);

        _state.Commit(id, page, route.KeepOthers);
        UsesTypewriter = traits.UsesTypewriter;
        KeepsCharacterName = traits.KeepsCharacterName;
        _pending = null;
        _restore = false;
    }

    // 이미 지나온 창은 완성된 글을 즉시 보여준다. 입력 대기와 앵커는 현재 줄만 소유한다.
    private void Restore(string id)
    {
        var surface = _surfaces.For(id);
        var page = _state.Find(id);
        if (page?.IsVisible == true)
        {
            surface.ShowLine(page.Content(false));
            var text = surface.LineTextTarget;
            if (text) text.maxVisibleCharacters = int.MaxValue;
        }
        surface.SetVisibleImmediate(page?.IsVisible == true);
    }

    internal void SetPreviewVisible(bool visible)
    {
        _previewHidden = !visible;
        if (ShowsLine) ActiveSurface.SetVisibleImmediate(visible);
    }

    public async Awaitable HideForStageStepAsync(LinePresentationRun run, bool immediate)
    {
        if (!ShowsLine) return;
        var visible = ActiveSurface;
        if (!immediate && FadeDownDuration > 0f)
        {
            await visible.FadeOutAsync(FadeDownDuration, run.VisualToken);
            if (!run.IsValid) return;
        }
        visible.SetVisibleImmediate(false);
        ObserveStageHide();
    }

    internal void ObserveStageHide() => _state.SetVisible(ActivePrinterId, false);

    public void CloseAll()
    {
        foreach (string id in _surfaces.Ids) _surfaces.For(id).CloseImmediate();
    }

    public void ResetScene()
    {
        PreviewRevision++;
        _previewHidden = false;
        _restore = false;
        _pending = null;
        _state.Reset();
        CloseAll();
        _surfaces.ReleaseDynamic();
    }

    public void CleanupStale()
    {
        foreach (string id in _surfaces.Ids)
        {
            if (id == _pending) Restore(id);
            else _surfaces.For(id).SetVisibleImmediate(_state.Find(id)?.IsVisible == true);
        }
        _pending = null;
    }

    public void Dispose()
    {
        _choiceMotion?.Dispose();
        _surfaces.Dispose();
    }
}
