using System;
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

        public Body load, sound, settings;
        public TMP_Text heading;
        public YuzuButton[] slots;
        public YuzuButton skip;
        public RangeRow[] volume;
        public RangeRow speed, delay, opacity;
        readonly YuzuControlBindings bindings = new();

        public RectTransform Show(YuzuCommand command, Action close)
        {
            bindings.Release();
            var body = command switch
            {
                YuzuCommand.QuickLoad => load,
                YuzuCommand.Volume => sound,
                YuzuCommand.Settings => settings,
                _ => throw new ArgumentOutOfRangeException(nameof(command))
            };
            load.frame.gameObject.SetActive(body == load);
            sound.frame.gameObject.SetActive(body == sound);
            settings.frame.gameObject.SetActive(body == settings);
            bindings.Click(body.close, () => close());
            gameObject.SetActive(true);
            return body.frame;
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
