using System;
using System.Collections.Generic;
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
            SafeAreaRoot, AdvanceArea, HudRoot, RestoreArea, HudControls
        }

        public event Action AdvanceClicked;
        public event Action RestoreClicked;

        [SerializeField] private PlayPrinterCatalog printers = new();
        private IPlayLinePages _readingTarget;
        private float _textScale = 1;
        private float _opacity = 1;
        private bool _outline;
        private bool _portraits = true;
        private PlayOptionsBox _optionsBox;
        private PlayStackPanel _stack;
        private PlayMessengerPanel _messenger;
        private PlayOptionsView _choices;
        private PlayStackView _narration;
        private bool _lineReady;
        private bool _suppressNext;
        private bool _hudHidden;
        private GameObject _focusBeforeHide;

        internal PlayPrinterCatalog Printers { get { EnsureInitialized(); return printers; } }
        public PlayDialogueBox Dialogue => Printers.Main.Box;
        public PlayOptionsBox Options { get { EnsureInitialized(); return _optionsBox; } }
        public PlayStackPanel Stack { get { EnsureInitialized(); return _stack; } }
        public PlayMessengerPanel Messenger { get { EnsureInitialized(); return _messenger; } }
        public bool IsHudHidden => _hudHidden;

        public void CheckPrinters(List<string> problems) => printers.Check(transform, problems);

        protected override void OnDestroy()
        {
            printers.Dispose();
            base.OnDestroy();
        }

        private void OnRectTransformDimensionsChange()
        {
            foreach (var box in printers.Windows) box.FitBackdrop();
        }

        protected override void OnInitialize()
        {
            var advance = View.Button(Refs.AdvanceArea);
            printers.Initialize(this, advance.gameObject);
            _choices = GetComponentInChildren<PlayOptionsView>(true);
            _optionsBox = _choices.Create();
            _narration = GetComponentInChildren<PlayStackView>(true);
            _stack = _narration?.Create(advance.gameObject);
            _messenger = GetComponentInChildren<PlayMessengerView>(true)?.Create(advance.gameObject);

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
            _optionsBox.SetVisibleImmediate(false);
            _optionsBox.SetInputEnabled(false);
            SetHudHidden(false);
        }

        protected override void OnPresented(in UIAppliedTheme theme)
        {
            _textScale = theme.TextScale;
            foreach (var box in printers.Windows)
            {
                box.RefreshProjectDialogue();
                box.SetTextScale(_textScale);
            }
            _stack?.SetTextScale(theme.TextScale);
            _messenger?.SetTextScale(theme.TextScale);
            _optionsBox?.RefreshLayout();
        }

        public void SetHudHidden(bool hidden)
        {
            bool changed = hidden != _hudHidden;
            _hudHidden = hidden;
            RefreshReadingPages(!hidden);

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

        public PlayLineScroll ReadingPages => _readingTarget?.Pages;

        // 보이는 창이 여러 개여도 현재 줄의 창만 다음 표시와 페이지 입력을 받는다.
        internal void SetReadingTarget(IPlayLinePages target)
        {
            if (ReferenceEquals(target, _readingTarget)) return;
            _readingTarget?.SetNextMarkerVisible(false);
            _readingTarget = target;
            RefreshReadingPages(!_hudHidden);
            RefreshMarkers();
        }

        internal void ForgetReadingTarget(IPlayLinePages target)
        {
            if (ReferenceEquals(target, _readingTarget)) SetReadingTarget(null);
        }

        internal void RefreshReadingPages(bool allowInput, bool messengerActive = false)
        {
            bool canRead = allowInput && !_hudHidden && !_optionsBox.IsShowing;
            var active = canRead ? ReadingPages : null;
            _messenger?.AllowInput(canRead && messengerActive);
            _messenger?.RefreshSize();
            var windows = printers.Windows;
            for (int i = 0; i < windows.Count; i++)
            {
                var pages = windows[i].Pages;
                if (!pages) continue;
                pages.AllowInput(pages == active);
                pages.RefreshSize();
            }
            _stack?.Pages.AllowInput(_stack.Pages == active);
            _stack?.RefreshSize();
        }

        public bool CanSaveReadingPage => ReadingPages?.MoreBelow != true;
        public bool TurnPage(int direction) => ReadingPages?.Turn(direction) == true;

        public void SetNextMarkerVisible(bool visible)
        {
            _lineReady = visible;
            RefreshMarkers();
        }

        // 빠른 창을 닫을 때는 원래 줄의 완료 여부와 현재 읽는 페이지를 그대로 사용한다.
        public void SuppressNextMarker(bool suppress)
        {
            if (_suppressNext == suppress) return;
            _suppressNext = suppress;
            RefreshMarkers();
        }

        private void RefreshMarkers()
        {
            bool visible = _lineReady && !_optionsBox.IsShowing && !_suppressNext;
            _readingTarget?.SetNextMarkerVisible(visible);
        }

        internal void ApplyReadingSettings(PlayDialogueBox box)
        {
            box.SetTextScale(_textScale);
            box.SetOpacity(_opacity);
            ReadingOutline.SetOutline(box.Line, _outline);
            ReadingOutline.SetOutline(box.Name, _outline);
            box.EnablePortrait(_portraits);
        }

        public void SetDialogueOpacity(float opacity)
        {
            _opacity = opacity;
            foreach (var box in printers.Windows) box.SetOpacity(opacity);
        }

        public void EnablePortraits(bool enabled)
        {
            if (_portraits == enabled) return;
            _portraits = enabled;
            foreach (var box in printers.Windows) box.EnablePortrait(enabled);
        }

        public void SetNarrationShade(float value)
        {
            EnsureInitialized();
            _narration?.SetShade(value);
        }

        public void SetReadingOutline(bool on)
        {
            EnsureInitialized();
            _outline = on;
            foreach (var box in printers.Windows)
            {
                ReadingOutline.SetOutline(box.Line, on);
                ReadingOutline.SetOutline(box.Name, on);
            }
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
