using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Ked.Samples.UI
{
    public sealed partial class KedUIFlow
    {
        // 파생 템플릿은 None(열람·음성) 또는 CurrentScene(장면 내 되감기)도 선택할 수 있다.
        private const BacklogJumpScope PlayerBacklogJumps = BacklogJumpScope.All;
        private BacklogControls _backlog;
        private readonly YuzuLogScene _logScene=new();

        private void RememberScene()
        {
            var log=Features.Backlogs;
            if(log.Count>0) _logScene.Record(Library?.LogStage,log[log.Count-1]);
        }

        private void ConfigureBacklog(IScriptLineLookup scriptLines)
        {
            if (Library!=null && !_launcher.IsPreview) _logScene.Load(Library.LogCache);
            _runtime.LineFlow.LineDisplayed+=RememberScene;
            _backlog = new BacklogControls(_runtime, scriptLines, CloseAllPanels, PlayerBacklogJumps)
            {
                HasScene=_logScene.Has,
                PreviewScene=_logScene.Show,
                HideScene=_logScene.Hide,
                CanJumpToPast = entry => _saves != null && _saves.CanForkFrom(entry),
                RequestPastJump = entry => _modals.Confirm(ConfirmPanel.Question.Fork, () => ForkFromBacklog(entry)),
            };
        }

        private void OpenBacklog()
        {
            StopFastForward();
            if (!_launcher.IsPreview) _logScene.Flush(true);
            PushPanel<BacklogPanel>(panel =>
            {
                Unbind(panel);
                AddCleanup(panel, _backlog.Unbind);
                panel.SetChapter(ReadingChapter());
                _backlog.PastJumpHint = Text("backlog.past");
                _backlog.CurrentJumpHint = Text("backlog.hint");
                _backlog.Present(panel, ClosePanel);
                panel.SetHint(T("깃털에 마우스를 올리면 장면 미리보기     ·     마이크로 다시 듣기     ·     되감기로 이동",
                    "Hover a feather to preview   /   Microphone to replay voice   /   Rewind to jump"));
            });
        }

        // 편집기에서 이미 읽은 현재 장면의 줄로 이동할 때 사용한다. 툴의 GoTo와 시간 미리 보기는 별도로 유지한다.
        public Task<bool> TryJumpInCurrentSceneAsync(DialogueLogEntry entry) =>
            _backlog?.TryJumpInCurrentSceneAsync(entry) ?? Task.FromResult(false);

        private async void ForkFromBacklog(DialogueLogEntry entry)
        {
            try
            {
                await _saves.ForkFromBacklogAsync(entry, () =>
                {
                    StopFastForward();
                    CloseAllPanels();
                });
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                _modals.Notice(NoticePanel.Message.ForkFailed);
            }
        }
    }
}
