using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace UIPresentationFlow.Tests
{
    public sealed class PopupPlacementTests
    {
        private RectTransform _area;

        [SetUp]
        public void SetUp()
        {
            _area = RectUnder(null, 320, 240);
            _area.pivot = Vector2.zero;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_area.gameObject);

        private static RectTransform RectUnder(RectTransform parent, float width, float height)
        {
            var rect = (RectTransform)new GameObject("Rect", typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        [TestCase(0, 0, 12, 28, true)]
        [TestCase(300, 210, 208, 142, false)]
        [TestCase(150, 140, 110, 168, true)]
        public void FitsInsideMarginsAndFlipsAtTop(float x, float y, float left, float bottom, bool expectedAbove)
        {
            var result = PopupPlacement.Resolve(_area.rect, new Rect(x, y, 20, 20),
                new Vector2(100, 60), 8, 12, out bool above);
            Assert.AreEqual(expectedAbove, above);
            Assert.AreEqual(new Rect(left, bottom, 100, 60), result);
        }

        [Test]
        public void ChoosesRoomierSideAndCentersOversizedWidthWithoutScaling()
        {
            var result = PopupPlacement.Resolve(_area.rect, new Rect(240, 130, 20, 20),
                new Vector2(400, 160), 8, 12, out bool above);
            Assert.IsFalse(above);
            Assert.AreEqual(new Rect(-40, 12, 400, 160), result);
        }

        [Test]
        public void ScaledTriggerKeepsPointerAlignedWhenFrameIsClampedAndParentResizes()
        {
            _area.sizeDelta = new Vector2(1920, 1080);
            _area.localScale = Vector3.one * .75f;
            var trigger = RectUnder(_area, 100, 52);
            trigger.localScale = Vector3.one * .84f;
            trigger.anchoredPosition = new Vector2(1662, -1036);
            var layer = RectUnder(_area, 0, 0);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.pivot = Vector2.one * .5f;
            var frame = RectUnder(layer, 556, 211);
            var pointer = RectUnder(layer, 24, 24);
            pointer.pivot = Vector2.one * .5f;
            pointer.localRotation = Quaternion.Euler(0, 0, -90);
            var placement = new PopupPlacement();
            Assert.IsTrue(placement.Place(frame, trigger, 35, 12, pointer, 6));
            Assert.That(frame.anchoredPosition.x, Is.EqualTo(1352).Within(.001f));
            Assert.That(frame.anchoredPosition.y, Is.EqualTo(-790).Within(.001f));
            Assert.That(pointer.anchoredPosition.x, Is.EqualTo(1704).Within(.001f));
            Assert.That(pointer.anchoredPosition.y, Is.EqualTo(-1007).Within(.001f));

            _area.sizeDelta = new Vector2(1760, 1080);
            placement.Place(frame, trigger, 35, 12, pointer, 6);
            Assert.That(frame.anchoredPosition.x, Is.EqualTo(1192).Within(.001f));
            Assert.That(pointer.anchoredPosition.x, Is.EqualTo(1704).Within(.001f));
            Assert.AreEqual(Vector2.up, frame.pivot);
        }

        [Test]
        public void TooltipTracksOwnerAndIgnoresExitFromPreviousRow()
        {
            var first = RectUnder(_area, 40, 20);
            var second = RectUnder(_area, 40, 20);
            var tip = RectUnder(_area, 80, 30);
            var background = tip.gameObject.AddComponent<Image>();
            var icon = RectUnder(tip, 20, 20).gameObject.AddComponent<Image>();
            var tooltip = new RowTooltip(tip, null, 5);
            tip.gameObject.SetActive(false);
            tooltip.Show(first, "A");
            Assert.IsTrue(tip.gameObject.activeSelf);
            Assert.IsFalse(background.raycastTarget);
            Assert.IsFalse(icon.raycastTarget);
            Assert.AreEqual(-25, tip.anchoredPosition.y);
            tooltip.Show(second, "B", .2f);
            tooltip.Hide(first);
            tooltip.Tick(.1f);
            Assert.IsFalse(tip.gameObject.activeSelf);
            tooltip.Tick(.1f);
            Assert.IsTrue(tip.gameObject.activeSelf);
            second.anchoredPosition = new Vector2(200, -150);
            tooltip.Tick(0);
            Assert.AreEqual(new Vector2(180, -115), tip.anchoredPosition);
            second.gameObject.SetActive(false);
            tooltip.Tick(0);
            Assert.IsFalse(tip.gameObject.activeSelf);
        }

        [Test]
        public void HidingPendingTooltipCancelsReveal()
        {
            var owner = RectUnder(_area, 40, 20);
            var tip = RectUnder(_area, 80, 30);
            var tooltip = new RowTooltip(tip, null, 5);
            tooltip.Show(owner, "A", .2f);
            tooltip.Hide(owner);
            tooltip.Tick(1);
            Assert.IsFalse(tip.gameObject.activeSelf);
        }
    }
}
