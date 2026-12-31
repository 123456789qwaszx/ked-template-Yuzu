using Ked.Samples.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Ked.Classic.Tests
{
    public sealed class PlayNovelTests
    {
        private GameObject _canvas;
        private TMP_Text _previous;
        private PlayStackPanel _panel;
        private RectTransform _next, _more;

        [SetUp]
        public void SetUp()
        {
            _canvas = new GameObject("Novel test", typeof(RectTransform), typeof(Canvas));
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Classic/UI/Screens/Play/Prefabs/PlayStackView.prefab");
            var view = Object.Instantiate(source, _canvas.transform, false).GetComponent<PlayStackView>();
            var root = (RectTransform)view.transform;
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.sizeDelta = new Vector2(1920, 1080);
            using var fields = new SerializedObject(view);
            T Read<T>(string field) where T : Object => (T)fields.FindProperty(field).objectReferenceValue;
            _previous = Read<TMP_Text>("stackPrevious");
            _next = Read<RectTransform>("stackNext");
            _more = Read<RectTransform>("stackMore");
            _next.name = "Next";
            _more.name = "More";
            _panel = new PlayStackPanel(root, view.GetComponent<CanvasGroup>(), _previous,
                Read<TMP_Text>("stackLine"), null, _next, _more, Read<RectTransform>("stackAccent"),
                fields.FindProperty("paragraphGap").floatValue);
            _panel.SetShown(true);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_canvas);

        [Test]
        public void RestoreAndClearPreserveSpacingAndOriginalText()
        {
            _previous.lineSpacing = 17f;
            const string first = "<size=130%>First</size>";
            _panel.Render(new[] { first }, "Second");
            _panel.Render(new[] { first, "Second" }, "Third");
            float top = _panel.Line.rectTransform.offsetMax.y;
            Assert.Less(top, 0f);
            _panel.Render(null, "First");
            Assert.AreEqual(string.Empty, _previous.text);
            _panel.Render(new[] { first, "Second" }, "Third");
            Assert.AreEqual(first + "\nSecond", _previous.text);
            Assert.AreEqual(17f, _previous.lineSpacing);
            Assert.AreEqual(top, _panel.Line.rectTransform.offsetMax.y, .01f);
        }

        [Test]
        public void LongLineKeepsAnchorWhenScaledAndOnlyFinalPageRemains()
        {
            const string text = "First<page><size=120%>Second</size>";
            _panel.Render(null, text);
            _panel.Pages.SetCompleted(true);
            Assert.IsTrue(_more.gameObject.activeSelf);
            Assert.IsTrue(_panel.Pages.Turn(1));
            Assert.IsTrue(_next.gameObject.activeSelf);
            int anchor = _panel.Pages.Anchor;
            _panel.SetTextScale(1.3f);
            Assert.AreEqual(anchor, _panel.Pages.Anchor);
            Assert.AreEqual(text, _panel.Line.text);
            _panel.Render(new[] { text }, "After");
            Assert.AreEqual(2, _previous.pageToDisplay);
            Assert.AreEqual(text, _previous.text);
            Assert.Less(_panel.Line.rectTransform.offsetMax.y, 0f);
        }
    }
}
