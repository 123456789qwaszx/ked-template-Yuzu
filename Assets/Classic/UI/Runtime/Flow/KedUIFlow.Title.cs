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
                    RefreshTitle(root);
                },
                afterClosed: Unbind);
        }

        private void ApplyBindings(TitleScreen root)
        {
            root.Bind(TitleScreen.Refs.NewGame, HandleStartClicked);
            root.Bind(TitleScreen.Refs.Load, OpenLoad);
            root.Bind(TitleScreen.Refs.Continue, HandleContinueClicked);
            root.Bind(TitleScreen.Refs.Flowchart, () => OpenSheet(Sheet.Flow));
            root.Bind(TitleScreen.Refs.OpenExtra, () => OpenSheet(Sheet.Extra));
            root.Bind(TitleScreen.Refs.After, () => OpenSheet(Sheet.After));
            root.Bind(TitleScreen.Refs.OpenSettings, YuzuSettings);
            root.Bind(TitleScreen.Refs.Quit, HandleQuitClicked);
            root.Bind(TitleScreen.Refs.Language, () =>
            {
                English = !English;
                _texts.SetLocale(English ? "en-US" : "ko-KR");
                FlagSet("en", English);
                foreach (var overlay in Overlays.Values) overlay.Prepare(English);
                RefreshTitle(root);
            });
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

        private void RefreshTitle(TitleScreen root)
        {
            var model = new TitleScreen.Model
            {
                CanStart = CanStartStory,
                CanContinue = HasResumePoint(),
                ShowLoad = _saves != null,
                ShowExtra = CanOpenArchive(),
                WorkTitle = Library?.Title ?? Text(_example?.TitleKey),
                Cover = _example?.Preview
            };
            if (Library != null)
            {
                // 표지가 없는 작품에 본편의 임의 장면을 노출하지 않는다.
                model.Cover = ClassicLibrary.BackgroundArt("cover");
                model.Logo = TitleArt("title/logo.png");
                model.LoadMusic = TitleTheme();
                FillTitleRecords(root, model);
            }
            root.Present(model);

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
