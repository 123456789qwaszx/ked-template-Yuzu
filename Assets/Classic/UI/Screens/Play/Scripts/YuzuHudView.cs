using System;
using System.Collections.Generic;
using System.Linq;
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

        public RectTransform controlBounds;
        public Control[] controls;
        public TMP_Text hint, chapterText, modeText;
        public Image chapterPlate, voiceMeter;
        public YuzuQuickPopupView popup;
        public event Action<YuzuCommand> Pressed;
        public event Action<YuzuCommand,bool> Hovered;
        readonly Dictionary<YuzuCommand,YuzuButton> buttons = new();
        float chapterUntil, noticeUntil;
        string currentChapter;

        public void Notice(string message)
        {
            noticeUntil=Time.unscaledTime+1.6f;
            chapterText.enableAutoSizing=true;
            chapterText.fontSizeMax=28;
            chapterText.fontSizeMin=15;
            chapterText.text=message;
            chapterPlate.gameObject.SetActive(true);
            chapterText.gameObject.SetActive(true);
        }

        public void Initialize()
        {
            if (buttons.Count != 0) return;
            // Match the bottom-anchored dialogue even when the canvas is taller than 16:9.
            var root = (RectTransform)transform;
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, 0);
            root.anchoredPosition = Vector2.zero;
            foreach (var control in controls)
            {
                var command = control.command;
                var key = control.button;
                buttons.Add(command, key);
                key.onClick.AddListener(() => Pressed?.Invoke(command));
                key.gameObject.AddComponent<YuzuHover>().Changed = over => Hovered?.Invoke(command, over);
            }
            ShowControls(false);
        }

        public bool NearBottom(Vector2 pointer)
        {
            var root = (RectTransform)transform;
            return pointer.x >= 0 && pointer.x < Screen.width && pointer.y >= 0 &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, pointer, null, out var point)
                && point.y >= 0 && point.y <= root.rect.height + controlBounds.anchoredPosition.y + 14;
        }

        public void ShowControls(bool visible)
        {
            if (hint.gameObject.activeSelf == visible && controls[0].button.gameObject.activeSelf == visible) return;
            if (!visible) hint.text = "";
            hint.gameObject.SetActive(visible);
            foreach (var control in controls) control.button.gameObject.SetActive(visible);
        }

        public YuzuButton ButtonFor(YuzuCommand id) => buttons.TryGetValue(id,out var button) ? button : null;
        YuzuCommand[] order;
        public void ApplyOrder(string stored)
        {
            order=Array.ConvertAll(controls,c=>c.command);
            var ids=stored.Split(',');
            if (ids.Length==order.Length && ids.All(v=>int.TryParse(v,out _)))
            {
                var parsed=Array.ConvertAll(ids,v=>(YuzuCommand)int.Parse(v));
                if (parsed[0]==order[0] && parsed[1]==order[1] && parsed.Distinct().Count()==order.Length &&
                    parsed.All(buttons.ContainsKey)) order=parsed;
            }
            LayoutButtons();
        }

        public string Swap(YuzuCommand a,YuzuCommand b)
        {
            int first=Array.IndexOf(order,a),second=Array.IndexOf(order,b);
            if (first>=2 && second>=2) (order[first],order[second])=(order[second],order[first]);
            LayoutButtons();
            return string.Join(",",order.Select(id=>(int)id));
        }

        void LayoutButtons()
        {
            var area = controlBounds.rect;
            float width = 0, height = 0;
            foreach (var control in controls)
            {
                var size = ((RectTransform)control.button.transform).sizeDelta;
                width += size.x;
                height = Mathf.Max(height, size.y);
            }
            if (width <= 0 || height <= 0) return;
            float scale = Mathf.Max(0, Mathf.Min(area.height / height, area.width / width));
            float gap = (area.width - width * scale) / Mathf.Max(1, order.Length - 1);
            var position = controlBounds.anchoredPosition;
            foreach (var id in order)
            {
                var rect=(RectTransform)buttons[id].transform;
                rect.localScale = Vector3.one * scale;
                rect.anchoredPosition = position;
                position.x += rect.sizeDelta.x * scale + gap;
            }
        }

        public void Chapter(string chapter, bool entering)
        {
            if (!entering && currentChapter == chapter) return;
            currentChapter=chapter;
            noticeUntil=0;
            chapterText.text = chapter;
            chapterUntil = Time.unscaledTime + 4;
        }

        public void Present(bool pinned, bool automatic, bool skipping, bool chapter, bool voice, string mode)
        {
            ButtonFor(YuzuCommand.Pin).SetLatched(pinned);
            ButtonFor(YuzuCommand.Auto).SetLatched(automatic);
            ButtonFor(YuzuCommand.Skip).SetLatched(skipping);
            bool notice=Time.unscaledTime<noticeUntil;
            if (!notice && noticeUntil>0)
            {
                noticeUntil=0;
                chapterText.text=currentChapter;
            }
            bool header = notice || chapter && !string.IsNullOrWhiteSpace(currentChapter) && Time.unscaledTime < chapterUntil;
            chapterPlate.gameObject.SetActive(header);
            chapterText.gameObject.SetActive(header);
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
