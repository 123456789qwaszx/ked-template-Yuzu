using UnityEngine;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        private Vector2Int _observedSize;
        private bool _observedFullscreen;
        private double _displayDeadline;
        private FullScreenMode _oldMode;
        private int _oldWidth, _oldHeight;
        private ConfirmPanel.Model _displayConfirmation;
        private bool DisplayConfirmationOnTop => _displayConfirmation != null &&
            _modals.PendingConfirmation == _displayConfirmation && _ui.TopPanel is ConfirmPanel;

        private const string PendingDisplay = "KedUI.PendingDisplay";

        // 화면 시험 도중 강제 종료되면 다음 실행에서 확인 전의 모드로 돌아간다.
        private static void RestoreInterruptedDisplay()
        {
            if (Application.isEditor || !PlayerPrefs.HasKey(PendingDisplay)) return;
            string[] state = PlayerPrefs.GetString(PendingDisplay).Split(',');
            ClearDisplayTrial();
            if (state.Length == 3 && int.TryParse(state[0], out int width) &&
                int.TryParse(state[1], out int height) && int.TryParse(state[2], out int mode) &&
                width > 0 && height > 0 && System.Enum.IsDefined(typeof(FullScreenMode), mode))
                Screen.SetResolution(width, height, (FullScreenMode)mode);
        }

        private static void ClearDisplayTrial()
        {
            PlayerPrefs.DeleteKey(PendingDisplay);
            PlayerPrefs.Save();
        }

        private void WatchDisplay()
        {
            // 같은 프리팹을 새 질문이 재사용해도 이전 타이머로 새 질문을 닫지 않는다.
            if (_displayConfirmation != null && _modals.PendingConfirmation != _displayConfirmation)
            {
                _displayConfirmation = null;
                CancelDisplayChange();
            }
            // 안내창에 덮인 채 만료돼도 해상도는 즉시 복원한다. 질문은 다시 맨 위가 될 때 닫는다.
            if (_displayDeadline > 0 && Time.realtimeSinceStartupAsDouble >= _displayDeadline)
                CancelDisplayChange();
            if (_displayDeadline == 0 && DisplayConfirmationOnTop) ClosePanel();

            if (settingsPage is YuzuDisplayPage or YuzuBasicPage &&
                _dialog == null && (_observedSize != new Vector2Int(Screen.width,Screen.height) || _observedFullscreen!=Screen.fullScreen))
            {
                _observedSize = new Vector2Int(Screen.width,Screen.height);
                _observedFullscreen = Screen.fullScreen;
                settingsPage.Refresh();
            }
        }

        private void TryDisplay(int width, int height, bool fullscreen)
        {
            if (Application.isEditor || _displayDeadline > 0) return;
            _oldMode = Screen.fullScreenMode;
            _oldWidth = Screen.width;
            _oldHeight = Screen.height;
            PlayerPrefs.SetString(PendingDisplay, $"{_oldWidth},{_oldHeight},{(int)_oldMode}");
            PlayerPrefs.Save();
            Screen.SetResolution(width, height, fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            _displayDeadline = Time.realtimeSinceStartupAsDouble + 15;
            _displayConfirmation = Ask(T("변경한 화면을 유지할까요?", "Keep these display settings?"),
                $"{width} × {height}\n" +
                T("15초 안에 확인하지 않으면 원래 화면으로 돌아갑니다.", "The previous display will return in 15 seconds."),
                T("변경 유지", "Keep changes"), () =>
                {
                    if (Time.realtimeSinceStartupAsDouble >= _displayDeadline ||
                        Screen.fullScreen != fullscreen || Screen.width != width || Screen.height != height)
                    {
                        CancelDisplayChange();
                        return;
                    }
                    _displayDeadline = 0;
                    ClearDisplayTrial();
                }, CancelDisplayChange);
        }

        private void CancelDisplayChange()
        {
            if (_displayDeadline <= 0) return;
            _displayDeadline = 0;
            Screen.SetResolution(_oldWidth, _oldHeight, _oldMode);
            ClearDisplayTrial();
        }
    }
}
