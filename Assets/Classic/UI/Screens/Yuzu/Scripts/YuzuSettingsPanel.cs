using System;
using TMPro;
using UnityEngine;

namespace Ked.Samples.UI
{
    [UIViewKey("Yuzu.Settings")]
    public sealed class YuzuSettingsPanel : UIPanel<YuzuSettingsPanel.Refs>, IUIPageOwner
    {
        public enum Refs { SettingsFrame, PageRoot }
        public RectTransform PageRoot => View.Rect(Refs.PageRoot);
        public YuzuButton[] tabs;
        public YuzuButton back, resetAll, resetDevice;
        public TMP_Text help;
        public event Action<int> Tab;
        public event Action Back, ResetAll, ResetDevice;

        protected override void OnInitialize()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                KedUIUtil.OnClick(tabs[i], () => Tab?.Invoke(index), UISound.Toggle);
            }
            KedUIUtil.OnClick(back, () => Back?.Invoke(), UISound.Cancel);
            KedUIUtil.OnClick(resetAll, () => ResetAll?.Invoke());
            KedUIUtil.OnClick(resetDevice, () => ResetDevice?.Invoke());
        }

        public void Present(int index, string hint, string returnText, string defaults, string device)
        {
            help.text = hint;
            for (int i = 0; i < tabs.Length; i++)
            {
                bool selected = i == index;
                var button = tabs[i];
                button.SetAppearance(selected ? "tabOn" : "tab",
                    selected ? Color.white : YuzuUI.Ink, selected);
            }
            back.SetAppearance(returnText, "pearl", YuzuUI.Ink, false);
            resetAll.SetAppearance(defaults, "pearl", YuzuUI.Ink, false);
            resetDevice.gameObject.SetActive(device != null);
            if (device != null) resetDevice.SetAppearance(device, "pearl", YuzuUI.Ink, false);
        }

        private void LateUpdate() => YuzuUI.Fit(View.Rect(Refs.SettingsFrame));
    }
}
