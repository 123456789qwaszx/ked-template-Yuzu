using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    [RequireComponent(typeof(Button))]
    public sealed class TitleFocus : MonoBehaviour, IPointerMoveHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private RectTransform underline;
        private Button _button;

        private void Awake() => _button = GetComponent<Button>();

        public void OnPointerMove(PointerEventData data)
        {
            if (data.delta != Vector2.zero && data.selectedObject != gameObject && _button.IsInteractable())
                data.selectedObject = gameObject;
        }

        public void OnSelect(BaseEventData data) => KedUIUtil.SetActive(underline, true);
        public void OnDeselect(BaseEventData data) => KedUIUtil.SetActive(underline, false);
        private void OnDisable() => KedUIUtil.SetActive(underline, false);
    }
}
