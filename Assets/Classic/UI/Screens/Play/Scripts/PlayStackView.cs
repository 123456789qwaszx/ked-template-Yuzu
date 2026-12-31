using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PlayStackView : MonoBehaviour
    {
        [SerializeField] private TMP_Text stackPrevious;
        [SerializeField] private TMP_Text stackLine;
        [SerializeField] private Image stackDim;
        [SerializeField] private Image stackFalloff;
        [SerializeField] private RectTransform stackNext;
        [SerializeField] private RectTransform stackMore;
        [SerializeField] private RectTransform stackAccent;
        [SerializeField, Min(0), Tooltip("이전 본문과 현재 문단 사이의 여백 (현재 글자 크기의 배수). 줄 간격은 각 TMP에서 지정합니다.")]
        private float paragraphGap = .65f;

        internal PlayStackPanel Create(GameObject advance) =>
            new PlayStackPanel((RectTransform)transform, GetComponent<CanvasGroup>(), stackPrevious, stackLine, advance,
                stackNext, stackMore, stackAccent, paragraphGap);

        internal void SetShade(float value)
        {
            stackDim.canvasRenderer.SetAlpha(value);
            stackFalloff.canvasRenderer.SetAlpha(value);
        }

        internal void SetOutline(bool on)
        {
            ReadingOutline.SetOutline(stackLine, on);
            ReadingOutline.SetOutline(stackPrevious, on);
        }
    }
}
