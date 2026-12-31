using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using static Ked.Samples.UI.YuzuUI;

namespace Ked.Samples.UI
{
    public abstract class YuzuSettingsPage : UIPage<YuzuSettingsPage.Refs>
    {
        public enum Refs { Content }
        public RectTransform Content => View.Rect(Refs.Content);

        [Serializable]
        public sealed class Choice
        {
            public TMP_Text title;
            public YuzuButton[] buttons;
        }

        [Serializable]
        public struct Tile
        {
            public YuzuCommand command;
            public YuzuButton button;
        }

        readonly List<Action> updates = new();
        readonly YuzuControlBindings bindings = new();

        public void Watch(Action update) => updates.Add(update);

        public void Refresh()
        {
            foreach (var update in updates) update();
        }

        public void Release()
        {
            bindings.Release();
            updates.Clear();
        }

        public void Click(YuzuButton button, UnityAction handler) => bindings.Click(button, handler);
        public void Change(RangeRow row, UnityAction<float> handler) => bindings.Change(row, handler);

        public void Range(RangeRow row, string title, Func<float> read, Action<float> set, string format = "P0")
        {
            row.title.text = title;
            Change(row, v => { row.output.text = v.ToString(format); set(v); });
            Watch(() => row.Present(read(), format));
        }

        public void Options(Choice row, string title, string[] labels, Func<int> selected, Action<int> set)
        {
            row.title.text = title;
            for (int i = 0; i < row.buttons.Length; i++)
            {
                int index = i;
                var button = row.buttons[index];
                button.gameObject.SetActive(i < labels.Length);
                if (i >= labels.Length) continue;
                ButtonInteraction.Of(button).ConfirmSound = UISound.Toggle;
                Click(button, () => { set(index); Refresh(); });
            }
            Watch(() =>
            {
                int current = selected();
                for (int i = 0; i < row.buttons.Length && i < labels.Length; i++)
                {
                    bool active = current == i;
                    row.buttons[i].SetAppearance(labels[i], active ? "coral" : "pearl", active ? YuzuUI.Light : Ink, active);
                }
            });
        }
    }
}
