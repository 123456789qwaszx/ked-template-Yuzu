using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace UIPresentationFlow.Tests
{
    public sealed class ButtonMotionTests
    {
        private Button _button;
        private ButtonAnimation _animation;
        private Image _visual;
        private ButtonMotionPreset _preset;
        private Sprite _idle, _active;
        private bool _previousMotion;

        [SetUp]
        public void SetUp()
        {
            _previousMotion = ButtonAnimation.MotionEnabled;
            ButtonAnimation.MotionEnabled = true;
            var root = new GameObject("Action", typeof(RectTransform), typeof(Button));
            root.transform.localScale = new Vector3(2, 3, 1);
            _button = root.GetComponent<Button>();
            _animation = ButtonAnimation.Of(_button);
            var child = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            child.transform.SetParent(root.transform, false);
            _visual = child.GetComponent<Image>();
            _visual.rectTransform.anchoredPosition = new Vector2(8, -2);
            _visual.transform.localScale = new Vector3(.5f, 2, 1);
            _visual.transform.localRotation = Quaternion.Euler(0, 0, 15);
            _visual.color = new Color(1, .5f, .5f, .5f);
            _idle = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            _active = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one);
            _visual.sprite = _idle;
            _preset = ScriptableObject.CreateInstance<ButtonMotionPreset>();
        }

        [TearDown]
        public void TearDown()
        {
            ButtonAnimation.MotionEnabled = _previousMotion;
            Object.DestroyImmediate(_button.gameObject);
            Object.DestroyImmediate(_preset);
            Object.DestroyImmediate(_idle);
            Object.DestroyImmediate(_active);
        }

        private ButtonInteraction BindTrack(RectTransform target)
        {
            using var serialized = new SerializedObject(_animation);
            var tracks = serialized.FindProperty("_tracks");
            tracks.arraySize = 1;
            var track = tracks.GetArrayElementAtIndex(0);
            track.FindPropertyRelative("preset").objectReferenceValue = _preset;
            track.FindPropertyRelative("target").objectReferenceValue = target;
            track.FindPropertyRelative("graphic").objectReferenceValue = _visual;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            ButtonFeedback.Bind(_button);
            return ButtonInteraction.Of(_button);
        }

        [Test]
        public void FirstMatchingPoseWinsAndNormalCanServeAsFallback()
        {
            var both = new ButtonMotionPreset.Pose { when = UIButtonState.Selected | UIButtonState.Focused };
            var selected = new ButtonMotionPreset.Pose { when = UIButtonState.Selected };
            var fallback = new ButtonMotionPreset.Pose { when = UIButtonState.Normal };
            _preset.poses = new[] { both, selected, fallback };
            Assert.AreSame(both, _preset.Resolve(both.when | UIButtonState.Hovered));
            Assert.AreSame(selected, _preset.Resolve(UIButtonState.Selected));
            Assert.AreSame(fallback, _preset.Resolve(UIButtonState.Locked));
            _preset.poses = new[] { selected, both };
            Assert.AreSame(selected, _preset.Resolve(both.when));
            Assert.IsNull(_preset.Resolve(UIButtonState.Focused));
        }

        [Test]
        public void NormalPoseIsVisibleBeforeAnyInputWithMotionDisabled()
        {
            ButtonAnimation.MotionEnabled = false;
            _preset.poses = new[]
            {
                new ButtonMotionPreset.Pose { when = UIButtonState.Normal, offset = new Vector2(1, 4) }
            };
            var interaction = BindTrack(_visual.rectTransform);
            Assert.AreEqual(UIButtonState.Normal, interaction.State);
            Assert.AreEqual(new Vector2(9, 2), _visual.rectTransform.anchoredPosition);
            _animation.ResetAll();
            AssertOriginalArtwork();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TrackAppliesPoseRelativeToArtworkAndKeepsHitAreaFixed(bool motion)
        {
            ButtonAnimation.MotionEnabled = motion;
            _preset.poses = new[]
            {
                new ButtonMotionPreset.Pose
                {
                    when = UIButtonState.Selected, offset = new Vector2(-3, 5), scale = new Vector2(2, .5f),
                    rotation = 30, tint = new Color(.5f, 1, .5f, .5f), sprite = _active, seconds = 1
                }
            };
            var interaction = BindTrack(_visual.rectTransform);
            // EditMode에서는 보간하지 않는다. 모션을 끈 경우에도 선택 상태는 그대로 보인다.
            interaction.SetSelected(true);
            Assert.AreEqual(new Vector2(5, 3), _visual.rectTransform.anchoredPosition);
            Assert.AreEqual(Vector3.one, _visual.transform.localScale);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0, 0, 45), _visual.transform.localRotation), .1f);
            Assert.AreEqual(new Color(.5f, .5f, .25f, .25f), _visual.color);
            Assert.AreSame(_active, _visual.sprite);
            Assert.AreEqual(new Vector3(2, 3, 1), _button.transform.localScale);
            Assert.AreEqual(Vector2.zero, ((RectTransform)_button.transform).anchoredPosition);

            interaction.SetSelected(false);
            AssertOriginalArtwork();
            interaction.SetSelected(true);
            _animation.ResetAll();
            AssertOriginalArtwork();
        }

        private void AssertOriginalArtwork()
        {
            Assert.AreEqual(new Vector2(8, -2), _visual.rectTransform.anchoredPosition);
            Assert.AreEqual(new Vector3(.5f, 2, 1), _visual.transform.localScale);
            Assert.Less(Quaternion.Angle(Quaternion.Euler(0, 0, 15), _visual.transform.localRotation), .1f);
            Assert.AreEqual(new Color(1, .5f, .5f, .5f), _visual.color);
            Assert.AreSame(_idle, _visual.sprite);
        }

        [Test]
        public void TrackRejectsButtonRootAsItsTarget()
        {
            _preset.poses = new[]
            {
                new ButtonMotionPreset.Pose { when = UIButtonState.Selected, scale = Vector2.zero, sprite = _active }
            };
            BindTrack((RectTransform)_button.transform).SetSelected(true);
            Assert.AreEqual(new Vector3(2, 3, 1), _button.transform.localScale);
            AssertOriginalArtwork();
        }

        [Test]
        public void DisabledSpringAndResetUseTheVisualsAuthoredScale()
        {
            ButtonAnimation.MotionEnabled = false;
            using var serialized = new SerializedObject(_animation);
            serialized.FindProperty("_visual").objectReferenceValue = _visual.rectTransform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _animation.Hover();
            _animation.Press();
            _animation.Punch();
            AssertOriginalArtwork();
            _visual.transform.localScale = Vector3.one;
            _animation.ResetAll();
            AssertOriginalArtwork();
            Assert.AreEqual(new Vector3(2, 3, 1), _button.transform.localScale);
        }
    }
}
