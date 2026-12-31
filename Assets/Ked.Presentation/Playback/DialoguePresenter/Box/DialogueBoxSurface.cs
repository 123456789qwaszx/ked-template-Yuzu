using System.Threading;
using TMPro;
using UnityEngine;

/// <summary>
/// 대사창의 표면 — 대사창 뷰를 감싸고, 그 줄의 배치와 초상 칸을 얹은 뒤 글을 넣는다.
/// 컨트롤러는 이 차례를 모른다(IPresentationLineSurface).
/// </summary>
public sealed class DialogueBoxSurface : IPresentationLineSurface, IPresentationPrinterBinding
{
    private readonly IPresentationDialogueBoxView _box;
    private readonly DialogueSurfaceLayoutPresetDBSO _surfaceLayoutDb;

    // 초상 칸을 켜는 배치(Entry.usePortrait)의 줄에 그림을 내는 촬영소. 없으면(null) 초상 칸은 늘 꺼져 있다.
    private readonly PortraitStudio _portraitStudio;
    private bool _visible;
    private bool _studioLayout;
    private bool _shared;

    public System.IDisposable BindPrinter(string id)
    {
        if (!_portraitStudio) return null;
        var frame = (_box as IPresentationPortraitView)?.PortraitFrame;
        return _portraitStudio.Register(id, frame, () => _visible, () => _studioLayout && !_shared,
            shared =>
            {
                _shared = shared;
                ApplyPortrait();
            });
    }

    public DialogueBoxSurface(
        IPresentationDialogueBoxView box,
        DialogueSurfaceLayoutPresetDBSO surfaceLayoutDb,
        PortraitStudio portraitStudio)
    {
        _box = box;
        _surfaceLayoutDb = surfaceLayoutDb;
        _portraitStudio = portraitStudio;
    }

    public TMP_Text LineTextTarget => _box.GetLineText();

    // 이름을 글 앞에 붙이는 배치(자막)에서 이름과 글 사이.
    private const string NameInLineSeparator = " : ";

    public IPresentationLineSurfaceView View => _box;

    public DialogueBoxKind ResolveKind(in PrinterDirective route)
    {
        // 기존 원고의 배치 지시를 유지한다. ID로 지정한 창은 자신의 프리팹에서 기본 배치를 얻는다.
        if (route.Kind is DialogueBoxKind.Stack or DialogueBoxKind.Messenger ||
            (route.Explicit && route.Kind is DialogueBoxKind.Surface or DialogueBoxKind.Thought))
        {
            var kind = (_box as IPresentationPrinterLayout)?.DefaultKind ?? DialogueBoxKind.Surface;
            return kind == DialogueBoxKind.Portrait && route.Thought ? DialogueBoxKind.Thought : kind;
        }
        return route.Kind;
    }

    public LineSurfaceTraits TraitsOf(in LineAppearance appearance)
        => new(usesTypewriter: appearance.Typewriter || !LayoutFor(appearance).nameInLine,
            accumulates: false, keepsCharacterName: false);

    // ApplySurfaceLayout이 이름 표시 여부를 정하고, PrimeText가 그걸 읽는 순서다.
    public void ShowLine(in LineSurfaceContent content)
    {
        _box.ResetPresentationTransform();

        DialogueSurfaceLayoutPresetDBSO.Entry layout = LayoutFor(content.Appearance);
        _box.ApplySurfaceLayout(layout);
        _studioLayout = layout.usePortrait;
        ApplyPortrait();

        if (!layout.nameInLine)
        {
            _box.PrimeText(content.Text, content.CharacterName, content.HasCharacterName);
            return;
        }

        // 자막 — 이름표 없이 「화자 : 글」 한 줄로, 글자를 다 보인 채로 둔다(타자기가 열지 않는다).
        bool named = content.HasCharacterName && !string.IsNullOrEmpty(content.CharacterName);
        string text = named ? content.CharacterName + NameInLineSeparator + content.Text : content.Text;

        _box.PrimeText(text, content.CharacterName, hasCharacterName: false);

        TMP_Text line = _box.GetLineText();

        if (line != null && !content.Appearance.Typewriter)
            line.maxVisibleCharacters = int.MaxValue;
    }

    public void CloseImmediate()
    {
        _visible = _studioLayout = false;
        _box.SetVisibleImmediate(false);
        _box.SetPortrait(null, null);
    }

    public void SetVisibleImmediate(bool visible)
    {
        _visible = visible;
        _box.SetVisibleImmediate(visible);
    }
    public void PrepareHidden() => _box.PrepareHidden();
    public Awaitable FadeInAsync(float duration, CancellationToken token)
    {
        _visible = true;
        return _box.FadeInAsync(duration, token);
    }
    public Awaitable FadeOutAsync(float duration, CancellationToken token) => _box.FadeOutAsync(duration, token);

    private DialogueSurfaceLayoutPresetDBSO.Entry LayoutFor(in LineAppearance appearance)
    {
        var layout = appearance.LayoutKey != null
            ? _surfaceLayoutDb.FindOrDefault(appearance.LayoutKey)
            : _surfaceLayoutDb.FindByKind(appearance.Kind);
        if (appearance.Thought && layout.kind != DialogueBoxKind.Thought)
        {
            var thought = _surfaceLayoutDb.FindByKind(DialogueBoxKind.Thought);
            if (thought.overrideBoxColor)
            {
                layout.overrideBoxColor = true;
                layout.boxColor = thought.boxColor;
            }
            if (thought.overrideLineColor)
            {
                layout.overrideLineColor = true;
                layout.lineColor = thought.lineColor;
            }
        }
        return layout;
    }

    // 공유 슬롯을 연결하면 표시 프레임을 그 슬롯에 맡긴다. 해제하면 현재 배치의 독립 초상으로 복귀한다.
    private void ApplyPortrait()
    {
        if (_shared || !_studioLayout || _portraitStudio == null)
        {
            _box.SetPortrait(null, null);
            return;
        }

        // 촬영소의 인물은 그 줄의 앞 앵커 · start의 명령으로 이미 서 있다. 아직 한 프레임도 찍히지 않았어도 칸은 켠다 —
        // 그 프레임 끝에 찍힌다. 인물이 없다는 판정(HasSubject)은 촬영소가 다음 LateUpdate에야 알므로 여기서 묻지 않는다.
        _box.SetPortrait(_portraitStudio.Texture, _portraitStudio.ReadCellRect);
    }
}
