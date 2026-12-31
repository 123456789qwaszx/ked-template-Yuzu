using Ked.Presentation.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Ked.Presentation.Tests
{
    public sealed class CharacterViewIntegrationTests
    {
        private const string Id = "stage01";
        private RectTransform _mount;
        private CharacterFocusTuningDBSO _focus;
        private CutInPresetDBSO _panel;
        private StageMaskMotionPresetDBSO _transition;
        private StageRigRegistry _stages;
        private StageFrameRegistry _frames;
        private PresentationStage _stage;
        private CharacterRigRefs _actor;
        private Texture2D _texture;
        private Sprite _sprite;

        private sealed class Skip : ICommandCompressionPolicy
        {
            public bool ShouldCompress => true;
        }

        [SetUp]
        public void SetUp()
        {
            _mount = (RectTransform)new GameObject("Stage", typeof(RectTransform)).transform;
            _mount.sizeDelta = new Vector2(1920, 1080);
            _focus = ScriptableObject.CreateInstance<CharacterFocusTuningDBSO>();
            _panel = ScriptableObject.CreateInstance<CutInPresetDBSO>();
            _stage = new PresentationStage(_focus);
            _stages = new StageRigRegistry(new StageRigBuilder()) { OverlayMount = _mount };
            var main = _stages.Build(_mount, StageRoles.MainStageKey);
            _frames = new StageFrameRegistry(_stages, _stage.actorMotion, _stage.views);
            _stages.OverlayDestroying += overlay => _stage.RemoveOverlay(overlay.Space);

            var builder = new CharacterRigBuilder();
            var root = builder.BuildCharacterRigRoot();
            root.SetParent(main.RigMount, false);
            builder.BindRefsFromRoot(root, "", out _actor);
            _actor.StandIn(main.Space);
            _texture = new Texture2D(4, 4);
            _sprite = Sprite.Create(_texture, new Rect(0, 0, 4, 4), Vector2.zero);
            _actor.CharacterPortraitSprite_Image.sprite = _sprite;
            _actor.CharacterPortraitSprite_Root.GetComponent<CanvasGroup>().alpha = 1;
            _stage.characterRigs.Register("c1", _actor);
            _stage.castRegistry.CastCharRig("c1", "Yuzu");
        }

        [TearDown]
        public void TearDown()
        {
            _stage.views.Dispose();
            Object.DestroyImmediate(_mount.gameObject);
            Object.DestroyImmediate(_focus);
            Object.DestroyImmediate(_panel);
            if (_transition) Object.DestroyImmediate(_transition);
            Object.DestroyImmediate(_sprite);
            Object.DestroyImmediate(_texture);
        }

        private StageCutInSlot Open()
        {
            var slot = _frames.CutIn(Id);
            var center = new Vector2(200, -104);
            slot.SetPanel(_sprite, center, .5f);
            slot.SnapOpen(_panel, center, 1, null);
            return slot;
        }

        private void CheckOriginal()
        {
            Assert.IsTrue(_stage.characterRigs.TryGetRig("c1", out var original));
            Assert.AreSame(_actor, original);
            Assert.AreEqual("c1", CharacterRigResolver.ResolveSlotKey(_stage, "Yuzu"));
            Assert.AreSame(_stages.Get(StageRoles.MainStageKey).RigMount, original.RigRoot.parent);
        }

        [Test]
        public void ClosingOnlyReleasesTheCutInAndReopeningCannotInheritItsBinding()
        {
            var slot = Open();
            var view = new CharacterViewSpec(true, Id, "c1");
            // 같은 이름을 써도 대사창과 컷인은 독립적인 자리다.
            var frame = (RectTransform)new GameObject("Portrait", typeof(RectTransform)).transform;
            frame.SetParent(_mount, false);
            using var portrait = _stage.views.Register(false, Id, frame, () => true);
            Assert.IsTrue(_stage.views.Apply(new CharacterViewSpec(false, Id, "c1", CharacterFocusPreset.Bust)));
            Assert.IsTrue(_stage.views.Apply(view));
            _stage.views.Refresh();
            Assert.AreSame(_sprite, frame.GetComponentInChildren<Image>().sprite);
            Assert.AreEqual(2, _stages.All.Count);

            slot.SnapClose();
            Assert.AreEqual(1, _stages.All.Count);
            Assert.IsFalse(_stage.views.TryGet(true, Id, out _));
            Assert.IsFalse(_stage.views.Apply(view));
            Assert.IsTrue(_stage.views.TryGet(false, Id, out var retained));
            Assert.AreEqual(CharacterFocusPreset.Bust, retained.Focus);
            CheckOriginal();

            Assert.AreNotSame(slot, Open());
            Assert.IsFalse(_stage.views.TryGet(true, Id, out _));
            Assert.IsTrue(_stage.views.Apply(view));
            _frames.ResetAll();
            Assert.IsFalse(_stage.views.TryGet(true, Id, out _));
            Assert.IsFalse(_stage.views.Apply(view));
            Open();
            Assert.IsTrue(_stage.views.Apply(view));
            _stage.views.Reset();
            Assert.IsEmpty(_stage.views.ActiveViews);
            CheckOriginal();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StageMaskResetOnlyRemovesOuterTransition(bool allStages)
        {
            var slot = Open();
            Assert.IsTrue(_stage.views.Apply(new CharacterViewSpec(true, Id, "c1")));
            var overlay = _stages.Get(Id);
            var mask = overlay.Mask;
            int version = mask.Graphic.CustomQuadVersion;
            var panel = mask.transform.Find(StageCutInSlot.PanelNodeName(Id)).GetComponent<Image>();
            _transition = ScriptableObject.CreateInstance<StageMaskMotionPresetDBSO>();
            using var serialized = new SerializedObject(_transition);
            var entries = serialized.FindProperty("entries");
            entries.arraySize = 1;
            var entry = entries.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("key").stringValue = StageMaskMotionPresetDBSO.DefaultPresetKey;
            entry.FindPropertyRelative("kind").intValue = (int)StageMaskKind.HorizontalStrip;
            entry.FindPropertyRelative("stripHeightPixels").floatValue = 240;
            entry.FindPropertyRelative("fullVisibleOnComplete").boolValue = false;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var scope = new CommandRunScope(new Skip());
            var enter = new StageMaskMotionCommand(new StageMaskMotionCommandSpec { stage = Id }, _transition, _stages);
            Assert.IsFalse(enter.Execute(scope).MoveNext());
            var outer = overlay.Root.GetComponent<StageMaskSlot>();
            Assert.IsTrue(outer && outer.Mask.enabled);
            var reset = new StageMaskClearCommand(new StageMaskClearCommandSpec
                { stage = Id, allStages = allStages }, _stages);
            Assert.IsFalse(reset.Execute(scope).MoveNext());

            Assert.IsFalse(outer.Mask.enabled);
            Assert.IsTrue(mask.Mask.enabled && panel.enabled && slot.IsOpen);
            Assert.AreEqual(StageMaskKind.CustomQuad, mask.Graphic.Kind);
            Assert.AreEqual(version, mask.Graphic.CustomQuadVersion);
            Assert.AreSame(_sprite, panel.sprite);
            Assert.IsTrue(_stage.views.TryGet(true, Id, out _));
            CheckOriginal();
        }

        [Test]
        public void ReframingACutInMovesItsPictureAndKeepsTheSourceInPlace()
        {
            var slot = Open();
            var original = _actor.CharSlot_Track.anchoredPosition;
            Assert.IsTrue(_stage.views.Apply(new CharacterViewSpec(true, Id, "c1")));
            var frame = (RectTransform)_stages.Get(Id).MaskRoot.Find(Id + "_View");
            var projected = frame.GetComponentInChildren<Image>();
            Assert.AreSame(_sprite, projected.sprite);
            Assert.AreEqual(new Vector2(200, -104), frame.anchoredPosition);
            var center = new Vector2(-300, 140);
            slot.SetPanel(_sprite, center, .75f);
            slot.SnapOpen(_panel, center, 1.5f, null);
            _stage.views.Refresh();
            Assert.AreEqual(center, frame.anchoredPosition);
            Assert.AreEqual(_panel.panelSize * 1.5f, frame.rect.size);
            Assert.AreSame(projected, frame.GetComponentInChildren<Image>());
            Assert.AreEqual(original, _actor.CharSlot_Track.anchoredPosition);
            CheckOriginal();
        }
    }
}
