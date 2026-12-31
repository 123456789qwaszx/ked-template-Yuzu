using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    [System.Serializable]
    public sealed class PlayMessengerLayout
    {
        [Min(0)] public float top = 70f, bottom = 16f, right = 99f, gap = 21f;
        [Min(0)] public float paddingX = 25f, paddingY = 14f, outgoingExtraHeight = 3f;
        [Min(0)] public float avatarLeft = 23.5f, avatarRight = 18.5f, avatarInset = 4f;
        [Min(1)] public float systemFontSize = 22f, stickerSize = 150f, photoSize = 240f;
        public float stickerInset = 15f, stickerRightInset = 8f;
        [Min(0)] public float typingSeconds = 1f, moveDuration = .13f, appearDuration = .1f, rise = 8f;

        [Header("Outgoing & System")]
        [Tooltip("받은 메시지의 색은 Row Template의 Balloon, Text, Dots에서 편집한다.")]
        public Color outgoingBalloon = KedColors.Charcoal;
        public Color outgoingText = KedColors.White;
        public Color outgoingDots = KedColors.White;
        public Color systemText = KedColors.Divider;
    }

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
        [SerializeField] private ScrollRect messengerScroll;
        [SerializeField] private PlayMessengerLayout layout = new();
        [System.Serializable]
        private struct Art
        {
            public string key;
            public Sprite sprite;
        }
        [SerializeField] private Art[] avatars = System.Array.Empty<Art>();
        [SerializeField] private Art[] pictures = System.Array.Empty<Art>();
        private PlayMessengerPanel _panel;

        internal PlayMessengerPanel Create(GameObject advance)
        {
            _panel = new PlayMessengerPanel(this, (RectTransform)transform, GetComponent<CanvasGroup>(),
                messengerDim, messengerFrame, messengerViewport, messengerHeaderAvatar,
                messengerTitle, messengerStatus, messengerRowTemplate, messengerAvatarTemplate,
                messengerScroll, layout, advance);
            _panel.AvatarResolver = key => Resolve(avatars, key, "Messenger/Avatars/");
            _panel.PictureResolver = key => Resolve(pictures, key, "Messenger/Images/");
            return _panel;
        }

        private static Sprite Resolve(Art[] art, string key, string path)
        {
            foreach (var entry in art)
                if (entry.key == key && entry.sprite) return entry.sprite;
            return Resources.Load<Sprite>(path + key);
        }

        private void OnDisable() => _panel?.CompleteReveal();
    }
}
