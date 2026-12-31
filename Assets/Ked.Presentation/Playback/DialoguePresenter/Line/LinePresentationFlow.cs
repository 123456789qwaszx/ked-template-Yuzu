using System;
using UnityEngine;

// 줄 하나를 정해진 차례(phase)로 보인다. 받는 줄은 구운 줄(EpisodeLine)이다.

// Runs one line presentation transaction through its explicit phase sequence.
public sealed class LinePresentationFlow
{
    public event Action LineDisplayed;
    // 시크 통과 줄과 정상 플레이를 구분해 호스트가 읽음·해금 정책을 결정한다.
    public event Action<Ked.Presentation.Core.EpisodeLine, bool> LineEntering;

    // 표시가 끝난 줄의 입력 대기 구간만 노출한다. 시크 통과·정지 시각·다음 줄에는 남기지 않는다.
    private LinePresentationContext _displayed;
    public LinePresentationContext DisplayedLine => _boxPresentation.ShowsLine ? _displayed : null;
    // 타자기가 연출 앵커를 실행하는 동안에도 장면은 움직인다. 본문 편집은 여전히 입력 대기 중에만 허용한다.
    private LinePresentationContext _typing;
    public LinePresentationContext StudioLine => DisplayedLine ??
        (_boxPresentation.ShowsLine && _typing?.Phase is LinePresentationPhase.TypewriterReady
            or LinePresentationPhase.TypewriterCompleted ? _typing : null);
    public bool StandReady => _displayed?.Line.Id == StandScript.LineId && _displayed.Run.IsValid;
    public IPresentationLineSurface VisibleSurface => _boxPresentation.ShowsLine ? _boxPresentation.ActiveSurface : null;
    public bool CanReplaceBody => DisplayedLine is { UsesTypewriter: true, BodyOnly: true };

    // 현재 줄의 화면 편집만 반영한다. 대본·백로그·화자 정보는 그대로 둔다.
    public void RecordDisplayedBody(LinePresentationContext line, string body)
    {
        if (!CanReplaceBody || !ReferenceEquals(line, _displayed) || !line.Run.IsValid) return;
        line.Text = body;
        _boxPresentation.ReplaceActiveBody(body);
    }

    // (줄, 시각, 일부 명령 누락). 장면을 새로 열든 멈춘 줄을 다시 쓰든 적용이 끝난 뒤 한 번 알린다.
    public event Action<string, long, bool> TimePreviewApplied;

    // 앞 앵커부터 실행하는 목표 줄만 기록 후보로 보낸다. 실제 수집 여부는 호스트가 고른다.
    public Func<string, LinePlaybackTrace> BeginPreviewTrace { private get; set; }
    public long? PreviewTimeUs { get; set; }
    public Func<CommandSpecBase, Action> CapturePreviewState { private get; set; }
    private LinePreviewSession _heldPreview;
    private (float Speed, float Multiplier) _previewSpeed;
    private int _previewPrinters;

    public void InvalidateTimePreview() => _heldPreview = null;

    public bool TrySeekPreview(string lineId, long us)
    {
        // 글자 속도, 출력 창이나 배치가 바뀌면 공개 시각과 TMP 대상을 다시 구한다.
        if (!PreviewTimeUs.HasValue || _heldPreview == null ||
            _previewPrinters != _boxPresentation.PreviewRevision ||
            _previewSpeed != (_typewriter.unitsPerSecond, _typewriter.SpeedMultiplier) ||
            !_heldPreview.TrySeek(lineId, us))
            return false;

        PreviewTimeUs = us;
        TimePreviewApplied?.Invoke(lineId, us, _heldPreview.Partial);
        return true;
    }

    private readonly LineBoundary _lineBoundary;
    private readonly LineDisplayState _lineDisplayState;
    private readonly SeekState _seekState;
    private readonly DialogueBoxPresentationController _boxPresentation;
    private readonly EllipsisBreathTypewriter _typewriter;
    private readonly StepHead _stepHead;
    private readonly StageStepFlow _stageStep;
    private readonly InlineCommandTrack _inlineCommands;
    private readonly LineHurrySpeedController _lineHurrySpeed;

