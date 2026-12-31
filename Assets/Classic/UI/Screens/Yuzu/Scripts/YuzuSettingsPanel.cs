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
        public GameObject citrus;
        public event Action<int> Tab;
        public event Action Back, ResetAll, ResetDevice;

        protected override void OnInitialize()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].onClick.AddListener(() => Tab?.Invoke(index));
            }
            back.onClick.AddListener(() => Back?.Invoke());
            resetAll.onClick.AddListener(() => ResetAll?.Invoke());
            resetDevice.onClick.AddListener(() => ResetDevice?.Invoke());
        }

        public void Present(int index, string hint, string returnText, string defaults, string device)
        {
            help.text = hint;
            citrus.SetActive(index < 7);
            for (int i = 0; i < tabs.Length; i++)
            {
                bool selected = i == index;
                var button = tabs[i];
                button.SetAppearance(button.name, selected ? "tabOn" : "tab",
                    selected ? Color.white : YuzuUI.Ink, selected);
            }
            back.SetAppearance(returnText, "pearl", YuzuUI.Ink, false);
            resetAll.SetAppearance(defaults, "pearl", YuzuUI.Ink, false);
            resetDevice.gameObject.SetActive(device != null);
            if (device != null) resetDevice.SetAppearance(device, "pearl", YuzuUI.Ink, false);
        }

        void LateUpdate() => Fit(View.Rect(Refs.SettingsFrame));

        public static void Fit(RectTransform frame)
        {
            var area = ((RectTransform)frame.parent).rect;
            float scale = Mathf.Min(area.width / 1920, area.height / 1080);
            if (scale > 0 && frame.localScale.x != scale) frame.localScale = Vector3.one * scale;
        }
    }
}
