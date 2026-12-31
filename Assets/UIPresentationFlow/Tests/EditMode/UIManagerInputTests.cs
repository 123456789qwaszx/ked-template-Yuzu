using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UIPresentationFlow.Tests
{
    public sealed class UIManagerInputTests
    {
        public enum Empty { }
        public sealed class Title : UIRoot<Empty> { }
        public sealed class Settings : UIPanel<Empty>, IUIPageOwner
        {
            public RectTransform PageRoot => (RectTransform)transform;
        }
        public sealed class Display : UIPage<Empty> { }
        public sealed class Sound : UIPage<Empty> { }
        public sealed class Confirm : UIPanel<Empty>, IUIModal<bool>
        {
            public event System.Action<bool> Resolved;
            // 이전 요청에서 예약한 콜백이 뒤늦게 도착하는 상황을 재현한다.
            public System.Action<bool> CurrentRequest => Resolved;
            public void Cancel() => Resolved?.Invoke(false);
        }
        public sealed class Hint : UIOverlay<Empty> { }
        public sealed class QuickMenu : UIOverlay<Empty> { }

        // EditMode에서도 EventSystem이 OnEnable/OnDisable로 자신을 등록하고 해제한다.
        [ExecuteAlways]
        public sealed class TestEventSystem : EventSystem { }

        private GameObject _canvas;
        private UIManager _ui;
        private UIPresentationSpec _spec;
        private IButtonSounds _previousSounds;

        private GameObject Child(string name, Transform parent)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child;
        }

        private T Register<T>(Transform parent = null) where T : UIBase
        {
            var node = Child(typeof(T).Name, parent ? parent : _canvas.transform);
            node.SetActive(false);
            var view = node.AddComponent<T>();
            _ui.Register(view);
            return view;
        }

        [SetUp]
        public void SetUp()
        {
            _previousSounds = ButtonFeedback.Sounds;
            ButtonFeedback.Sounds = null;
            _canvas = new GameObject("Canvas", typeof(RectTransform));
            _spec = ScriptableObject.CreateInstance<UIPresentationSpec>();
            _ui = new UIManager(
                Child("Roots", _canvas.transform).transform, Child("Panels", _canvas.transform).transform,
                new UIResolver(new UIContext("default", "en"), new UIThemeAssets(null, null, null)),
                new UIPresentationApplier());
            Register<Title>();
            _ui.SwitchRoot<Title>(_spec);
        }

        [TearDown]
        public void TearDown()
        {
            ButtonFeedback.Sounds = _previousSounds;
            _ui.ReleaseAllBindings();
            Object.DestroyImmediate(_canvas);
            Object.DestroyImmediate(_spec);
        }

        [Test]
        public void CancellingTopPanelRestoresFocusWithoutEnablingTheRoot()
        {
            var events = _canvas.AddComponent<TestEventSystem>();
            EventSystem.current = events;
            var start = Child("Start", _ui.CurrentRoot.transform).AddComponent<Button>();
            var settings = Register<Settings>();
            var resolution = Child("Resolution", settings.transform).AddComponent<Button>();
            var confirm = Register<Confirm>();
            var cancel = Child("Cancel", confirm.transform).AddComponent<Button>();

            events.SetSelectedGameObject(start.gameObject);
            _ui.PushPanel<Settings>(_spec);
            events.SetSelectedGameObject(resolution.gameObject);
            _ui.PushPanel<Confirm>(_spec);
            events.SetSelectedGameObject(cancel.gameObject);
            _ui.CaptureInput(confirm, () => _ui.PopPanel());

            Assert.IsFalse(start.IsInteractable());
            Assert.IsFalse(resolution.IsInteractable());
            Assert.IsTrue(cancel.IsInteractable());
            Assert.IsTrue(_ui.CancelCapturedInput());
            Assert.IsTrue(_ui.InputConsumed);
            Assert.IsFalse(_ui.CancelCapturedInput());
            Assert.AreSame(settings, _ui.InputOwner);
            Assert.IsFalse(start.IsInteractable());
            Assert.IsTrue(resolution.IsInteractable());
            Assert.AreSame(resolution.gameObject, events.currentSelectedGameObject);

            _ui.PopPanel();
            Assert.IsTrue(start.IsInteractable());
            Assert.AreSame(start.gameObject, events.currentSelectedGameObject);
        }

        [Test]
        public void PresentingTheSameModalAgainInvalidatesItsPreviousRequest()
        {
            var confirm = Register<Confirm>();
            var results = new List<bool>();
            _ui.PushModal<Confirm, bool>(_spec, _ => { }, _ => Assert.Fail("Replaced request resolved."));
            var stale = confirm.CurrentRequest;
            _ui.PushModal<Confirm, bool>(_spec, _ => { }, results.Add);
            stale(true);
            Assert.AreSame(confirm, _ui.TopPanel);
            Assert.IsEmpty(results);

            var current = confirm.CurrentRequest;
            current(true);
            current(false);
            CollectionAssert.AreEqual(new[] { true }, results);
            Assert.IsFalse(_ui.HasPanel);
            Assert.IsNull(confirm.CurrentRequest);
        }

        [Test]
        public void CaptureHandlesCancelBeforeTheModalAndExternalCloseDiscardsTheResult()
        {
            var confirm = Register<Confirm>();
            var results = new List<bool>();
            _ui.PushModal<Confirm, bool>(_spec, _ => { }, results.Add);
            _ui.CaptureInput(confirm, () => { });
            Assert.IsFalse(_ui.TryCancelModal());
            Assert.IsTrue(_ui.CancelCapturedInput());
            Assert.AreSame(confirm, _ui.TopPanel);
            Assert.IsTrue(_ui.TryCancelModal());
            Assert.IsFalse(_ui.TryCancelModal());
            CollectionAssert.AreEqual(new[] { false }, results);

            _ui.PushModal<Confirm, bool>(_spec, _ => { }, results.Add);
            var stale = confirm.CurrentRequest;
            _ui.PopAllPanels();
            Assert.IsNull(confirm.CurrentRequest);
            stale(true);
            CollectionAssert.AreEqual(new[] { false }, results);
        }

        [Test]
        public void ResultCanReopenTheModalAfterFocusAndInputHaveReturned()
        {
            var events = _canvas.AddComponent<TestEventSystem>();
            EventSystem.current = events;
            var start = Child("Start", _ui.CurrentRoot.transform).AddComponent<Button>();
            var confirm = Register<Confirm>();
            var accept = Child("Accept", confirm.transform).AddComponent<Button>();
            var results = new List<bool>();
            void Present(Confirm _) => events.SetSelectedGameObject(accept.gameObject);

            events.SetSelectedGameObject(start.gameObject);
            _ui.PushModal<Confirm, bool>(_spec, Present, result =>
            {
                results.Add(result);
                Assert.IsTrue(_ui.InputConsumed);
                Assert.IsFalse(_ui.HasPanel);
                Assert.IsTrue(start.IsInteractable());
                Assert.AreSame(start.gameObject, events.currentSelectedGameObject);
                _ui.PushModal<Confirm, bool>(_spec, Present, results.Add);
            });

            var first = confirm.CurrentRequest;
            first(true);
            first(true);
            Assert.AreSame(confirm, _ui.TopPanel);
            Assert.AreSame(accept.gameObject, events.currentSelectedGameObject);
            Assert.IsTrue(_ui.TryCancelModal());
            Assert.AreSame(start.gameObject, events.currentSelectedGameObject);
            CollectionAssert.AreEqual(new[] { true, false }, results);
        }

        [Test]
        public void CoveredPageResumesItsCaptureButReplacingThePageReleasesIt()
        {
            var settings = Register<Settings>();
            var page = Register<Display>(settings.transform);
            Register<Sound>(settings.transform);
            Register<Confirm>();
            _ui.PushPanel<Settings>(_spec);
            _ui.SwitchPage<Display>(settings, _spec);
            var previous = _ui.CaptureInput(page, () => Assert.Fail("A hidden page must not receive cancel."));

            _ui.PushPanel<Confirm>(_spec);
            Assert.IsFalse(_ui.CancelCapturedInput());
            _ui.PopPanel();
            Assert.IsTrue(_ui.HasInputCapture);
            _ui.SwitchPage<Sound>(settings, _spec);
            _ui.SwitchPage<Display>(settings, _spec);
            Assert.IsFalse(_ui.HasInputCapture);

            int calls = 0;
            _ui.CaptureInput(page, () => calls++);
            previous.Dispose();
            Assert.IsTrue(_ui.CancelCapturedInput());
            Assert.AreEqual(1, calls);
        }

        [Test]
        public void ShowingAnOverlayAgainRaisesItsCaptureAndClosesItFirst()
        {
            var quick = Register<QuickMenu>();
            var hint = Register<Hint>();
            _ui.ShowOverlay<QuickMenu>(_spec);
            _ui.CaptureInput(quick, () => Assert.Fail("Closing must release the capture without cancelling."));
            _ui.ShowOverlay<Hint>(_spec);
            Assert.AreSame(quick, _ui.InputOwner);
            _ui.CaptureInput(hint, () => Assert.Fail("Closing must release the capture without cancelling."));
            Assert.AreSame(hint, _ui.InputOwner);

            _ui.ShowOverlay<QuickMenu>(_spec);
            Assert.Greater(quick.transform.GetSiblingIndex(), hint.transform.GetSiblingIndex());
            Assert.AreSame(quick, _ui.InputOwner);
            Assert.IsFalse(_ui.HasPanel);

            var closed = new List<UIBase>();
            _ui.HideAllOverlays(closed.Add);
            CollectionAssert.AreEqual(new UIBase[] { quick, hint }, closed);
            Assert.IsFalse(_ui.HasInputCapture);
            Assert.AreSame(_ui.CurrentRoot, _ui.InputOwner);
        }
    }
}
