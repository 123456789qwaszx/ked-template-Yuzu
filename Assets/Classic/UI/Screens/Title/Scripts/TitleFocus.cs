using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    public sealed class TitleFocus : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        public RectTransform underline;

        public void OnPointerEnter(PointerEventData data)
        {
            var button = GetComponent<Button>();
            if (button.IsInteractable()) KedUIUtil.Focus(button);
        }

        public void OnSelect(BaseEventData data)
        {
            var caption = GetComponentInChildren<TMP_Text>();
            underline.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, caption.preferredWidth);
            underline.gameObject.SetActive(true);
        }

        public void OnDeselect(BaseEventData data) => underline.gameObject.SetActive(false);
        void OnDisable() { if (underline) underline.gameObject.SetActive(false); }
    }
}
