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
            foreach (string key in new[] { "dialogue", "nameplate", "choice", "choiceOn", "disabled", "dock" })
                Assert.IsNotNull(Resources.Load<Sprite>("Yuzu/" + key), key);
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
                Assert.AreEqual(23,(int)YuzuCommand.Disabled);
                Assert.AreEqual(27,YuzuCommands.Keyboard.Length);
                string[] expected={
                    "F2,Shift+S","F3,L","S","F11","F12","F8","F4","Enter,Space","F6,A","F7,F",
                    "Ctrl","N","Q","F5,R","PageUp","PageDown","Backspace","D","P","B","W","F10",
                    "Home","Delete","F9","V","Shift+V"
                };
                CollectionAssert.AreEqual(expected,YuzuCommands.Keyboard.Select(id=>
                    string.Join(",",keys.Row(id).Where(k=>k.Key!=KeyCode.None).Select(k=>k.Label))));
                foreach (var id in YuzuCommands.Keyboard)
                    foreach (var chord in keys.Row(id).Where(k=>k.Key!=KeyCode.None))
                        Assert.AreEqual(id,keys.Resolve(chord),chord.Label);
                Assert.IsFalse(keys.TryAssign(YuzuCommand.Advance,0,default));
                Assert.IsFalse(keys.TryAssign(YuzuCommand.Skip,1,new YuzuBindings.Chord(KeyCode.A)));
                Assert.IsFalse(keys.TryAssign(YuzuCommand.Skip,1,new YuzuBindings.Chord(KeyCode.V,true)));
                Assert.IsTrue(keys.TryAssign(YuzuCommand.Save,1,default));
                keys=new YuzuBindings(scope);
                Assert.AreEqual(YuzuCommand.Disabled,keys.Resolve(new YuzuBindings.Chord(KeyCode.S,true)));
                Assert.AreEqual(YuzuCommand.DirectSave,keys.Resolve(new YuzuBindings.Chord(KeyCode.S)));
                Assert.IsTrue(keys.TryAssign(YuzuCommand.Skip,0,default));
                keys=new YuzuBindings(scope);
                Assert.AreEqual(KeyCode.None,keys.Row(YuzuCommand.Skip)[0].Key);
                Assert.AreEqual(KeyCode.F,keys.Row(YuzuCommand.Skip)[1].Key);
                keys.ClearOverrides();
                PlayerPrefs.SetInt(scope+"key.F6.slot",0);
                PlayerPrefs.SetInt(scope+"key.F11.slot",1);
                PlayerPrefs.SetInt(scope+"key.S.slot",2);
                PlayerPrefs.SetInt(scope+"key.F7",9);
                PlayerPrefs.SetInt(scope+"key.F4",22);
                keys=new YuzuBindings(scope);
                Assert.AreEqual(YuzuCommand.Fullscreen,keys.Resolve(new YuzuBindings.Chord(KeyCode.F4)));
                Assert.AreEqual(YuzuCommand.Backlog,keys.Resolve(new YuzuBindings.Chord(KeyCode.F7)));
                Assert.IsTrue(keys.TryAssign(YuzuCommand.QuickSave,0,default));
                keys=new YuzuBindings(scope);
                Assert.AreEqual(KeyCode.None,keys.Row(YuzuCommand.QuickSave)[0].Key);
                Assert.AreEqual(KeyCode.F11,keys.Row(YuzuCommand.QuickSave)[1].Key);
                Assert.AreEqual(KeyCode.S,keys.Row(YuzuCommand.QuickSave)[2].Key);
                Assert.IsTrue(keys.TryAssign(YuzuCommand.QuickSave,2,default));
                Assert.AreEqual(2,keys.Row(YuzuCommand.QuickSave).Count);
                Assert.AreEqual(YuzuCommand.Disabled,new YuzuBindings(scope).Resolve(new YuzuBindings.Chord(KeyCode.S)));
                keys.ClearOverrides();
                keys=new YuzuBindings(scope);
                Assert.AreEqual(YuzuCommand.Resolution,keys.Resolve(new YuzuBindings.Chord(KeyCode.F4)));
                Assert.AreEqual(YuzuCommand.Auto,keys.Resolve(new YuzuBindings.Chord(KeyCode.F6)));
                Assert.AreEqual(YuzuCommand.Skip,keys.Resolve(new YuzuBindings.Chord(KeyCode.F7)));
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
            var pad=pages.OfType<YuzuGamepadPage>().Single();
            Assert.AreEqual(12,pad.slots.Length);
            Assert.AreEqual(12,pad.buttonNames.Length);
            Assert.AreEqual(30,pad.commands.Select(c=>c.command).Distinct().Count());
            Assert.AreEqual(24,YuzuCommands.Mouse.Length);
            Assert.AreEqual(YuzuCommands.LegacyKeyboard.Length,pages.OfType<YuzuKeyboardPage>().Single().legacy.Length);
            CollectionAssert.AreEquivalent(Enumerable.Range(0,12),YuzuCommands.PadButtons);
            Assert.AreEqual(System.Enum.GetValues(typeof(YuzuCommand)).Length,YuzuCommands.Korean.Length);
            Assert.AreEqual(YuzuCommands.Korean.Length,YuzuCommands.English.Length);
            CollectionAssert.AreEqual(YuzuCommands.Mouse.Concat(YuzuCommands.PadExtra),
                pages.OfType<YuzuGamepadPage>().Single().commands.Select(t=>t.command));
            CollectionAssert.AreEqual(YuzuCommands.Mouse,pages.OfType<YuzuMousePage>().Single().commands.Select(t=>t.command));
            CollectionAssert.AreEqual(YuzuCommands.Keyboard,pages.OfType<YuzuKeyboardPage>().Single().rows.Select(t=>t.command));
            var play=AssetDatabase.LoadAssetAtPath<GameObject>(screens+"Play/Prefabs/PlayScreen.prefab");
            var hud=play.GetComponentsInChildren<YuzuHudView>(true).Single();
            CollectionAssert.AreEquivalent(YuzuCommands.Keyboard.Except(new[]{YuzuCommand.Resolution,YuzuCommand.DirectSave,
                YuzuCommand.HoldSkip,YuzuCommand.LogUp,YuzuCommand.LogDown,YuzuCommand.VoiceList,YuzuCommand.Advance})
                .Concat(new[]{YuzuCommand.Pin,YuzuCommand.Customize}),
                hud.controls.Select(c=>c.command));
            Assert.IsTrue(hud.controls.All(c=>c.button && c.button.image && c.button.image.canvasRenderer));
            Assert.AreEqual(12,hud.popup.slots.Length);
            Assert.AreEqual(7,hud.popup.GetComponentsInChildren<Slider>(true).Length);
            foreach (var graphic in hud.GetComponentsInChildren<Graphic>(true))
                Assert.IsTrue(graphic.TryGetComponent<CanvasRenderer>(out _),graphic.name);
        }

        [UnityTest]
        public IEnumerator StandaloneSceneOpensTitleAndSettings()
        {
            if (!Application.isBatchMode)
                Assert.Ignore("Batch-only. Keep the author's current scene open.");
            YuzuArtwork.Open();
            var bootstrap = Object.FindFirstObjectByType<ClassicBootstrap>();
            Assert.IsNotNull(bootstrap);
            var folder = new SerializedObject(bootstrap).FindProperty("projectFolder");
            Assert.AreEqual("UnityPlay", folder.stringValue);
            yield return new EnterPlayMode();
            YuzuButton FindSettings() => Object.FindObjectsByType<YuzuButton>(FindObjectsSortMode.None)
                .FirstOrDefault(b=>b.name is "환경 설정" or "SETTINGS");
            for (int i=0;i<600 && !FindSettings();i++) yield return null;
            var button = FindSettings();
            Assert.That(button,Is.Not.Null);
            Assert.That(button.interactable);
            Assert.That(button.image.sprite,Is.Not.Null);
            var title = button.GetComponentInParent<TitleScreen>();
            var start = title.GetComponentsInChildren<YuzuButton>().Single(b=>b.name is "처음부터" or "NEW GAME");
            Assert.IsFalse(start.interactable, "Empty Play scene must not start playback.");
            CheckPointerInput(title);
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
            Assert.AreEqual(27,keyboard.rows.Length);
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
