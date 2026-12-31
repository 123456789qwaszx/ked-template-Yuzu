using System;
using System.Collections.Generic;
using System.Linq;
using Ked.Presentation.Core;
using Ked.Presentation.Preview;
using NUnit.Framework;

namespace Ked.Presentation.Tests
{
    public sealed class CharacterViewStateTests
    {
        private static StageCommand Cmd(string name, params string[] args) => new(name, args);

        // 런타임의 노드 정의만 읽는다. Unity 오브젝트 없이 같은 리그를 접고 시간 평가한다.
        private static StageReducerTuning Tuning()
        {
            var rig = new RigSchemaRigDto
            {
                rigKind = "character",
                nodes = CharacterRigSchema.Nodes.Select(node => new RigSchemaNodeDto
                {
                    id = node.Id.ToString(), parent = node.Parent?.ToString() ?? "",
                    anchoredPosition = new(), anchorMin = new(), anchorMax = new() { x = 1, y = 1 },
                    pivot = new() { x = .5f, y = node.NeedsBottomPivot ? 0 : .5f }, sizeDelta = new(),
                    localScale = new() { x = 1, y = 1, z = 1 }, localEulerAngles = new(),
                    hasCanvasGroup = node.NeedsCanvasGroup, canvasGroupAlpha = node.InitialCanvasGroupAlpha
                }).ToList()
            };
            return new StageReducerTuning
            {
                BaseResolution = new Vec2(1920, 1080),
                ReferenceStageWidth = 1920,
                RigSchemas = new() { rigs = new List<RigSchemaRigDto> { rig } },
                RoleAnchors = new() { entries = new() },
                PortraitDimensions = new()
                {
                    entries = new()
                    {
                        new() { character = "hana", variant = "a", emotion = "01", width = 400, height = 1080 },
                        new() { character = "hana", variant = "a", emotion = "02", width = 420, height = 1080 },
                    }
                }
            };
        }

        private static StageState Fold(params StageCommand[] commands)
        {
            var tuning = Tuning();
            var state = StageReducer.ApplyAll(StageReducer.CreateInitialState(tuning), commands, tuning);
            Assert.IsEmpty(state.Unhandled, string.Join("\n", state.Unhandled));
            return state;
        }

