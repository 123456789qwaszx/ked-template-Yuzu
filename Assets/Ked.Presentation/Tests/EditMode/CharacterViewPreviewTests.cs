using System.Linq;
using Ked.Presentation.Core;
using NUnit.Framework;

namespace Ked.Presentation.Tests
{
    public sealed class CharacterViewPreviewTests
    {
        private static LinePreviewSession.Batch Preview(params string[] commands)
        {
            string script = "title: Preview\n---\n" +
                string.Concat(commands.Select(c => $"<<at start {c}>>\n")) +
                "하나: 안녕하세요. #portrait #line:sample\n===\n";
            var episode = EpisodeScriptReader.Read(script, "test.yarn").Single();
            Assert.IsTrue(episode.IsBaked, string.Join("\n", episode.Refusals));
            var anchor = episode.Lines.Single().Anchors.Single(a => a.Kind == LineAnchorKind.Start);
            var bridge = new StageCommandBridge(null);
            bridge.Bind(new PresentationStage(), null);
            var track = new InlineCommandTrack(bridge, null, null, null, null);
            var batch = track.ReadPreviewAnchor(anchor);
            Assert.IsFalse(batch.Partial);
            return batch;
        }

        [Test]
        public void SameAnchorPreservesWindowMotionViewsAndWaitOrder()
        {
            var batch = Preview("actor_move Main 0u 2u 12fr linear", "cutin_open stage01 panel",
                "cutin_view stage01 c1 face 1.2", "pause 0.5s", "voice sample",
                "portrait_view Portrait c1 bust 0.8", "stage_mask_reset", "cutin_close stage01");
            var cues = batch.Cues;
            Assert.AreEqual(7, cues.Count);
            Assert.IsInstanceOf<ActorMotionCommandSpec>(cues[0].Spec);
            Assert.IsInstanceOf<CutInOpenCommandSpec>(cues[1].Spec);
            var cut = ((CharacterViewCommandSpec)cues[2].Spec).View;
            Assert.AreEqual("stage01", cut.Id);
            Assert.AreEqual("c1", cut.Slot);
            Assert.AreEqual(1.2f, cut.Zoom);
            Assert.IsNull(cues[3].Spec);
            Assert.AreEqual(.5f, cues[3].Wait);
            var portrait = ((CharacterViewCommandSpec)cues[4].Spec).View;
            Assert.AreEqual("Portrait", portrait.Id);
            Assert.AreEqual(CharacterFocusPreset.Bust, portrait.Focus);
            Assert.IsInstanceOf<StageMaskClearCommandSpec>(cues[5].Spec);
            Assert.IsInstanceOf<CutInCloseCommandSpec>(cues[6].Spec);
        }

        [Test]
        public void OneActorCanDriveBothFramesFromTheSameStartAnchor()
        {
            var batch = Preview("slot c1 stage00", "cast c1 hana a 01", "fade_in c1 0fr",
                "cutin_open stage01 panel 8u 1u 1", "cutin_view stage01 c1 face 1.2",
                "portrait_view Portrait c1 bust 0.8");
            Assert.AreEqual(1, batch.Cues.Count(c => c.Spec is SetupCharRigCommandSpec));
            Assert.AreEqual(1, batch.Cues.Count(c => c.Spec is CastCharacterCommandSpec));
            var views = batch.Cues.Select(c => c.Spec).OfType<CharacterViewCommandSpec>().ToList();
            Assert.AreEqual(2, views.Count);
            Assert.IsTrue(views.All(v => v.View.Slot == "c1"));
        }

        [Test]
        public void StudioSlotAndItsPerformanceRemainAvailableToTheTargetLine()
        {
            var batch = Preview("portrait hana a 01", "mirror portrait left",
                "portrait_view Portrait off", "portrait_close");
            Assert.That(batch.Cues.Any(c => c.Spec is MirrorCharacterCommandSpecCharR));
            Assert.That(batch.Cues.Any(c => c.Spec is CharacterViewCommandSpec view && view.View.IsClear));
            Assert.That(batch.Cues.Any(c => c.Spec is SetupCharRigCommandSpec rig &&
                rig.stage == StageRoles.StudioStageKey && rig.roleKey == StageRoles.PortraitSlotKey));
        }
    }
}
