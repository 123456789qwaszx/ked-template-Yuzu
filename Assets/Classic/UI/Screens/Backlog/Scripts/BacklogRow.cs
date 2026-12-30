using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Ked.Samples.UI
{
    internal sealed class FeatherPreview : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler
    {
        internal Action<bool> Changed;
        public void OnPointerEnter(PointerEventData e) => Changed?.Invoke(true);
        public void OnPointerExit(PointerEventData e) => Changed?.Invoke(false);
        public void OnSelect(BaseEventData e) => Changed?.Invoke(true);
        public void OnDeselect(BaseEventData e) => Changed?.Invoke(false);
        void OnDisable() => Changed?.Invoke(false);
    }

    /// <summary>
    /// 백로그 한 줄(시안 08). BacklogPanel이 숨겨 둔 견본(LogRowTemplate)을 복제해 쓴다. UIPF 위젯 — 등록하지 않는다.
    /// 이동 버튼은 그 줄로 실제로 갈 수 있을 때만 보인다(현재 장면 되감기 또는 과거 장면 갈라지기).
    /// 보이스 버튼은 보이스가 있는 줄에만 보인다. 재생 중에는 산호색이고, 다시 누르면 멈춘다.
    /// </summary>
    [UIViewKey("Ked.BacklogRow")]
    public sealed class BacklogRow : UIBase<BacklogRow.Refs>
    {
        public enum Refs
        {
            RowHighlight,
            RowSpeaker,
            RowText,
            RowDivider,
            RowJump,
            RowJumpBase,
            RowJumpIcon,
            RowJumpLabel,
            RowCurrentLabel,
            RowVoice,
            RowVoiceBase,
            RowVoiceIcon,
            RowVoiceSlot,
        }

        public sealed class Model
        {
            public string Speaker;
            public string Text;
            public bool CanJump;
            public bool HasVoice;
            public bool HasScene;
            public bool VoicePlaying;
            public bool IsCurrent;
            public bool ShowDivider;
        }

        public event Action<BacklogRow> JumpClicked;
        public event Action<BacklogRow> VoiceClicked;
        public event Action<int,bool> PreviewChanged;
        private Button _feather;
        private Image _glyph;
        private bool _preview;

        public int Index { get; set; }

        private KedButton _voiceLook;
        private string _speaker;
        private string _narration;

        protected override void OnInitialize()
        {
            KedUIUtil.OnClick(View.Button(Refs.RowJump), () => JumpClicked?.Invoke(this));
            KedUIUtil.OnClick(View.Button(Refs.RowVoice), () => VoiceClicked?.Invoke(this));

            UnityEngine.UI.Button voice = View.Button(Refs.RowVoice);
            if (voice != null)
                voice.TryGetComponent(out _voiceLook);

            YuzuSkin.Paint(View.Image(Refs.RowVoiceBase),"pearl");
            var voiceIcon=View.Image(Refs.RowVoiceIcon);
            YuzuSkin.Paint(voiceIcon,"icon-voice");
            voiceIcon.color=YuzuSkin.Ink;
            var cell=new GameObject("Feather",typeof(RectTransform),typeof(Image),typeof(Button),typeof(LayoutElement));
            cell.transform.SetParent(transform,false);
            cell.transform.SetSiblingIndex(SpeakerText.transform.GetSiblingIndex());
            View.Rect(Refs.RowVoiceSlot).SetSiblingIndex(cell.transform.GetSiblingIndex()+1);
            var layout=cell.GetComponent<LayoutElement>();
            layout.minWidth=layout.preferredWidth=layout.preferredHeight=57;
            var body=BodyText.GetComponent<LayoutElement>();
            body.minWidth=body.preferredWidth=751;
            _feather=cell.GetComponent<Button>();
            _feather.targetGraphic=cell.GetComponent<Image>();
            _feather.transition=Selectable.Transition.None;
            var art=new GameObject("Feather glyph",typeof(RectTransform),typeof(Image));
            art.transform.SetParent(cell.transform,false);
            _glyph=art.GetComponent<Image>();
            _glyph.rectTransform.sizeDelta=new Vector2(34,34);
            _glyph.raycastTarget=false;
            YuzuSkin.Paint(_glyph,"icon-feather");
            cell.AddComponent<FeatherPreview>().Changed=Preview;
        }

        void Preview(bool over)
        {
            if (!_feather || !_feather.interactable || over==_preview) return;
            _preview=over;
            YuzuSkin.Paint(_feather.image,over?"coral":"pearl");
            _glyph.color=over?Color.white:YuzuSkin.Ink;
            PreviewChanged?.Invoke(Index,over);
        }

        public void SetVoicePlaying(bool playing)
        {
            _voiceLook?.SetSelectedLook(playing);
            YuzuSkin.Paint(View.Image(Refs.RowVoiceBase),playing?"coral":"pearl");
            View.Image(Refs.RowVoiceIcon).color=playing?Color.white:YuzuSkin.Ink;
        }

        public void Relocalize(Localizer texts)
        {
            _narration = KedUIUtil.Text(texts, "backlog.narrator");
            KedUIUtil.SetText(View.Text(Refs.RowJumpLabel), KedUIUtil.Text(texts, "backlog.rewind"));
            KedUIUtil.SetText(View.Text(Refs.RowCurrentLabel), KedUIUtil.Text(texts, "backlog.current"));
            if (string.IsNullOrWhiteSpace(_speaker)) KedUIUtil.SetText(SpeakerText, _narration);
        }

        public void Present(Model model)
        {
            _speaker = model.Speaker;
            var speaker = SpeakerText;
            _preview=false;
            _feather.interactable=model.HasScene;
            YuzuSkin.Paint(_feather.image,model.HasScene?"pearl":"disabled");
            _glyph.color=model.HasScene?YuzuSkin.Ink:new Color32(118,147,160,160);
            speaker.color=new Color32(255,180,187,255);
            BodyText.color=Color.white;
            View.Text(Refs.RowCurrentLabel).color=new Color32(139,241,255,255);
            View.Image(Refs.RowDivider).color=new Color32(197,230,250,76);
            var box = View.Rect(Refs.RowHighlight).GetComponent<UnityEngine.UI.Image>();
            YuzuSkin.Paint(box, "inset");
            box.color=new Color32(36,151,202,94);
            KedUIUtil.SetText(SpeakerText, string.IsNullOrWhiteSpace(_speaker) ? _narration : _speaker);
            KedUIUtil.SetText(View.Text(Refs.RowText), model.Text);

            KedUIUtil.SetActive(View.Rect(Refs.RowHighlight), model.IsCurrent);
            KedUIUtil.SetActive(View.Rect(Refs.RowDivider), model.ShowDivider && !model.IsCurrent);

            // 갈 수 없는 줄은 버튼을 숨긴다. 글자 칸은 폭이 정해져 있어 버튼이 빠져도 줄이 흔들리지 않는다.
            bool canJump = model.CanJump && !model.IsCurrent;
            KedUIUtil.SetButton(View.Button(Refs.RowJump), canJump, canJump);

            // 보이스 버튼은 자리를 지킨 채 감춘다 — 꺼 버리면 레이아웃이 이동 버튼을 당겨 줄마다 위치가 달라진다.
            // 버튼 자신의 CanvasGroup은 KedButton이 막힘 모양으로 덮어쓰므로, 바깥 자리의 것을 쓴다.
            KedUIUtil.SetCanvasGroup(View.Component<UnityEngine.CanvasGroup>(Refs.RowVoiceSlot), model.HasVoice, model.HasVoice);
            SetVoicePlaying(model.HasVoice && model.VoicePlaying);
        }

        public TMPro.TMP_Text SpeakerText => View.Text(Refs.RowSpeaker);
        public TMPro.TMP_Text BodyText => View.Text(Refs.RowText);
    }
}