    public LinePresentationFlow(
        LineBoundary lineBoundary,
        LineDisplayState lineDisplayState,
        SeekState seekState,
        DialogueBoxPresentationController boxPresentation,
        EllipsisBreathTypewriter typewriter,
        StepHead stepHead,
        StageStepFlow stageStep,
        InlineCommandTrack inlineCommands,
        LineHurrySpeedController lineHurrySpeed)
    {
        _lineBoundary = lineBoundary;
        _lineDisplayState = lineDisplayState;
        _seekState = seekState;
        _boxPresentation = boxPresentation;
        _typewriter = typewriter;
        _stepHead = stepHead;
        _stageStep = stageStep;
        _inlineCommands = inlineCommands;
        _lineHurrySpeed = lineHurrySpeed;
    }

    public async Awaitable RunAsync(
        LinePresentationContext ctx,
        Func<LinePresentationRun> beginRun,
        Func<LineAdvanceTokens, Awaitable> waitForAdvance)
    {
        _displayed = null;
        _typing = null;
        InvalidateTimePreview();
        SetPhase(ctx, LinePresentationPhase.LineReceived);
        
        _lineDisplayState.MarkLineEntered();
        LineMeta meta = _lineBoundary.BuildLineMeta(ctx.Line);
        
        // Phase: LineRuntimeStateResolved
        ctx.EntrySeekKind = _seekState.Kind;
        _seekState.ObserveLine(meta.lineId);

        ctx.SeekDecision   = ResolveSeekDecision(ctx.EntrySeekKind);
        ctx.RecordDecision = LineRecordPolicy.Resolve(ctx.EntrySeekKind);
        ctx.AdvanceMode    = LineAdvancePolicy.Resolve(ctx.EntrySeekKind, ctx.SeekDecision, ctx.Tags);
        SetPhase(ctx, LinePresentationPhase.LineRuntimeStateResolved);
        
        // Phase: LineEnteredCommitted
        string voiceKey = _stepHead.FindVoiceKey(ctx.Line);
        _lineBoundary.CommitLineEntered(meta, voiceKey, ctx.RecordDecision);
        bool autoAdvance = ctx.AdvanceMode == LineAdvanceMode.AutoWhenShown;
        float autoHold = 0f;

        if (autoAdvance)
            LineAdvanceTag.TryGetAuto(ctx.Tags, out autoHold);

        bool seekPassThrough = ctx.SeekDecision == SeekLineDecision.SkipVisualAndDispatchSeekNext;
        bool seekArrived = ctx.SeekDecision == SeekLineDecision.TargetLineReached;

        // 줄에 들어선다 — 앞 줄의 서두르기와 보이스가 끝나고, 글의 표지와 쌓인 <<at>>이 이 줄의 앵커가 된다.
        // 여기서부터 이 줄이 제 연출을 모두 실행한다: 앞 앵커 → start → 글 표지 → end(docs/PLAN_line-anchor.md §4).
        LineEntering?.Invoke(ctx.Line, ctx.EntrySeekKind == SeekKind.None);
        _stepHead.Enter();
        LinePlaybackTrace trace = seekArrived && _seekState.TargetPlaysPrelude
            ? BeginPreviewTrace?.Invoke(meta.lineId)
            : null;
        _inlineCommands.Begin(ctx.Line, ctx.Token.HurryUpToken, trace);

        // 앞 앵커 — 대사창이 열리기 전. 시크가 지나가는 줄과 시크로 닿은 줄은 기다리지 않고 끝값으로 놓는다(A11).
        // 시크가 살아 있는 동안이라야 명령이 압축된다 — 시크를 끝내기 전에 한다.
        // 지금 줄 다시 재생(T)과 줄 미리 보기의 목표 줄은 예외 — 시크를 끝낸 뒤 앞 앵커를 제 속도로 돌린다(아래 Prelude).
        bool hasPrelude = _stageStep.HasLinePrelude;
        bool snapPrelude = seekPassThrough || (seekArrived && !_seekState.TargetPlaysPrelude);

        if (hasPrelude && snapPrelude)
        {
            _stageStep.PlayLinePreludeSnapped();
            hasPrelude = false;
        }

        if (seekArrived)
        {
            _seekState.End(SeekEndReason.Arrived);
        }

        // 루트에서 목표 줄 직전까지는 기존 시크가 무대를 만든다. 이 줄만 지정 시각에 멈춘다.
        if (seekArrived && PreviewTimeUs is long timeUs)
        {
            ctx.Run = beginRun();
            var session = _inlineCommands.CreateTimePreview(meta.lineId, ctx.Run.VisualToken, CapturePreviewState);
            _heldPreview = session;
            _previewPrinters = _boxPresentation.PreviewRevision;
            _previewSpeed = (_typewriter.unitsPerSecond, _typewriter.SpeedMultiplier);
            try
            {
                await ShowAtTimeAsync(ctx, session, timeUs);
                if (!ctx.Run.IsValid)
                    return;

                SetPhase(ctx, LinePresentationPhase.PreviewHeld);
                if (ReferenceEquals(_heldPreview, session))
                    TimePreviewApplied?.Invoke(meta.lineId, timeUs, session.Partial);
                Debug.Log($"[시각 미리 보기] {meta.lineId} {timeUs}us (장면 재구성)");
                await waitForAdvance(ctx.Token);
            }
            finally
            {
                if (ReferenceEquals(_heldPreview, session))
                    InvalidateTimePreview();
            }
            return;
        }

        if (hasPrelude)
        {
            // Phase: Prelude — 대사창을 닫고 앞 앵커를 차례로 연다. 이 줄의 화면 수명은 여기서 시작한다.
            ctx.Run = beginRun();
            SetPhase(ctx, LinePresentationPhase.Prelude);

            await _stageStep.RunLinePreludeAsync(ctx.Run);

            if (!ctx.Run.IsValid) {
                await CompleteStaleAfterBoxAsync(ctx, waitForAdvance);
                return;
            }
        }

        // start — 대사창이 열리는 때. #auto의 머무름은 여기서부터 잰다(AR11).
        _lineDisplayState.MarkLineStarted();
        _lineDisplayState.SetLineAutoAdvance(autoAdvance, autoHold);

        // start의 <<at>> — 그 명령이 다 돈 뒤에 장면 BGM을 맞춘다. 글 표지 · end는 타자기가 글자 자리에서 연다.
        _inlineCommands.PlayStart();
        _stepHead.Settle(seekPassThrough);
        SetPhase(ctx, LinePresentationPhase.LineEnteredCommitted);
        
        if (seekPassThrough) {
            RunSeekPassThrough(ctx);
            return;
        }

        // Phase: VisualRunStarted — 앞 앵커가 열어 둔 화면 수명이 있으면 그대로 쓴다.
        ctx.Run ??= beginRun();
        SetPhase(ctx, LinePresentationPhase.VisualRunStarted);

        // Phase: BoxTransitioning -> BoxReady
        await PrepareLineAsync(ctx, ctx.ShouldUseImmediateTransition);

        SetPhase(ctx, LinePresentationPhase.DialogueSurfaceResolved);

        if (!ctx.Run.IsValid) {
            await CompleteStaleAfterBoxAsync(ctx, waitForAdvance);
            return;
        }

        // 타자기를 쓰지 않는 창은 직접 공개하는 내용(예: 입력 표시 뒤의 말풍선)이 끝날 때까지 기다린다.
        if (ctx.UsesTypewriter)
        {
            // Phase: TypewriterReady
            _typing = ctx;
            SetPhase(ctx, LinePresentationPhase.TypewriterReady);

            trace?.TypingStarted(_typewriter.unitsPerSecond, _typewriter.SpeedMultiplier, !ctx.BodyOnly);

            // Phase: TypewriterCompleted
            try
            {
                await _typewriter
                    .RunTypewriter(
                        ctx.Token.HurryUpToken,
                        ctx.Token.NextContentToken,
                        _lineHurrySpeed.Enter, trace)
                    .SuppressCancellationThrow();
            }
            finally
            {
                _lineHurrySpeed.Exit();
            }

            trace?.TypingEnded();
            SetPhase(ctx, LinePresentationPhase.TypewriterCompleted);

            if (!ctx.Run.IsValid) {
                await CompleteStaleAfterTypewriterAsync(ctx, waitForAdvance);
                return;
            }
        }
        else if (ctx.Surface?.View is IPresentationLineReveal reveal)
        {
            while (AwaitingReveal(ctx, reveal))
                await Awaitable.NextFrameAsync();
            if (Abandon(ctx)) return;
            if (!ctx.Run.IsValid)
            {
                await CompleteStaleAfterTypewriterAsync(ctx, waitForAdvance);
                return;
            }
        }

        // 타자기가 닿지 않은 앵커 — 글 끝의 표지, end, 표지를 잃은 것, 다 보이기 전에 넘어간 줄, 글 칸이 없는 줄.
        // 타자기를 건너뛰는 줄(메신저 말풍선)은 여기서 전부 실행된다 — 글자 자리가 없다.
        // 관문(AR3)을 지나 차례로 열고, end의 간격만큼 머문다(AR4). 넘어간 줄은 기다리지 않는다 — 끝 상태는 접힘과 같아야 한다.
        // 끊긴 줄(위 · 아래)은 실행하지 않는다 — 장면을 다시 접는다.
        await _inlineCommands.OpenRemainingAsync(ctx.Run, ctx.Token.NextContentToken);

        if (!ctx.Run.IsValid) {
            await CompleteStaleAfterTypewriterAsync(ctx, waitForAdvance);
            return;
        }

        // Phase: DisplayCommitted
        _lineDisplayState.MarkLineDisplayCompleted("normal");

        SetPhase(ctx, LinePresentationPhase.DisplayCommitted);

        trace?.Displayed(ctx.Run.VisualToken, ctx.Token.HurryUpToken);
        LineDisplayed?.Invoke();

        // Phase: WaitingForAdvance -> Completed
        SetPhase(ctx, LinePresentationPhase.WaitingForAdvance);
        _typing = null;
        _displayed = ctx;
        try { await waitForAdvance(ctx.Token); }
        finally
        {
            if (ReferenceEquals(_displayed, ctx)) _displayed = null;
        }

        SetPhase(ctx, LinePresentationPhase.Completed);
    }
    
