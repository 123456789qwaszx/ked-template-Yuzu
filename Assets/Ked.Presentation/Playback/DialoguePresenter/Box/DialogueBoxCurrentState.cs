using System;
using System.Collections.Generic;

// 출력기 한 개에 보존된 내용. 프리팹, TMP와 독립적이므로 시크 도중에도 쌓을 수 있다.
public sealed class DialogueBoxCurrentState
{
    private readonly List<SurfaceRunLine> _previous = new();
    private SurfaceRunLine _current;
    private string _displayName;
    private bool _named;

    public bool IsVisible { get; internal set; }
    public bool HasContent { get; private set; }
    public bool Accumulates { get; private set; }
    public bool Persistent { get; private set; }
    public bool SuppressHistory { get; private set; }
    public LineAppearance Appearance { get; private set; }
    public IReadOnlyList<SurfaceRunLine> RunBefore => _previous;
    public SurfaceRunLine Current => _current;

    internal void RetainHistory()
    {
        if (Accumulates && IsVisible) Persistent = true;
    }

    internal void Set(in LineAppearance appearance, in SurfaceRunLine line, string displayName,
        bool named, bool accumulates, bool persistent, bool visible, DialogueBoxCurrentState previous)
    {
        if (previous == null)
            _previous.Clear();
        else if (previous.HasContent)
        {
            if (previous != this) _previous.AddRange(previous._previous);
            _previous.Add(previous._current);
        }

        Appearance = appearance;
        _current = line;
        _displayName = displayName;
        _named = named;
        HasContent = true;
        IsVisible = visible;
        Persistent = persistent;
        Accumulates = accumulates;
        SuppressHistory = appearance.Kind == DialogueBoxKind.Stack && !visible;
    }

    internal void ReplaceBody(string body)
    {
        string full = _current.FullText;
        if (full.EndsWith(_current.Text, StringComparison.Ordinal))
            full = full.Substring(0, full.Length - _current.Text.Length) + body;
        else full = body;
        _current = new SurfaceRunLine(_current.Speaker, body, full, _current.Tags);
    }

    internal void Restyle(string layout)
        => Appearance = new LineAppearance(Appearance.Kind, layout, Appearance.Thought, Appearance.Typewriter);

    internal LineSurfaceContent Content(bool animate)
        => new(Appearance, _current.Text, _current.FullText, _current.Speaker, _displayName, _named,
            _current.Tags, _previous, animate);
}
