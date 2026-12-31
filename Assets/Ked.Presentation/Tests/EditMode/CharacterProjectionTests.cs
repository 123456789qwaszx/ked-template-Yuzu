using Ked.Presentation.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Ked.Presentation.Tests
{
    public sealed class CharacterProjectionTests
    {
        private PresentationStage _stage;
        private RectTransform _scene;
        private RectTransform _frame;
        private CharacterFocusTuningDBSO _focus;
        private CharacterRigRefs _rig;
        private Sprite _base;
        private Sprite _wipe;
        private Texture2D _texture;
        private CharacterProjection _projection;

        [SetUp]
        public void SetUp()
        {
            _scene = MakeRect("Scene", null, 1920, 1080);
            _frame = MakeRect("Frame", _scene, 400, 210);
            _stage = new PresentationStage();
            _focus = ScriptableObject.CreateInstance<CharacterFocusTuningDBSO>();
            _texture = new Texture2D(4, 4);
            _base = Sprite.Create(_texture, new Rect(0, 0, 2, 2), Vector2.zero);
            _wipe = Sprite.Create(_texture, new Rect(2, 2, 2, 2), Vector2.zero);
            _rig = MakeRig();
            _projection = new CharacterProjection(_frame, _stage, _focus);
        }

        [TearDown]
        public void TearDown()
        {
            _projection.Dispose();
            Object.DestroyImmediate(_scene.gameObject);
            Object.DestroyImmediate(_base);
            Object.DestroyImmediate(_wipe);
            Object.DestroyImmediate(_texture);
            Object.DestroyImmediate(_focus);
        }

        private static RectTransform MakeRect(string name, Transform parent, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private CharacterRigRefs MakeRig()
        {
            var builder = new CharacterRigBuilder();
            var root = builder.BuildCharacterRigRoot();
            root.SetParent(_scene, false);
            builder.BindRefsFromRoot(root, "", out var rig);
            rig.CharacterPortraitSprite_Image.sprite = _base;
            rig.CharacterPortraitSprite_Root.GetComponent<CanvasGroup>().alpha = 1;
            _stage.characterRigs.Register("c1", rig);
            _stage.castRegistry.CastCharRig("c1", "Yuzu");
            return rig;
        }

        private static CharacterViewSpec View(params string[] args)
        {
            var cmd = new StageCommand("portrait_view", args);
            Assert.IsTrue(CharacterViewSpec.TryParse(cmd, 1920, out var spec, out string reason), reason);
            return spec;
        }

        private static void CheckPoint(RectTransform frame, Image copy, CharacterRigRefs rig,
            Vector2 focus, float scale)
        {
            Vector3 corner = rig.CharacterPortraitSprite_Image.rectTransform.rect.max;
            Vector2 point = rig.CharacterPortrait_VisualOffset.InverseTransformPoint(
                rig.CharacterPortraitSprite_Image.rectTransform.TransformPoint(corner));
            Vector2 expected = frame.rect.center + (point - focus) * scale;
            Vector2 actual = frame.InverseTransformPoint(copy.rectTransform.TransformPoint(corner));
            Assert.That(Vector2.Distance(actual, expected), Is.LessThan(.01f));
        }

        [Test]
        public void OnePerformanceKeepsTwoCompositionsIndependentOfTheMainShot()
        {
            _frame.pivot = Vector2.zero;
            _frame.localRotation = Quaternion.Euler(0, 0, 11);
            var other = MakeRect("CutIn", _scene, 800, 340);
            using var second = new CharacterProjection(other, _stage, _focus);
            _projection.Show(View("Portrait", "c1", "face"));
            second.Show(View("Another", "c1", "bust", "1.5"));

            _rig.CharSlot_Track.anchoredPosition = new Vector2(-85, 44);
            _rig.CharacterPortrait_DepthScale.localScale = new Vector3(.5f, .5f, 1);
            _rig.CharacterPortrait_VisualOffset.localScale = new Vector3(.8f, .8f, 1);
            _rig.CharacterPortrait_Track.localScale = new Vector3(1.05f, .9f, 1);
            _rig.CharacterPortrait_Rotation.localRotation = Quaternion.Euler(0, 0, -14);
            _rig.CharacterPortrait_Shake.anchoredPosition = new Vector2(6, 5);
            _rig.CharacterPortrait_Mirror.localScale = new Vector3(-1, 1, 1);
            _projection.Refresh();
            second.Refresh();

            Image firstImage = _frame.GetComponentsInChildren<Image>(true)[0];
            Image secondImage = other.GetComponentsInChildren<Image>(true)[0];
            CheckPoint(_frame, firstImage, _rig, _focus.baseOffsets.face, .5f);
            CheckPoint(other, secondImage, _rig, _focus.baseOffsets.bust, 1.5f);
            _projection.Dispose();
            Assert.AreEqual(0, _frame.childCount);
            Assert.IsTrue(secondImage.isActiveAndEnabled);
            Assert.IsTrue(_stage.characterRigs.TryGetRig("c1", out var original));
            Assert.AreSame(_rig, original);
            Assert.AreEqual("c1", CharacterRigResolver.ResolveSlotKey(_stage, "Yuzu"));
        }

        [Test]
        public void FacingAndSizeChangeReframeWithoutRebuildingTheImages()
        {
            _stage.castRegistry.SetFacing("c1", CharacterFacing.Left);
            _focus.baseOffsets.face = new Vector2(12, 500);
            _projection.Show(View("Portrait", "c1", "face", "1", "1u", "-2u"));
            var copy = _frame.GetComponentsInChildren<Image>(true)[0];
            CheckPoint(_frame, copy, _rig, new Vector2(-52, 420), .5f);
            _frame.sizeDelta = new Vector2(700, 350);
            _stage.castRegistry.SetFacing("c1", CharacterFacing.Right);
            _projection.Refresh();
            CheckPoint(_frame, copy, _rig, new Vector2(52, 420), .875f);
            Assert.AreSame(copy, _frame.GetComponentsInChildren<Image>(true)[0]);
        }

        [Test]
        public void BothSpriteLayersFollowTheWipeAndNeverConsumeInput()
        {
            _projection.Show(View("Portrait", "c1"));
            var copy = _frame.GetComponentsInChildren<Image>(true);
            Assert.AreEqual(2, copy.Length);
            Assert.AreSame(_base, copy[0].sprite);
            Assert.IsFalse(copy[1].enabled);

            _rig.CharacterPortraitSprite_Image.color = new Color(.5f, .7f, .3f, 1);
            _rig.CharacterPortraitSprite_Root.GetComponent<CanvasGroup>().alpha = .75f;
            _rig.CharacterPortraitSpriteOverlay_Image.sprite = _wipe;
            _rig.CharacterPortraitSpriteOverlay_Image.enabled = true;
            _rig.CharacterPortraitSpriteOverlay_Root.GetComponent<CanvasGroup>().alpha = .25f;
            _projection.Refresh();
            Assert.AreEqual(_rig.CharacterPortraitSprite_Image.color, copy[0].color);
            Assert.AreEqual(.75f, copy[0].transform.parent.GetComponent<CanvasGroup>().alpha);
            Assert.AreEqual(.25f, copy[1].transform.parent.GetComponent<CanvasGroup>().alpha);
            Assert.AreSame(_wipe, copy[1].sprite);
            Assert.IsTrue(copy[1].enabled);
            Assert.IsFalse(copy[0].raycastTarget || copy[1].raycastTarget);
            _rig.CharacterPortraitSpriteOverlay_Image.enabled = false;
            _projection.Refresh();
            Assert.IsFalse(copy[1].enabled);
        }

        [Test]
        public void EmojiAddedAndRemovedDuringPlaybackIsOnlyProjectedWhilePresent()
        {
            _projection.Show(View("Portrait", "c1"));
            var builder = new EmojiRigBuilder();
            var locator = builder.EnsureLocator(_rig.CharacterPortrait_Shake, "c1_");
            var emoji = builder.BuildEmoji(locator, "c1_", "joy", new[] { "spark" });
            emoji.Rigs[0].Image.sprite = _wipe;
            emoji.OffsetCanvasGroup.alpha = .375f;
            _projection.Refresh();
            var copy = _frame.GetComponentsInChildren<Image>(true);
            Assert.AreEqual(3, copy.Length);
            Assert.AreSame(_wipe, copy[2].sprite);
            Assert.AreEqual(.375f, copy[2].transform.parent.parent.GetComponent<CanvasGroup>().alpha);

            Object.DestroyImmediate(emoji.Emoji_Offset.gameObject);
            _projection.Refresh();
            Assert.AreEqual(2, _frame.GetComponentsInChildren<Image>(true).Length);
        }

        [Test]
        public void MissingReplacedAndHiddenSourcesLeaveNoStalePicture()
        {
            _projection.Show(View("Portrait", "c1"));
            Object.DestroyImmediate(_rig.RigRoot.gameObject);
            _projection.Refresh();
            Assert.IsNull(_frame.GetComponentInChildren<Image>());
            var next = MakeRig();
            next.CharacterPortraitSprite_Image.sprite = _wipe;
            _projection.Refresh();
            Assert.AreSame(_wipe, _frame.GetComponentInChildren<Image>().sprite);
            _projection.Hide();
            _projection.Refresh();
            Assert.IsNull(_frame.GetComponentInChildren<Image>());
            Assert.IsTrue(next.CharacterPortraitSprite_Image.isActiveAndEnabled);
        }
    }
}