    // 이전 줄의 취소 신호로 재사용된 창의 새 연출을 끝내지 않는다.
    internal static bool AwaitingReveal(LinePresentationContext ctx, IPresentationLineReveal reveal)
    {
        if (!ctx.Run.IsValid || ctx.IsAbandoned?.Invoke() == true || !reveal.IsRevealing)
            return false;
        if (!ctx.IsRapidSkip && !ctx.ShouldUseImmediateTransition &&
            !ctx.Token.HurryUpToken.IsCancellationRequested && !ctx.Token.NextContentToken.IsCancellationRequested)
            return true;
        reveal.CompleteReveal();
        return false;
    }

    // 재생과 시간 미리보기 모두 출력기가 최종 문자열을 그린 뒤 같은 공개 대상과 앵커 위치를 사용한다.
    private async Awaitable PrepareLineAsync(LinePresentationContext ctx, bool immediate)
    {
        await _boxPresentation.ShowLineAsync(new DialogueBoxPresentationContext(
            ctx.Line, ctx.Tags, ctx.Run, immediate));
        if (!ctx.Run.IsValid) return;

        ctx.PrinterId = _boxPresentation.ActivePrinterId;
        ctx.Surface = _boxPresentation.ActiveSurface;
        ctx.LineText = ctx.Surface?.LineTextTarget;
        ctx.Text = ctx.LineText == null ? null : ctx.LineText.text;
        ctx.BodyOnly = ctx.Text == ctx.Line.Body && !_boxPresentation.KeepsCharacterName;
        ctx.UsesTypewriter = _boxPresentation.UsesTypewriter && ctx.LineText != null;
        if (ctx.UsesTypewriter)
            _inlineCommands.RevealMap = _typewriter.PrepareForContent(ctx.LineText, ctx.Line.Body);
    }

