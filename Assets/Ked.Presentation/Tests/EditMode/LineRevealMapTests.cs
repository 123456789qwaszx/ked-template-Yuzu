using System;
using System.Collections.Generic;
using Ked.Presentation.Core;
using NUnit.Framework;

namespace Ked.Presentation.Tests
{
    public sealed class LineRevealMapTests
    {
        [TestCase("")]
        [TestCase("나: ")]
        [TestCase("낯선 목소리 : ")]
        public void PrefixIsImmediateAndDoesNotMoveTheBodyAnchor(string prefix)
        {
            var map = new LineRevealMap(prefix + "가나", "가나");
            Assert.AreEqual(prefix.Length, map.FirstCharacter);
            Assert.AreEqual(0, map.BodyPosition(prefix.Length));
            Assert.AreEqual(1, map.BodyPosition(prefix.Length + 1));

            // 이름은 길어도 기다리지 않는다. 100ms 뒤 두 번째 글자 직전에 표지가 열린다.
            var delays = new double[prefix.Length + 2];
            for (int i = 0; i < prefix.Length; i++) delays[i] = 10;
            delays[prefix.Length] = .1;
            delays[prefix.Length + 1] = .2;
            CheckPreview(map, delays, 1, 99999, prefix.Length + 1, "start");
            CheckPreview(map, delays, 1, 100000, prefix.Length + 2, "start", "beat");
            CheckPreview(map, delays, 1, 300000, prefix.Length + 2, "start", "beat", "end");
        }

        [Test]
        public void SourceOffsetsDistinguishTmpCharactersFromUtf16AnchorPositions()
        {
            // 화면에는 이름, 콜론, 이모지, '가' 네 글자가 보인다.
            var map = new LineRevealMap("나:😀가", "😀가", new[] { 0, 1, 2, 4 });
            Assert.AreEqual(2, map.FirstCharacter);
            Assert.AreEqual(0, map.BodyPosition(2));
            Assert.AreEqual(2, map.BodyPosition(3));
            CheckPreview(map, new[] { 0d, 0d, .1, .2 }, 2, 100000, 4, "start", "beat");
        }

        [Test]
        public void MarkupInNameDoesNotIncreaseVisiblePrefix()
        {
            var map = new LineRevealMap("<b>나</b>: 가나", "가나", new[] { 3, 8, 9, 10, 11 });
            Assert.AreEqual(3, map.FirstCharacter);
            Assert.AreEqual(0, map.BodyPosition(3));
            Assert.AreEqual(1, map.BodyPosition(4));
        }

        [Test]
        public void InstantPrinterStillRunsRemainingAnchors()
        {
            CheckPreview(default, Array.Empty<double>(), 10, 0, 0, "start", "beat", "end");
        }

        private static void CheckPreview(LineRevealMap map, double[] delays, int beatAt, long timeUs,
            int visible, params string[] expected)
        {
            var opened = new List<string>();
            var anchors = new[]
            {
                new LineAnchor("start", LineAnchorKind.Start, 0),
                new LineAnchor("beat", LineAnchorKind.Text, beatAt),
                new LineAnchor("end", LineAnchorKind.End, LineBeatSchedule.LineEnd)
            };
            var preview = new LineTimePreview(timeUs, anchors, (anchor, _) => opened.Add(anchor.Name),
                _ => Assert.Fail("No stage commands"), _ => { });
            Assert.IsTrue(preview.RunToStart());
            int count = 0;
            preview.RunText(delays, next => count = next, map);
            Assert.AreEqual(visible, count);
            CollectionAssert.AreEqual(expected, opened);
        }
    }
}
