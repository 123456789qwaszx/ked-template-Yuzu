using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    // Pointer and keyboard selection share focus visuals. The active tab keeps its own fill.
    public sealed class YuzuButton : Button
    {
        [SerializeField] TMP_Text caption;
        [SerializeField] Image glyph;
        [SerializeField] GameObject star;
        [SerializeField] string normal;
        [SerializeField] Color ink;
        [SerializeField] bool latched, dock;
        Coroutine motion, pulse;
        [SerializeField] Vector2 captionRest, glyphRest;
        float lift;
        bool flashing, unavailable;
        Image[] dockGlyphs;
        public static bool MotionEnabled
        {
            get => ButtonAnimation.MotionEnabled;
            set => ButtonAnimation.MotionEnabled = value;
        }

        private ButtonInteraction _interaction;

        protected override void Awake()
        {
            base.Awake();
            if (!Application.isPlaying) return;
            if (dock)
            {
                if (caption) captionRest = caption.rectTransform.anchoredPosition;
                if (glyph)
                {
                    glyphRest = glyph.rectTransform.anchoredPosition;
                    dockGlyphs = glyph.GetComponentsInChildren<Image>(true);
                }
            }
            ButtonFeedback.Bind(this, animate: false);
            _interaction = ButtonInteraction.Of(this);
            _interaction.Denied = unavailable;
            _interaction.SetSelected(latched);
        }

        public void SetAvailable(bool value)
        {
            if (unavailable==!value) return;
            unavailable=!value;
            if (_interaction) _interaction.Denied = unavailable;
            Paint(currentSelectionState);
        }

        public void Style(TMP_Text label, string face, Color text, bool selected)
        {
            caption = label;
            captionRest = caption.rectTransform.anchoredPosition;
            transition = Transition.None;
            SetAppearance(face, text, selected);
        }

        public Image Icon => glyph;
        public void SetLabel(string text) => caption.text = text;

        public void Decorate(Image icon,GameObject indicator=null)
        {
            glyph = icon;
            glyphRest = glyph.rectTransform.anchoredPosition;
            star = indicator;
            Paint(currentSelectionState);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state,instant);
            if (!string.IsNullOrEmpty(normal) && image) Paint(state,instant);
        }

        public void SetAppearance(string text, string face, Color color, bool selected)
        {
            if (caption.text != text) caption.text = text;
            SetAppearance(face, color, selected);
        }

        // 탭의 프리팹 문구와 번역은 그대로 두고 선택 상태만 반영할 때도 같은 경로를 사용한다.
        public void SetAppearance(string face, Color color, bool selected)
        {
            normal = face;
            dock = face == "dock";
            ink = color;
            latched = selected;
            if (_interaction) _interaction.SetSelected(latched);
            Paint(currentSelectionState);
        }

        public void SetLatched(bool value)
        {
            if (latched==value) return;
            latched=value;
            if (_interaction) _interaction.SetSelected(latched);
            Paint(currentSelectionState,false);
        }

        public void Pulse()
        {
            if (!isActiveAndEnabled || !IsInteractable() || !MotionEnabled) return;
            if (pulse!=null) StopCoroutine(pulse);
            pulse=StartCoroutine(Flash());
        }

        IEnumerator Flash()
        {
            flashing=true;
            Paint(currentSelectionState,false);
            yield return new WaitForSecondsRealtime(.105f);
            flashing=false;
            Paint(currentSelectionState,false);
            pulse=null;
        }

        protected override void OnDisable()
        {
            if (motion!=null) StopCoroutine(motion);
            if (pulse!=null) StopCoroutine(pulse);
            motion=pulse=null;
            flashing=false;
            if (lift!=0) Lift(0);
            base.OnDisable();
        }

        // Move only the artwork. The raycast area stays still at the pointer's edge.
        void Lift(float y)
        {
            lift=y;
            if (caption) caption.rectTransform.anchoredPosition=captionRest+Vector2.up*y;
            if (glyph) glyph.rectTransform.anchoredPosition=glyphRest+Vector2.up*y;
        }

        IEnumerator Ease(float target,float seconds)
        {
            float start=lift;
            for(float t=0; MotionEnabled && t<1; t+=Time.unscaledDeltaTime/seconds)
            {
                Lift(Mathf.Lerp(start,target,UIMotion.EaseOut(t)));
                yield return null;
            }
            Lift(target);
            motion=null;
        }

        void Paint(SelectionState state,bool instant=true)
        {
            bool disabled = state == SelectionState.Disabled || unavailable;
            bool pressed = !disabled && (flashing || state == SelectionState.Pressed);
            bool hot = !disabled && (pressed || state != SelectionState.Normal);
            bool title = star;
            if (dock || normal=="tile" || (glyph && !title))
            {
                if (dock && !Application.isPlaying) return;
                float y=pressed?-2:hot?2:0;
                bool animate=MotionEnabled && !instant && isActiveAndEnabled && Application.isPlaying;
                if (motion!=null) StopCoroutine(motion);
                motion=null;
                if (animate && y!=lift) motion=StartCoroutine(Ease(y,pressed ? .045f : .105f));
                else Lift(y);
                if (dock)
                {
                    // 가리킬 때는 글자만, 켜진 기능과 누르는 동안에는 바탕까지 강조한다.
                    var palette = colors;
                    bool filled = !disabled && (latched || pressed);
                    if (filled) image.color = pressed ? palette.pressedColor : palette.selectedColor;
                    image.CrossFadeAlpha(filled ? 1 : 0, animate && !pressed ? palette.fadeDuration : 0, true);
                    var tint = disabled ? palette.disabledColor : filled ? ink :
                        hot ? palette.highlightedColor : palette.normalColor;
                    if (caption) caption.color = tint;
                    if (dockGlyphs != null)
                        foreach (var part in dockGlyphs) part.color = tint;
                    else if (glyph) glyph.color = tint;
                    return;
                }
            }
            string face = disabled ? "disabled" : pressed ? "navy" :
                hot && !latched ? (title ? "coral" : "focus") : normal;
            image.sprite = YuzuUI.Asset(face);
            image.type = Image.Type.Sliced;
            var text = disabled ? YuzuUI.Muted : pressed || (hot && title) ? Color.white :
                hot && !latched ? YuzuUI.Ink : ink;
            if (caption) caption.color = text;
            if (glyph) glyph.color = disabled ? YuzuUI.Muted :
                (pressed || latched || (hot && title)) ? Color.white : YuzuUI.Blue;
            if (star) star.SetActive(hot);
        }
    }
}
