using UnityEngine;

// 팝업 부모의 로컬 좌표를 기준으로 계산한다. 부모를 SafeAreaRoot로 두면 그 안에 맞춘다.
public sealed class PopupPlacement
{
    private readonly Vector3[] _corners = new Vector3[4];

    public static Rect Resolve(Rect bounds, Rect trigger, Vector2 size, float gap, float margin, out bool above)
    {
        float upper = bounds.yMax - margin - trigger.yMax - gap;
        float lower = trigger.yMin - gap - bounds.yMin - margin;
        above = size.y <= upper || upper >= lower;
        float x = trigger.center.x - size.x * .5f;
        float y = above ? trigger.yMax + gap : trigger.yMin - gap - size.y;
        return new Rect(
            Fit(x, size.x, bounds.xMin + margin, bounds.xMax - margin),
            Fit(y, size.y, bounds.yMin + margin, bounds.yMax - margin),
            size.x, size.y);
    }

    // 영역보다 큰 경우에는 프리팹 크기를 유지하며 양쪽에 같은 만큼 넘긴다.
    private static float Fit(float start, float size, float min, float max) =>
        size > max - min ? (min + max - size) * .5f : Mathf.Clamp(start, min, max - size);

    // 포인터가 있으면 팝업과 같은 부모 아래 둔다. 위에 배치했을 때 true를 반환한다.
    public bool Place(RectTransform popup, RectTransform trigger, float gap, float margin = 0,
        RectTransform pointer = null, float pointerOffset = 0)
    {
        var parent = (RectTransform)popup.parent;
        Rect target = Bounds(trigger, parent);
        Rect current = Bounds(popup, parent);
        Rect next = Resolve(parent.rect, target, current.size, gap, margin, out bool above);
        Move(popup, next.center - current.center);
        if (pointer)
        {
            Rect arrow = Bounds(pointer, parent);
            float x = Fit(target.center.x - arrow.width * .5f, arrow.width, next.xMin, next.xMax);
            float y = above ? next.yMin - pointerOffset : next.yMax + pointerOffset;
            Move(pointer, new Vector2(x + arrow.width * .5f, y) - arrow.center);
        }
        return above;
    }

    private static void Move(RectTransform rect, Vector2 delta)
    {
        if (delta.sqrMagnitude > .000001f) rect.anchoredPosition += delta;
    }

    private Rect Bounds(RectTransform rect, RectTransform parent)
    {
        rect.GetWorldCorners(_corners);
        Vector2 min = parent.InverseTransformPoint(_corners[0]);
        Vector2 max = min;
        for (int i = 1; i < _corners.Length; i++)
        {
            Vector2 point = parent.InverseTransformPoint(_corners[i]);
            min = Vector2.Min(min, point);
            max = Vector2.Max(max, point);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
