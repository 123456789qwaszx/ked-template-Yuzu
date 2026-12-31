using System;
using UnityEngine;
using System.Linq;

namespace Ked.Samples.UI
{
    // 01 타이틀 — 작품 표지와 회차 상태에 맞춘 시작 메뉴.
    public sealed partial class KedUIFlow
    {
        // Root를 타이틀로. 열린 Panel은 GoToTitle이 먼저 닫았다.
        private void OpenTitle()
        {
            _ui.SwitchRoot<TitleScreen>(
                Presentation<TitleScreen>(),
                afterPresented: root =>
                {
                    BindView(root, ApplyBindings);
                    RefreshTitle(root, entering: true);
                },
                afterClosed: Unbind);
        }

        private void ApplyLanguage(bool english)
        {
            English = english;
            string locale = english ? "en-US" : "ko-KR";
            _texts.SetLocale(locale);
            foreach (var overlay in Overlays.Values) overlay.English = english;
            var context = _ui.Context;
            if (context.LocaleId != locale)
                _ui.SetContext(context.With(context.ThemeId, locale, context.TextScale));
        }

        private void ApplyBindings(TitleScreen root)
        {
            void Flowchart() => OpenSheet(StorySection.Flow);
            void Extra() => OpenSheet(StorySection.Extra);
            void After() => OpenSheet(StorySection.After);
            void Language()
            {
                ApplyLanguage(!English);
                FlagSet("en", English);
                RefreshTitle(root);
            }

            AddBinding(root, r => r.StartClicked += HandleStartClicked, r => r.StartClicked -= HandleStartClicked);
            AddBinding(root, r => r.LoadClicked += OpenLoad, r => r.LoadClicked -= OpenLoad);
            AddBinding(root, r => r.ContinueClicked += HandleContinueClicked, r => r.ContinueClicked -= HandleContinueClicked);
            AddBinding(root, r => r.FlowchartClicked += Flowchart, r => r.FlowchartClicked -= Flowchart);
            AddBinding(root, r => r.ExtraClicked += Extra, r => r.ExtraClicked -= Extra);
            AddBinding(root, r => r.AfterClicked += After, r => r.AfterClicked -= After);
            AddBinding(root, r => r.SettingsClicked += YuzuSettings, r => r.SettingsClicked -= YuzuSettings);
            AddBinding(root, r => r.QuitClicked += HandleQuitClicked, r => r.QuitClicked -= HandleQuitClicked);
            AddBinding(root, r => r.LanguageClicked += Language, r => r.LanguageClicked -= Language);
            AddCleanup(root, () => _titleRecovery = null);
        }

        #region Handlers

        // 에디터의 빈 장면은 타이틀에서 바로 종료 처리로 진입하지 않는다.
        private bool CanStartStory => !Application.isEditor || Library?.Scripts == null || Library.Scripts.LineIds.Any();

        private void HandleStartClicked()
        {
            if (_launcher == null || _launcher.IsTransitioning || Blocked) return;
            if (CanStartStory && _story != null) BeginChapter(_story.StartChapterId);
        }

        private void HandleContinueClicked()
        {
            if (_launcher == null || _launcher.IsTransitioning || Blocked) return;
            if (_titleRecovery != null)
            {
                ConfirmTitleRun(_ui.GetUI<TitleScreen>(), _titleRecovery, null);
                return;
            }
            if (!HasResumePoint() || _launcher?.Resume() != true)
            {
                RefreshTitle(_ui.GetUI<TitleScreen>());
                _modals.Notice(NoticePanel.Message.LoadFailed);
            }
        }

        private void HandleQuitClicked()
        {
            if (!HomeVisible || _dialog != null || _exiting || _launcher?.IsTransitioning == true) return;
            if (!Flag("confirmExit"))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                return;
            }
            Ask(T("게임을 종료할까요?", "Quit the game?"),
                T("현재 창을 닫습니다.", "The game window will close."), T("종료", "Quit"), () =>
                {
                    if (!HomeVisible || _exiting || _launcher?.IsTransitioning == true) return;
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                });
        }

        #endregion

        #region Refresh

        private void RefreshTitle(TitleScreen root, bool entering = false)
        {
            var model = new TitleScreen.Model
            {
                CanStart = CanStartStory,
                CanLoad = _saves != null,
                CanContinue = HasResumePoint(),
                WorkTitle = Application.isEditor ? null : Library?.Title ?? Text(_example?.TitleKey),
                Cover = Library == null ? _example?.Preview : ClassicLibrary.BackgroundArt("cover"),
                Logo = Library == null ? null : TitleArt("title/logo.png")
            };

            model.FirstChoice = model.CanStart ? TitleScreen.Refs.NewGame : TitleScreen.Refs.OpenSettings;
            _titleRecovery = null;
            if (Library != null) FillTitleRecords(model);
            if (model.CanContinue || model.CanRecover) model.FirstChoice = TitleScreen.Refs.Continue;

            root.GetComponent<TitleMusic>().Configure(Library == null ? null : TitleTheme());
            root.Present(model, entering);
        }

        // 파일 감시에서 표지와 음악을 갱신해도 탐색 중인 버튼과 회차 상태는 유지한다.
        public void RefreshTitleAssets()
        {
            if (_disposed || Library == null || _ui.CurrentRoot is not TitleScreen root) return;
            RefreshTitle(root);
        }

        private Func<AudioClip> TitleTheme()
        {
            if (ProjectSounds.FindPath("title") != null)
                return () => ProjectSounds.Resolve("title");
            return null;
        }

        private static Sprite TitleArt(string relativePath)
        {
            string file = ProjectPictures.Files.FirstOrDefault(p =>
                p.Equals(relativePath, StringComparison.OrdinalIgnoreCase));
            return file == null ? null : ProjectPictures.ResolveFile(file);
        }

        // 회차가 있거나 목록을 읽지 못하면 새 회차를 만들기 전에 확인한다.
        private bool HasAnyProgress()
        {
            if (Library == null) return HasResumePoint();
            try { return Library.Store.ActiveId != null || Library.Store.ListPlaythroughIds().Count > 0; }
            catch (Exception) { return true; }
        }

        private bool HasResumePoint()
        {
            try
            {
                return _hasResumePoint != null && _hasResumePoint();
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[Ked UI] 이어하기 기록을 확인하지 못했다 — 이어하기를 막는다. {error.Message}");
                return false;
            }
        }

        #endregion
    }
}
