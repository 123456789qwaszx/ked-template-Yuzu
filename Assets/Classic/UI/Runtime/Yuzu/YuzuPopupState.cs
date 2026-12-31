using System;
using UnityEngine;

namespace Ked.Samples.UI
{
    // Hover and explicit popups share one owner. The hit region includes the
    // trigger and the gap while crossing, but doesn't block unrelated hotkeys.
    internal sealed class YuzuPopupState
    {
        public YuzuCommand? Current { get; private set; }
        public YuzuCommand? Pending { get; private set; }
        public bool Hovering { get; private set; }
        float openAt, closeAt;
        RectTransform panel, trigger;
        YuzuQuickPopupView popup;
        IDisposable capture;
        UIManager ui;
        bool dragging;

        public void Hover(YuzuCommand id, bool over, bool allowed)
        {
            if (id is not (YuzuCommand.QuickLoad or YuzuCommand.Settings or YuzuCommand.Volume or YuzuCommand.Save or YuzuCommand.FavoriteVoice)) return;
            if (over && allowed)
            {
                Pending=id;
                openAt=Time.unscaledTime+(id==YuzuCommand.QuickLoad ? .65f : .48f);
            }
            else if (Pending==id) Pending=null;
        }

        public void Open(UIManager manager, PlayScreen screen, YuzuHudView view,
            YuzuCommand id, RectTransform body, bool hover)
        {
            ui=manager;
            capture ??= ui.CaptureInput(screen, Hide);
            popup=view.popup;
            panel=body;
            trigger=(RectTransform)view.ButtonFor(id).transform;
            Current=id;
            Pending=null;
            Hovering=hover;
            closeAt=Time.unscaledTime+.14f;
        }

        public bool Dragging => dragging;

        public void Hide()
        {
            capture?.Dispose();
            capture=null;
            Current=Pending=null;
            Hovering=dragging=false;
            if (!popup) return;
            var selected=KedUIUtil.CurrentFocus();
            bool restore=selected && selected.transform.IsChildOf(popup.transform) && !ui.HasPanel;
            popup.Hide();
            popup=null;
            if (restore && trigger) KedUIUtil.TryFocus(trigger.gameObject);
        }

        public YuzuCommand? Tick()
        {
            float now=Time.unscaledTime;
            if (Pending.HasValue && now>=openAt && (!Current.HasValue || Hovering) && !dragging)
            {
                var target=Pending;
                Pending=null;
                if (target!=Current) return target;
            }
            if (!Current.HasValue) return null;
            var position=Input.mousePosition;
            bool inside=RectTransformUtility.RectangleContainsScreenPoint(panel,position);
            if (inside && Input.GetMouseButtonDown(0)) dragging=true;
            if (dragging)
            {
                ui.ConsumeInput();
                if (!Input.GetMouseButton(0)) dragging=false;
            }
            if (!Hovering) return null;
            if (dragging || inside || RectTransformUtility.RectangleContainsScreenPoint(trigger,position))
                closeAt=now+.14f;
            else if (now>=closeAt && !Pending.HasValue) Hide();
            return null;
        }
    }
}
