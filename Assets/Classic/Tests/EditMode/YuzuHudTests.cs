using System.Linq;
using Ked.Samples.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Classic.Tests
{
    public sealed class YuzuHudTests
    {
        private YuzuHudView _hud;

        [SetUp]
        public void SetUp()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Classic/UI/Screens/Play/Prefabs/PlayScreen.prefab");
            _hud = Object.Instantiate(source.GetComponentInChildren<YuzuHudView>(true));
            _hud.Initialize();
            _hud.ApplyOrder("");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_hud.gameObject);

        [Test]
        public void ToolbarFitsBetweenModeAndVoiceAfterSwappingButtons()
        {
            var root = (RectTransform)_hud.transform;
            Assert.AreEqual(0, root.anchorMin.y);
            Assert.AreEqual(0, root.pivot.y);
            _hud.ShowControls(true);
            _hud.ApplyOrder(_hud.Swap(YuzuCommand.QuickLoad, YuzuCommand.Title));
            var last = _hud.modeText.rectTransform;
            float right = last.anchoredPosition.x + last.rect.width;
            foreach (var item in _hud.controls.Select(c => (RectTransform)c.button.transform)
                         .OrderBy(t => t.anchoredPosition.x))
            {
                Assert.GreaterOrEqual(item.anchoredPosition.x + .01f, right, item.name);
                right = item.anchoredPosition.x + item.rect.width * item.localScale.x;
                Assert.LessOrEqual(item.rect.height * item.localScale.y - item.anchoredPosition.y,
                    root.rect.height + .01f, item.name);
            }
            Assert.LessOrEqual(right, _hud.voiceGroup.anchoredPosition.x);
        }

        [Test]
        public void MeterAndPlaybackStateRemainIndependentOfToolbar()
        {
            _hud.ShowControls(false);
            _hud.ShowVoice(true, .37f);
            Assert.AreEqual(Image.Type.Filled, _hud.voiceMeter.type);
            Assert.AreEqual(Image.FillMethod.Horizontal, _hud.voiceMeter.fillMethod);
            Assert.IsNotNull(_hud.voiceMeter.sprite);
            Assert.AreEqual(.37f, _hud.voiceMeter.fillAmount, .001f);
            Assert.IsTrue(_hud.voiceGroup.gameObject.activeSelf);
            _hud.ShowMode("READ", false);
            var read = _hud.modeText.color;
            _hud.ShowMode("AUTO", true);
            Assert.AreNotEqual(read, _hud.modeText.color);
            _hud.ShowVoice(false, 0);
            Assert.IsFalse(_hud.voiceGroup.gameObject.activeSelf);
            Assert.AreEqual("AUTO", _hud.modeText.text);
        }

        [Test]
        public void TooltipNeverInterceptsClicksOrSurvivesClosedToolbar()
        {
            _hud.ShowControls(true);
            _hud.ShowHint(YuzuCommand.Skip, "건너뛰기\nCtrl / F7");
            Assert.AreSame(_hud.hintFrame, _hud.hint.transform.parent);
            Assert.IsFalse(_hud.hintFrame.GetComponentsInChildren<Graphic>(true).Any(g => g.raycastTarget));
            StringAssert.Contains("Ctrl / F7", _hud.hint.text);
            StringAssert.DoesNotContain("\n", _hud.hint.text);
            _hud.ShowControls(false);
            Assert.IsFalse(_hud.HintVisible);
        }
    }
}
