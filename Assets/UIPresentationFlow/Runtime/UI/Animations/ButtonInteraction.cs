using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[Flags]
public enum UIButtonState
{
    Normal = 0,
    Hovered = 1,
    Focused = 2,
    Pressed = 4,
    Selected = 8,
    Disabled = 16,
    Locked = 32,
    Blocked = 64
}

// Button의 클릭 판정은 그대로 둔다. 포커스는 입력 위치, 선택은 탭·토글 등의 값이다.
[DisallowMultipleComponent, RequireComponent(typeof(Button))]
public sealed class ButtonInteraction : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler, IPointerClickHandler, ISubmitHandler
{
    [SerializeField] private UISound _confirmSound = UISound.Confirm;
    [SerializeField] private AudioClip _confirmOverride;
    [SerializeField] private AudioClip _hoverOverride;
    public UISound ConfirmSound { get => _confirmSound; set => _confirmSound = value; }
    // 클릭으로 사유를 안내하는 항목은 입력을 허용하고 거부음만 낸다.
    public bool Denied { get; set; }
    public event Action<bool> HoverChanged;
    private Button _button;
    private ButtonAnimation _animation;
    private bool _selected, _focused, _hovered, _pressed, _locked, _beforeLock;
    private double _submitUntil;
    private Action _click, _enter, _leave, _down, _up;

    public UIButtonState State { get; private set; }
    public event Action<UIButtonState> Changed;

    public static ButtonInteraction Of(Button button)
    {
        if (!button.TryGetComponent(out ButtonInteraction interaction))
            interaction = button.gameObject.AddComponent<ButtonInteraction>();

        interaction.Initialize();
        return interaction;
    }

    private void OnEnable() => Initialize(entering: true);

    private void Initialize(bool entering = false)
    {
        if (_button == null)
        {
            _button = GetComponent<Button>();
            _button.onClick.AddListener(Confirm);
            TryGetComponent(out _animation);
        }
        else if (!entering) return;

        // 비활성 프리팹에 먼저 연결해도, 다시 열 때도 현재 포즈를 한 번만 적용한다.
        var previous = State;
        Refresh();
        if (_animation && State == previous) _animation.ApplyState(State);
    }

    internal void Bind(ButtonAnimation animation, Action click, Action enter, Action leave, Action down, Action up)
    {
        if (_animation != animation)
        {
            if (_animation) _animation.ResetAll();
            _animation = animation;
            if (_animation) _animation.ApplyState(State);
        }
        Subscribe(ref _click, click);
        Subscribe(ref _enter, enter);
        Subscribe(ref _leave, leave);
        Subscribe(ref _down, down);
        Subscribe(ref _up, up);
    }

    private static void Subscribe(ref Action callbacks, Action callback)
    {
        if (callback == null) return;
        callbacks -= callback;
        callbacks += callback;
    }

    private void OnDestroy()
    {
        if (_button != null)
        {
            _button.onClick.RemoveListener(Confirm);
            if (_locked) _button.interactable = _beforeLock;
        }
    }

    private void OnDisable()
    {
        bool leave = _hovered;
        _focused = _hovered = _pressed = false;
        _submitUntil = 0;
        Refresh();
        if (leave)
        {
            _leave?.Invoke();
            HoverChanged?.Invoke(false);
        }
    }

    public void SetSelected(bool selected)
    {
        _selected = selected;
        Refresh();
    }

    public void SetInteractable(bool enabled)
    {
        Initialize();
        if (_locked) _beforeLock = enabled;
        else _button.interactable = enabled;
        Refresh();
    }

    // 잠긴 동안에는 Unity의 마우스 클릭과 Submit을 모두 막는다.
    public void SetLocked(bool locked)
    {
        Initialize();
        if (_locked == locked) return;
        if (locked) _beforeLock = _button.interactable;
        _locked = locked;
        _button.interactable = !locked && _beforeLock;
        Refresh();
    }

    // Selectable에는 interactable 변경 이벤트가 없다. 부모 CanvasGroup의 차단도 감지한다.
    private void LateUpdate()
    {
        Refresh();
        if (_animation) _animation.SyncMotion();
    }

    private bool Reachable => isActiveAndEnabled && _button != null && _button.isActiveAndEnabled &&
        !_locked && _button.IsInteractable();

    public void Refresh()
    {
        if (_button == null) return;
        UIButtonState next = _selected ? UIButtonState.Selected : UIButtonState.Normal;
        if (!Reachable)
        {
            _pressed = false;
            _submitUntil = 0;
            next |= _locked ? UIButtonState.Locked :
                !_button.interactable || !_button.enabled ? UIButtonState.Disabled : UIButtonState.Blocked;
        }
        else
        {
            if (_hovered) next |= UIButtonState.Hovered;
            if (_focused) next |= UIButtonState.Focused;
            if ((_pressed && _hovered) || (_submitUntil > 0 && Time.unscaledTimeAsDouble < _submitUntil))
                next |= UIButtonState.Pressed;
        }
        if (State == next) return;
        State = next;
        if (_animation && isActiveAndEnabled) _animation.ApplyState(next);
        Changed?.Invoke(next);
    }

    public void OnSelect(BaseEventData data)
    {
        if (!_focused && Reachable && !Denied && data is AxisEventData)
            UIAudio.Play(UISound.Navigate, _hoverOverride);
        _focused = true;
        Refresh();
    }

    public void OnDeselect(BaseEventData data)
    {
        _focused = false;
        _submitUntil = 0;
        Refresh();
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (_hovered) return;
        _hovered = true;
        if (Reachable && !Denied) UIAudio.Play(UISound.Hover, _hoverOverride);
        Refresh();
        _enter?.Invoke();
        HoverChanged?.Invoke(true);
    }

    public void OnPointerExit(PointerEventData data)
    {
        if (!_hovered) return;
        _hovered = false;
        Refresh();
        _leave?.Invoke();
        HoverChanged?.Invoke(false);
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || !Reachable) return;
        _pressed = true;
        if (!Denied) UIAudio.Play(UISound.Press);
        Refresh();
        _down?.Invoke();
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (data.button != PointerEventData.InputButton.Left || !_pressed) return;
        _pressed = false;
        Refresh();
        _up?.Invoke();
    }

    public void OnPointerClick(PointerEventData data)
    {
        if (_locked && data.button == PointerEventData.InputButton.Left)
            UIAudio.Play(UISound.Denied);
    }

    // 실제 확정은 Button.onClick만 담당한다. 키보드·패드도 uGUI의 눌림 시간만큼 같은 포즈를 보인다.
    public void OnSubmit(BaseEventData data)
    {
        if (!Reachable || !ButtonAnimation.MotionEnabled) return;
        _submitUntil = Time.unscaledTimeAsDouble + _button.colors.fadeDuration;
        Refresh();
    }

    private void Confirm()
    {
        // Button.Press가 이미 입력을 확정했다. 앞선 리스너가 창을 닫아도 같은 클릭을 끝까지 전달한다.
        if (_locked || !enabled) return;
        if (Denied) UIAudio.Play(UISound.Denied);
        else UIAudio.Play(_confirmSound, _confirmOverride);
        _click?.Invoke();
    }
}
