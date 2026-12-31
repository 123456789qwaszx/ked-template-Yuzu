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
        public CanvasGroup group;
        public TMP_Text heading;
        public YuzuButton[] slots;
        public YuzuButton skip, all, alternate;
        public RangeRow[] volume;
        public RangeRow speed, delay, opacity;
        readonly YuzuControlBindings bindings = new();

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
            bindings.Click(body.close, () => close());
            var button=(RectTransform)trigger.transform;
            float center=button.anchoredPosition.x+button.sizeDelta.x*button.localScale.x*.5f;
            float width=body.frame.sizeDelta.x;
            float left=Mathf.Clamp(center-width*.5f,12,1920-width-12);
            body.frame.anchoredPosition=new Vector2(left,body.frame.sizeDelta.y+button.anchoredPosition.y+35);
            pointer.anchoredPosition=new Vector2(center,button.anchoredPosition.y+29);
            gameObject.SetActive(true);
            StopAllCoroutines();
            if (YuzuButton.MotionEnabled) StartCoroutine(Reveal());
            else group.alpha=1;
            return body.frame;
        }

        IEnumerator Reveal()
        {
            for(float t=0;t<1;t+=Time.unscaledDeltaTime/.09f)
            {
                group.alpha=1-(1-t)*(1-t);
                yield return null;
            }
            group.alpha=1;
        }

        public void Hide()
        {
            bindings.Release();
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
