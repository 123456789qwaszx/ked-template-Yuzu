using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Ked.Samples.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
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
        public void RuntimePlateSupportsPointerRaycastsBeforeFirstRebuild()
        {
            var root = new GameObject("Test canvas", typeof(Canvas), typeof(GraphicRaycaster));
            try
            {
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var item = new GameObject("Plate", typeof(RectTransform));
                item.transform.SetParent(root.transform, false);
                var plate = item.AddComponent<YuzuPlate>();
                // Box starts as decoration. Title backgrounds and slider tracks opt into pointer input.
                plate.raycastTarget = false;
                plate.raycastTarget = true;
                Assert.That(GraphicRegistry.GetRaycastableGraphicsForCanvas(canvas).Contains(plate), Is.True);
                var pointer = new PointerEventData(EventSystem.current) {
                    position = new Vector2(Screen.width, Screen.height) * .5f
                };
                root.GetComponent<GraphicRaycaster>().Raycast(pointer, new List<RaycastResult>());
                Assert.That(item.GetComponents<CanvasRenderer>(), Has.Length.EqualTo(1));
            }
            finally { Object.DestroyImmediate(root); }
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
            CheckPointerInput(button.GetComponentInParent<TitleScreen>());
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
            CheckPointerInput(panel);
            Debug.Log("YUZU_EDITOR_PLAY_OK");
            yield return new ExitPlayMode();
        }

        static void CheckPointerInput(Component screen)
        {
            var plates = screen.GetComponentsInChildren<YuzuPlate>();
            Assert.That(plates.Any(p => p.raycastTarget), Is.True, screen.name);
            foreach (var plate in plates)
                Assert.That(plate.TryGetComponent<CanvasRenderer>(out _), Is.True, screen.name);
            var events = EventSystem.current;
            Assert.That(events, Is.Not.Null);
            var pointer = new PointerEventData(events) { position = new Vector2(Screen.width, Screen.height) * .5f };
            events.RaycastAll(pointer, new List<RaycastResult>());
        }
    }
}
