using System;
using UnityEngine;

namespace Ked.Samples.UI
{
    /// <summary>
    /// 09 확인 팝업. UIPF Panel로 쌓는다 — Panel 스택의 맨 위만 입력을 받고(아래 Panel은 UIPF가 막는다),
    /// 딤이 화면 전체의 포인터를 막는다. 그래서 "모달"의 입력 차단은 UIPF의 Panel 규칙으로 얻는다.
    /// (UIPF의 Overlay는 아래 화면을 막지 않는 층이라 모달에 쓰지 않는다.)
    ///
    /// 공통 질문은 글자 표에서, 동적 질문은 호출 화면에서 문구를 받는다.
    /// 수락 후 동작은 호출자가, 결과 전달과 화면 복귀는 UIManager가 맡는다.
    /// 버튼은 OnInitialize에서 한 번만 묶는다. 다시 열어도 리스너가 늘지 않는다.
    /// </summary>
    [UIViewKey("Ked.ConfirmPanel")]
    public sealed class ConfirmPanel : UIPanel<ConfirmPanel.Refs>, ILocalizedView, IUIModal<bool>
    {
        public enum Refs
        {
            SafeAreaRoot,
            ConfirmDim,
            ConfirmPopup,
            ConfirmTitle,
            ConfirmBody,
            ConfirmCancel,
            ConfirmCancelLabel,
            ConfirmAccept,
            ConfirmAcceptLabel,
        }

        public enum Question
        {
            SkipEpisode,
            ReturnToTitle,
            Save,
            Overwrite,
            Load,
            Fork,
            NewGame,
        }

        public sealed class Model
        {
            public Question Question;
            public string Title, Body, Accept;
            public int SlotNumber;      // 저장 · 덮어쓰기 · 불러오기 본문의 번호(1부터)
        }

        /// <summary>요청이 끝났다(수락이면 true). 흐름이 이 Panel을 닫고 부른 쪽의 일을 한다.</summary>
        public event Action<bool> Resolved;
        public void Cancel() => Resolved?.Invoke(false);

        private Model _model;
        private Localizer _texts;

        protected override void OnInitialize()
        {
            KedUIUtil.OnClick(View.Button(Refs.ConfirmAccept), () => Resolved?.Invoke(true));
            var cancel = View.Button(Refs.ConfirmCancel);
            ButtonInteraction.Of(cancel).ConfirmSound = UISound.Cancel;
            KedUIUtil.OnClick(cancel, Cancel);

            Styled.AddText(View.Text(Refs.ConfirmBody), UITextRole.Body, UITextSizePolicy.Prefab);
        }

        public void Present(Model model)
        {
            _model = model;
            Redraw();

            KedUIUtil.Focus(View.Button(Refs.ConfirmCancel));
        }

        public void Relocalize(Localizer localizer)
        {
            _texts = localizer;
            Redraw();
        }

        private void Redraw()
        {
            if (_model == null)
                return;

            if (_model.Title != null)
            {
                KedUIUtil.SetText(View.Text(Refs.ConfirmTitle), _model.Title);
                KedUIUtil.SetText(View.Text(Refs.ConfirmBody), _model.Body);
                KedUIUtil.SetText(View.Text(Refs.ConfirmAcceptLabel), _model.Accept);
                KedUIUtil.SetText(View.Text(Refs.ConfirmCancelLabel), Text("common.cancel"));
                return;
            }

            string key = KeyOf(_model.Question);
            bool numbered = _model.Question is Question.Save or Question.Overwrite or Question.Load;

            KedUIUtil.SetText(View.Text(Refs.ConfirmTitle), Text(key + ".title"));
            KedUIUtil.SetText(View.Text(Refs.ConfirmBody), numbered
                ? KedUIUtil.Format(_texts, key + ".body", KedUIUtil.TwoDigits(_model.SlotNumber))
                : Text(key + ".body"));
            KedUIUtil.SetText(View.Text(Refs.ConfirmAcceptLabel), Text(key + ".accept"));

            // 타이틀로만 취소가 "계속하기"다.
            KedUIUtil.SetText(View.Text(Refs.ConfirmCancelLabel),
                Text(_model.Question == Question.ReturnToTitle ? "confirm.title.cancel" : "common.cancel"));
        }

        private static string KeyOf(Question question) => question switch
        {
            Question.SkipEpisode => "confirm.skip",
            Question.ReturnToTitle => "confirm.title",
            Question.NewGame => "confirm.new",
            Question.Save => "confirm.save",
            Question.Overwrite => "confirm.overwrite",
            Question.Load => "confirm.load",
            _ => "confirm.fork",
        };

        private string Text(string key) => KedUIUtil.Text(_texts, key);
    }
}
