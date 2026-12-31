using System;
using UnityEngine;

namespace Ked.Samples.UI
{
    /// <summary>
    /// 04 시스템 메뉴. UIPF Panel — 재생 화면 위에 쌓인다. 여닫는 것은 UI 흐름이 하고, 재생은 건드리지 않는다
    /// (메뉴가 열려 있는 동안 입력 소유권만 UI가 갖는다 — 재생 단위를 멈추거나 기억을 지우지 않는다).
    ///
    /// 각 버튼의 표시 여부와 사용 가능 여부는 화면을 여는 템플릿이 정한다.
    /// </summary>
    [UIViewKey("Ked.SystemMenuPanel")]
    public sealed class SystemMenuPanel : UIPanel<SystemMenuPanel.Refs>
    {
        public enum Refs
        {
            SafeAreaRoot,
            Dim,
            MenuPanel,
            MenuTitle,
            MenuChapter,
            MenuHint,

            MenuActions,
            MenuContinue,
            MenuContinueLabel,
            MenuSave,
            MenuSaveLabel,
            MenuLoad,
            MenuLoadLabel,
            MenuSettings,
            MenuSettingsLabel,
            MenuBacklog,
            MenuBacklogLabel,
            MenuSkipEpisode,
            MenuSkipEpisodeLabel,
            MenuTitleReturn,
            MenuTitleReturnLabel,
            MenuSaveKey,
            MenuSaveKeyLabel,
            MenuLoadKey,
            MenuLoadKeyLabel,
            MenuBacklogKey,
            MenuBacklogKeyLabel,
        }

        public sealed class Model
        {
            public string Chapter;
            public bool ShowContinue = true;
            public bool ShowSave;
            public bool ShowLoad;
            public bool ShowSettings = true;
            public bool ShowBacklog = true;
            public bool ShowSkipEpisode = true;
            public bool ShowTitle = true;

            public bool CanSave;
            public bool CanLoad = true;
            public bool CanOpenSettings = true;
            public bool CanSkipEpisode;
            public bool CanReturnToTitle = true;
        }

        public event Action CloseClicked;
        public event Action SaveClicked;
        public event Action LoadClicked;
        public event Action SettingsClicked;
        public event Action BacklogClicked;
        public event Action SkipEpisodeClicked;
        public event Action TitleClicked;

        protected override void OnInitialize()
        {
            KedUIUtil.OnClick(View.Button(Refs.MenuContinue), () => CloseClicked?.Invoke(), UISound.Cancel);
            KedUIUtil.OnClick(View.Button(Refs.MenuSave), () => SaveClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.MenuLoad), () => LoadClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.MenuSettings), () => SettingsClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.MenuBacklog), () => BacklogClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.MenuSkipEpisode), () => SkipEpisodeClicked?.Invoke());
            KedUIUtil.OnClick(View.Button(Refs.MenuTitleReturn), () => TitleClicked?.Invoke());
        }

        // 배지는 첫 번째 유효한 배정 하나를 표시한다. 입력은 보조 키까지 같은 명령으로 해석한다.
        public void ShowShortcuts(YuzuBindings bindings)
        {
            // 처음 열기 전에는 등록만 되어 있다. 스택 아래에서 잠시 비활성화된 메뉴는 갱신한다.
            if (View == null) return;
            Show(YuzuCommand.Save, Refs.MenuSaveKey, Refs.MenuSaveKeyLabel);
            Show(YuzuCommand.Load, Refs.MenuLoadKey, Refs.MenuLoadKeyLabel);
            Show(YuzuCommand.Backlog, Refs.MenuBacklogKey, Refs.MenuBacklogKeyLabel);

            void Show(YuzuCommand command, Refs badge, Refs caption)
            {
                string text = null;
                foreach (var chord in bindings.Row(command))
                {
                    if (chord.Key == KeyCode.None) continue;
                    text = chord.Label;
                    break;
                }
                KedUIUtil.SetText(View.Text(caption), text);
                KedUIUtil.SetActive(View.Rect(badge), text != null);
            }
        }

        public void ReadShortcut(YuzuCommand command)
        {
            var button = command switch
            {
                YuzuCommand.Save => View.Button(Refs.MenuSave),
                YuzuCommand.Load => View.Button(Refs.MenuLoad),
                YuzuCommand.Backlog => View.Button(Refs.MenuBacklog),
                _ => null
            };
            if (button && button.isActiveAndEnabled && button.IsInteractable()) button.onClick.Invoke();
        }

        public void Present(Model model)
        {
            KedUIUtil.SetText(View.Text(Refs.MenuChapter), model.Chapter);
            KedUIUtil.SetButton(View.Button(Refs.MenuContinue), model.ShowContinue, true);
            KedUIUtil.SetButton(View.Button(Refs.MenuSave), model.ShowSave, model.CanSave);
            KedUIUtil.SetButton(View.Button(Refs.MenuLoad), model.ShowLoad, model.CanLoad);
            KedUIUtil.SetButton(View.Button(Refs.MenuSettings), model.ShowSettings, model.CanOpenSettings);
            KedUIUtil.SetButton(View.Button(Refs.MenuBacklog), model.ShowBacklog, true);
            KedUIUtil.SetButton(View.Button(Refs.MenuSkipEpisode), model.ShowSkipEpisode, model.CanSkipEpisode);
            KedUIUtil.SetButton(View.Button(Refs.MenuTitleReturn), model.ShowTitle, model.CanReturnToTitle);

            if (model.ShowContinue)
                KedUIUtil.Focus(View.Button(Refs.MenuContinue));
            else
                KedUIUtil.FocusFirstIn(View.Rect(Refs.MenuActions));
        }
    }
}
