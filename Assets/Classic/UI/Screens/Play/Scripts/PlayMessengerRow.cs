using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    /// <summary>
    /// 메신저 목록의 한 줄 — 말풍선 판 · 글 · 그림 · 입력 표시(점 셋). 프리팹의 본(MessengerRowTemplate)을 패널이 복제해 쓴다.
    /// 프리팹에서 지정한 칸에 PlayMessengerPanel이 내용과 배치를 적용한다.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayMessengerRow : MonoBehaviour
    {
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private Image _balloon;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Image _picture;
        [SerializeField] private RectTransform _dots;

        public RectTransform Root => (RectTransform)transform;
        public CanvasGroup Group => _group;
        public Image Balloon => _balloon;
        public TMP_Text Text => _text;
        public Image Picture => _picture;
        public RectTransform Dots => _dots;
    }
}
