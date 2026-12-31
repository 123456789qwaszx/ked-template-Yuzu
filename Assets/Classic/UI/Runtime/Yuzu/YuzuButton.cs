using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    // Pointer and keyboard selection share focus visuals. The active tab keeps its own fill.
    public sealed class YuzuButton : Button
    {
        TMP_Text caption;
        Image glyph;
        GameObject star;
        string normal;
        Color ink;
        bool latched, dock;
        Coroutine motion, pulse;
        Vector2 captionRest, glyphRest;
        float lift;
        bool flashing;

        internal void Style(TMP_Text label, string face, Color text, bool selected)
        {
            caption = label;
            captionRest = caption.rectTransform.anchoredPosition;
            normal = face;
            dock = normal == "dock";
            ink = text;
            latched = selected;
            transition = Transition.None;
            Paint(currentSelectionState);
        }

        internal void Decorate(Image icon,GameObject indicator=null)
        {
            glyph = icon;
            glyphRest = glyph.rectTransform.anchoredPosition;
            star = indicator;
            Paint(currentSelectionState);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state,instant);
            if (normal != null && image) Paint(state,instant);
        }

        internal void SetLatched(bool value)
        {
            if (latched==value) return;
            latched=value;
            Paint(currentSelectionState,false);
        }

        internal void Pulse()
        {
            if (!isActiveAndEnabled || !IsInteractable()) return;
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
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/seconds)
            {
                Lift(Mathf.Lerp(start,target,1-(1-t)*(1-t)));
                yield return null;
            }
            Lift(target);
            motion=null;
        }

        void Paint(SelectionState state,bool instant=true)
        {
            bool disabled = state == SelectionState.Disabled;
            bool pressed = !disabled && (flashing || state == SelectionState.Pressed);
            bool hot = !disabled && (pressed || state != SelectionState.Normal);
            bool title = star;
            string face = disabled ? "disabled" : pressed ? "navy" :
                dock ? (latched && !hot ? "lagoon" : "coral") :
                hot && !latched ? (title ? "coral" : "focus") : normal;
            image.sprite = YuzuUI.Asset(face);
            image.type = Image.Type.Sliced;
            if (dock || normal=="tile" || (glyph && !title))
            {
                float y=pressed?-2:hot?2:0;
                bool animate=!instant && isActiveAndEnabled && Application.isPlaying;
                if (motion!=null) StopCoroutine(motion);
                motion=null;
                if (animate && y!=lift) motion=StartCoroutine(Ease(y,pressed ? .045f : .105f));
                else Lift(y);
                if (dock) image.CrossFadeAlpha(hot || latched ? 1 : 0,animate && !pressed ? .09f : 0,true);
            }
            var text = disabled ? YuzuUI.Muted : pressed || (hot && title) ? Color.white :
                hot && !latched && !dock ? YuzuUI.Ink : ink;
            if (caption) caption.color = text;
            if (glyph) glyph.color = disabled ? YuzuUI.Muted :
                (dock || pressed || latched || (hot && title)) ? Color.white : YuzuUI.Blue;
            if (star) star.SetActive(hot);
        }
    }
}
