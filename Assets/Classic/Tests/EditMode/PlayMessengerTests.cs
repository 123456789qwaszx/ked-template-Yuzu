using Ked.Samples.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Classic.Tests
{
    public sealed class PlayMessengerTests
    {
        private GameObject _parent;
        private PlayMessengerPanel _panel;
        private ScrollRect _scroll;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("Phone test", typeof(RectTransform), typeof(Canvas));
            var host = new GameObject("Play", typeof(RectTransform));
            host.SetActive(false);
            host.transform.SetParent(_parent.transform, false);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Classic/UI/Screens/Play/Prefabs/PlayScreen.prefab");
            _panel = Object.Instantiate(source, host.transform, false).GetComponent<PlayScreen>().Messenger;
            var root = (RectTransform)_panel.Group.transform;
            root.SetParent(_parent.transform, false);
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.sizeDelta = new Vector2(1920, 1080);
            _scroll = root.GetComponentInChildren<ScrollRect>(true);
            _panel.SetVisibleImmediate(true);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_parent);

        [Test]
        public void InstantLongBubbleCanBeScrolledAndReflowsOnScale()
        {
            var message = new PlayMessengerBubble
            {
                instant = true, typingSeconds = 5f, text = new string('X', 1200)
            };
            _panel.Render(default, new[] { message }, true);
            Assert.IsFalse(_panel.IsRevealing);
            var row = _scroll.content.GetComponentInChildren<PlayMessengerRow>();
            Assert.AreEqual(message.text, row.Text.text);
            float height = row.Root.rect.height;
            Assert.Greater(height, _scroll.viewport.rect.height);
            Assert.AreEqual(_scroll.content.rect.height - _scroll.viewport.rect.height,
                _scroll.content.anchoredPosition.y, .1f);
            // 화면에 보이더라도 현재 대사를 담당하는 창에만 스크롤 입력을 준다.
            Assert.IsFalse(_panel.Group.blocksRaycasts);
            _panel.AllowInput(true);
            Assert.IsTrue(_panel.Group.blocksRaycasts);
            _panel.AllowInput(false);
            Assert.IsFalse(_panel.Group.blocksRaycasts);
            _panel.SetTextScale(1.4f);
            Assert.Greater(row.Root.rect.height, height);
            _panel.AllowInput(true);
            _panel.Render(default, new[] { new PlayMessengerBubble { text = "Hi" } }, false);
            Assert.IsFalse(_panel.Group.blocksRaycasts);
            Assert.AreEqual(0f, _scroll.content.anchoredPosition.y);
        }

        [Test]
        public void ReusedIncomingBubbleRestoresItsTemplateColors()
        {
            var template = _panel.Group.GetComponentInChildren<PlayMessengerRow>(true);
            template.Text.color = Color.green;
            template.Balloon.color = Color.black;
            _panel.Render(default, new[] { new PlayMessengerBubble { mine = true, text = "A" } }, false);
            var row = _scroll.content.GetComponentInChildren<PlayMessengerRow>();
            Assert.AreNotEqual(template.Text.color, row.Text.color);
            _panel.Render(default, new[] { new PlayMessengerBubble { text = "B" } }, false);
            Assert.AreEqual(template.Text.color, row.Text.color);
            Assert.AreEqual(template.Balloon.color, row.Balloon.color);
        }

        [Test]
        public void MissingStickerFallsBackToKeyAndReusesRow()
        {
            _panel.PictureResolver = _ => null;
            var sticker = new PlayMessengerBubble { kind = PlayMessengerKind.Sticker, imageKey = "missing" };
            _panel.Render(default, new[] { sticker }, false);
            var row = _scroll.content.GetComponentInChildren<PlayMessengerRow>();
            Assert.AreEqual("missing", row.Text.text);
            Assert.IsFalse(row.Picture.enabled);
            _panel.Render(default, new[] { new PlayMessengerBubble { kind = PlayMessengerKind.System, text = "OK" } }, false);
            Assert.AreEqual("OK", row.Text.text);
            Assert.IsFalse(row.Balloon.enabled);
        }
    }
}
