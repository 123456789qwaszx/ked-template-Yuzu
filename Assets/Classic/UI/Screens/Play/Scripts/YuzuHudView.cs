using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    public sealed class YuzuHudView : MonoBehaviour
    {
        [Serializable]
        public struct Control
        {
            public YuzuCommand command;
            public YuzuButton button;
        }

        public Control[] controls;
        public TMP_Text hint, chapterText, modeText;
        public Image chapterPlate, voiceMeter, seal;
        public YuzuQuickPopupView popup;
        public event Action<YuzuCommand> Pressed;
        public event Action<YuzuCommand,bool> Hovered;
        readonly Dictionary<YuzuCommand,YuzuButton> buttons = new();
        float chapterUntil;

        public void Initialize()
        {
            if (buttons.Count != 0) return;
            foreach (var control in controls)
            {
                var command = control.command;
                var key = control.button;
                buttons.Add(command, key);
                key.onClick.AddListener(() => Pressed?.Invoke(command));
                key.gameObject.AddComponent<YuzuHover>().Changed = over => Hovered?.Invoke(command, over);
            }
        }

        public YuzuButton ButtonFor(YuzuCommand id) => buttons.TryGetValue(id,out var button) ? button : null;
        public void Chapter(string chapter, bool entering)
        {
            if (!entering && chapterText.text == chapter) return;
            chapterText.text = chapter;
            chapterUntil = Time.unscaledTime + 4;
        }

        public void Present(bool pinned, bool automatic, bool skipping, bool chapter, bool badge, bool voice, string mode)
        {
            ButtonFor(YuzuCommand.Pin).SetLatched(pinned);
            ButtonFor(YuzuCommand.Auto).SetLatched(automatic);
            ButtonFor(YuzuCommand.Skip).SetLatched(skipping);
            bool header = chapter && Time.unscaledTime < chapterUntil;
            chapterPlate.gameObject.SetActive(header);
            chapterText.gameObject.SetActive(header);
            seal.gameObject.SetActive(badge);
            modeText.text = pinned ? "PIN   " + mode : mode;
            voiceMeter.gameObject.SetActive(voice);
        }

        void LateUpdate()
        {
            var rect = (RectTransform)transform;
            var area = ((RectTransform)rect.parent).rect;
            float scale = Mathf.Min(area.width/1920, area.height/1080);
            if (scale > 0 && rect.localScale.x != scale) rect.localScale = Vector3.one * scale;
        }
    }
}
