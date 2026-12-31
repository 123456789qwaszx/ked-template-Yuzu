using System;
using System.Threading;
using Ked.Presentation.Core;
using UnityEngine;

namespace Ked.Samples.UI
{
    // 페이지와 본문 편집은 출력기별로 제공한다. 메신저는 둘 다 제공하지 않는다.
    internal interface IPlayLinePages
    {
        PlayLineScroll Pages { get; }
        void SetNextMarkerVisible(bool visible);
    }

    internal interface IPlayBodyEditor
    {
        bool TryReplaceDisplayedBody(string body);
    }

    /// <summary>
    /// 한 UIManager에 등록한 PlayScreen과 재생 런타임을 잇는다.
    /// 입력 차단은 타이틀에서도 유지하고 버튼과 줄 알림은 화면이 열려 있을 때만 받는다.
    /// </summary>
    public sealed class PlayScreenControls : IDisposable, ILineRevealHandler
    {
        private readonly UIManager _ui;
        private readonly PlayScreen _screen;
        private readonly PresentationRuntime _runtime;
        private readonly PlaybackRuntimeState _state;
        private readonly AdvanceInputPoller _poller;
        private readonly Func<bool> _previousBlock;
        private bool _bound;
        private bool _disposed;
        private int _uiInputFrame = -1;
        private int _readFrame = -1;
        private bool _skipHeld, _resumeSkip, _rewinding;
        public bool HeldSkipActive { get; private set; }
        public Func<bool> ResumeSkipAfterChoice { get; set; }
        private int _preparedFrame = -1;
        private bool _inputBlocked;
        private readonly EllipsisBreathTypewriter _typewriter;
        private LinePresentationContext _typing;
        private PlayLineScroll _pages;

        private IPlayBodyEditor BodyEditor(LinePresentationContext line) =>
            line != null && ReferenceEquals(line, _runtime.LineFlow.DisplayedLine) &&
            _runtime.LineFlow.CanReplaceBody && line.Run.IsValid &&
            line.LineText != null && line.LineText.isActiveAndEnabled && !string.IsNullOrWhiteSpace(line.Text)
                ? line.Surface?.View as IPlayBodyEditor : null;

        public bool CanReplaceDisplayedBody(LinePresentationContext line) => BodyEditor(line) != null;

        public bool TryReplaceDisplayedBody(LinePresentationContext line, string body)
        {
            if (BodyEditor(line)?.TryReplaceDisplayedBody(body) != true)
                return false;
            _runtime.LineFlow.RecordDisplayedBody(line, body);
            return true;
        }

        public Func<bool> IsTransitioning { get; set; }
        public Func<bool> ResumeAutoAfterChoice { get; set; }

        public PlayScreenControls(UIManager ui, PresentationRuntime runtime, PlaybackRuntimeState state,
            AdvanceInputPoller poller, EllipsisBreathTypewriter typewriter)
        {
            _ui = ui ?? throw new ArgumentNullException(nameof(ui));
            _screen = ui.GetUI<PlayScreen>();
            if (_screen == null)
                throw new InvalidOperationException("[Ked UI] PlayScreen을 먼저 등록해야 합니다.");

            _runtime = runtime ?? throw new ArgumentNullException(nameof(runtime));
            _state = state ?? throw new ArgumentNullException(nameof(state));
            _typewriter = typewriter ?? throw new ArgumentNullException(nameof(typewriter));
            // 다음 면의 첫 앵커보다 먼저 대기한다. 줄 완료·자동 진행·읽음 기록은 마지막 면 뒤에 한 번만 온다.
            _typewriter.RevealHandlers.Insert(0, this);
            _runtime.LineFlow.LineEntering += OnLineEntering;
            _poller = poller;
            if (_poller != null)
            {
                _previousBlock = _poller.InputBlocked;
                _poller.InputBlocked = IsInputBlocked;
            }
        }

        // 툴 시크는 현재 UI 상태만 본다. 폴러의 한 프레임 유예는 키 입력에만 적용한다.
        public Func<bool> BlockLocalInput { get; set; }
        public Func<bool> SkipHeld { get; set; }
        public Action SkipBlocked { get; set; }
        public bool UiOwnsInput => _ui.CurrentRoot != _screen || _ui.HasPanel ||
                                   _screen.IsHudHidden || IsTransitioning?.Invoke() == true;