    private async Awaitable ShowAtTimeAsync(LinePresentationContext ctx, LinePreviewSession session, long timeUs)
    {
        LineTimePreview preview = session.Begin(timeUs);
        if (_stageStep.HasLinePrelude)
            await _boxPresentation.HideForStageStepAsync(ctx.Run, immediate: true);

        if (!ctx.Run.IsValid)
            return;
        if (!preview.RunToStart())
        {
            session.Hold(null, _boxPresentation.SetPreviewVisible);
            return;
        }

        // 대사창 자체의 UI 페이드는 재생 시간에 속하지 않는다.
        await PrepareLineAsync(ctx, immediate: true);
        if (!ctx.Run.IsValid)
            return;

        Action<LineTimePreview> sample;
        if (ctx.UsesTypewriter)
            sample = _typewriter.PrepareTimePreview();
        else
            sample = time => time.RunText(Array.Empty<double>(), null);

        sample(preview);
        session.Hold(sample, _boxPresentation.SetPreviewVisible);
    }

    private void RunSeekPassThrough(LinePresentationContext ctx)
    {
        SetPhase(ctx, LinePresentationPhase.SeekPassThrough);

        // 일반 재생처럼 start 직후 대상을 결정한다. 글 표지·end의 선택 명령은 다음 줄부터 적용된다.
        _boxPresentation.ObservePassThroughLine(ctx.Line, ctx.Tags);
        _inlineCommands.PlayRemaining();

        _boxPresentation.CloseAll();
        _lineDisplayState.MarkLineDisplayCompleted("passThrough");
    }

