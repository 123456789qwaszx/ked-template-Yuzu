using System;
using System.Collections;
using TMPro;
using UnityEngine;
using static Ked.Samples.UI.YuzuUI;

namespace Ked.Samples.UI
{
    public sealed class YuzuQuickPopupView : MonoBehaviour
    {
        [Serializable]
        public sealed class Body
        {
            public RectTransform frame;
            public YuzuButton close;
        }

        public Body load, sound, settings, secondary;
        public RectTransform pointer;
        [SerializeField, Min(0)] float gap = 12f;
        public CanvasGroup group;
        public TMP_Text heading;
        public YuzuButton[] slots;
        public YuzuButton skip, all, alternate;
        public RangeRow[] volume;
        public RangeRow speed, delay, opacity;
        readonly YuzuControlBindings bindings = new();
        readonly PopupPlacement placement = new();
        RectTransform activeFrame, anchorButton;
        Quaternion pointerRotation;
        bool above = true;

        public RectTransform Show(YuzuCommand command, Action close, YuzuButton trigger)
        {
            bindings.Release();
            var body = command switch
            {
                YuzuCommand.QuickLoad => load,
                YuzuCommand.Volume => sound,
                YuzuCommand.Save or YuzuCommand.FavoriteVoice => secondary,
                YuzuCommand.Settings => settings,
                _ => throw new ArgumentOutOfRangeException(nameof(command))
            };
            load.frame.gameObject.SetActive(body == load);
            sound.frame.gameObject.SetActive(body == sound);
            settings.frame.gameObject.SetActive(body == settings);
            secondary.frame.gameObject.SetActive(body == secondary);
            ButtonInteraction.Of(body.close).ConfirmSound = UISound.Cancel;
            bindings.Click(body.close, () => close());
            activeFrame = body.frame;
            anchorButton = (RectTransform)trigger.transform;
            gameObject.SetActive(true);
            PlacePopup();
            StopAllCoroutines();
            if (YuzuButton.MotionEnabled) StartCoroutine(Reveal());
            else group.alpha=1;
            return body.frame;
        }

        void LateUpdate()
        {
            if (activeFrame && anchorButton) PlacePopup();
        }

        void PlacePopup()
        {
            bool placeAbove = placement.Place(activeFrame, anchorButton, gap, margin: 12,
                pointer: pointer, pointerOffset: 6);
            if (!pointer || above == placeAbove) return;
            if (above) pointerRotation = pointer.localRotation;
            above = placeAbove;
            pointer.localRotation = above ? pointerRotation : pointerRotation * Quaternion.Euler(0, 0, 180);
        }

        IEnumerator Reveal()
        {
            for(float t=0; YuzuButton.MotionEnabled && t<1; t+=Time.unscaledDeltaTime/.09f)
            {
                group.alpha=UIMotion.EaseOut(t);
                yield return null;
            }
            group.alpha=1;
        }

        public void Hide()
        {
            bindings.Release();
            activeFrame = anchorButton = null;
            gameObject.SetActive(false);
        }

        public void ActionButton(YuzuButton button, Action action)
        {
            button.interactable = action != null;
            if (action != null) bindings.Click(button, () => action());
        }

        public void Range(RangeRow row, string title, float level, Action<float> change, string format = "P0")
        {
            row.title.text = title;
            row.Present(level, format);
            bindings.Change(row, value =>
            {
                row.output.text = value.ToString(format);
                change(value);
            });
        }
    }
}