        [Test]
        public void TwoIndependentViewsShareOnePerformance()
        {
            var state = Fold(Cmd("slot", "A"), Cmd("cast", "A", "hana"), Cmd("cutin_open", "stage01", "panel"),
                Cmd("cutin_view", "Stage01", "A", "face", "1.5", "1u", "-2u"),
                Cmd("portrait_view", "Stage01", "A", "bust"), Cmd("face_swap", "hana", "2"));
            Assert.AreEqual(1, state.Slots.Count);
            Assert.AreEqual("02", state.GetEmotion("A"));
            Assert.That(state.TryGetCharacterView(true, "stage01", out var cut));
            Assert.That(state.TryGetCharacterView(false, "Stage01", out var portrait));
            Assert.IsFalse(state.TryGetCharacterView(false, "stage01", out _));
            Assert.AreEqual("A", cut.Slot);
            Assert.AreEqual(cut.Slot, portrait.Slot);
            Assert.AreEqual(CharacterFocusPreset.Face, cut.Focus);
            Assert.AreEqual(CharacterFocusPreset.Bust, portrait.Focus);
            Assert.AreEqual(new Vec2(40, -80), cut.Offset);
            Assert.AreEqual(1.5f, cut.Zoom);
            Assert.AreEqual(1, portrait.Zoom);
            var copy = state.Clone();
            Assert.IsTrue(StageStateComparer.Compare(state, copy).IsEquivalent);
            copy.ClearCharacterView(true, "stage01");
            Assert.IsFalse(StageStateComparer.Compare(state, copy).IsEquivalent);
            Assert.AreEqual(1, state.CutInViews.Count);
            var closed = StageReducer.Apply(state, Cmd("cutin_close", "stage01"), Tuning());
            Assert.IsTrue(closed.HasSlot("A"));
            Assert.IsEmpty(closed.CutInViews);
            Assert.AreEqual(1, closed.PortraitViews.Count);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void MainOwnsTheCharacterNameRegardlessOfCastOrder(bool mainFirst)
        {
            string first = mainFirst ? "A" : "B";
            string next = mainFirst ? "B" : "A";
            var state = Fold(Cmd("slot", "A"), Cmd("slot", "B", "stage01"),
                Cmd("cast", first, "hana"), Cmd("cast", next, "hana"), Cmd("face", "hana", "02"));
            Assert.AreEqual("01", state.GetEmotion("B"));
            Assert.AreEqual("02", state.GetEmotion("A"));
            Assert.IsTrue(state.TryGetCharacter("B", out _));
            state.RemoveSlot("B");
            Assert.That(state.TryResolveSlot("hana", out var key));
            Assert.AreEqual("A", key);
        }

        [Test]
        public void PortraitIsASeparateSubjectOutsideMain()
        {
            var history = new[] { Cmd("slot", "A"), Cmd("cast", "A", "hana"), Cmd("portrait", "hana") };
            var timeline = new StageTimeline(Tuning(), history, new[]
            {
                new StageCue(Cmd("face", "portrait", "02"), .1f, 0),
                new StageCue(Cmd("portrait_close"), .2f, 0),
                new StageCue(Cmd("portrait", "hana"), .3f, 0)
            });
            var frame = timeline.Sample(.1);
            Assert.IsEmpty(frame.State.Unhandled, string.Join("\n", frame.State.Unhandled));
            Assert.AreEqual("02", frame.StudioPortrait.Sprite);
            Assert.AreEqual("01", frame.Slots.Single().Sprite);
            Assert.AreEqual("A", frame.Slots.Single().Id);
            Assert.AreEqual(0, timeline.Sample(.2).StudioPortrait.Alpha);
            Assert.AreEqual("01", timeline.Sample(.3).StudioPortrait.Sprite);
            Assert.AreEqual(1, timeline.Sample(.1).StudioPortrait.Alpha);
        }

        [Test]
        public void MainCameraDoesNotPanAnOverlayAndClosingCancelsItsMotion()
        {
            var timeline = new StageTimeline(Tuning(), new[]
            {
                Cmd("slot", "A"), Cmd("slot", "B", "stage01"), Cmd("cutin_open", "stage01", "panel")
            }, new[]
            {
                new StageCue(Cmd("shot_pan", "2u", "1u"), .1f, 0),
                new StageCue(Cmd("place", "B", "1u", "0u"), .2f, 1),
                new StageCue(Cmd("cutin_close", "stage01"), .3f, 0)
            });
            Vec2 Corner(string id, double time) => timeline.Sample(time).Slots.Single(x => x.Id == id).TopLeft;
            Assert.AreNotEqual(Corner("A", 0), Corner("A", .1));
            Assert.AreEqual(Corner("B", 0), Corner("B", .1));
            Assert.AreEqual("A", timeline.Sample(.4).Slots.Single().Id);
        }

        [Test]
        public void SharedSourceCanBeRemovedAndReturnedWithoutRebinding()
        {
            var view = Fold(Cmd("slot", "B", "stage01"), Cmd("cutin_open", "stage01", "panel"),
                Cmd("portrait_view", "Left", "B"), Cmd("cutin_view", "stage01", "B"),
                Cmd("insert_close", "stage01"));
            Assert.IsEmpty(view.CutInViews);
            Assert.IsFalse(view.HasSlot("B"));
            Assert.AreEqual("B", view.PortraitViews["Left"].Slot);
            var invalid = StageReducer.Apply(view, Cmd("cutin_view", "stage01", "B"), Tuning());
            Assert.AreEqual(1, invalid.Unhandled.Count);
            var returned = StageReducer.Apply(view, Cmd("slot", "B"), Tuning());
            Assert.IsTrue(returned.HasSlot(returned.PortraitViews["Left"].Slot));
            Assert.IsEmpty(returned.CutInViews);
        }

        [Test]
        public void ReleaseAndOffOnlyAffectTheSpecifiedFrame()
        {
            var state = Fold(Cmd("portrait_view", "Left", "A"), Cmd("portrait_view", "Right", "A"),
                Cmd("portrait_view", "Other", "A"), Cmd("printer_release", "Left"),
                Cmd("printer_spawn", "Left", "Portrait"), Cmd("portrait_view", "Right", "off"));
            CollectionAssert.AreEquivalent(new[] { "Other" }, state.PortraitViews.Keys);
        }

        [Test]
        public void TimelineRestoresViewHistoryInBothDirections()
        {
            var cues = new[]
            {
                new StageCue(Cmd("cutin_open", "stage01", "panel"), 0, 0),
                new StageCue(Cmd("cutin_view", "stage01", "A"), .1f, 0),
                new StageCue(Cmd("cutin_view", "stage01", "A", "bust"), .2f, 0),
                new StageCue(Cmd("cutin_close", "stage01"), .3f, 0)
            };
            var timeline = new StageTimeline(Tuning(), Array.Empty<StageCommand>(), cues);
            Assert.AreEqual(CharacterFocusPreset.Bust, timeline.Sample(.2).State.CutInViews["stage01"].Focus);
            Assert.IsEmpty(timeline.Sample(.4).State.CutInViews);
            Assert.AreEqual(CharacterFocusPreset.Face, timeline.Sample(.1).State.CutInViews["stage01"].Focus);
            var changes = new StageTimeline.Inspector(Tuning()).ReadLine(cues);
            Assert.AreEqual("cutin:stage01:view", changes[1].Channels.Single());
            Assert.AreEqual(CharacterFocusPreset.Face, changes[2].Before.CutInViews["stage01"].Focus);
        }

        [Test]
        public void ScriptRoundTripKeepsOriginalSlotIds()
        {
            const string script = "<<at start cutin_view stage01 Side-A face 2 1u -1u>>\n" +
                "<<at start portrait_view Upper Side-A bust>>\n" +
                "<<at end portrait_view Upper off>>\nText #line:text";
            string source = KedScript.Format(script);
            StringAssert.Contains("cutin.view stage01 Side-A", source);
            StringAssert.Contains("portrait.view Upper", source);
            Assert.AreEqual(script, KedScript.Compile(source));
        }

        [TestCase("stage00", "A", "Face", "1")]
        [TestCase("Studio", "A", "Face", "1")]
        [TestCase("stage01", "A", "0", "1")]
        [TestCase("stage01", "A", "Face", "NaN")]
        [TestCase("stage01", "A", "Face", "0")]
        [TestCase("stage01", "off", "Face", "1")]
        public void RejectInvalidView(string id, string slot, string focus, string zoom)
        {
            Assert.IsFalse(CharacterViewSpec.TryParse(Cmd("cutin_view", id, slot, focus, zoom),
                1920, out _, out var reason));
            Assert.IsNotEmpty(reason);
        }
    }
}
