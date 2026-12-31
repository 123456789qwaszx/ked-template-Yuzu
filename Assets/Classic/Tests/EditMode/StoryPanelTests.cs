using System.Collections.Generic;
using Ked.Samples.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Classic.Tests
{
    public sealed class StoryPanelTests
    {
        private const string Folder = "Assets/Classic/UI/Screens/Story/";
        private GameObject _canvas;
        private UIManager _ui;
        private StoryPanel _story;
        private BranchPanel _branches;

        private T Register<T>(Transform parent) where T : UIBase
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Prefabs/" + typeof(T).Name + ".prefab");
            var panel = Object.Instantiate(prefab, parent, false).GetComponent<T>();
            panel.gameObject.SetActive(false);
            _ui.Register(panel);
            return panel;
        }

        private static UIPresentationSpec Spec<T>() => AssetDatabase.LoadAssetAtPath<UIPresentationSpec>(
            Folder + "Presentation/Ked." + typeof(T).Name + "Presentation.asset");

        [SetUp]
        public void SetUp()
        {
            _canvas = new GameObject("Story", typeof(RectTransform));
            var layer = new GameObject("Panels", typeof(RectTransform)).transform;
            layer.SetParent(_canvas.transform, false);
            _ui = new UIManager(_canvas.transform, layer,
                new UIResolver(new UIContext("Light", "ko-KR"), new UIThemeAssets(null, null, null)),
                new UIPresentationApplier());
            _story = Register<StoryPanel>(layer);
            _branches = Register<BranchPanel>(layer);
            _ui.PushPanel<StoryPanel>(Spec<StoryPanel>());
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_canvas);

        [Test]
        public void ChangingSectionsKeepsTheAuthoredTabsAndLocalizedCaptions()
        {
            _story.Present(StorySection.Extra, 1, "Back");
            Assert.IsTrue(_story.TryGetRect("SceneTab", out var tab));
            Assert.IsTrue(_story.TryGetText("SceneTabLabel", out var label));
            label.text = "장면 감상";
            _story.Present(StorySection.Flow, 0, "Back");
            Assert.IsFalse(tab.gameObject.activeSelf);
            _story.Present(StorySection.Extra, 0, "Back");
            Assert.IsTrue(tab.gameObject.activeSelf);
            Assert.AreEqual("장면 감상", _story.TabLabel(1));
            Assert.IsFalse(tab.IsChildOf(_story.Content));
            int selected = -1;
            _story.TabClicked += i => selected = i;
            tab.GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, selected);
        }

        [Test]
        public void MusicControlsSurviveTabChangesAndRespectListBounds()
        {
            _story.Present(StorySection.Extra, 0, "Back");
            Assert.IsFalse(_story.GetComponent<AudioSource>().playOnAwake);
            Assert.AreEqual(8, _story.Tracks.Length);
            var play = _story.Playback;
            Assert.IsTrue(play.gameObject.activeInHierarchy);
            Assert.IsFalse(play.transform.IsChildOf(_story.Content));
            _story.PresentMusic(0, 0, false, false, false);
            Assert.IsFalse(play.interactable || _story.NextPage.interactable || _story.Stop.interactable);
            _story.PresentMusic(0, 9, true, true, true);
            Assert.IsTrue(play.interactable && _story.NextPage.interactable && _story.Stop.interactable);
            Assert.IsFalse(_story.PreviousPage.interactable);
            _story.PresentMusic(1, 9, true, false, true);
            Assert.IsTrue(_story.PreviousPage.interactable);
            Assert.IsFalse(_story.NextPage.interactable);
            _story.MusicVolume.Present(.4f);
            Assert.AreEqual(.4f, _story.MusicVolume.slider.value, .001f);
            _story.Present(StorySection.Extra, 3, "Back");
            Assert.IsFalse(play.gameObject.activeInHierarchy);
            _story.Present(StorySection.Extra, 1, "Back");
            Assert.AreSame(play, _story.Playback);
            Assert.IsTrue(play.gameObject.activeInHierarchy);
        }

        [Test]
        public void BranchModalBlocksUnderlyingInputAndReopensAtFirstPage()
        {
            var choices = new (string, int)[] { ("A", -1), ("B", 1), ("C", 2), ("D", 3), ("E", 4), ("F", 9) };
            var results = new List<int>();
            void Open() => _ui.PushModal<BranchPanel, int>(Spec<BranchPanel>(),
                panel => panel.Present(choices), results.Add);
            Open();
            Assert.IsFalse(_story.GetComponent<CanvasGroup>().interactable);
            Assert.IsTrue(_branches.TryGetRect("Next", out var next));
            Assert.IsTrue(_branches.TryGetRect("Option", out var option));
            var first = option.GetComponent<Button>();
            Assert.IsFalse(first.interactable);
            next.GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(first.interactable);
            first.onClick.Invoke();
            Assert.AreSame(_story, _ui.TopPanel);
            Assert.IsTrue(_story.GetComponent<CanvasGroup>().interactable);
            Open();
            Assert.IsFalse(first.interactable);
            Assert.IsTrue(_ui.TryCancelModal());
            CollectionAssert.AreEqual(new[] { 9, -1 }, results);
        }

        [TestCase(1600, 900)]
        [TestCase(1200, 900)]
        [TestCase(2100, 900)]
        public void FitUsesAuthoredDimensions(int width, int height)
        {
            Assert.IsTrue(_story.TryGetRect("StoryFrame", out var frame));
            var parent = (RectTransform)frame.parent;
            parent.anchorMin = parent.anchorMax = Vector2.zero;
            parent.sizeDelta = new Vector2(width, height);
            frame.sizeDelta = new Vector2(1440, 900);
            YuzuUI.Fit(frame);
            Assert.AreEqual(Mathf.Min(width / 1440f, height / 900f), frame.localScale.x, .001f);
            Assert.AreEqual(frame.localScale.x, frame.localScale.y);
        }
    }
}