        // KedUIHost.Update에서 UI 명령을 처리한 다음 한 번만 갱신한다.
        // 실행 순서가 늦은 공통 폴러는 판정 결과만 읽는다.
        public void UpdatePlaybackInput()
        {
            if (!_poller || !_poller.isActiveAndEnabled || _state.IsTimePreview || _preparedFrame == Time.frameCount) return;
            _preparedFrame = Time.frameCount;
            _inputBlocked = ProcessReadingInput();

            // 선택지는 Ctrl의 눌림을 해제한다. 일반 UI 차단이나 미독 정지는 누름 상태를 유지한다.
            if (!_bound || _ui.CurrentRoot != _screen)
            {
                _skipHeld = HeldSkipActive = _resumeSkip = false;
                return;
            }
            if (_screen.Options.IsShowing)
            {
                PauseSkipForChoice();
                return;
            }
            bool held = SkipHeld?.Invoke() == true;
            if (_skipHeld && !held)
            {
                _skipHeld = false;
                if (HeldSkipActive && _state.IsRapidSkipMode) _runtime.Features.EndRapidSkip();
                HeldSkipActive = false;
            }
            if (_inputBlocked) return;
            if (held && !_skipHeld)
            {
                _skipHeld = true;
                _resumeSkip = false;
                HeldSkipActive = true;
                if (_state.IsRapidSkipMode) _runtime.Features.EndRapidSkip();
                BeginSkip();
            }
            else if (_resumeSkip)
            {
                _resumeSkip = false;
                HeldSkipActive = false;
                BeginSkip();
            }
        }

        private void PauseSkipForChoice()
        {
            if (_state.IsRapidSkipMode && !HeldSkipActive && ResumeSkipAfterChoice?.Invoke() == true)
                _resumeSkip = true;
            if (_state.IsRapidSkipMode) _runtime.Features.EndRapidSkip();
            _skipHeld = HeldSkipActive = false;
        }

        // UI가 같은 프레임에 뒤늦게 열리거나 입력을 소비하면 진행을 보류한다.
        private bool IsInputBlocked() => _preparedFrame != Time.frameCount || _inputBlocked ||
            UiOwnsInput || _screen.Options.IsShowing || BlockLocalInput?.Invoke() == true;

        private bool ProcessReadingInput()
        {
            if (UiOwnsInput || BlockLocalInput?.Invoke() == true || _previousBlock?.Invoke() == true)
                _uiInputFrame = Time.frameCount;

            // 메뉴를 닫은 Enter와 타이틀에서 누른 Space가 대사까지 넘기지 않게 한다.
            if (_uiInputFrame >= Time.frameCount - 1 || _screen.Options.IsShowing) return true;
            if (!_bound) return false;
            if (_readFrame == Time.frameCount) return true;

            // 이전 면을 다시 읽으면 독자 Auto만 끈다. 일반 대사의 되감기·배속·스킵 키는 계속 받는다.
            var displayed = _runtime.LineFlow.DisplayedLine;
            if (displayed == null || _screen.ReadingPages?.MoreBelow != true || SkipPages) return false;
            if (_state.IsAutoMode) _runtime.Features.ToggleAuto();
            // #auto는 독자 Auto와 독립적으로 Poller.Tick에서 실행된다.
            return displayed.AdvanceMode == LineAdvanceMode.AutoWhenShown;
        }

        /// <summary>Root 표시 직후 호출. 같은 화면에 재진입하는 되감기·장면 전환은 HUD 상태를 보존한다.</summary>
        public void Present(bool entering)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(PlayScreenControls));

            if (!_bound)
            {
                _screen.AdvanceClicked += Advance;
                _screen.RestoreClicked += RestoreHud;
                if (_runtime.LineFlow != null)
                    _runtime.LineFlow.LineDisplayed += OnLineDisplayed;
                _bound = true;
            }

