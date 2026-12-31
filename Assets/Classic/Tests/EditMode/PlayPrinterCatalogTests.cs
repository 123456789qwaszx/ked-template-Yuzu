using System.Collections.Generic;
using System.Threading;
using Ked.Samples.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Ked.Classic.Tests
{
    public sealed class PlayPrinterCatalogTests
    {
        private GameObject _parent;
        private PlayScreen _screen;
        private DialogueSurfaceLayoutPresetDBSO _layouts;

        [SetUp]
        public void SetUp()
        {
            _parent = new GameObject("Printer test", typeof(RectTransform));
            _parent.SetActive(false);
            ((RectTransform)_parent.transform).sizeDelta = new Vector2(1600, 900);
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Classic/UI/Screens/Play/Prefabs/PlayScreen.prefab");
            _screen = Object.Instantiate(source, _parent.transform, false).GetComponent<PlayScreen>();
            _layouts = AssetDatabase.LoadAssetAtPath<DialogueSurfaceLayoutPresetDBSO>(
                "Assets/Classic/Settings/KedSurfaceLayoutPresetDB.asset");
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_parent);

        [Test]
        public void PlayScreenRegistersIndependentWindows()
        {
            var errors = new List<string>();
            _screen.CheckPrinters(errors);
            Assert.IsEmpty(errors);
            var adapters = new PlayScreenAdapters(_screen, null);
            var bindings = new PresentationBindings();
            adapters.Bind(bindings, null, _layouts);
            var catalog = bindings.Printers;
            CollectionAssert.AreEquivalent(
                new[] { "Subtitle", "Portrait", "Narration", "PortraitLeft", "PortraitRight", "Fullscreen" },
                catalog.PlacedIds);
            Assert.IsTrue(catalog.TryGetPlaced("Subtitle", out var caption));
            Assert.IsTrue(catalog.TryGetPlaced("Portrait", out var portrait));
            Assert.IsFalse(catalog.TryGetPlaced("Main", out _));
            Assert.AreSame(_screen.Dialogue.Line, bindings.DialogueBox.GetLineText());
            Assert.AreEqual(DialogueBoxKind.Surface, ((IPresentationPrinterLayout)bindings.DialogueBox).DefaultKind);
            Assert.AreEqual(DialogueBoxKind.Caption, ((IPresentationPrinterLayout)caption).DefaultKind);
            Assert.AreEqual(DialogueBoxKind.Portrait, ((IPresentationPrinterLayout)portrait).DefaultKind);
            Assert.AreNotSame(caption.GetLineText(), portrait.GetLineText());
            Assert.IsNull(caption.GetNameText());
            Assert.AreEqual(30f, caption.GetLineText().fontSize);
            Assert.AreEqual(30f, portrait.GetLineText().fontSize);
            Assert.IsInstanceOf<IPresentationActorView>(bindings.Messenger);
            Assert.IsInstanceOf<IPresentationActorView>(bindings.Stack);
        }

        [Test]
        public void CancelledFadesLeaveAllThreePrinterKindsUntouched()
        {
            var adapters = new PlayScreenAdapters(_screen, null);
            var cancelled = new CancellationToken(true);
            foreach (var printer in new IPresentationLineSurfaceView[]
                     { adapters.DialogueBox, adapters.Stack, adapters.Messenger })
            {
                var group = ((IPresentationActorView)printer).ActorRoot.GetComponent<CanvasGroup>();
                group.alpha = .42f;
                printer.FadeOutAsync(0f, cancelled).GetAwaiter().GetResult();
                Assert.AreEqual(.42f, group.alpha);
                printer.FadeInAsync(0f, cancelled).GetAwaiter().GetResult();
                Assert.AreEqual(.42f, group.alpha);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SpeakerFollowsTheAuthoredVisibilityAcrossNarration(bool showName)
        {
            using var screen = new SerializedObject(_screen);
            using var window = new SerializedObject(screen.FindProperty("printers.main").objectReferenceValue);
            var speaker = (Component)window.FindProperty("speaker").objectReferenceValue;
            speaker.gameObject.SetActive(showName);
            var box = new PlayScreenAdapters(_screen, null).DialogueBox;
            var layout = _layouts.FindByKind(DialogueBoxKind.Surface);
            box.ApplySurfaceLayout(layout);
            box.PrimeText("본문", "하나", true);
            Assert.AreEqual(showName, speaker.gameObject.activeSelf);
            box.PrimeText("지문", "", false);
            Assert.IsFalse(speaker.gameObject.activeSelf);
            box.ApplySurfaceLayout(layout);
            box.PrimeText("다음", "유즈", true);
            Assert.AreEqual(showName, speaker.gameObject.activeSelf);
            if (showName) Assert.AreEqual("유즈", box.GetNameText().text);
        }

        [Test]
        public void StandardPrintersShareTheReadingAreaAndFitThreeLinesAtDefaultScale()
        {
            var adapters = new PlayScreenAdapters(_screen, null);
            var main = adapters.DialogueBox.GetLineText();
            var body = BoundsOf(main.transform.parent);
            Assert.Greater(BoundsOf(adapters.DialogueBox.GetNameText().transform).yMin, body.yMax);
            foreach (string id in new[] { "Main", "Narration", "PortraitLeft", "PortraitRight" })
            {
                var line = main;
                if (id != "Main")
                {
                    Assert.IsTrue(adapters.Printers.TryGetPlaced(id, out var window));
                    line = window.GetLineText();
                }
                var area = BoundsOf(line.transform.parent);
                Assert.AreEqual(body.yMax, area.yMax, .01f, id);
                Assert.AreEqual(body.size, area.size, id);
                if (id != "PortraitRight") Assert.AreEqual(body.xMin, area.xMin, .01f, id);
                float height = line.GetPreferredValues("하나\n둘\n셋").y;
                Assert.LessOrEqual(height, line.rectTransform.rect.height, id);
            }
        }

        [TestCase("Narration", DialogueBoxKind.Surface)]
        [TestCase("Fullscreen", DialogueBoxKind.Surface)]
        [TestCase("PortraitLeft", DialogueBoxKind.Portrait)]
        [TestCase("PortraitRight", DialogueBoxKind.Portrait)]
        public void PlacedAndClonedWindowsKeepTheirOwnLayout(string id, DialogueBoxKind kind)
        {
            var catalog = new PlayScreenAdapters(_screen, null).Printers;
            Assert.IsTrue(catalog.TryGetPlaced(id, out var placed));
            Assert.IsTrue(catalog.TryCreate(id, "Copy", out var copy));
            Assert.AreNotSame(placed.GetLineText(), copy.GetLineText());
            foreach (var window in new[] { placed, copy })
            {
                Assert.AreEqual(kind, ((IPresentationPrinterLayout)window).DefaultKind);
                var root = ((IPresentationActorView)window).ActorRoot;
                Assert.AreSame(_screen.Options.Root.parent, root.parent);
                Assert.Less(root.GetSiblingIndex(), _screen.Options.Root.GetSiblingIndex());
                var viewport = root.Find("DialogueTextViewport");
                var input = root.Find("DialogueTextInput");
                Assert.AreSame(viewport, window.GetLineText().transform.parent);
                Assert.IsTrue(input.TryGetComponent<PlayLineScroll>(out _));
                Assert.IsTrue(input.GetComponent<Graphic>().raycastTarget);
                var body = BoundsOf(viewport);
                Assert.AreEqual(body, BoundsOf(input));
                window.ApplySurfaceLayout(_layouts.FindByKind(kind));
                window.PrimeText("본문", "하나", true);
                Assert.AreEqual(body, BoundsOf(viewport));
                var next = BoundsOf(root.Find("NextMarker"));
                Assert.Less(body.xMax, next.xMin);

                var frame = ((IPresentationPortraitView)window).PortraitFrame;
                if (kind == DialogueBoxKind.Surface)
                {
                    Assert.IsNull(window.GetNameText());
                    Assert.IsNull(frame);
                    continue;
                }

                Assert.IsTrue(frame.IsChildOf(root));
                Assert.IsTrue(frame.parent.TryGetComponent<Mask>(out _));
                var face = BoundsOf(frame);
                var speaker = window.GetNameText();
                Assert.IsTrue(speaker.gameObject.activeSelf);
                Assert.AreEqual("하나", speaker.text);
                var name = BoundsOf(speaker.transform);
                Assert.Greater(name.yMin, body.yMax);
                if (id == "PortraitLeft")
                    Assert.Less(face.xMax, Mathf.Min(name.xMin, body.xMin));
                else
                    Assert.Greater(face.xMin, Mathf.Max(name.xMax, next.xMax));
            }
            catalog.Release("Copy");
        }

        [TestCase(1600, 900)]
        [TestCase(2100, 900)]
        [TestCase(1600, 1080)]
        public void FullscreenReplacesTheLineAndKeepsItsPageInsideTheScreen(int width, int height)
        {
            ((RectTransform)_parent.transform).sizeDelta = new Vector2(width, height);
            var catalog = new PlayScreenAdapters(_screen, null).Printers;
            Assert.IsTrue(catalog.TryGetPlaced("Fullscreen", out var window));
            var root = ((IPresentationActorView)window).ActorRoot;
            window.ApplySurfaceLayout(_layouts.FindByKind(DialogueBoxKind.Surface));
            window.PrimeText("첫 문장", "", false);
            window.PrimeText("다음 문장", "", false);
            Assert.AreEqual("다음 문장", window.GetLineText().text);
            Assert.AreEqual(1, root.GetComponentsInChildren<TMPro.TMP_Text>(true).Length);

            var screen = BoundsOf(root.parent);
            Assert.AreEqual(screen, BoundsOf(root));
            Assert.AreEqual(screen, BoundsOf(root.Find("DialogueBox")));
            var page = BoundsOf(window.GetLineText().transform.parent);
            Assert.Greater(page.width, screen.width * .5f);
            Assert.Greater(page.height, screen.height * .5f);
            Assert.IsTrue(screen.Contains(page.min));
            Assert.IsTrue(screen.Contains(page.max));
            Assert.AreEqual(page, BoundsOf(root.Find("DialogueTextInput")));
            Assert.IsTrue(screen.Contains(BoundsOf(root.Find("NextMarker")).max));
        }

        private static Rect BoundsOf(Transform target)
        {
            var corners = new Vector3[4];
            ((RectTransform)target).GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        [Test]
        public void PortraitFramesBelongToTheirWindowsAndFollowTheUserSetting()
        {
            var adapters = new PlayScreenAdapters(_screen, null);
            var catalog = adapters.Printers;
            Assert.IsTrue(catalog.TryGetPlaced("Portrait", out var portrait));
            Assert.IsTrue(catalog.TryGetPlaced("Subtitle", out var caption));
            var main = ((IPresentationPortraitView)adapters.DialogueBox).PortraitFrame;
            var placed = ((IPresentationPortraitView)portrait).PortraitFrame;
            Assert.IsNull(((IPresentationPortraitView)caption).PortraitFrame);
            Assert.AreNotSame(main, placed);
            Assert.IsTrue(placed.parent.TryGetComponent<Mask>(out _));
            Assert.AreEqual(Vector2.zero, placed.anchorMin);
            Assert.AreEqual(Vector2.one, placed.anchorMax);
            Assert.AreEqual(Vector2.zero, placed.sizeDelta);

            adapters.DialogueBox.ApplySurfaceLayout(_layouts.FindByKind(DialogueBoxKind.Bare));
            Assert.IsTrue(main.parent.GetComponent<Mask>().enabled);
            Assert.IsTrue(main.parent.GetComponent<Image>().enabled);

            _screen.EnablePortraits(false);
            Assert.IsFalse(main.gameObject.activeSelf);
            Assert.IsFalse(placed.gameObject.activeSelf);
            Assert.IsTrue(catalog.TryCreate("Portrait", "Aside", out var clone));
            var dynamicFrame = ((IPresentationPortraitView)clone).PortraitFrame;
            Assert.AreNotSame(placed, dynamicFrame);
            Assert.IsFalse(dynamicFrame.gameObject.activeSelf);
            _screen.EnablePortraits(true);
            Assert.IsTrue(main.gameObject.activeSelf);
            Assert.IsTrue(placed.gameObject.activeSelf);
            Assert.IsTrue(dynamicFrame.gameObject.activeSelf);
            catalog.Release("Aside");
            Assert.IsTrue(dynamicFrame == null);
            Assert.IsTrue(placed != null);
        }

        [Test]
        public void CapturedTextureFitsInsideTheAuthoredFrameAndCanYieldToSharedActing()
        {
            var box = _screen.Dialogue;
            var frame = box.PortraitFrame;
            frame.anchoredPosition = new Vector2(6, -15);
            frame.sizeDelta = new Vector2(-40, -50);
            var texture = new Texture2D(64, 32);
            try
            {
                box.SetPortrait(texture, () => throw new System.InvalidOperationException(), null);
                var picture = frame.GetComponentInChildren<RawImage>(true);
                Assert.IsNotNull(picture);
                Assert.IsFalse(picture.raycastTarget);
                Assert.IsTrue(picture.TryGetComponent<AspectRatioFitter>(out var fit));
                Assert.AreEqual(AspectRatioFitter.AspectMode.FitInParent, fit.aspectMode);
                Assert.AreEqual(2f, fit.aspectRatio);
                box.SetPortrait(null, null, null);
                Assert.IsFalse(picture.enabled);
                Assert.IsFalse(picture.GetComponent<PlayPortraitCell>().enabled);
                Assert.IsNull(picture.texture);
                Assert.IsTrue(frame.gameObject.activeSelf);
                box.SetPortrait(Texture2D.whiteTexture, null, null);
                Assert.IsTrue(picture.enabled);
                Assert.IsTrue(picture.GetComponent<PlayPortraitCell>().enabled);
                Assert.AreEqual(1f, fit.aspectRatio);
                Assert.AreEqual(1, frame.GetComponentsInChildren<RawImage>(true).Length);
                Assert.AreEqual(new Vector2(6, -15), frame.anchoredPosition);
                Assert.AreEqual(new Vector2(-40, -50), frame.sizeDelta);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void LegacyWindowUsesCellGeometryOnlyWhenTheFrameIsUnassigned()
        {
            var view = _screen.transform.Find("SafeAreaRoot/HudRoot/PlayDialogueView").GetComponent<PlayDialogueView>();
            var serialized = new SerializedObject(view);
            var property = serialized.FindProperty("portraitFrame");
            property.objectReferenceValue = serialized.FindProperty("portraitMask").objectReferenceValue;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var errors = new List<string>();
            _screen.CheckPrinters(errors);
            Assert.AreEqual(1, errors.Count);
            property.objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var box = _screen.Dialogue;
            Assert.IsNull(box.PortraitFrame);
            box.SetPortrait(Texture2D.whiteTexture, () => new Rect(0, 0, 100, 60), null);
            var picture = view.GetComponentInChildren<RawImage>(true);
            Assert.AreEqual(new Vector2(100, 60), picture.rectTransform.sizeDelta);
            Assert.AreSame(view.transform.Find("PortraitMask"), picture.transform.parent);
        }

        [Test]
        public void RenamingIdsAndTemplateKeysPreservesThePrefabRole()
        {
            var serialized = new SerializedObject(_screen);
            var templates = serialized.FindProperty("printers.templates");
            templates.GetArrayElementAtIndex(1).FindPropertyRelative("key").stringValue = "Face";
            templates.GetArrayElementAtIndex(2).FindPropertyRelative("key").stringValue = "Credit";
            var placed = serialized.FindProperty("printers.placed");
            placed.GetArrayElementAtIndex(1).FindPropertyRelative("id").stringValue = "Opening";
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var catalog = new PlayScreenAdapters(_screen, null).Printers;
            Assert.IsTrue(catalog.TryGetPlaced("Opening", out var opening));
            Assert.IsTrue(catalog.TryCreate("Face", "Aside", out var portrait));
            Assert.IsTrue(catalog.TryCreate("Credit", "End", out var caption));
            Assert.AreEqual(DialogueBoxKind.Caption, ((IPresentationPrinterLayout)opening).DefaultKind);
            Assert.AreEqual(DialogueBoxKind.Portrait, ((IPresentationPrinterLayout)portrait).DefaultKind);
            Assert.AreEqual(DialogueBoxKind.Caption, ((IPresentationPrinterLayout)caption).DefaultKind);
        }

        [Test]
        public void DynamicWindowsHaveIndependentLifetimesAndOnlyInstancesCanBeReleased()
        {
            var catalog = new PlayScreenAdapters(_screen, null).Printers;
            Assert.IsFalse(catalog.TryCreate("missing", "A", out _));
            Assert.IsFalse(catalog.TryCreate("Subtitle", "Main", out _));
            Assert.IsFalse(catalog.TryCreate("Subtitle", "Portrait", out _));
            Assert.IsTrue(catalog.TryCreate("Subtitle", "A", out var first));
            Assert.IsTrue(catalog.TryCreate("Subtitle", "B", out var second));
            Assert.IsFalse(catalog.TryCreate("Dialogue", "A", out _));
            Assert.AreNotSame(first.GetLineText(), second.GetLineText());

            var old = ((IPresentationActorView)first).ActorRoot;
            Assert.AreSame(_screen.Options.Root.parent, old.parent);
            Assert.Less(old.GetSiblingIndex(), _screen.Options.Root.GetSiblingIndex());
            catalog.Release("A");
            Assert.IsTrue(old == null);
            Assert.IsTrue(((IPresentationActorView)second).ActorRoot != null);
            Assert.IsTrue(catalog.TryCreate("Subtitle", "A", out _));
            catalog.Release("Portrait");
            Assert.IsTrue(catalog.TryGetPlaced("Portrait", out _));
        }

        [Test]
        public void PlacedAndDynamicWindowIdsFollowTheSameScriptRules()
        {
            var catalog = new PlayScreenAdapters(_screen, null).Printers;
            var serialized = new SerializedObject(_screen);
            var id = serialized.FindProperty("printers.placed").GetArrayElementAtIndex(0).FindPropertyRelative("id");
            foreach (var invalid in new[] { "", "Window ", "a b", "a\tb", "a#b", "[x]", "a%", "popup.Photo",
                         "choice.Question", "Main", "Phone", "Novel", "Subtitle" })
            {
                id.stringValue = invalid;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var errors = new List<string>();
                _screen.CheckPrinters(errors);
                Assert.AreEqual(1, errors.Count, invalid);
                Assert.IsFalse(catalog.TryCreate("Subtitle", invalid, out _), invalid);
            }
            Assert.IsTrue(catalog.TryCreate("Subtitle", "말풍선-A_1", out _));
            Assert.IsTrue(catalog.TryCreate("Subtitle", "subtitle", out _));
        }

        [Test]
        public void PrefabDesignSurvivesAlternateLayoutsAndSubsequentLines()
        {
            var view = _screen.transform.Find("SafeAreaRoot/HudRoot/PlayDialogueView");
            Assert.IsNotNull(view);
            var root = (RectTransform)view;
            var viewport = (RectTransform)view.Find("DialogueTextViewport");
            var mask = (RectTransform)view.Find("PortraitMask");
            var image = view.Find("DialogueBox").GetComponent<Image>();
            var name = (RectTransform)view.Find("Speaker");
            var line = viewport.Find("DialogueText").GetComponent<TMPro.TMP_Text>();
            root.anchoredPosition = new Vector2(45, 12);
            viewport.anchoredPosition += Vector2.right * 10;
            var authoredPosition = viewport.anchoredPosition;
            name.anchoredPosition = new Vector2(90, -35);
            mask.anchoredPosition = new Vector2(17, -291);
            line.color = Color.yellow;
            line.fontSize = 33;
            image.color = new Color(1, 1, 1, .6f);
            root.GetComponent<CanvasGroup>().alpha = .75f;

            var adapter = new PlayScreenAdapters(_screen, null).DialogueBox;
            _screen.SetDialogueOpacity(.5f);
            foreach (var kind in new[] { DialogueBoxKind.Bare, DialogueBoxKind.OnlyText, DialogueBoxKind.BlackBook })
            {
                var special = _layouts.FindByKind(kind);
                adapter.ApplySurfaceLayout(special);
                Assert.AreEqual(special.lineFontSize, line.fontSize);
                adapter.ResetPresentationTransform();
                adapter.ApplySurfaceLayout(_layouts.FindByKind(DialogueBoxKind.Surface));
                adapter.SetVisibleImmediate(true);
                Assert.AreEqual(.75f, root.GetComponent<CanvasGroup>().alpha);
                Assert.AreEqual(new Vector2(45, 12), root.anchoredPosition);
                Assert.AreEqual(authoredPosition, viewport.anchoredPosition);
                Assert.AreEqual(new Vector2(90, -35), name.anchoredPosition);
                Assert.AreEqual(new Vector2(17, -291), mask.anchoredPosition);
                Assert.AreEqual(33, line.fontSize);
                Assert.AreEqual(Color.yellow, line.color);
                Assert.AreEqual(.3f, image.color.a, .001f);
            }
        }

        [Test]
        public void DuplicateAndMissingReferencesAreReportedBeforeInitialization()
        {
            var serialized = new SerializedObject(_screen);
            var slots = serialized.FindProperty("printers.placed");
            var first = slots.GetArrayElementAtIndex(0);
            first.FindPropertyRelative("id").stringValue = "Subtitle";
            first.FindPropertyRelative("view").objectReferenceValue = null;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var errors = new List<string>();
            _screen.CheckPrinters(errors);
            Assert.AreEqual(2, errors.Count);
        }
    }
}
