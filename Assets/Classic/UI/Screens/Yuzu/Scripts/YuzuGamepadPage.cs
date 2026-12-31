namespace Ked.Samples.UI
{
    [UIViewKey("Yuzu.Gamepad")]
    public sealed class YuzuGamepadPage : YuzuSettingsPage
    {
        public Choice enabledPad;
        public YuzuButton[] slots;
        public Tile[] commands;
        public TMPro.TMP_Text heading, instructions;
    }
}
