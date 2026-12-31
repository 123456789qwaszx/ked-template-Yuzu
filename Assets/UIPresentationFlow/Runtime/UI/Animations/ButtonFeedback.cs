using System;
using UnityEngine.UI;

public interface IButtonSounds
{
    void PlayHover();
    void PlayClick();
}

// 클릭은 Button.onClick 한 경로에서만 확정한다. 포인터와 Submit에 같은 피드백을 준다.
public static class ButtonFeedback
{
    public static IButtonSounds Sounds { get; set; }

    public static ButtonAnimation Bind(
        Button button,
        Action onClick = null,
        Action onHover = null,
        Action onLeave = null,
        Action onPress = null,
        Action onRelease = null,
        bool animate = true)
    {
        if (button == null) return null;
        ButtonAnimation animation = animate ? ButtonAnimation.Of(button) : null;
        ButtonInteraction.Of(button).Bind(animation, onClick, onHover, onLeave, onPress, onRelease);
        return animation;
    }
}
