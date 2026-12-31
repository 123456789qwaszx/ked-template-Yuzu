// 편집 도구에는 글자 공개 중인 TMP, 가변 이력 목록과 뷰를 넘기지 않는다.
// Visible은 연출상 표시 여부다. 퀵 메뉴로 HUD 전체를 숨기거나 알파를 낮춰도 바뀌지 않는다.
public readonly struct PrinterSnapshot
{
    public readonly string Id;
    public readonly string Definition;
    public readonly bool Dynamic;
    public readonly bool Active;
    public readonly bool SelectedForSection;
    public readonly bool Visible;
    public readonly string LayoutKey;
    public readonly DialogueBoxKind? Kind;
    public readonly string Body;
    public readonly int LineCount;

    internal PrinterSnapshot(string id, string definition, bool dynamicInstance,
        DialogueSurfaceState state, bool previewHidden)
    {
        var page = state.Find(id);
        Id = id;
        Definition = definition;
        Dynamic = dynamicInstance;
        Active = id == state.ActiveId;
        SelectedForSection = id == state.Section;
        Visible = !previewHidden && page?.IsVisible == true;
        LayoutKey = page == null ? state.LayoutFor(id) : page.Appearance.LayoutKey;
        Kind = page?.Appearance.Kind;
        Body = page?.Current.Text;
        LineCount = page == null ? 0 : page.RunBefore.Count + 1;
    }
}
