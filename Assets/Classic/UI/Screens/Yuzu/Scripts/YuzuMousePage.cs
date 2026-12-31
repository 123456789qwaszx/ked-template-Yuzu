namespace Ked.Samples.UI
{
    [UIViewKey("Yuzu.Mouse")]
    public sealed class YuzuMousePage : YuzuSettingsPage
    {
        [System.Serializable]
        public struct Slot
        {
            public int id;
            public YuzuButton button;
        }

        public Slot[] slots;
        public Tile[] commands;
        public TMPro.TMP_Text heading, palette, help, middle, instructions, rightClick, ghostText;
        public YuzuButton gestures, wheel;
        public UnityEngine.UI.Image right, ghost;
    }
}
