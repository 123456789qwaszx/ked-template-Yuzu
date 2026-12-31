using System;
using System.Collections.Generic;

// 장면을 재생한 결과. 표시 여부, 다음 출력 대상과 각 창의 내용을 독립적으로 관리한다.
public sealed class DialogueSurfaceState
{
    private readonly Dictionary<string, DialogueBoxCurrentState> _pages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _styles = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _links = new(StringComparer.OrdinalIgnoreCase);

    public string Section { get; set; }
    public string ActiveId { get; private set; }
    public DialogueBoxCurrentState Active => Find(ActiveId);
    public DialogueBoxCurrentState Find(string id)
        => id != null && _pages.TryGetValue(id, out var page) ? page : null;
    public bool HasRun => Active?.Accumulates == true;
    public DialogueBoxKind RunKind => Active?.Appearance.Kind ?? default;
    public IReadOnlyList<SurfaceRunLine> RunBefore => Active?.RunBefore ?? Array.Empty<SurfaceRunLine>();
    public string OverrideLayoutKey { get; private set; }

    // 원고 화자만 비교한다. 출력기 ID와 표시 이름은 각각의 표기를 유지한다.
    public string LinkedPrinter(string speaker)
        => !string.IsNullOrWhiteSpace(speaker) && _links.TryGetValue(speaker.Trim(), out var id) ? id : null;

    internal void Link(string speaker, string id) => _links[speaker.Trim()] = id;
    internal void Unlink(string speaker) => _links.Remove(speaker.Trim());

    public void SetLayout(string key) => OverrideLayoutKey =
        key == null ? null : DialogueSurfaceLayoutPresetDBSO.NormalizeKey(key);

    public string LayoutFor(string id)
        => OverrideLayoutKey ?? (_styles.TryGetValue(id, out string layout) ? layout : null);

    public void SetStyle(string id, string layout)
    {
        if (layout == null) _styles.Remove(id);
        else _styles[id] = layout;
        Find(id)?.Restyle(LayoutFor(id));
    }

    public void ObserveLine(DialogueBoxKind kind, in SurfaceRunLine line, bool accumulates)
        => ObserveLine(PrinterDirective.DefaultId(kind), new LineAppearance(kind, null, false, false),
            line, line.Speaker, !string.IsNullOrEmpty(line.Speaker), accumulates, false, false, true);

    public DialogueBoxCurrentState ObserveLine(string id, in LineAppearance appearance, in SurfaceRunLine line,
        string displayName, bool named, bool accumulates, bool persistent, bool keepOthers, bool visible)
    {
        var page = Prepare(id, appearance, line, displayName, named, accumulates, persistent, visible, true);
        Commit(id, page, keepOthers);
        return page;
    }

    internal DialogueBoxCurrentState Prepare(string id, in LineAppearance appearance, in SurfaceRunLine line,
        string displayName, bool named, bool accumulates, bool persistent, bool visible, bool inPlace)
    {
        var previous = Find(id);
        bool retain = accumulates && (persistent || previous?.Persistent == true);
        // #msg와 #stack은 연속 구간만 잇는다. 직접 지정하거나 함께 남겨 둔 창은 다른 창을 거쳐도 이어진다.
        bool append = accumulates && previous?.Accumulates == true && !previous.SuppressHistory &&
            (ActiveId == id || retain) &&
            !(appearance.Kind == DialogueBoxKind.Stack && Array.Exists(line.Tags, IsPageBreak));

        // 전환을 취소하면 기존 페이지를 그대로 사용한다. 시크 통과 때만 제자리에서 갱신한다.
        var page = inPlace && previous != null ? previous : new DialogueBoxCurrentState();
        page.Set(appearance, line, displayName, named, accumulates, retain, visible, append ? previous : null);
        return page;
    }

    internal void Commit(string id, DialogueBoxCurrentState page, bool keepOthers)
    {
        if (!keepOthers)
            foreach (var item in _pages)
                if (item.Key != id) item.Value.IsVisible = false;
        if (keepOthers && ActiveId != id) Active?.RetainHistory();
        _pages[id] = page;
        ActiveId = id;
    }

    private static bool IsPageBreak(string tag) => string.Equals(tag?.TrimStart('#'), "nvlpage",
        StringComparison.OrdinalIgnoreCase);

    public bool SetVisible(string id, bool visible)
    {
        var page = Find(id);
        if (page == null) return false;
        page.IsVisible = visible;
        return true;
    }

    public void Clear(string id)
    {
        _pages.Remove(id);
        if (ActiveId == id) ActiveId = null;
    }

    public void Release(string id)
    {
        Clear(id);
        _styles.Remove(id);
        if (Section == id) Section = null;
        if (_links.ContainsValue(id))
        {
            var removed = new List<string>();
            foreach (var pair in _links)
                if (pair.Value == id) removed.Add(pair.Key);
            foreach (string speaker in removed) _links.Remove(speaker);
        }
    }

    public void Reset()
    {
        Section = ActiveId = OverrideLayoutKey = null;
        _links.Clear();
        _styles.Clear();
        _pages.Clear();
    }
}
