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

        private TMP_Text _conflict;
        private Color _originalColor;

        public void ClearConflict()
        {
            if (_conflict) _conflict.color = _originalColor;
            _conflict = null;
        }

        public void HighlightConflict(YuzuCommand id)
        {
            ClearConflict();
            foreach (var row in rows)
            {
                if (row.command != id) continue;
                _conflict = row.title;
                _originalColor = _conflict.color;
                _conflict.color = YuzuUI.Pink;
                break;
            }
        }

        protected override void OnInitialize()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                KedUIUtil.OnClick(row.first, () => Edit?.Invoke(row.command, 0));
                KedUIUtil.OnClick(row.second, () => Edit?.Invoke(row.command, 1));
                KedUIUtil.OnClick(extras[i], () => More?.Invoke(row.command));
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
                ButtonInteraction.Of(key).Denied = locked;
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
