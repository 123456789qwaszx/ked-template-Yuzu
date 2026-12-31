using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PlayDialogueView : MonoBehaviour
    {
        [SerializeField] private Image dialogueBox;
        [SerializeField] private TMP_Text dialogueText;
        [SerializeField] private TMP_Text speaker;
        [SerializeField] private RectTransform nextMarker;
        [SerializeField] private RectTransform dialogueRule;
        [SerializeField] private RectTransform dialogueShade;
        [SerializeField] private RectTransform portraitMask;
        [SerializeField] private RectTransform dialogueTextViewport;
        [SerializeField] private RectTransform dialogueTextInput;
        [SerializeField] private RectTransform dialogueScrollThumb;
        [SerializeField] private RectTransform dialogueMoreMarker;

        internal PlayDialogueBox Create(GameObject advance)
        {
            var box = new PlayDialogueBox((RectTransform)transform, GetComponent<CanvasGroup>(),
                dialogueBox, dialogueText, speaker, nextMarker.gameObject,
                dialogueRule.gameObject, dialogueShade.gameObject);
            box.BindPortraitMask(portraitMask);
            box.BindLineScroll(dialogueTextViewport, dialogueTextInput, dialogueScrollThumb,
                dialogueMoreMarker, advance);
            return box;
        }
    }
}
