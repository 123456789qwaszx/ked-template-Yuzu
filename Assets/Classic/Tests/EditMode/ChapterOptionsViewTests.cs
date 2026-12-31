using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Ked.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Ked.Samples.UI.Tests
{
    public sealed class ChapterOptionsViewTests
    {
        // 실제 CanvasGroup과 선택지 항목을 쓰고, 페이드 완료 시점만 테스트가 정한다.
        private sealed class Box : IChapterOptionsBoxView
        {
            public PlayOptionsBox View { get; }
            public RectTransform ItemContainer => View.ItemContainer;
            public AwaitableCompletionSource Fade { get; private set; }
            public CancellationToken FadeToken { get; private set; }

            public Box(PlayOptionsBox view) => View = view;
            public void PrepareHidden() => View.PrepareHidden();
            public void SetVisibleImmediate(bool visible) => View.SetVisibleImmediate(visible);
            public void SetInputEnabled(bool enabled) => View.SetInputEnabled(enabled);

            public Awaitable FadeInAsync(float duration, CancellationToken token)
            {
                View.SetVisibleImmediate(true);
                FadeToken = token;
                Fade = new AwaitableCompletionSource();
                return Fade.Awaitable;
            }
        }

        private GameObject _root;
        private Box _box;
        private ChapterOptionsView _choices;
        private IReadOnlyList<ResolvedOption> _options;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Choices", typeof(RectTransform), typeof(CanvasGroup));
            var items = (RectTransform)new GameObject("Items", typeof(RectTransform)).transform;
            items.SetParent(_root.transform, false);
            var item = new GameObject("Option", typeof(RectTransform), typeof(CustomOptionItem));
            item.transform.SetParent(_root.transform, false);
            item.SetActive(false);
            _box = new Box(new PlayOptionsBox((RectTransform)_root.transform, _root.GetComponent<CanvasGroup>(), items));
            _choices = new ChapterOptionsView(_box, item.GetComponent<CustomOptionItem>());

            var stats = Array.Empty<StatDefinition>();
            var nodes = new[]
            {
                new EpisodeNode("start", "Start", "start",
                    new[] { EpisodeOption.Choice("A", "left"), EpisodeOption.Choice("B", "right") }),
                new EpisodeNode("left", "A", "left"),
                new EpisodeNode("right", "B", "right")
            };
            var chapter = new ChapterDefinition("test", "Test", "start", stats, nodes);
            _options = ChapterTransition.Resolve(chapter, ChapterState.CreateInitial(stats, "start")).Options;
        }

        [TearDown]
        public void TearDown()
        {
            _choices?.Cancel();
            Object.DestroyImmediate(_root);
        }

        [Test]
        public void VisibilityNeverEnablesInputAndHidingReleasesIt()
        {
            var group = _box.View.Group;
            _box.SetInputEnabled(true);
            Assert.IsFalse(group.interactable);
            _box.SetVisibleImmediate(true);
            Assert.AreEqual(1f, group.alpha);
            Assert.IsFalse(group.interactable || group.blocksRaycasts);
            _box.SetInputEnabled(true);
            Assert.IsTrue(group.interactable && group.blocksRaycasts);
            _box.SetVisibleImmediate(false);
            _box.SetVisibleImmediate(true);
            Assert.IsFalse(group.interactable || group.blocksRaycasts);
        }

        [Test]
        public void PreviewKeepsAuthoredPositionAndNeverAcceptsSubmit()
        {
            var start = new Vector2(22, -35);
            _box.View.Root.anchoredPosition = start;
            Assert.IsTrue(_choices.ShowPreview(_options));
            Assert.IsTrue(_box.View.IsShowing);
            Assert.AreEqual(start, _box.View.Root.anchoredPosition);
            Assert.IsFalse(_box.View.Group.blocksRaycasts);
            var items = _box.ItemContainer.GetComponentsInChildren<CustomOptionItem>();
            Assert.AreEqual(2, items.Length);
            foreach (var item in items)
            {
                Assert.IsFalse(item.IsInteractable());
                item.Submitted += _ => Assert.Fail("Preview accepted input.");
                item.OnSubmit(null);
            }
            _choices.HidePreview();
            Assert.IsFalse(_box.View.IsShowing);
            Assert.AreEqual(0, _box.ItemContainer.childCount);
        }

        [Test]
        public void ChoiceUsesOneButtonConfirmationAndRejectsBlockedOrRepeatedSubmit()
        {
            _box.SetVisibleImmediate(true);
            var item = new GameObject("Choice", typeof(RectTransform), typeof(CustomOptionItem))
                .GetComponent<CustomOptionItem>();
            item.transform.SetParent(_box.ItemContainer, false);
            int clicks = 0, decisions = 0;
            item.onClick.AddListener(() => clicks++);
            item.Submitted += _ => decisions++;
            item.Bind("A", true);
            item.OnSubmit(null);
            Assert.AreEqual(0, clicks);
            _box.SetInputEnabled(true);
            item.Bind("Locked", false);
            item.OnSubmit(null);
            Assert.AreEqual(0, clicks);
            item.Bind("B", true);
            item.OnSubmit(null);
            item.OnSubmit(null);
            Assert.AreEqual(1, clicks);
            Assert.AreEqual(1, decisions);
        }

        [UnityTest]
        public IEnumerator CancelDuringFadeAndReenterWithoutClosingTheNextChoice()
        {
            _choices.ShowPreview(_options);
            var previous = _choices.ShowAsync(_options, 0);
            var previousFade = _box.Fade;
            var token = _box.FadeToken;
            Assert.IsFalse(_box.View.Group.interactable);
            _choices.Cancel();
            Assert.IsTrue(token.IsCancellationRequested);
            var current = _choices.ShowAsync(_options, 0);
            Assert.IsFalse(_choices.ShowPreview(_options));
            _choices.HidePreview();
            previousFade.SetResult();
            Assert.IsTrue(_box.View.IsShowing);
            Assert.IsFalse(_box.View.Group.interactable);
            Assert.AreEqual(2, _box.ItemContainer.childCount);
            _box.Fade.SetResult();
            var items = _box.ItemContainer.GetComponentsInChildren<CustomOptionItem>();
            Assert.IsTrue(items[1].IsInteractable());
            items[1].OnSubmit(null);
            items[0].OnSubmit(null);
            for (int i = 0; i < 60 && (!current.IsCompleted || !previous.IsCompleted); i++)
                yield return null;
            Assert.IsTrue(previous.IsCanceled);
            Assert.IsTrue(current.IsCompleted);
            Assert.AreEqual(1, current.Result);
            Assert.IsFalse(_box.View.IsShowing);
            Assert.AreEqual(0, _box.ItemContainer.childCount);
        }
    }
}
