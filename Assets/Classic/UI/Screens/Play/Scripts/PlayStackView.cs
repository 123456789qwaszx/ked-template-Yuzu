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

        internal PlayStackPanel Create(GameObject advance) =>
            new PlayStackPanel((RectTransform)transform, GetComponent<CanvasGroup>(), stackPrevious, stackLine, advance);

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
