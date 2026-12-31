using System;
using TMPro;
using UnityEngine;

namespace Ked.Samples.UI
{
    [UIViewKey("Yuzu.Keyboard")]
    public sealed class YuzuKeyboardPage : YuzuSettingsPage
    {
        [Serializable]
        public struct BindingRow
        {
            public YuzuCommand command;
            public TMP_Text title;
            public YuzuButton first, second;
        }

        public BindingRow[] rows;
        public TMP_Text[] reserved;
        public TMP_Text instructions;
        public event Action<YuzuCommand, int> Edit;
        public event Action<YuzuCommand> More;
        public YuzuButton[] extras, legacy;

        public void ClearConflict()
        {
            foreach (var row in rows) row.title.color=YuzuUI.Ink;
        }
        public void HighlightConflict(YuzuCommand id)
        {
            ClearConflict();
            foreach (var row in rows)
                if (row.command==id) row.title.color=YuzuUI.Pink;
        }

        protected override void OnInitialize()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                row.first.onClick.AddListener(() => Edit?.Invoke(row.command, 0));
                row.second.onClick.AddListener(() => Edit?.Invoke(row.command, 1));
                extras[i].onClick.AddListener(() => More?.Invoke(row.command));
            }
        }

        public void PresentRow(YuzuCommand id, string title, YuzuBindings keys, int selected = -1, int extraSlot = 2)
        {
            int index = Array.FindIndex(rows, r => r.command == id);
            if (index<0) return;
            var row = rows[index];
            row.title.text = title;
            var bindings = keys.Row(id);
            void Show(YuzuButton key, int slot)
            {
                bool active = slot == selected;
                bool locked=YuzuBindings.Fixed(bindings[slot].Key);
                string caption=bindings[slot].Label;
                if (slot>1 && bindings.Count>3) caption+=$"  {slot+1}/{bindings.Count}";
                key.SetAppearance(active ? "…" : caption, active ? "coral" : locked ? "navy" : "tile",
                    active || locked ? Color.white : YuzuUI.Ink, active || locked);
            }
            Show(row.first,0);
            Show(row.second,1);
            extras[index].gameObject.SetActive(bindings.Count > 2);
            if (bindings.Count > 2) Show(extras[index],Mathf.Clamp(extraSlot,2,bindings.Count-1));
        }

        public YuzuButton KeyButton(YuzuCommand id, int slot)
        {
            int i = Array.FindIndex(rows, r => r.command == id);
            return slot == 0 ? rows[i].first : slot == 1 ? rows[i].second : extras[i];
        }
    }
}
