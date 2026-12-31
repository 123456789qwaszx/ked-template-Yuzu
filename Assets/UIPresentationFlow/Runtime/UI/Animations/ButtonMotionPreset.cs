using System;
using UnityEngine;

// 일치하는 첫 항목을 적용한다. 복합 상태(예: Selected | Hovered)를 단일 상태보다 위에 둔다.
[CreateAssetMenu(menuName = "UI Presentation Flow/Button Motion")]
public sealed class ButtonMotionPreset : ScriptableObject
{
    [Serializable]
    public sealed class Pose
    {
        public UIButtonState when;
        public Vector2 offset;
        public Vector2 scale = Vector2.one;
        public float rotation;
        public Color tint = Color.white;
        public Sprite sprite;
        [Min(0)] public float seconds = .1f;
    }

    public AnimationCurve easing = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [Tooltip("위에서부터 모든 플래그가 일치하는 첫 항목을 적용한다. 복합 상태를 먼저, Normal은 마지막에 둔다.")]
    public Pose[] poses = Array.Empty<Pose>();

    public Pose Resolve(UIButtonState state)
    {
        foreach (Pose pose in poses)
            if (pose != null && (pose.when & state) == pose.when)
                return pose;
        return null;
    }
}
