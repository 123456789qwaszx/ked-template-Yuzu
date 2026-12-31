namespace Ked.Samples.UI
{
    [UIViewKey("Yuzu.Display")]
    public sealed class YuzuDisplayPage : YuzuSettingsPage
    {
        public Choice mode, size, chapter, portrait, hover;
        public UnityEngine.UI.Image preview;
        public TMPro.TMP_Text heading, resolution;
    }
}
