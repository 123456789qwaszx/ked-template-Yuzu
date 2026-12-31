using System;
using System.Collections.Generic;

// 장면을 재생한 결과. 표시 여부, 다음 출력 대상과 각 창의 내용을 독립적으로 관리한다.
public sealed class DialogueSurfaceState
{
    private readonly Dictionary<string, DialogueBoxCurrentState> _pages = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _styles = new(StringComparer.Ordinal);

    public string Section { get; set; }
    public string ActiveId { get; private set; }
    public DialogueBoxCurrentState Active => Find(ActiveId);
    public DialogueBoxCurrentState Find(string id)
        => id != null && _pages.TryGetValue(id, out var page) ? page : null;
    public bool HasRun => Active?.Accumulates == true;
    public DialogueBoxKind RunKind => Active?.Appearance.Kind ?? default;
    public IReadOnlyList<SurfaceRunLine> RunBefore => Active?.RunBefore ?? Array.Empty<SurfaceRunLine>();
    public string OverrideLayoutKey { get; private set; }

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
        // 구형 #msg와 #stack은 연속된 구간만 합친다. ID가 명시된 대화와 보존한 창은 다시 불러올 수 있다.
        var page = Find(id) ?? new DialogueBoxCurrentState();
        if (!inPlace) page = page.CopyForDisplay();
        bool newPage = (ActiveId != id && !page.Persistent) ||
            (appearance.Kind == DialogueBoxKind.Stack && Array.Exists(line.Tags, IsPageBreak));
        page.Set(appearance, line, displayName, named, accumulates, persistent || page.Persistent,
            visible, newPage);
        return page;
    }

    internal void Commit(string id, DialogueBoxCurrentState page, bool keepOthers)
    {
        if (!keepOthers)
            foreach (var item in _pages)
                if (item.Key != id) item.Value.IsVisible = false;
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
    }

    public void Reset()
    {
        Section = ActiveId = OverrideLayoutKey = null;
        _styles.Clear();
        _pages.Clear();
    }
}
