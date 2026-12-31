using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 기본은 스프링. 트랙을 지정하면 버튼 루트를 고정하고 자식만 프리셋으로 연출한다.
[DisallowMultipleComponent]
public sealed class ButtonAnimation : MonoBehaviour
{
    public static bool MotionEnabled { get; set; } = true;

    [Tooltip("트랙이 있으면 아래 스프링 대신 각 자식에 프리셋을 적용한다.")]
    [SerializeField] private ButtonMotionTrack[] _tracks = System.Array.Empty<ButtonMotionTrack>();
    [Tooltip("비워 두면 기존처럼 버튼 자체를 확대한다. 클릭 영역을 고정하려면 자식만 지정한다.")]
    [SerializeField] private RectTransform _visual;
    private Transform Target => _visual != null && _visual.IsChildOf(transform) ? _visual : transform;
    private UIButtonState _state;
    private bool _motionEnabled;

    internal void ApplyState(UIButtonState state)
    {
        EnsureInitialized();
        _motionEnabled = MotionEnabled;
        _state = state;
        if (!isActiveAndEnabled) return;
        if (_tracks.Length == 0)
        {
            _hovered = (state & (UIButtonState.Hovered | UIButtonState.Focused)) != 0;
            _pressed = (state & UIButtonState.Pressed) != 0;
            Play();
            return;
        }

        if (_routine != null) StopCoroutine(_routine);
        _routine = null;
        foreach (var track in _tracks) track?.Begin(transform, state);
        if (StepTracks(0)) _routine = StartCoroutine(AnimateTracks());
    }

    internal void SyncMotion()
    {
        if (_motionEnabled != MotionEnabled) ApplyState(_state);
    }

    private bool StepTracks(float delta)
    {
        bool moving = false;
        foreach (var track in _tracks)
            moving |= track?.Step(delta, !MotionEnabled || !Application.isPlaying) == true;
        return moving;
    }

    private IEnumerator AnimateTracks()
    {
        do { yield return null; } while (StepTracks(Time.unscaledDeltaTime));
        _routine = null;
    }

    // 한 프레임에 나아가는 최대 시간. 프레임이 끊겨도 스프링이 튀어 나가지 않게 한다.
    private const float MaxStep = 1f / 30;
    private const float RestEpsilon = 0.0005f;

    [SerializeField, Min(0)] private float _hoverScale = 1.06f;
    [SerializeField, Min(0)] private float _pressScale = 0.93f;
    [Tooltip("클수록 빨리 따라간다.")]
    [SerializeField, Min(1)] private float _stiffness = 500;
    [Tooltip("작을수록 목표를 지나쳤다가 돌아오며 더 튄다.")]
    [SerializeField, Min(0)] private float _damping = 18;

    private bool _initialized;
    private Selectable _selectable;
    private Vector3 _rest;
    private Coroutine _routine;
    private float _scale = 1;
    private float _velocity;
    private bool _hovered;
    private bool _pressed;

    // 버튼의 연출. 프리팹에 없으면 기본값으로 붙인다(BindEvent가 UI_EventHandler를 붙이는 것과 같다).
    public static ButtonAnimation Of(Selectable button)
    {
        if (button == null)
            return null;

        if (!button.TryGetComponent(out ButtonAnimation animation))
            animation = button.gameObject.AddComponent<ButtonAnimation>();

        return animation;
    }

    // 막힌 버튼은 반응하지 않는다.
    public void Hover()
    {
        if (!IsInteractable())
            return;

        _hovered = true;
        Play();
    }

    // 버튼을 벗어나면 누름 모양도 푼다(Selectable의 눌림 색과 같다).
    public void Leave()
    {
        _hovered = false;
        _pressed = false;
        Play();
    }

    public void Press()
    {
        if (!IsInteractable())
            return;

        _pressed = true;
        Play();
    }

    public void Release()
    {
        _pressed = false;
        Play();
    }

    // 한 번 튀어오른다(확정·완료 같은 순간). 스프링에 속도를 더해 커졌다가 제자리로 돌아온다. 막힌 버튼도 튄다.
    public void Punch(float kick = 2.5f)
    {
        EnsureInitialized();
        _velocity += kick;
        Play();
    }

