namespace Ked.Samples.UI
{
    [UIViewKey("Yuzu.Text")]
    public sealed class YuzuTextPage : YuzuSettingsPage
    {
        public YuzuUI.RangeRow speed, delay, scale, opacity, shade;
        public Choice skip, outline, instant, ctrl, resumeSkip, resumeAuto;
        public TMPro.TMP_Text preview;

        private float _previewSize;
        protected override void OnInitialize() => _previewSize = preview.fontSize;
        protected override void OnPresented(in UIAppliedTheme theme) =>
            preview.fontSize = _previewSize * theme.TextScale;
    }
}
