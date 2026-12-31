using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 행(버튼) 위 가운데에 붙는 이름 툴팁. 툴팁은 레이캐스트를 받지 않아 행의 올림을 가로채지 않는다.
// 지금 붙은 행을 기억해, 다른 행으로 막 옮겨 간 툴팁은 앞 행의 벗어남으로 닫지 않는다. 순수 C#.
public sealed class RowTooltip
{
    private readonly RectTransform _root;
    private readonly TMP_Text _text;
    // 툴팁과 행 사이의 틈.
    private readonly float _gap;
    private readonly PopupPlacement _placement = new();
    private RectTransform _owner;
    private float _remaining;

    // root: 툴팁 상자(없으면 아무것도 띄우지 않는다). text: 이름을 쓸 글자.
    public RowTooltip(RectTransform root, TMP_Text text, float gap)
    {
        _root = root;
        _text = text;
        _gap = gap;
        if (_root != null)
            foreach (var graphic in _root.GetComponentsInChildren<Graphic>(true))
                graphic.raycastTarget = false;
    }

    public void Show(Component row, string text) => Show(row, text, 0);

    public void Show(Component row, string text, float delaySeconds)
    {
        if (_root == null || row == null)
            return;

        _owner = (RectTransform)row.transform;
        _remaining = Mathf.Max(0, delaySeconds);

        if (_text != null)
            _text.text = text;

        if (_remaining > 0) _root.gameObject.SetActive(false);
        else Reveal();
    }

    private void Reveal()
    {
        _root.gameObject.SetActive(true);
        _root.SetAsLastSibling();
        LayoutRebuilder.ForceRebuildLayoutImmediate(_root);
        _placement.Place(_root, _owner, _gap);
    }

    // 지연 표시 또는 스크롤·크기 변경 추적이 필요하면 소유 화면의 LateUpdate에서 호출한다.
    public void Tick(float unscaledDeltaTime)
    {
        if (ReferenceEquals(_owner, null)) return;
        if (!_root || !_owner || !_owner.gameObject.activeInHierarchy)
        {
            Hide();
            return;
        }
        if (_remaining > 0)
        {
            _remaining -= Mathf.Max(0, unscaledDeltaTime);
            if (_remaining <= 0) Reveal();
        }
        else _placement.Place(_root, _owner, _gap);
    }

    // 그 행에 붙어 있을 때만 닫는다.
    public void Hide(Component row)
    {
        if (row != null && row.transform == _owner)
            Hide();
    }

    public void Hide()
    {
        _owner = null;
        _remaining = 0;

        if (_root != null)
            _root.gameObject.SetActive(false);
    }
}
