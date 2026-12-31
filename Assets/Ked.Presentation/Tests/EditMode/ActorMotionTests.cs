using System;
using Ked.Presentation.Core;
using Ked.Presentation.Preview;
using NUnit.Framework;

namespace Ked.Presentation.Tests
{
    public sealed class ActorMotionTests
    {
        private readonly StageReducerTuning _tuning = new()
        {
            ReferenceStageWidth = 1920,
            BaseResolution = new Vec2(1920, 1080)
        };

        private StageCue Motion(float at, string name, params string[] args)
        {
            Assert.IsTrue(StageCue.TryCreateActorMotion(new StageCommand(name, args), at,
                _tuning.ReferenceStageWidth, out var cue, out var reason), reason);
            return cue;
        }

        private StageTimeline Timeline(params StageCue[] cues) =>
            new(_tuning, Array.Empty<StageCommand>(), cues);

        [Test]
        public void ScriptRoundTripKeepsIdsAndAuthoredTimes()
        {
            const string program = "<<at start actor_move Main 0u 2u 12fr linear>>\n" +
                "<<at start actor_scale Phone 1.2>>\n" +
                "<<at start actor_rotate popup.photo -5>>\n" +
                "<<at start actor_alpha choice.Default .5>>\n" +
                "한 줄 #line:actor";
            var source = KedScript.Format(program);
            StringAssert.Contains("actor.move Main 0u 2u 12fr linear", source);
            Assert.AreEqual(program, KedScript.Compile(source));
        }

        [Test]
        public void SampleAndSeekUseReferenceUnitsAndIndependentChannels()
        {
            StageTimeline timeline = Timeline(
                Motion(0, "actor_move", "Main", "0u", "2u", "12fr", "linear"),
                Motion(0, "actor_rotate", "Main", "-30", "0.4s"),
                Motion(0, "actor_alpha", "Main", "0", "0.4s"),
                Motion(0, "actor_scale", "Main", "2", "0.4s"),
                Motion(0, "actor_scale", "Phone", "3", "0s"));
            foreach (var time in new[] { .2, 0, .4, .1, .2 })
            {
                var state = timeline.Sample(time).State;
                Assert.IsEmpty(state.Unhandled);
                var main = state.GetActorMotion("Main");
                Assert.That(main.Offset.Y, Is.EqualTo(200 * time).Within(.0001));
                Assert.That(main.Rotation, Is.EqualTo(-75 * time).Within(.0001));
                Assert.That(main.Scale, Is.EqualTo(1 + time / .4).Within(.0001));
                Assert.That(main.Alpha, Is.EqualTo(1 - time / .4).Within(.0001));
                Assert.AreEqual(3, state.GetActorMotion("Phone").Scale);
                Assert.AreEqual(ActorMotionState.Identity, state.GetActorMotion("main"));
            }
        }

        [Test]
        public void ReplacementTakesTheSampledValueAndInspectorShowsTheSameHistory()
        {
            var cues = new[]
            {
                Motion(0, "actor_move", "Main", "0u", "2u"),
                Motion(0, "actor_alpha", "Main", "0"),
                Motion(.2f, "actor_move", "Main", "0u", "-1u", "0.2", "InQuad")
            };
            var history = new StageTimeline.Inspector(_tuning).ReadLine(cues);
            var change = history[2];
            Assert.AreEqual(40, change.Before.GetActorMotion("Main").Offset.Y);
            Assert.AreEqual(-40, change.Goal.GetActorMotion("Main").Offset.Y);
            CollectionAssert.AreEqual(history[0].Channels, change.Channels);
            Assert.AreNotEqual(history[0].Channels[0], history[1].Channels[0]);

            var timeline = Timeline(cues);
            foreach (var time in new[] { .3, .4, .3 })
            {
                var motion = timeline.Sample(time).State.GetActorMotion("Main");
                Assert.That(motion.Offset.Y, Is.EqualTo(time == .3 ? 20 : -40).Within(.001));
                Assert.That(motion.Alpha, Is.EqualTo(time == .3 ? .25 : 0).Within(.001));
            }
        }

        [Test]
        public void ReusedIdHasNoWriterFromItsPreviousInstance()
        {
            var timeline = Timeline(
                Motion(0, "actor_scale", "Bubble1", "2", "1s"),
                new StageCue(new StageCommand("printer_release", new[] { "Bubble1" }), .2f, 0),
                new StageCue(new StageCommand("printer_spawn", new[] { "Bubble1", "Bubble" }), .3f, 0),
                Motion(.35f, "actor_alpha", "Bubble1", ".3", "0s"));
            Assert.IsFalse(timeline.Sample(.25).State.ActorMotions.ContainsKey("Bubble1"));
            var current = timeline.Sample(.9).State.GetActorMotion("Bubble1");
            Assert.AreEqual(1, current.Scale);
            Assert.AreEqual(.3f, current.Alpha);
        }

        [Test]
        public void PopupMotionIsIndependentOfPicturePositionAndEndsOnClose()
        {
            var open = new StageCommand("popup", new[] { "Photo", "photo01", "1u", "-1u", "1.5" });
            var timeline = Timeline(new StageCue(open, 0, 0),
                Motion(0, "actor_move", "popup.Photo", "0u", "2u", ".4s"),
                new StageCue(new StageCommand("popup_close", new[] { "Photo" }), .3f, 0),
                new StageCue(open, .4f, 0));
            var state = timeline.Sample(.2).State;
            Assert.IsEmpty(state.Unhandled);
            Assert.AreEqual(40, state.GetActorMotion("popup.photo").Offset.Y);
            Assert.AreEqual(ActorMotionState.Identity, timeline.Sample(.5).State.GetActorMotion("popup.photo"));
            Assert.IsTrue(timeline.Sample(.5).State.Popups["photo"].IsOpen);
        }

        [TestCase("actor_scale", "0", ".4s", "OutCubic")]
        [TestCase("actor_rotate", "NaN", ".4s", "OutCubic")]
        [TestCase("actor_alpha", "1.1", ".4s", "OutCubic")]
        [TestCase("actor_alpha", "0.5", "1fr", "1")]
        [TestCase("actor_alpha", "0.5", "NaN", "linear")]
        [TestCase("actor_move", "0u", "oops", ".4s")]
        public void InvalidArgumentsAreReportedAndNeverChangeState(string command, string x, string y, string z)
        {
            var cmd = new StageCommand(command, new[] { "Main", x, y, z });
            var initial = StageReducer.CreateInitialState(_tuning);
            var state = StageReducer.Apply(initial, cmd, _tuning);
            Assert.AreEqual(1, state.Unhandled.Count);
            Assert.IsEmpty(state.ActorMotions);
            Assert.IsEmpty(initial.Unhandled);
        }
    }
}
