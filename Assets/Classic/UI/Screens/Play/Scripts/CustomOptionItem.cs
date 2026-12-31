using System;
using Ked.Samples.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 선택지의 문구와 표시 상태를 맡는다. 클릭·키보드·재지정 단축키는 모두 Button.onClick으로 확정한다.
public sealed class CustomOptionItem : Button
{
    [Header("Text")]
    [SerializeField] private TextMeshProUGUI _label;
    [SerializeField] private TextMeshProUGUI _effectText;
    [SerializeField] private TextMeshProUGUI _number;

    [Header("Visual State")]
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private GameObject _selectionIndicator;
    [SerializeField] private Image _accent;
    [SerializeField] private Image _divider;
    [SerializeField] private Image _arrow;
    [SerializeField] private Sprite _lockedIcon;
    [SerializeField] private Color _selectedText = Color.white;
    [SerializeField] private Color _selectedNumber = Color.cyan;
    [SerializeField] private Color _selectedAccent = Color.cyan;
    [SerializeField] private Color _selectedDivider = Color.cyan;
    [SerializeField] private Color _disabledInk = Color.gray;

    private Color _textColor, _effectColor, _numberColor, _accentColor, _dividerColor;
    private Sprite _arrowIcon;
    private Color _arrowColor;
    private bool _showArrow;

    [Header("Appearance")]
    [SerializeField] private float _disabledAlpha = 0.35f;
    [SerializeField] private float _normalAlpha = 0.75f;
    [SerializeField] private float _hoveredAlpha = 1.0f;

    // 진행 층의 에피소드 선택지(ChapterOptionsView)가 묶는 값 — 문구와 고를 수 있는지.
    private bool _hasSubmitted;
    public bool IsBound { get; private set; }
    public event Action<CustomOptionItem> Submitted;

    protected override void Awake()
    {
        base.Awake();
        if (_label != null) _textColor = _label.color;
        if (_effectText != null) _effectColor = _effectText.color;
        if (_number != null) _numberColor = _number.color;
        if (_accent != null) _accentColor = _accent.color;
        if (_divider != null) _dividerColor = _divider.color;
        if (_arrow != null)
        {
            _arrowIcon = _arrow.sprite;
            _arrowColor = _arrow.color;
            _showArrow = _arrow.enabled;
        }

        if (Application.isPlaying)
            ButtonFeedback.Bind(this, animate: TryGetComponent<ButtonAnimation>(out _));
        onClick.AddListener(Submit);
    }

    // 진행 층의 에피소드 선택지(ChapterOptionsView)가 묶는다.
    public void Bind(string label, bool isAvailable, string effectText = null, int number = 1)
    {
        IsBound = true;
        _hasSubmitted = false;

        KedUIUtil.SetText(_number, KedUIUtil.TwoDigits(number));
        KedUIUtil.SetText(_label, label);
        KedUIUtil.SetText(_effectText, effectText);
        KedUIUtil.SetActive(_effectText, !string.IsNullOrEmpty(effectText));
        interactable = isAvailable;
        SetHighlighted(false);
    }

    public override void OnSelect(BaseEventData eventData)
    {
        base.OnSelect(eventData);

        if (!CanInteract())
            return;

        GetComponentInParent<PlayOptionsView>()?.Remember(this);
        SetHighlighted(true);
        if (eventData is not PointerEventData)
            ScrollIntoView();
    }

    public override void OnDeselect(BaseEventData eventData)
    {
        base.OnDeselect(eventData);
        SetHighlighted(false);
    }

    public override void OnPointerEnter(PointerEventData eventData)
    {
        base.OnPointerEnter(eventData);

        if (CanInteract() && !eventData.dragging && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(gameObject, eventData);
    }

    public override void OnSubmit(BaseEventData eventData)
    {
        // 키 재지정이 켜져 있으면 게임 단축키와 EventSystem의 이중 확정을 막는다.
        if (GetComponentInParent<PlayOptionsView>()?.RoutesSubmit != true)
            TrySubmit();
    }

    public override void OnPointerClick(PointerEventData eventData)
    {
        if (!eventData.dragging && CanInteract())
            base.OnPointerClick(eventData);
    }

    internal void TrySubmit()
    {
        if (CanInteract()) onClick.Invoke();
    }

    private void Submit()
    {
        if (!CanInteract()) return;
        _hasSubmitted = true;
        Submitted?.Invoke(this);
    }

    private bool CanInteract() => IsBound && !_hasSubmitted && isActiveAndEnabled && IsInteractable();

    public void RefreshStyle()
    {
        bool focused = KedUIUtil.CurrentFocus() == gameObject;
        SetHighlighted(focused);
        if (focused) ScrollIntoView();
    }

    // 마우스가 목록을 지날 때에는 움직이지 않는다. 키보드로 옮긴 항목은 테두리까지 보인다.
    private void ScrollIntoView()
    {
        var scroll = GetComponentInParent<ScrollRect>();
        if (scroll == null || scroll.viewport == null || scroll.content == null) return;
        Rect view = scroll.viewport.rect;
        if (scroll.content.rect.height <= view.height) return;

        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, transform);
        float top = view.yMax - bounds.max.y;
        float bottom = view.yMin - bounds.min.y;
        float move = top < 0 || bounds.size.y > view.height ? top : Mathf.Max(0, bottom);
        scroll.StopMovement();
        scroll.content.anchoredPosition += Vector2.up * move;
    }

    private void SetHighlighted(bool highlighted)
    {
        bool selected = highlighted && IsBound && interactable;
        KedUIUtil.SetActive(_selectionIndicator, selected);
        if (image != null)
            image.overrideSprite = !interactable ? spriteState.disabledSprite : selected ? spriteState.selectedSprite : null;

        Color Ink(Color normal, Color focus) => !interactable ? _disabledInk : selected ? focus : normal;
        if (_label != null) _label.color = Ink(_textColor, _selectedText);
        if (_effectText != null) _effectText.color = Ink(_effectColor, _selectedText);
        if (_number != null) _number.color = Ink(_numberColor, _selectedNumber);
        if (_accent != null) _accent.color = Ink(_accentColor, _selectedAccent);
        if (_divider != null) _divider.color = Ink(_dividerColor, _selectedDivider);
        if (_arrow != null)
        {
            _arrow.enabled = _showArrow && (!selected || !_selectionIndicator);
            _arrow.sprite = interactable ? _arrowIcon : _lockedIcon;
            _arrow.color = Ink(_arrowColor, _selectedAccent);
        }

        if (_canvasGroup != null)
            _canvasGroup.alpha = !interactable ? _disabledAlpha : selected ? _hoveredAlpha : _normalAlpha;
    }
}
