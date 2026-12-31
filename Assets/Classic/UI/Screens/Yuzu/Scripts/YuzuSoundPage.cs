namespace Ked.Samples.UI
{
    [UIViewKey("Yuzu.Sound")]
    public sealed class YuzuSoundPage : YuzuSettingsPage
    {
        public YuzuUI.RangeRow[] volume, voices;
        public Choice mute;
        public TMPro.TMP_Text heading, empty, pageNumber;
        public YuzuButton previous, next;
    }
}
