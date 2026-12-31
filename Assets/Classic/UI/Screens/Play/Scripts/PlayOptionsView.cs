using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PlayOptionsView : MonoBehaviour
    {
        [SerializeField] private RectTransform optionsContainer;

        internal PlayOptionsBox Create() =>
            new PlayOptionsBox((RectTransform)transform, GetComponent<CanvasGroup>(), optionsContainer);

        internal bool RoutesSubmit { get; set; }
        private GameObject lastOption;

        internal void Remember(CustomOptionItem item) => lastOption = item.gameObject;
        internal void ClearFocus() => lastOption = null;

        internal void Confirm()
        {
            // 미리보기와 등장 중에는 단축키로도 포커스를 옮기거나 선택할 수 없다.
            if (!GetComponent<CanvasGroup>().interactable) return;
            var current = KedUIUtil.CurrentFocus();
            if (current && current.transform.IsChildOf(optionsContainer) &&
                current.TryGetComponent<CustomOptionItem>(out var option))
                option.TrySubmit();
            else RestoreFocus();
        }

        internal void RestoreFocus()
        {
            var group = GetComponent<CanvasGroup>();
            if (group.alpha > 0 && group.interactable)
            {
                if (lastOption && lastOption.transform.IsChildOf(optionsContainer) && KedUIUtil.TryFocus(lastOption))
                    return;
                foreach (var item in optionsContainer.GetComponentsInChildren<Selectable>())
                    if (KedUIUtil.TryFocus(item.gameObject)) return;
            }
            KedUIUtil.ClearFocus();
        }
    }
}
