namespace Ked.Samples.UI
{
    [UIViewKey("Yuzu.Text")]
    public sealed class YuzuTextPage : YuzuSettingsPage
    {
        public YuzuUI.RangeRow speed, delay, scale, opacity, shade;
        public Choice skip, outline, instant, ctrl, resumeSkip, resumeAuto;
        public TMPro.TMP_Text preview;
    }
}
