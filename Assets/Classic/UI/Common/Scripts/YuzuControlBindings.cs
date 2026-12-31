using System;
using System.Collections.Generic;
using UnityEngine.Events;

namespace Ked.Samples.UI
{
    // Keep listeners installed by the prefab or by other components intact.
    public sealed class YuzuControlBindings
    {
        readonly List<Action> listeners = new();

        public void Click(YuzuButton button, UnityAction handler)
        {
            ButtonInteraction.Of(button);
            var signal = button.onClick;
            signal.AddListener(handler);
            listeners.Add(() => signal.RemoveListener(handler));
        }

        public void Change(YuzuUI.RangeRow row, UnityAction<float> handler)
        {
            var signal = row.slider.onValueChanged;
            void Changed(float value)
            {
                UIAudio.Play(UISound.ValueChanged);
                handler(value);
            }
            signal.AddListener(Changed);
            listeners.Add(() => signal.RemoveListener(Changed));
        }

        public void Release()
        {
            foreach (var remove in listeners) remove();
            listeners.Clear();
        }
    }
}
