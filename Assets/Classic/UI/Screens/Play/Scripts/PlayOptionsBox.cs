using System;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    /// <summary>
    /// 재생 화면의 선택지 상자 — 딤과 상자의 보이기 · 입력만 맡는다(시안 03). 항목은 앱이 ItemContainer에 만든다
    /// (선택 가능 · 불가 조건도 그쪽이 정한다). 재생 런타임은 모른다.
    /// 재생 계약은 이 템플릿의 Playback의 KedOptionsBoxView에서 연결한다.
    /// </summary>
    public sealed class PlayOptionsBox
    {
        private readonly RectTransform _root;
        private readonly CanvasGroup _group;
        private readonly RectTransform _itemContainer;
        private readonly ScrollRect _scroll;

        public PlayOptionsBox(RectTransform root, CanvasGroup group, RectTransform itemContainer)
        {
            _root = root;
            _group = group;
            _itemContainer = itemContainer;
            _scroll = itemContainer != null ? itemContainer.GetComponentInParent<ScrollRect>(true) : null;
            SetInputEnabled(false);
        }

        public RectTransform Root => _root;
        public CanvasGroup Group => _group;
        public RectTransform ItemContainer => _itemContainer;

        public bool IsShowing { get; private set; }
        public event Action<bool> VisibilityChanged;

        // 설정에서 글자 크기를 바꾼 뒤에도 항목의 높이와 포커스를 다시 맞춘다.
        public void RefreshLayout()
        {
            if (!IsShowing || _itemContainer == null) return;
            LayoutRebuilder.ForceRebuildLayoutImmediate(_itemContainer);
            foreach (var item in _itemContainer.GetComponentsInChildren<CustomOptionItem>())
                item.RefreshStyle();
        }

        public void SetVisibleImmediate(bool visible)
        {
            KedUIUtil.SetActive(_root, true);
            SetShown(visible);
        }

        public void SetInputEnabled(bool enabled)
        {
            if (_group == null)
                return;

            _group.interactable = IsShowing && enabled;
            _group.blocksRaycasts = IsShowing && enabled;
        }

        public void PrepareHidden()
        {
            KedUIUtil.SetActive(_root, true);
            SetShown(false);
        }

        // 표시만으로는 선택할 수 없다. 진행 요청이 페이드를 마치고 입력을 명시적으로 연다.
        public void SetShown(bool visible)
        {
            if (_group == null)
                return;

            _group.alpha = visible ? 1f : 0f;
            if (!visible) SetInputEnabled(false);
            if (visible == IsShowing) return;

            IsShowing = visible;
            if (_scroll != null && visible)
            {
                _scroll.StopMovement();
                RefreshLayout();
                _scroll.verticalNormalizedPosition = 1f;
            }
            VisibilityChanged?.Invoke(visible);
        }
    }
}
