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

        internal void Style(TMP_Text label, string face, Color text, bool selected)
        {
            caption = label;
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
            star = indicator;
            Paint(currentSelectionState);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state,instant);
            if (normal != null && image) Paint(state);
        }

        void Paint(SelectionState state)
        {
            bool disabled = state == SelectionState.Disabled;
            bool hot = !disabled && state != SelectionState.Normal;
            bool pressed = state == SelectionState.Pressed;
            bool title = star;
            string face = disabled ? "disabled" : pressed ? "navy" :
                hot && !latched ? (title || dock ? "coral" : "focus") : normal;
            if (dock && !hot)
            {
                image.sprite = null;
                image.color = Color.clear;
            }
            else
            {
                image.sprite = YuzuUI.Asset(face);
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            var text = disabled ? YuzuUI.Muted : pressed || (hot && title) ? Color.white :
                hot && !latched && !dock ? YuzuUI.Ink : ink;
            if (caption) caption.color = text;
            if (glyph) glyph.color = disabled ? YuzuUI.Muted : (dock || hot) ? Color.white : YuzuUI.Blue;
            if (star) star.SetActive(hot);
        }
    }
}
