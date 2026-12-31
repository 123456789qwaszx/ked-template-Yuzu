using System;
using Ked.Presentation.Core;
using TMPro;

public enum SeekLineDecision
{
    NotSeeking = 0,
    SkipVisualAndDispatchSeekNext,
    TargetLineReached,
}

public sealed class LinePresentationContext
{
    // Input — 구운 줄과 그 줄의 넘김 신호(docs/PLAN_runtime-owns-script.md 2단계)
    public EpisodeLine Line { get; set; }

    // 줄의 꼬리표 — Line.Tags를 배열로(넘김 · 대사창의 꼬리표 읽기가 배열을 받는다).
    public string[] Tags { get; set; }

    public LineAdvanceTokens Token { get; set; }

    // 이 줄을 보이던 재생이 버려졌나 — 줄을 보이는 자리(LinePresentationHost.Abandon)가 정한다. null이면 버려지지 않는다.
    // 버려진 줄은 늦게 빠져나오며 공유 상태(대사창 · 줄 표시 상태)를 건드리면 안 된다 — 새 재생의 것이다.
    public Func<bool> IsAbandoned { get; set; }
    public bool ShouldUseImmediateTransition { get; set; }
    public bool IsRapidSkip { get; set; }

    // Seek Kind
    public SeekKind EntrySeekKind { get; set; }
    
    // Record Decision
    public LineRecordDecision RecordDecision { get; set; }

    // Seek Decision
    public SeekLineDecision SeekDecision { get; set; }

    // Advance Mode
    public LineAdvanceMode AdvanceMode { get; set; }

    // Visual Run
    public LinePresentationRun Run { get; set; }

    // 이번 줄을 표시한 출력기. 화면 전환 뒤 다른 창이 선택돼도 이 줄의 대상은 바뀌지 않는다.
    public IPresentationLineSurface Surface { get; internal set; }
    public string PrinterId { get; internal set; }
    internal bool UsesTypewriter { get; set; }
    internal bool BodyOnly { get; set; }
    public TMP_Text LineText { get; set; }
    public string Text { get; set; }

    // Phase Tracking
    public LinePresentationPhase Phase { get; set; } = LinePresentationPhase.None;
}
