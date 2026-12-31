using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Samples.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PlayDialogueView : MonoBehaviour
    {
        // 이 창이 기본으로 제공하는 방식만 Inspector에 노출한다. 줄별 특수 배치는 별도 설정이다.
        internal enum Layout { Surface, Portrait, Caption }

        [Tooltip("등록 ID나 프리팹 키를 바꿔도 유지할 기본 표시 방식. 대사창, 초상화, 자막 중 하나입니다.")]
        [SerializeField] private Layout defaultLayout;
        [SerializeField] private Image dialogueBox;
        [SerializeField] private TMP_Text dialogueText;
        [Tooltip("화자가 있는 줄에 이름표를 표시합니다. 이름을 숨길 창은 Speaker 오브젝트를 끄거나 비워 두세요.")]
        [SerializeField] private TMP_Text speaker;
        [SerializeField] private RectTransform nextMarker;
        [SerializeField] private RectTransform dialogueRule;
        [SerializeField] private RectTransform dialogueShade;
        [SerializeField] private RectTransform portraitMask;
        [Tooltip("초상을 표시할 영역. 마스크를 쓸 때는 마스크 아래에 둡니다. 위치와 크기는 이 창의 RectTransform에서 조정합니다.")]
        [SerializeField] private RectTransform portraitFrame;
        [SerializeField] private RectTransform dialogueTextViewport;
        [SerializeField] private RectTransform dialogueTextInput;
        [SerializeField] private RectTransform dialogueScrollThumb;
        [SerializeField] private RectTransform dialogueMoreMarker;

        internal Layout DefaultLayout => defaultLayout;

        internal void Check(string id, List<string> problems)
        {
            if (defaultLayout != Layout.Surface && defaultLayout != Layout.Portrait && defaultLayout != Layout.Caption)
                problems.Add($"{id} 창의 기본 표시 방식을 다시 선택하세요.");
            if (!dialogueText || !dialogueText.transform.IsChildOf(transform))
                problems.Add($"{id} 창 내부의 본문 TMP를 연결하세요.");
            foreach (var part in new Component[] { dialogueBox, speaker, nextMarker, dialogueRule, dialogueShade,
                         portraitMask, dialogueTextViewport, dialogueTextInput, dialogueScrollThumb, dialogueMoreMarker })
                if (part && !part.transform.IsChildOf(transform))
                    problems.Add($"{id} 창 바깥의 {part.name}을 연결했습니다.");
            var frameParent = portraitMask ? portraitMask : transform;
            if (portraitFrame && (portraitFrame == frameParent || !portraitFrame.IsChildOf(frameParent)))
                problems.Add($"{id} 초상 표시 영역은 {frameParent.name} 아래의 별도 자식으로 연결하세요.");
            if (dialogueTextViewport || dialogueTextInput)
            {
                if (!dialogueTextViewport || !dialogueTextInput || !dialogueText ||
                    dialogueText.transform.parent != dialogueTextViewport)
                    problems.Add($"{id} 페이지에는 본문을 직접 자식으로 둔 Viewport와 입력 영역이 필요합니다.");
            }
        }

        internal PlayDialogueBox Create(GameObject advance)
        {
            var box = new PlayDialogueBox((RectTransform)transform, GetComponent<CanvasGroup>(),
                dialogueBox, dialogueText, speaker, nextMarker ? nextMarker.gameObject : null,
                dialogueRule ? dialogueRule.gameObject : null, dialogueShade ? dialogueShade.gameObject : null);
            box.BindPortraitMask(portraitMask, portraitFrame);
            box.BindLineScroll(dialogueTextViewport, dialogueTextInput, dialogueScrollThumb,
                dialogueMoreMarker, advance);
            box.SetVisibleImmediate(false);
            box.SetNextMarkerVisible(false);
            return box;
        }
    }
}
