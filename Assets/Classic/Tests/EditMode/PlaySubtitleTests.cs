using Ked.Samples.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Classic.Tests
{
    public sealed class PlaySubtitleTests
    {
        private GameObject _canvas;
        private IPresentationDialogueBoxView _caption;
        private TMP_Text _line;
        private RectTransform _viewport;
        private PlayLineScroll _pages;
        private GameObject _next, _more, _thumb;

        [SetUp]
        public void SetUp()
        {
            _canvas = new GameObject("Subtitle test", typeof(RectTransform), typeof(Canvas));
            var prefab = AssetDatabase.LoadAssetAtPath<PlayScreen>(
                "Assets/Classic/UI/Screens/Play/Prefabs/PlayScreen.prefab");
            var screen = Object.Instantiate(prefab, _canvas.transform, false);
            var catalog = new PlayScreenAdapters(screen, null).Printers;
            Assert.IsTrue(catalog.TryGetPlaced("Subtitle", out _caption));
            var layouts = AssetDatabase.LoadAssetAtPath<DialogueSurfaceLayoutPresetDBSO>(
                "Assets/Classic/Settings/KedSurfaceLayoutPresetDB.asset");
            var kind = ((IPresentationPrinterLayout)_caption).DefaultKind;
            Assert.AreEqual(DialogueBoxKind.Caption, kind);
            var layout = layouts.FindByKind(kind);
            Assert.IsTrue(layout.nameInLine);
            _caption.ApplySurfaceLayout(layout);
            _caption.SetVisibleImmediate(true);

            var root = ((IPresentationActorView)_caption).ActorRoot;
            _line = _caption.GetLineText();
            _viewport = (RectTransform)_line.transform.parent;
            _pages = root.GetComponentInChildren<PlayLineScroll>(true);
            Assert.IsNotNull(_pages);
            _pages.AllowInput(true);
            _next = root.Find("NextMarker").gameObject;
            _more = _viewport.Find("DialogueMoreMarker").gameObject;
            _thumb = _viewport.Find("DialogueScrollThumb").gameObject;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_canvas);

        // 자막은 표면이 화자까지 합친 한 줄을 보낸다. 완료되면 남은 면이 있는 동안만 더 보기 표시를 쓴다.
        private void Show(string text)
        {
            _caption.PrimeText(text, "", false);
            _line.maxVisibleCharacters = int.MaxValue;
            _pages.SetCompleted(true);
        }

        [Test]
        public void ShortCaptionKeepsItsCenteredBaselineAndPassesClicksThrough()
        {
            const string text = "하나 : 안녕";
            Show(text);
            Assert.IsNull(_caption.GetNameText());
            Assert.AreEqual(text, _line.text);
            Assert.AreEqual(30f, _line.fontSize);
            Assert.AreEqual(TextAlignmentOptions.Center, _line.alignment);
            Assert.AreEqual(1400f, _viewport.rect.width, .01f);
            Assert.AreEqual(60f, _viewport.rect.height, .01f);
            Assert.AreEqual(0f, _viewport.localPosition.x, .01f);
            Assert.AreEqual(80f, _viewport.localPosition.y, .01f);
            var marker = (RectTransform)_next.transform;
            Assert.Greater(marker.localPosition.x + marker.rect.xMin, _viewport.rect.xMax);
            Assert.AreEqual(_viewport.localPosition.y, marker.localPosition.y, .01f);
            Assert.IsFalse(_line.raycastTarget);
            Assert.IsFalse(_pages.gameObject.activeSelf);
            Assert.IsFalse(_more.activeSelf);
            Assert.IsFalse(_thumb.activeSelf);
            Assert.IsTrue(_next.activeSelf);
        }

        [Test]
        public void EnlargingALongCaptionPreservesThePageAndTheNextLineResetsIt()
        {
            const string text = "하나 : First line\nSecond line\nThird line\nFourth line\nLast line";
            Show(text);
            Assert.IsTrue(_pages.IsOverflowing);
            Assert.IsTrue(_pages.gameObject.activeSelf);
            Assert.IsTrue(_pages.GetComponent<Image>().raycastTarget);
            Assert.IsTrue(_pages.GetComponent<CanvasGroup>().ignoreParentGroups);
            Assert.IsTrue(_more.activeSelf);
            Assert.IsTrue(_thumb.activeSelf);
            Assert.IsFalse(_next.activeSelf);
            Assert.IsTrue(_pages.Turn(1));
            int anchor = _pages.Anchor;
            Assert.Greater(anchor, 0);
            _pages.Fit(_line.fontSize * KedSettingRanges.MaxTextScale, anchor);
            Assert.AreEqual(anchor, _pages.Anchor);
            Assert.LessOrEqual(_pages.FirstCharacter, anchor);
            Assert.AreEqual(text, _line.text);
            int count = _pages.PageCount;
            for (int i = _pages.Page + 1; i < count; i++)
                Assert.IsTrue(_pages.Turn(1));
            Assert.IsFalse(_more.activeSelf);
            Assert.IsTrue(_next.activeSelf);
            Assert.IsTrue(_pages.Turn(-1));
            Assert.IsFalse(_next.activeSelf);
            _pages.AllowInput(false);
            Assert.IsFalse(_pages.gameObject.activeSelf);
            _pages.AllowInput(true);
            Show("짧은 자막");
            Assert.AreEqual(0, _pages.Page);
            Assert.IsFalse(_pages.IsOverflowing);
            Assert.IsFalse(_pages.gameObject.activeSelf);
            Assert.IsTrue(_next.activeSelf);
        }
    }
}
