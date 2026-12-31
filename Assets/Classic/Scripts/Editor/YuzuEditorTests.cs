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

        [Test]
        public void BindingsPreserveOldIdsAndRejectConflicts()
        {
            string scope="YuzuTests."+System.Guid.NewGuid()+".";
            var keys=new YuzuBindings(scope);
            try
            {
                Assert.AreEqual(3,keys.Row(YuzuCommand.QuickSave).Count);
                Assert.AreEqual(YuzuCommand.QuickSave,keys.Resolve(new YuzuBindings.Chord(KeyCode.S)));
                Assert.IsTrue(keys.TryAssign(YuzuCommand.QuickSave,0,default));
                keys=new YuzuBindings(scope);
                Assert.AreEqual(KeyCode.None,keys.Row(YuzuCommand.QuickSave)[0].Key);
                Assert.AreEqual(KeyCode.F11,keys.Row(YuzuCommand.QuickSave)[1].Key);
                Assert.AreEqual(KeyCode.S,keys.Row(YuzuCommand.QuickSave)[2].Key);
                PlayerPrefs.SetInt(scope+"key.F7",9);
                keys=new YuzuBindings(scope);
                Assert.AreEqual(YuzuCommand.Backlog,keys.Resolve(new YuzuBindings.Chord(KeyCode.F7)));
                Assert.IsFalse(keys.TryAssign(YuzuCommand.Skip,1,new YuzuBindings.Chord(KeyCode.F7)));
                Assert.IsFalse(keys.TryAssign(YuzuCommand.Skip,1,new YuzuBindings.Chord(KeyCode.V,true)));
                Assert.IsFalse(keys.TryAssign(YuzuCommand.Skip,1,new YuzuBindings.Chord(KeyCode.A)));
                var shiftS=new YuzuBindings.Chord(KeyCode.S,true);
                Assert.IsTrue(keys.TryAssign(YuzuCommand.Skip,1,shiftS));
                keys=new YuzuBindings(scope);
                Assert.AreEqual(shiftS,keys.Row(YuzuCommand.Skip)[1]);
                Assert.AreEqual(KeyCode.None,keys.Row(YuzuCommand.Skip)[0].Key);
                Assert.AreEqual(YuzuCommand.QuickSave,keys.Resolve(new YuzuBindings.Chord(KeyCode.S)));
                Assert.IsTrue(keys.TryAssign(YuzuCommand.Skip,1,default));
                Assert.AreEqual(YuzuCommand.Disabled,new YuzuBindings(scope).Resolve(shiftS));
            }
            finally { keys.ClearOverrides(); }
        }

        [Test]
        public void SettingsAndHudAreEditableWithCompleteCommandLists()
        {
            const string screens="Assets/Classic/UI/Screens/";
            var settings=AssetDatabase.LoadAssetAtPath<GameObject>(screens+"Yuzu/Prefabs/YuzuSettingsPanel.prefab");
            var pages=settings.GetComponentsInChildren<YuzuSettingsPage>(true);
            Assert.AreEqual(10,pages.Select(p=>p.GetType()).Distinct().Count());
            foreach (var page in pages)
            {
                Assert.IsNotEmpty(page.GetComponentsInChildren<YuzuButton>(true),page.name);
                foreach (var graphic in page.GetComponentsInChildren<Graphic>(true))
                    Assert.IsTrue(graphic.TryGetComponent<CanvasRenderer>(out _),graphic.name);
            }
            var commands=System.Enum.GetValues(typeof(YuzuCommand)).Cast<YuzuCommand>().ToArray();
            CollectionAssert.AreEquivalent(commands,pages.OfType<YuzuGamepadPage>().Single().commands.Select(t=>t.command));
            CollectionAssert.AreEquivalent(commands,pages.OfType<YuzuMousePage>().Single().commands.Select(t=>t.command));
            CollectionAssert.AreEquivalent(commands.Except(new[]{YuzuCommand.Disabled}),
                pages.OfType<YuzuKeyboardPage>().Single().rows.Select(t=>t.command));
            var play=AssetDatabase.LoadAssetAtPath<GameObject>(screens+"Play/Prefabs/PlayScreen.prefab");
            var hud=play.GetComponentsInChildren<YuzuHudView>(true).Single();
            CollectionAssert.AreEquivalent(commands.Except(new[]{YuzuCommand.Fullscreen,YuzuCommand.Disabled}),
                hud.controls.Select(c=>c.command));
            Assert.IsTrue(hud.controls.All(c=>c.button && c.button.image && c.button.image.canvasRenderer));
            Assert.AreEqual(12,hud.popup.slots.Length);
            Assert.AreEqual(7,hud.popup.GetComponentsInChildren<Slider>(true).Length);
            foreach (var graphic in hud.GetComponentsInChildren<Graphic>(true))
                Assert.IsTrue(graphic.TryGetComponent<CanvasRenderer>(out _),graphic.name);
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
            var panel = Object.FindFirstObjectByType<YuzuSettingsPanel>();
            for (int i=0;i<150 && !panel;i++)
            {
                yield return null;
                panel = Object.FindFirstObjectByType<YuzuSettingsPanel>();
            }
            Assert.That(panel,Is.Not.Null);
            Assert.That(panel.GetComponentsInChildren<Slider>().Length,Is.GreaterThanOrEqualTo(6));
            CheckPointerInput(panel);
            Assert.That(Object.FindFirstObjectByType<StoryPanel>(), Is.Null);
            Assert.AreEqual(10, panel.tabs.Length);
            var startingSlider=panel.GetComponentInChildren<Slider>();
            for (int i=1;i<panel.tabs.Length;i++)
            {
                panel.tabs[i].onClick.Invoke();
                yield return null;
                Assert.AreEqual(1,panel.GetComponentsInChildren<YuzuSettingsPage>().Length);
            }
            panel.tabs[8].onClick.Invoke();
            var keyboard=panel.GetComponentInChildren<YuzuKeyboardPage>();
            var key=keyboard.KeyButton(YuzuCommand.Skip,0);
            Assert.That(key,Is.Not.Null);
            Assert.AreEqual(23,keyboard.rows.Length);
            key.onClick.Invoke();
            panel.back.onClick.Invoke();
            Assert.That(panel.isActiveAndEnabled);
            Assert.AreSame(key,KedUIUtil.CurrentFocus().GetComponent<YuzuButton>());
            panel.tabs[0].onClick.Invoke();
            yield return null;
            Assert.AreSame(startingSlider,panel.GetComponentInChildren<Slider>());
            panel.back.onClick.Invoke();
            yield return null;
            Assert.IsFalse(panel.gameObject.activeSelf);
            button.onClick.Invoke();
            yield return null;
            Assert.AreSame(startingSlider,panel.GetComponentInChildren<Slider>());
            Assert.AreEqual(1,panel.GetComponentsInChildren<YuzuSettingsPage>().Length);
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
