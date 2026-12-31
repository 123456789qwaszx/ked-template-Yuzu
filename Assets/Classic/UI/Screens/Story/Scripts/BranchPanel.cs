using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Ked.Samples.UI
{
    // 방향키와 취소 입력, 닫은 뒤의 포커스 복원은 확인창과 같은 Panel 스택에서 처리한다.
    [UIViewKey("Ked.BranchPanel")]
    public sealed class BranchPanel : UIPanel<BranchPanel.Refs>, IUIModal<int>
    {
        public enum Refs { SafeAreaRoot, BranchFrame, Option, Previous, Next, Close, CloseLabel }

        [SerializeField, Min(1)] private int pageSize = 5;
        private (YuzuButton button, TMP_Text caption)[] _rows;
        private IReadOnlyList<(string label, int target)> _choices;
        private int _first;

        public event Action<int> Resolved;

        protected override void OnInitialize()
        {
            var template = View.Component<YuzuButton>(Refs.Option);
            _rows = new (YuzuButton, TMP_Text)[Mathf.Max(1, pageSize)];
            for (int i = 0; i < _rows.Length; i++)
            {
                var button = i == 0 ? template : Instantiate(template, template.transform.parent);
                int index = i;
                _rows[i] = (button, button.GetComponentInChildren<TMP_Text>(true));
                KedUIUtil.OnClick(button, () => Choose(index));
            }
            KedUIUtil.OnClick(View.Button(Refs.Previous), () => ShowPage(_first - _rows.Length));
            KedUIUtil.OnClick(View.Button(Refs.Next), () => ShowPage(_first + _rows.Length));
            KedUIUtil.OnClick(View.Button(Refs.Close), Cancel, UISound.Cancel);
        }

        public void Present(IReadOnlyList<(string label, int target)> choices)
        {
            _choices = choices ?? throw new ArgumentNullException(nameof(choices));
            ShowPage(0);
        }

        public void Cancel() => Resolved?.Invoke(-1);

        private void Choose(int index)
        {
            if (_first + index >= _choices.Count) return;
            int target = _choices[_first + index].target;
            if (target >= 0) Resolved?.Invoke(target);
        }

        private void ShowPage(int first)
        {
            if (first < 0 || (first > 0 && first >= _choices.Count)) return;
            _first = first;
            var focus = View.Button(Refs.Close);
            for (int i = _rows.Length - 1; i >= 0; i--)
            {
                var (button, caption) = _rows[i];
                bool used = first + i < _choices.Count;
                button.gameObject.SetActive(used);
                if (!used) continue;
                var choice = _choices[first + i];
                caption.text = choice.label;
                button.interactable = choice.target >= 0;
                if (button.interactable) focus = button;
            }
            View.Button(Refs.Previous).interactable = first > 0;
            View.Button(Refs.Next).interactable = first + _rows.Length < _choices.Count;
            KedUIUtil.Focus(focus);
        }

        private void LateUpdate() => YuzuUI.Fit(View.Rect(Refs.BranchFrame));
    }
}
