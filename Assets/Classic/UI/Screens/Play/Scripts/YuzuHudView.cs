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
        public RectTransform voiceGroup, hintFrame;
        [SerializeField, Min(0)] float hintDelay = .22f;
        [SerializeField, Min(0)] float hintGap = 5f;
        [SerializeField] Color runningColor = new Color32(255, 218, 101, 255);
        public YuzuQuickPopupView popup;
        public event Action<YuzuCommand> Pressed;
        public event Action<YuzuCommand,bool> Hovered;
        readonly Dictionary<YuzuCommand,YuzuButton> buttons = new();
        RowTooltip tooltip;
        Color restingColor;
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
            restingColor = modeText.color;
            tooltip = new RowTooltip(hintFrame, hint, hintGap);
            tooltip.Hide();
            voiceGroup.gameObject.SetActive(false);
            foreach (var control in controls)
            {
                var command = control.command;
                var key = control.button;
                buttons.Add(command, key);
                var interaction = ButtonInteraction.Of(key);
                interaction.HoverChanged += over => Hovered?.Invoke(command, over);
                key.onClick.AddListener(() => Pressed?.Invoke(command));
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
            if (controls[0].button.gameObject.activeSelf == visible) return;
            if (!visible) HideHint();
            foreach (var control in controls) control.button.gameObject.SetActive(visible);
        }

        public bool HintVisible => hintFrame.gameObject.activeSelf;
        public void ShowHint(YuzuCommand command, string text) =>
            tooltip.Show(ButtonFor(command), text.Replace("\n", "    "), hintDelay);
        public void HideHint() => tooltip?.Hide();

        public void ShowMode(string text, bool running)
        {
            modeText.text = text;
            modeText.color = running ? runningColor : restingColor;
        }

        public void ShowVoice(bool playing, float progress)
        {
            voiceGroup.gameObject.SetActive(playing);
            if (playing) voiceMeter.fillAmount = progress;
        }

        public YuzuButton ButtonFor(YuzuCommand id) => buttons.TryGetValue(id,out var button) ? button : null;
        YuzuCommand[] order;
        YuzuCommand[] DefaultOrder() => controls.Select(c => c.command).OrderBy(GroupFor).ToArray();

        public void ApplyOrder(string stored)
        {
            // Stable sorting keeps the prefab order within each group. Saved orders take precedence.
            order = DefaultOrder();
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

        enum ControlGroup { Toolbar, Saves, Navigation, Playback, Audio, System }

        static ControlGroup GroupFor(YuzuCommand command) => command switch
        {
            YuzuCommand.Pin or YuzuCommand.Customize => ControlGroup.Toolbar,
            YuzuCommand.Save or YuzuCommand.Load or YuzuCommand.QuickSave or YuzuCommand.QuickLoad => ControlGroup.Saves,
            YuzuCommand.Auto or YuzuCommand.Skip or YuzuCommand.ReverseSkip => ControlGroup.Playback,
            YuzuCommand.Volume or YuzuCommand.ReplayVoice or YuzuCommand.FavoriteVoice => ControlGroup.Audio,
            YuzuCommand.Settings or YuzuCommand.HideWindow or YuzuCommand.Title => ControlGroup.System,
            _ => ControlGroup.Navigation
        };

        static int GapWeight(YuzuCommand left, YuzuCommand right) =>
            GroupFor(left) == GroupFor(right) ? 1 : 16;

#if UNITY_EDITOR
        [ContextMenu("기본 버튼 순서로 배치")]
        public void LayoutDefaultButtons()
        {
            if (Application.isPlaying) return;
            UnityEditor.Undo.RecordObjects(controls.Select(c => c.button.transform).ToArray(), "하단 메뉴 배치");
            LayoutButtons(DefaultOrder(), controls.ToDictionary(c => c.command, c => c.button));
        }
#endif

        void LayoutButtons() => LayoutButtons(order, buttons);

        void LayoutButtons(YuzuCommand[] order, Dictionary<YuzuCommand, YuzuButton> buttons)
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
            int totalWeight = 0;
            for (int i = 1; i < order.Length; i++)
                totalWeight += GapWeight(order[i - 1], order[i]);
            float gap = (area.width - width * scale) / Mathf.Max(1, totalWeight);
            var position = controlBounds.anchoredPosition;
            for (int i = 0; i < order.Length; i++)
            {
                if (i > 0) position.x += gap * GapWeight(order[i - 1], order[i]);
                var rect = (RectTransform)buttons[order[i]].transform;
                rect.localScale = Vector3.one * scale;
                rect.anchoredPosition = position;
                position.x += rect.sizeDelta.x * scale;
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

        public void Present(bool pinned, bool automatic, bool skipping, bool chapter)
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
        }

        void LateUpdate()
        {
            var rect = (RectTransform)transform;
            var area = ((RectTransform)rect.parent).rect;
            float scale = Mathf.Min(area.width/1920, area.height/1080);
            if (scale > 0 && rect.localScale.x != scale) rect.localScale = Vector3.one * scale;
            tooltip?.Tick(Time.unscaledDeltaTime);
        }
    }
}
