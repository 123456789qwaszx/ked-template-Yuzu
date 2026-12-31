namespace Ked.Samples.UI
{
    [UIViewKey("Yuzu.Basic")]
    public sealed class YuzuBasicPage : YuzuSettingsPage
    {
        public Choice mode, size, skip, mute;
        public YuzuUI.RangeRow speed, delay;
        public YuzuUI.RangeRow[] volume;
    }
}
