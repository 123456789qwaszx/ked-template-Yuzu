using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    /// <summary>
    /// 버튼의 상태 그림. 선택값은 SetSelectedLook으로, 키보드 위치는 focusRing으로 표시한다.
    /// 비활성 그림이 없는 기존 프리팹에는 이전 투명도 규칙을 적용한다.
    ///
    /// 입력(클릭)은 받지 않는다 — 화면이 Button.onClick에 묶는다. 이것은 보이는 모양만 맡는다.
    /// 누름 크기 연출은 UIPF의 ButtonFeedback/ButtonAnimation을 그대로 쓴다(빌더가 크기 값을 시안에 맞춰 둔다).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class KedButton : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private GameObject focusRing;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text label;
        [Tooltip("기본 색은 아이콘에서 가져온다. 선택·비활성 시 글자와 같은 색으로 표시한다.")]
        [SerializeField] private Image icon;
        [Tooltip("가리킨 동안만 작동하는 미리보기 버튼은 포커스와 호버에도 선택 모양을 사용한다.")]
        [SerializeField] private bool highlightOnFocus;

        [Header("Sprites (비우면 그림을 바꾸지 않는다)")]
        [SerializeField] private Sprite normalSprite;
        [SerializeField] private Sprite hoverSprite;
        [SerializeField] private Sprite selectedSprite;
        [SerializeField] private Sprite disabledSprite;
        [Tooltip("올림은 그림으로, 현재 포커스는 선택된 탭에도 테두리로 표시")]
        [SerializeField] private bool separateFocus;

        [Header("Colors")]
        [SerializeField] private Color backgroundNormal = Color.white;
        [SerializeField] private Color backgroundSelected = Color.white;
        [SerializeField] private Color labelNormal = new(0.161f, 0.278f, 0.424f, 1f);
        [SerializeField] private Color labelSelected = Color.white;
        [SerializeField] private Color labelDisabled = Color.gray;

        private ButtonInteraction _interaction;
        private Sprite _restSprite;
        private Color _restIcon;
        private bool _selectedLook;

        public Button Button => button;
        public TMP_Text Label => label;
        public bool IsSelectedLook => _interaction ? (_interaction.State & UIButtonState.Selected) != 0 : _selectedLook;

        private void Awake()
        {
            if (button == null) TryGetComponent(out button);
            if (!button) return;
            if (background) _restSprite = background.sprite;
            if (icon) _restIcon = icon.color;
            ButtonFeedback.Bind(button);
            _interaction = ButtonInteraction.Of(button);
            _interaction.SetSelected(_selectedLook);
        }

        private void OnEnable()
        {
            if (!_interaction) return;
            _interaction.Refresh();
            _interaction.Changed += Refresh;
            Refresh(_interaction.State);
        }

        private void OnDisable()
        {
            if (_interaction) _interaction.Changed -= Refresh;
            if (focusRing) focusRing.SetActive(false);
        }

        public void SetLabel(string text)
        {
            if (label != null)
                label.text = text ?? string.Empty;
        }

        public void SetInteractable(bool interactable)
        {
            if (_interaction) _interaction.SetInteractable(interactable);
            else if (button) button.interactable = interactable;
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
                gameObject.SetActive(visible);
        }

        /// <summary>선택됨 그림(탭 선택·고른 배속·켜진 자동 진행).</summary>
        public void SetSelectedLook(bool selected)
        {
            if (IsSelectedLook == selected)
                return;

            _selectedLook = selected;
            if (_interaction) _interaction.SetSelected(selected);
        }

        private void Refresh(UIButtonState state)
        {
            bool interactable = (state & (UIButtonState.Disabled | UIButtonState.Locked)) == 0;
            bool reachable = interactable && (state & UIButtonState.Blocked) == 0;
            bool focused = (state & UIButtonState.Focused) != 0;
            bool hovered = (state & UIButtonState.Hovered) != 0;
            _selectedLook = (state & UIButtonState.Selected) != 0;
            bool highlighted = _selectedLook || (highlightOnFocus && reachable && (hovered || focused));

            bool showDisabled = !interactable && disabledSprite != null;
            if (canvasGroup != null)
                canvasGroup.alpha = interactable || showDisabled ? 1f : KedColors.DisabledAlpha;

            if (focusRing != null)
                focusRing.SetActive(reachable && (separateFocus
                    ? focused
                    : (hovered || focused) && !_selectedLook));

            if (background != null)
            {
                Sprite sprite = normalSprite ? normalSprite : _restSprite;
                if (showDisabled) sprite = disabledSprite;
                else if (highlighted && selectedSprite != null) sprite = selectedSprite;
                else if (reachable && hovered && hoverSprite != null) sprite = hoverSprite;

                if (normalSprite || hoverSprite || selectedSprite || disabledSprite)
                    background.sprite = sprite;

                background.color = showDisabled ? Color.white : highlighted ? backgroundSelected : backgroundNormal;
            }

            Color ink = showDisabled ? labelDisabled : highlighted ? labelSelected : labelNormal;
            if (label) label.color = ink;
            if (icon) icon.color = showDisabled || highlighted ? ink : _restIcon;
        }
    }
}