    // 진행 중인 움직임을 멈추고, 원래 크기와 원래 색으로 되돌린 뒤 상태를 비운다.
    public void ResetAll()
    {
        EnsureInitialized();

        if (_routine != null)
        {
            StopCoroutine(_routine);
            _routine = null;
        }

        _hovered = false;
        _pressed = false;
        _scale = 1;
        _velocity = 0;
        if (_tracks.Length == 0)
        {
            Target.localScale = _rest;
            RestoreColor();
        }
        else foreach (var track in _tracks) track?.Reset();
    }

    private void Awake() => EnsureInitialized();

    private void OnDisable() => ResetAll();

    // 기준 크기는 처음 쓸 때(제자리일 때) 잡는다. 화면이 꺼진 채 초기화되어 Awake보다 먼저 불릴 수 있다.
    private void EnsureInitialized()
    {
        if (_initialized)
            return;

        _initialized = true;
        _selectable = GetComponent<Selectable>();
        _rest = Target.localScale;
    }

    // 목표로 움직이기 시작한다. 이미 움직이는 중이면 코루틴이 새 목표를 따라가므로 할 일이 없다.
    // 꺼져 있으면 코루틴을 시작할 수 없으므로 제자리로 돌린다.
    private void Play()
    {
        EnsureInitialized();

        if (_tracks.Length != 0) return;
        if (!MotionEnabled || !Application.isPlaying)
        {
            if (_routine != null) StopCoroutine(_routine);
            _routine = null;
            _velocity = 0;
            _scale = 1;
            Apply();
            return;
        }
        if (!isActiveAndEnabled)
        {
            ResetAll();
            return;
        }

        if (_routine != null || (_velocity == 0 && Mathf.Approximately(_scale, Goal())))
            return;

        _routine = StartCoroutine(Animate());
    }

    // 첫 걸음은 다음 프레임에 딛는다. 그래서 StartCoroutine 안에서 끝나는 일이 없고, _routine은 늘 살아 있는 코루틴이다.
    // 일시정지(timeScale 0)에도 움직인다.
    private IEnumerator Animate()
    {
        while (true)
        {
            yield return null;
            if (!MotionEnabled)
            {
                _velocity = 0;
                _scale = 1;
                Apply();
                break;
            }

            float goal = Goal();
            if (Mathf.Abs(goal - _scale) < RestEpsilon && Mathf.Abs(_velocity) < RestEpsilon)
            {
                _scale = goal;
                _velocity = 0;
                Apply();
                break;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
            _velocity += (goal - _scale) * _stiffness * dt;
            _velocity *= Mathf.Exp(-_damping * dt);
            _scale += _velocity * dt;
            Apply();
        }

        _routine = null;
    }

    // 막힌 버튼은 제자리. 누름이 올림보다 먼저다(터치는 누르는 동안 올림도 함께 온다).
    private float Goal()
    {
        if (!IsInteractable())
            return 1;

        if (_pressed)
            return _pressScale;

        return _hovered ? _hoverScale : 1;
    }

    private void Apply() => Target.localScale = _rest * _scale;

    // 색은 Color Tint가 맡는다. 되돌릴 때는 지금 상태(켜짐·막힘)의 기본 색으로 곧바로 맞춘다.
    // Sprite Swap은 Selectable이 꺼질 때 스스로 기본 그림으로 돌려 놓으므로 할 일이 없다.
    private void RestoreColor()
    {
        if (_selectable == null
            || _selectable.transition != Selectable.Transition.ColorTint
            || _selectable.targetGraphic == null)
        {
            return;
        }

        ColorBlock colors = _selectable.colors;
        Color tint = _selectable.IsInteractable() ? colors.normalColor : colors.disabledColor;
        _selectable.targetGraphic.CrossFadeColor(tint * colors.colorMultiplier, 0, true, true);
    }

    private bool IsInteractable()
    {
        EnsureInitialized();
        return _selectable == null || _selectable.IsInteractable();
    }
}
