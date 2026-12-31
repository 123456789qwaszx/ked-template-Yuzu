namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        private void OpenMenu()
        {
            StopFastForward();
            PushPanel<SystemMenuPanel>(panel =>
            {
                BindView(panel, ApplyBindings);
                RefreshMenu(panel);
            });
        }

        private void ApplyBindings(SystemMenuPanel panel)
        {
            AddBinding(panel,
                p => p.CloseClicked += ClosePanel,
                p => p.CloseClicked -= ClosePanel);

            AddBinding(panel,
                p => p.SaveClicked += OpenSave,
                p => p.SaveClicked -= OpenSave);

            AddBinding(panel,
                p => p.LoadClicked += OpenLoad,
                p => p.LoadClicked -= OpenLoad);

            AddBinding(panel,
                p => p.SettingsClicked += YuzuSettings,
                p => p.SettingsClicked -= YuzuSettings);

            AddBinding(panel,
                p => p.BacklogClicked += HandleMenuBacklog,
                p => p.BacklogClicked -= HandleMenuBacklog);

            AddBinding(panel,
                p => p.SkipEpisodeClicked += HandleSkipEpisodeClicked,
                p => p.SkipEpisodeClicked -= HandleSkipEpisodeClicked);

            AddBinding(panel,
                p => p.TitleClicked += HandleTitleClicked,
                p => p.TitleClicked -= HandleTitleClicked);
        }

        #region Handlers

        private void HandleMenuBacklog()
        {
            // 대화 기록에서 '본문으로'를 누르면 읽던 장면으로 바로 돌아간다.
            ClosePanel();
            OpenBacklog();
        }

        private void HandleSkipEpisodeClicked()
        {
            _modals.Confirm(ConfirmPanel.Question.SkipEpisode, () =>
            {
                CloseAllPanels();

                if (Features.RequestSkipCurrentEpisode())
                    return;

                _modals.Notice(NoticePanel.Message.SkipUnavailable);
            });
        }

        private void HandleTitleClicked()
        {
            if (!Flag("confirmTitle")) { ReturnToTitle(); return; }
            Ask(T("타이틀로 돌아갈까요?", "Return to title?"), T("현재 대화를 마칩니다.", "Leave the current scene."),
                T("돌아가기", "Return"), ReturnToTitle);
        }

        #endregion

        #region Refresh

        private string ReadingChapter()
        {
            var chapter = _launcher?.CurrentChapter;
            if (_story != null && chapter != null)
                for (int i = 0; i < _story.Chapters.Count; i++)
                    if (_story.Chapters[i].ChapterId == chapter.ChapterId)
                        return KedUIUtil.Format(_texts, "reading.chapter", i + 1, ChapterName(chapter));
            return ChapterLabel();
        }

        private void RefreshMenu(SystemMenuPanel panel)
        {
            panel.ShowShortcuts(keymap);
            panel.Present(new SystemMenuPanel.Model
            {
                Chapter = ReadingChapter(),
                ShowContinue = true,
                ShowSave = _saves != null,
                ShowLoad = _saves != null,
                ShowSettings = true,
                ShowSkipEpisode = true,
                ShowTitle = true,
                CanSave = CanWriteSlot,
                CanSkipEpisode = IsRunning,
            });
        }

        // 설정창 밑에 열린 메뉴의 배지만 갱신한다. 선택과 포커스는 스택이 복원한다.
        private void RefreshMenuShortcuts()
        {
            var menu = _ui?.GetUI<SystemMenuPanel>();
            if (menu) menu.ShowShortcuts(keymap);
        }

        #endregion
    }
}
