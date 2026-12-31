using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UIPresentationFlow.Tests
{
    public sealed class ButtonInteractionTests
    {
        private sealed class Sounds : IButtonSounds
        {
            public int Hovers, Clicks;
            public void PlayHover() => Hovers++;
            public void PlayClick() => Clicks++;
        }

        private GameObject _root;
        private Button _button;
        private ButtonInteraction _interaction;
        private PointerEventData _pointer;
        private IButtonSounds _previousSounds;
        private Sounds _sounds;
        private int _confirmed;

        [SetUp]
        public void SetUp()
        {
            _previousSounds = ButtonFeedback.Sounds;
            ButtonFeedback.Sounds = _sounds = new Sounds();
            _root = new GameObject("Panel", typeof(RectTransform), typeof(CanvasGroup));
            var child = new GameObject("Action", typeof(RectTransform), typeof(Button));
            child.transform.SetParent(_root.transform, false);
            _button = child.GetComponent<Button>();
            _button.navigation = new Navigation { mode = Navigation.Mode.None };
            _pointer = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
            _confirmed = 0;
            ButtonFeedback.Bind(_button, Confirm, animate: false);
            _interaction = ButtonInteraction.Of(_button);
        }

        [TearDown]
        public void TearDown()
        {
            ButtonFeedback.Sounds = _previousSounds;
            Object.DestroyImmediate(_root);
        }

        private void Confirm() => _confirmed++;

        private void AssertConfirmations(int count)
        {
            Assert.AreEqual(count, _confirmed, "ButtonFeedback callback");
            Assert.AreEqual(count, _sounds.Clicks, "Confirmation sound");
        }

        [Test]
        public void BindingWhileHiddenAndReopeningKeepsOneConfirmationAndTheSelectedTab()
        {
            _root.SetActive(false);
            var target = new GameObject("Tab", typeof(RectTransform), typeof(Button));
            target.transform.SetParent(_root.transform, false);
            var tab = target.GetComponent<Button>();
            ButtonFeedback.Bind(tab, Confirm, animate: false);
            var state = ButtonInteraction.Of(tab);
            state.SetSelected(true);
            Assert.AreEqual(UIButtonState.Selected | UIButtonState.Blocked, state.State);
            for (int i = 1; i <= 2; i++)
            {
                _root.SetActive(true);
                state.Refresh();
                Assert.AreEqual(UIButtonState.Selected, state.State);
                tab.OnPointerClick(_pointer);
                AssertConfirmations(i);
                _root.SetActive(false);
            }
        }

        [Test]
        public void OnlyClickConfirmsAndRebindingPreservesOtherListeners()
        {
            int existing = 0, presses = 0, releases = 0;
            _button.onClick.AddListener(() => existing++);
            ButtonFeedback.Bind(_button, Confirm, onPress: () => presses++, onRelease: () => releases++, animate: false);
            Assert.AreSame(_interaction, ButtonInteraction.Of(_button));
            Assert.IsNull(_button.GetComponent<ButtonAnimation>());

            var target = _button.gameObject;
            ExecuteEvents.Execute(target, _pointer, ExecuteEvents.pointerEnterHandler);
            ExecuteEvents.Execute(target, _pointer, ExecuteEvents.pointerDownHandler);
            Assert.AreEqual(UIButtonState.Hovered | UIButtonState.Pressed, _interaction.State);
            Assert.AreEqual(1, presses);
            AssertConfirmations(0);
            ExecuteEvents.Execute(target, _pointer, ExecuteEvents.pointerUpHandler);
            Assert.AreEqual(UIButtonState.Hovered, _interaction.State);
            Assert.AreEqual(1, releases);
            AssertConfirmations(0);
            ExecuteEvents.Execute(target, _pointer, ExecuteEvents.pointerClickHandler);
            AssertConfirmations(1);
            Assert.AreEqual(1, existing);
            Assert.AreEqual(1, _sounds.Hovers);
        }

        [Test]
        public void SubmitConfirmsOnceEvenWhenActionClosesTheView()
        {
            // 닫힌 버튼에서는 Unity가 Submit의 눌림 복귀 코루틴을 시작하지 않는다.
            _button.onClick.AddListener(() => _root.SetActive(false));
            _button.OnSubmit(new BaseEventData(null));
            AssertConfirmations(1);
            Assert.IsFalse(_root.activeSelf);
        }

        [Test]
        public void EarlierListenerCanCloseTheViewWithoutSwallowingConfirmation()
        {
            var target = new GameObject("Earlier", typeof(RectTransform), typeof(Button));
            target.transform.SetParent(_root.transform, false);
            var button = target.GetComponent<Button>();
            button.onClick.AddListener(() => _root.SetActive(false));
            ButtonFeedback.Bind(button, Confirm, animate: false);
            button.OnPointerClick(_pointer);
            AssertConfirmations(1);
        }

        [Test]
        public void AvailabilityCanChangeWhileLocked()
        {
            _interaction.SetLocked(true);
            _interaction.SetInteractable(false);
            _interaction.SetLocked(false);
            Assert.IsFalse(_button.interactable);
            Assert.AreEqual(UIButtonState.Disabled, _interaction.State);
        }

        [Test]
        public void UnavailableActionMayExplainWhyWithoutPlayingSuccess()
        {
            _interaction.Denied = true;
            _interaction.OnPointerEnter(_pointer);
            _button.OnPointerClick(_pointer);
            Assert.AreEqual(1, _confirmed);
            Assert.AreEqual(0, _sounds.Clicks);
            Assert.AreEqual(0, _sounds.Hovers);
        }

        [Test]
        public void ReleasingOutsideCancelsThePress()
        {
            _interaction.OnPointerEnter(_pointer);
            _interaction.OnPointerDown(_pointer);
            _interaction.OnPointerExit(_pointer);
            _interaction.OnPointerUp(_pointer);
            Assert.AreEqual(UIButtonState.Normal, _interaction.State);
            _interaction.OnPointerEnter(_pointer);
            Assert.AreEqual(UIButtonState.Hovered, _interaction.State);
            AssertConfirmations(0);
        }

        [Test]
        public void SecondaryButtonDoesNotPressOrConfirm()
        {
            _pointer.button = PointerEventData.InputButton.Right;
            _interaction.OnPointerEnter(_pointer);
            _interaction.OnPointerDown(_pointer);
            Assert.AreEqual(UIButtonState.Hovered, _interaction.State);
            _interaction.OnPointerUp(_pointer);
            _button.OnPointerClick(_pointer);
            AssertConfirmations(0);
        }

        [Test]
        public void DragHandledLocallyConsumesClick()
        {
            var events = _button.gameObject.AddComponent<UI_EventHandler>();
            events.OnBeginDragHandler = _ => { };
            _pointer.eligibleForClick = true;
            events.OnBeginDrag(_pointer);
            Assert.IsFalse(_pointer.eligibleForClick);
            events.OnEndDrag(_pointer);
        }

        [Test]
        public void DragForwardedToScrollRectCancelsClickEligibility()
        {
            var scroll = _root.AddComponent<ScrollRect>();
            scroll.content = (RectTransform)_button.transform;
            var events = _button.gameObject.AddComponent<UI_EventHandler>();
            _pointer.eligibleForClick = true;
            _interaction.OnPointerEnter(_pointer);
            ExecuteEvents.Execute(_button.gameObject, _pointer, ExecuteEvents.pointerDownHandler);
            events.OnBeginDrag(_pointer);
            Assert.IsFalse(_pointer.eligibleForClick);
            ExecuteEvents.Execute(_button.gameObject, _pointer, ExecuteEvents.pointerUpHandler);
            events.OnEndDrag(_pointer);
            Assert.AreEqual(UIButtonState.Hovered, _interaction.State);
            AssertConfirmations(0);
        }

        [Test]
        public void FocusRestoreIsSilentAndDoesNotChangePersistentSelection()
        {
            var restore = new BaseEventData(null);
            _interaction.SetSelected(true);
            _interaction.OnSelect(restore);
            Assert.AreEqual(UIButtonState.Selected | UIButtonState.Focused, _interaction.State);
            _interaction.OnDeselect(restore);
            Assert.AreEqual(UIButtonState.Selected, _interaction.State);
            _interaction.OnSelect(restore);
            Assert.AreEqual(0, _sounds.Hovers);
            _interaction.SetSelected(false);
            Assert.AreEqual(UIButtonState.Focused, _interaction.State);
            _interaction.OnDeselect(restore);
            _interaction.OnSelect(new AxisEventData(null) { moveDir = MoveDirection.Right });
            Assert.AreEqual(1, _sounds.Hovers);
            AssertConfirmations(0);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void LockSuppressesUnityClicksAndRestoresPriorAvailability(bool available)
        {
            int unityClicks = 0;
            _button.onClick.AddListener(() => unityClicks++);
            _button.interactable = available;
            _interaction.SetLocked(true);
            _interaction.SetLocked(true);
            Assert.AreEqual(UIButtonState.Locked, _interaction.State);
            _button.OnPointerClick(_pointer);
            _button.OnSubmit(new BaseEventData(null));
            Assert.AreEqual(0, unityClicks);
            AssertConfirmations(0);
            _interaction.SetLocked(false);
            Assert.AreEqual(available, _button.interactable);
            Assert.AreEqual(available ? UIButtonState.Normal : UIButtonState.Disabled, _interaction.State);
        }

        [TestCase(false, UIButtonState.Disabled)]
        [TestCase(true, UIButtonState.Blocked)]
        public void LosingInteractionCancelsPressButKeepsSelection(bool parentBlocked, UIButtonState reason)
        {
            _interaction.SetSelected(true);
            _interaction.OnPointerEnter(_pointer);
            _interaction.OnPointerDown(_pointer);
            var group = _root.GetComponent<CanvasGroup>();
            if (parentBlocked) group.interactable = false;
            else _button.interactable = false;
            _interaction.Refresh();
            Assert.AreEqual(UIButtonState.Selected | reason, _interaction.State);
            _button.OnPointerClick(_pointer);
            AssertConfirmations(0);
            group.interactable = true;
            _button.interactable = true;
            _interaction.Refresh();
            Assert.AreEqual(UIButtonState.Selected | UIButtonState.Hovered, _interaction.State);
        }
    }
}
