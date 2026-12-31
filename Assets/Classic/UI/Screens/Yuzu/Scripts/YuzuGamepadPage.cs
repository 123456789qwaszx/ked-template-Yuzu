namespace Ked.Samples.UI
{
    [UIViewKey("Yuzu.Gamepad")]
    public sealed class YuzuGamepadPage : YuzuSettingsPage
    {
        public Choice enabledPad;
        public YuzuButton[] slots;
        public TMPro.TMP_Text[] buttonNames;
        public Tile[] commands;
        public YuzuButton remap;
        public UnityEngine.UI.Image ghost;
        public TMPro.TMP_Text ghostText;
        public TMPro.TMP_Text heading, instructions;
    }
}
