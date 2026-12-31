using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    [UIViewKey("Ked.PlayScreen")]
    public sealed class PlayScreen : UIRoot<PlayScreen.Refs>
    {
        // Keep only screen controls and the layout patch targets here.
        public enum Refs
        {
            SafeAreaRoot, AdvanceArea, HudRoot, RestoreArea,
            DialogueBox, NextMarker, HudControls
        }

        public event Action AdvanceClicked;
        public event Action RestoreClicked;

        private PlayDialogueBox _dialogueBox;
        private PlayOptionsBox _optionsBox;
        private PlayStackPanel _stack;
        private PlayMessengerPanel _messenger;
        private PlayOptionsView _choices;
        private PlayStackView _narration;
        private bool _lineReady;
        private bool _hudHidden;
        private GameObject _focusBeforeHide;

        public PlayDialogueBox Dialogue { get { EnsureInitialized(); return _dialogueBox; } }
        public PlayOptionsBox Options { get { EnsureInitialized(); return _optionsBox; } }
        public PlayStackPanel Stack { get { EnsureInitialized(); return _stack; } }
        public PlayMessengerPanel Messenger { get { EnsureInitialized(); return _messenger; } }
        public bool IsHudHidden => _hudHidden;

        private void OnRectTransformDimensionsChange() => _dialogueBox?.FitBackdrop();

        protected override void OnInitialize()
        {
            var advance = View.Button(Refs.AdvanceArea);
            _dialogueBox = GetComponentInChildren<PlayDialogueView>(true).Create(advance.gameObject);
            _choices = GetComponentInChildren<PlayOptionsView>(true);
            _optionsBox = _choices.Create();
            _narration = GetComponentInChildren<PlayStackView>(true);
            _stack = _narration?.Create(advance.gameObject);
            _messenger = GetComponentInChildren<PlayMessengerView>(true)?.Create();

            _optionsBox.VisibilityChanged += visible =>
            {
                if (!visible) _choices.ClearFocus();
                RefreshMarkers();
            };
            KedUIUtil.OnClick(advance, () => AdvanceClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.RestoreArea), () => RestoreClicked?.Invoke());

            if (_optionsBox.ItemContainer.TryGetComponent(out KedChildWatcher watcher))
                watcher.ChildrenChanged += RegisterOptionTexts;

            _stack?.SetVisibleImmediate(false);
            _messenger?.SetVisibleImmediate(false);
            _dialogueBox.SetVisibleImmediate(false);
            _dialogueBox.SetNextMarkerVisible(false);
            _optionsBox.SetVisibleImmediate(false);
            _optionsBox.SetInputEnabled(false);
            SetHudHidden(false);
        }

        protected override void OnPresented(in UIAppliedTheme theme)
        {
            // 대사·이름 크기는 레이아웃(연출 프리셋) × 사용자 글자 크기. 레이아웃을 따르는 글자라 Styled에 넣지 않고 여기서 곱한다.
            _dialogueBox?.RefreshProjectDialogue();
            _dialogueBox?.SetTextScale(theme.TextScale);
            _stack?.SetTextScale(theme.TextScale);
            _optionsBox?.RefreshLayout();
        }

        public void SetHudHidden(bool hidden)
        {
            bool changed = hidden != _hudHidden;
            _hudHidden = hidden;
            _dialogueBox?.Pages?.AllowInput(!hidden);
            _stack?.Pages.AllowInput(!hidden);

            // 숨길 때 포커스(재생 쪽이 고른 선택지일 수 있다)를 기억했다가 다시 보일 때 돌려준다.
            if (changed && hidden)
                _focusBeforeHide = KedUIUtil.CurrentFocus();

            KedUIUtil.SetCanvasGroup(View.CanvasGroup(Refs.HudRoot), visible: !hidden, interactive: !hidden);

            Button restore = View.Button(Refs.RestoreArea);
            if (restore != null)
                KedUIUtil.SetActive(restore, hidden);

            // 숨긴 동안은 되살리기 영역을 고른다 — Space · Enter(Submit)도 클릭과 같은 RestoreClicked로 온다.
            if (hidden)
            {
                KedUIUtil.Focus(restore);
            }
            else if (changed)
            {
                if (!KedUIUtil.TryFocus(_focusBeforeHide))
                    RestoreFocus();

                _focusBeforeHide = null;
            }
        }

        public bool RoutesOptionSubmit { set => _choices.RoutesSubmit = value; }
        public void ConfirmFocusedOption() => _choices.Confirm();
        public void RestoreFocus() => _choices.RestoreFocus();

        public PlayLineScroll ReadingPages => _stack?.Pages.IsShown == true ? _stack.Pages : _dialogueBox?.Pages;

        public bool CanSaveReadingPage => ReadingPages?.MoreBelow != true;
        public bool TurnPage(int direction) => ReadingPages?.Turn(direction) == true;

        public void SetNextMarkerVisible(bool visible)
        {
            _lineReady = visible;
            RefreshMarkers();
        }

        private void RefreshMarkers()
        {
            bool visible = _lineReady && !_optionsBox.IsShowing;
            _dialogueBox?.SetNextMarkerVisible(visible && _stack?.Pages.IsShown != true);
            _stack?.Pages.SetCompleted(visible && _stack.Pages.IsShown);
        }

        public void SetDialogueOpacity(float opacity) => _dialogueBox?.SetOpacity(opacity);

        public void SetNarrationShade(float value)
        {
            EnsureInitialized();
            _narration?.SetShade(value);
        }

        public void SetReadingOutline(bool on)
        {
            EnsureInitialized();
            ReadingOutline.SetOutline(_dialogueBox.Line, on);
            ReadingOutline.SetOutline(_dialogueBox.Name, on);
            _narration?.SetOutline(on);
        }

        private void RegisterOptionTexts()
        {
            RectTransform container = _optionsBox.ItemContainer;
            if (container == null)
                return;

            Styled.Prune();

            foreach (TMP_Text text in container.GetComponentsInChildren<TMP_Text>(true))
                Styled.AddText(text, UITextRole.Body, UITextSizePolicy.Prefab);
        }
    }
}
