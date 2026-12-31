using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PlayMessengerView : MonoBehaviour
    {
        [SerializeField] private Image messengerDim;
        [SerializeField] private RectTransform messengerFrame;
        [SerializeField] private RectTransform messengerViewport;
        [SerializeField] private PlayMessengerAvatar messengerHeaderAvatar;
        [SerializeField] private TMP_Text messengerTitle;
        [SerializeField] private TMP_Text messengerStatus;
        [SerializeField] private PlayMessengerRow messengerRowTemplate;
        [SerializeField] private PlayMessengerAvatar messengerAvatarTemplate;

        internal PlayMessengerPanel Create() =>
            new PlayMessengerPanel(this, (RectTransform)transform, GetComponent<CanvasGroup>(),
                messengerDim, messengerFrame, messengerViewport, messengerHeaderAvatar,
                messengerTitle, messengerStatus, messengerRowTemplate, messengerAvatarTemplate);
    }
}
