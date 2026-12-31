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
        private bool _selectedLook;

        public Button Button => button;
        public TMP_Text Label => label;
        public bool IsSelectedLook => _interaction ? (_interaction.State & UIButtonState.Selected) != 0 : _selectedLook;

        private void Awake()
        {
            if (button == null) TryGetComponent(out button);
            if (!button) return;
            ButtonFeedback.Bind(button);
            _interaction = ButtonInteraction.Of(button);
            _interaction.SetSelected(_selectedLook);
        }

        private void OnEnable()
        {
            if (!_interaction) return;
            _interaction.Changed += Refresh;
            _interaction.Refresh();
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

            bool showDisabled = !interactable && disabledSprite != null;
            if (canvasGroup != null)
                canvasGroup.alpha = interactable || showDisabled ? 1f : KedColors.DisabledAlpha;

            if (focusRing != null)
                focusRing.SetActive(reachable && (separateFocus
                    ? focused
                    : (hovered || focused) && !_selectedLook));

            if (background != null)
            {
                Sprite sprite = normalSprite;
                if (showDisabled) sprite = disabledSprite;
                else if (_selectedLook && selectedSprite != null) sprite = selectedSprite;
                else if (reachable && hovered && hoverSprite != null) sprite = hoverSprite;

                if (sprite != null)
                    background.sprite = sprite;

                background.color = showDisabled ? Color.white : _selectedLook ? backgroundSelected : backgroundNormal;
            }

            if (label != null)
                label.color = showDisabled ? labelDisabled : _selectedLook ? labelSelected : labelNormal;
        }
    }
}
