using System.Collections;
using System.Linq;
using Ked.Samples.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Ked.Yuzu.Tests
{
    public class YuzuEditorTests
    {
        [Test]
        public void GuiLibraryHasAllImportedSprites()
        {
            YuzuArtwork.Check();
            var paths = AssetDatabase.FindAssets("t:Sprite",new[]{"Assets/Classic/UI/Common/Resources/Yuzu"});
            Assert.That(paths.Length,Is.GreaterThanOrEqualTo(56));
            Assert.That(Resources.Load<Sprite>("Yuzu/dialogue").rect.width,Is.EqualTo(1600));
            Assert.That(Resources.Load<Sprite>("Yuzu/choiceOn").border.x,Is.Positive);
        }

        [Test]
        public void ControlsIncludeFeatherVoiceAndBothMouseDiagrams()
        {
            foreach(string id in new[]{"icon-feather","icon-voice","mouse-right","mouse-middle","icon-unbind"})
                Assert.That(Resources.Load<Sprite>("Yuzu/"+id),Is.Not.Null,id);
        }

        [Test]
        public void OnlyPlayScreenControlsPollsHeldSkip()
        {
            var scene=System.IO.File.ReadAllText(ClassicSceneUI.ScenePath);
            StringAssert.Contains("rapidSkipLeft: 0",scene);
            StringAssert.Contains("rapidSkipRight: 0",scene);
        }

        [Test]
        public void QuickSaveKeyDoesNotAlsoToggleSpeed()
        {
            var scene=System.IO.File.ReadAllText(ClassicSceneUI.ScenePath);
            StringAssert.Contains("speedUpToggle: 0",scene);
            StringAssert.DoesNotContain("speedUpToggle: "+(int)KeyCode.S,scene);
        }

        [UnityTest]
        public IEnumerator SampleSceneOpensTitleAndSettings()
        {
            if (!Application.isBatchMode)
                Assert.Ignore("Batch-only. Keep the author's current scene open.");
            YuzuArtwork.Open();
            yield return new EnterPlayMode();
            YuzuButton FindSettings() => Object.FindObjectsByType<YuzuButton>(FindObjectsSortMode.None)
                .FirstOrDefault(b=>b.name is "환경 설정" or "SETTINGS");
            for (int i=0;i<600 && !FindSettings();i++) yield return null;
            var button = FindSettings();
            Assert.That(button,Is.Not.Null);
            Assert.That(button.interactable);
            Assert.That(button.image.sprite,Is.Not.Null);
            for (int i=0;i<15;i++) yield return null;
            button.onClick.Invoke();
            var panel = Object.FindFirstObjectByType<StoryPanel>();
            for (int i=0;i<150 && !panel;i++)
            {
                yield return null;
                panel = Object.FindFirstObjectByType<StoryPanel>();
            }
            Assert.That(panel,Is.Not.Null);
            Assert.That(panel.GetComponentsInChildren<Slider>().Length,Is.GreaterThanOrEqualTo(6));
            Debug.Log("YUZU_EDITOR_PLAY_OK");
            yield return new ExitPlayMode();
        }
    }
}