    private async Awaitable CompleteStaleAfterBoxAsync(
        LinePresentationContext ctx,
        Func<LineAdvanceTokens, Awaitable> waitForAdvance)
    {
        if (Abandon(ctx))
            return;

        SetPhase(ctx, LinePresentationPhase.Stale);

        _boxPresentation.CleanupStale();
        _lineDisplayState.MarkLineTornDown("StaleAfterBox");

        SetPhase(ctx, LinePresentationPhase.WaitingForAdvance);
        await waitForAdvance(ctx.Token);

        SetPhase(ctx, LinePresentationPhase.Completed);
    }

    private async Awaitable CompleteStaleAfterTypewriterAsync(
        LinePresentationContext ctx,
        Func<LineAdvanceTokens, Awaitable> waitForAdvance)
    {
        if (Abandon(ctx))
            return;

        SetPhase(ctx, LinePresentationPhase.Stale);

        _lineDisplayState.MarkLineTornDown("StaleAfterTypewriter");

        SetPhase(ctx, LinePresentationPhase.WaitingForAdvance);
        await waitForAdvance(ctx.Token);

        SetPhase(ctx, LinePresentationPhase.Completed);
    }
    
    // 버려진 재생의 줄이면 아무것도 정리하지 않고 빠져나온다 — 무대 · 대사창은 이미 새 재생의 것이다.
    private static bool Abandon(LinePresentationContext ctx)
    {
        if (ctx.IsAbandoned == null || !ctx.IsAbandoned())
            return false;

        SetPhase(ctx, LinePresentationPhase.Abandoned);
        return true;
    }

    private SeekLineDecision ResolveSeekDecision(SeekKind entrySeekKind)
    {
        if (entrySeekKind == SeekKind.None)
            return SeekLineDecision.NotSeeking;

        return _seekState.LastObservedIsTarget
            ? SeekLineDecision.TargetLineReached
            : SeekLineDecision.SkipVisualAndDispatchSeekNext;
    }

    private static void SetPhase(LinePresentationContext ctx, LinePresentationPhase phase)
    {
        ctx.Phase = phase;
    }
}
