using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using Ked.Progression;

namespace Ked.Samples.UI
{
    // 바깥(Unity 입력 · 재생 · 진행)이 흐름을 부르는 입구. 몸은 각 화면 파일의 private 처리에 있고, 여기는 잇기만 한다.
    public sealed partial class KedUIFlow
    {
        // 외부 입력에도 같은 취소 순서를 적용한다.
        public void OnCancelPressed() => HandleCancel();

        // KedUIHost가 매 프레임 부른다 — 재생 상태에 바뀜을 알리는 이벤트가 없다.
        public void SyncPlaybackState() => RefreshPlaybackState();

        // 시작 · 타이틀 복귀. 재생은 이미 끝나 있어야 한다.
        public bool HomeVisible => _ui.CurrentRoot is TitleScreen && !_ui.HasPanel;
        public void GoToTitle() => HandleGoToTitle();

        // 재생을 끝내고 타이틀로 — 메뉴의 [타이틀로]와 같은 길이다.
        public void ExitToTitle() => ReturnToTitle();

        // 분기표와 새 회차가 참조할 시나리오를 바꾼다.
        public void UseStory(ScenarioDefinition story) => _story = story;

        // 메뉴를 닫거나 숨긴 HUD를 다시 열어야 하면 기존 GoTo를 따른다.
        public bool TrySeekPreview(string lineId, long us, Func<string, long, bool> seek) =>
            _launcher != null && !_controls.UiOwnsInput && _launcher.TrySeekPreview(lineId, us, seek);

        // 줄로 가기 · 이야기 고르기(툴의 요청 · 명령줄 — ClassicBootstrap.Request.cs).
        // 열린 화면을 닫고 새 회차나 저장하지 않는 줄 미리 보기를 연다.
        // 재생 화면은 재생이 시작될 때 본체가 연다(GoToPresentationView). 인자의 뜻은 ProgressionLauncher.StartAtAsync.
        public void GoTo(
            ChapterDefinition chapter,
            string sceneRootEpisodeId,
            IReadOnlyList<ScenePathStep> path,
            string lineId,
            IReadOnlyCollection<string> openEpisodes = null,
            bool previewLine = false,
            long? atUs = null) =>
            StartExternal(() => _launcher.StartAtAsync(chapter, sceneRootEpisodeId, path, lineId, openEpisodes, previewLine, atUs));

        public void Preview(ChapterDefinition chapter, bool stand) =>
            StartExternal(() => _launcher.StartPreviewAsync(chapter, stand));

        private async void StartExternal(Func<Task> start)
        {
            if (_launcher == null) return;
            try
            {
                StopFastForward();
                CloseAllPanels();
                await start();
            }
            catch (Exception error)
            {
                UnityEngine.Debug.LogException(error);
            }
        }

        // IPresentationView — 재생이 시작될 때 본체가 부른다.
        public void GoToPresentationView()
        {
            // 외부 미리보기로 바로 전환해도 타이틀의 확인창과 음악이 남지 않게 한다.
            if (_ui.CurrentRoot is TitleScreen title)
            {
                if (_ui.TopPanel is ConfirmPanel) ClosePanel();
                title.GetComponent<TitleMusic>().Stop();
            }
            OpenPlay();
        }

        // IChapterEndView — 챕터가 끝까지 갔을 때 SceneRunner가 부른다.
        void IChapterEndView.Show(ChapterDefinition chapter, EpisodeNode lastEpisode, ChapterState state)
            => HandleChapterEnd(chapter, lastEpisode, state);
    }
}
