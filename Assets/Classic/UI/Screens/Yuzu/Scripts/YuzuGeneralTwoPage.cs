namespace Ked.Samples.UI
{
    [UIViewKey("Yuzu.GeneralTwo")]
    public sealed class YuzuGeneralTwoPage : YuzuSettingsPage
    {
        public YuzuUI.RangeRow delay, skipSpeed;
        public Choice rate, instant, mute, loop, portrait;
    }
}
