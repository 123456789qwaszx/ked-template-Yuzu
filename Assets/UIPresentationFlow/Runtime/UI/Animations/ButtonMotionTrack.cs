using System;
using UnityEngine;
using UnityEngine.UI;

// 같은 버튼 안에서도 밑줄, 아이콘, 글자를 서로 다른 속도로 움직일 수 있다.
// 지정한 자식의 로컬 변환과 선택한 Graphic만 소유한다.
[Serializable]
public sealed class ButtonMotionTrack
{
    public ButtonMotionPreset preset;
    public RectTransform target;
    [Tooltip("색과 Sprite도 바꿀 때만 지정한다. Button의 Color Tint와 같은 대상을 지정하지 않는다.")]
    public Graphic graphic;

    private Vector2 _position, _fromPosition;
    private Vector3 _scale, _fromScale;
    private Quaternion _rotation, _fromRotation;
    private Color _color, _fromColor;
    private Sprite _sprite;
    private ButtonMotionPreset.Pose _pose;
    private bool _captured;
    private float _time;

    internal void Begin(Transform owner, UIButtonState state)
    {
        if (!preset || !target || target == owner || !target.IsChildOf(owner)) return;
        _fromPosition = target.anchoredPosition;
        _fromScale = target.localScale;
        _fromRotation = target.localRotation;
        if (graphic) _fromColor = graphic.color;
        if (!_captured)
        {
            _position = _fromPosition;
            _scale = _fromScale;
            _rotation = _fromRotation;
            _color = _fromColor;
            if (graphic is Image image) _sprite = image.sprite;
            _captured = true;
        }

        _pose = preset.Resolve(state);
        _time = 0;
        if (graphic is Image picture)
            picture.sprite = _pose?.sprite != null ? _pose.sprite : _sprite;
    }

    internal bool Step(float deltaTime, bool immediate)
    {
        if (!_captured || !target || !preset) return false;
        _time += deltaTime;
        float duration = _pose?.seconds ?? .1f;
        float t = immediate || _time >= duration ? 1f : _time / duration;
        float weight = t >= 1f ? 1f : preset.easing.Evaluate(t);
        Vector2 scale = _pose?.scale ?? Vector2.one;
        target.anchoredPosition = Vector2.LerpUnclamped(_fromPosition, _position + (_pose?.offset ?? Vector2.zero), weight);
        target.localScale = Vector3.LerpUnclamped(_fromScale, Vector3.Scale(_scale, new Vector3(scale.x, scale.y, 1)), weight);
        target.localRotation = Quaternion.SlerpUnclamped(_fromRotation, _rotation * Quaternion.Euler(0, 0, _pose?.rotation ?? 0), weight);
        if (graphic) graphic.color = Color.LerpUnclamped(_fromColor, _color * (_pose?.tint ?? Color.white), weight);
        return t < 1;
    }

    internal void Reset()
    {
        if (!_captured) return;
        _captured = false;
        if (target)
        {
            target.anchoredPosition = _position;
            target.localScale = _scale;
            target.localRotation = _rotation;
        }
        if (graphic) graphic.color = _color;
        if (graphic is Image image) image.sprite = _sprite;
    }
}