            if (entering)
            {
                RestoreHud();
            }
            RefreshReadingState();
        }

        public void Unbind()
        {
            if (!_bound)
                return;

            _screen.AdvanceClicked -= Advance;
            _screen.RestoreClicked -= RestoreHud;
            if (_runtime.LineFlow != null)
                _runtime.LineFlow.LineDisplayed -= OnLineDisplayed;
            _bound = false;
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            Unbind();
            _runtime.LineFlow.LineEntering -= OnLineEntering;
            _typewriter.RevealHandlers.Remove(this);
            _typing = null;
            if (_poller != null && _poller.InputBlocked == IsInputBlocked)
                _poller.InputBlocked = _previousBlock;
            _disposed = true;
        }

        private void OnLineEntering(EpisodeLine line, bool normal)
        {
            _typing = null;
            _pages = null;
            _screen.SetNextMarkerVisible(false);
            _screen.SetReadingTarget(null);
        }

        void ILineRevealHandler.OnLineDisplayBegin()
        {
            _typing = _runtime.LineFlow.StudioLine;
            var target = _typing?.Surface?.View as IPlayLinePages;
            _pages = target?.Pages;
            _screen.SetReadingTarget(target);
        }

        Awaitable ILineRevealHandler.OnCharacterWillAppear(int index, CancellationToken token)
        {
            if (!_bound || _pages == null || !_pages.IsOverflowing || SkipPages || !_pages.WaitBefore(index))
                return AwaitableTasks.Completed;
            return WaitForPage(_typing, _pages, index, token);
        }

        private bool SkipPages => _state.IsRapidSkipMode || _runtime.Features.SkippingEpisode || _state.IsTimePreview;

        private async Awaitable WaitForPage(LinePresentationContext line, PlayLineScroll pages, int index,
            CancellationToken token)
        {
            try
            {
                while (_bound && ReferenceEquals(line, _typing) && line.Run.IsValid &&
                       line.IsAbandoned?.Invoke() != true && !SkipPages && pages.WaitBefore(index))
                    await Awaitable.NextFrameAsync(token);
            }
            finally
            {
                if (ReferenceEquals(line, _typing) && pages != null) pages.ClearWait();
            }
        }

        void ILineRevealHandler.OnLineDisplayComplete() { }

        private bool ReadMore()
        {
            if (_state.IsRapidSkipMode) _runtime.Features.EndRapidSkip();
            if (_state.IsAutoMode) _runtime.Features.ToggleAuto();
            return _screen.TurnPage(1);
        }

        public void Advance()
        {
            if (!_bound || UiOwnsInput || _screen.Options.IsShowing || _state.IsTimePreview ||
                BlockLocalInput?.Invoke() == true || _readFrame == Time.frameCount) return;
            _readFrame = Time.frameCount;
            if (!ReadMore()) _runtime.AdvanceDispatcher?.DispatchAdvance();
        }
        public void ToggleAuto()
        {
            if (_state.IsRapidSkipMode) _runtime.Features.EndRapidSkip();
            _runtime.Features.ToggleAuto();
        }

        public void ToggleSkip()
        {
            if (UiOwnsInput || _screen.Options.IsShowing || _state.IsTimePreview) return;
            HeldSkipActive = _resumeSkip = false;
            if (_state.IsRapidSkipMode) _runtime.Features.EndRapidSkip();
            else BeginSkip();
        }

        private void BeginSkip()
        {
            _runtime.Features.BeginRapidSkip();
            if (!_state.IsRapidSkipMode) SkipBlocked?.Invoke();
            else if (_state.IsAutoMode) _runtime.Features.ToggleAuto();
        }

        public void StopPlaybackModes()
        {
            _resumeSkip = HeldSkipActive = false;
            var features = _runtime.Features;
            if (_state.IsRapidSkipMode) features.EndRapidSkip();
            if (_state.IsAutoMode) features.ToggleAuto();
            if (!_state.IsSpeedUpMode) return;
            features.EndSpeedUpMode();
            if (_state.IsSpeedUpMode) features.ToggleSpeedUpMode();
        }

        public void RestoreHud() => _screen.SetHudHidden(false);

        public bool Rewinding => _rewinding;
        public bool CanRewind => _bound && !_rewinding && _runtime.Host?.IsRunning == true &&
            !_state.IsTimePreview && !_runtime.Unit.IsSeeking && _runtime.Unit.LastHistoryIndex > 0;
        public async void Rollback()
        {
            if (!CanRewind) return;
            _rewinding = true;
            try
            {
                // 실행 중인 호스트가 없으면 시크 표적도 남기지 않는다.
                IPlaybackHost host = _runtime.Host;
                if (host?.IsRunning == true && _runtime.Features.RequestRollbackOneStep())
                    await host.RequestReplayAsync();
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }
            finally { _rewinding = false; }
        }

        private void OnLineDisplayed()
        {
            // 즉시 표시하는 줄은 타자기의 OnLineDisplayBegin을 거치지 않는다.
            _screen.SetReadingTarget(_runtime.LineFlow.VisibleSurface?.View as IPlayLinePages);
            _screen.SetNextMarkerVisible(true);
        }

        public void RefreshReadingState()
        {
            if (!_bound || _ui.CurrentRoot != _screen) return;
            bool allowInput = !UiOwnsInput && !_screen.Options.IsShowing && BlockLocalInput?.Invoke() != true;
            _screen.RefreshReadingPages(allowInput, _runtime.LineFlow.VisibleSurface?.View is KedMessengerView);
            var features = _runtime.Features;
            if (_screen.Options.IsShowing)
            {
                // 선택 중에는 IsInputBlocked가 자동 진행도 정지한다. 재개 설정은 이미 켜 둔 자동만 유지한다.
                if (_state.IsAutoMode && ResumeAutoAfterChoice?.Invoke() != true)
                    features.ToggleAuto();
                PauseSkipForChoice();
            }
        }
    }
}
