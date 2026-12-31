using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Ked.Presentation.Core;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Ked.Presentation.Tests
{
    public sealed class PrinterStateTests
    {
        // 시크 통과 중에는 TMP와 표시 메서드가 전혀 필요하지 않아야 한다.
        private sealed class Window : IPresentationLineSurface, IPresentationStackView, IPresentationMessengerView,
            IPresentationDialogueBoxView, IPresentationPrinterLayout
        {
            public DialogueBoxKind DefaultKind { get; set; }
            public TMP_Text GetNameText() => throw new InvalidOperationException();
            public void ApplySurfaceLayout(DialogueSurfaceLayoutPresetDBSO.Entry entry) => Assert.Fail();
            public void ResetPresentationTransform() => Assert.Fail();
            public void PrimeText(string text, string name, bool named) => Assert.Fail();
            public void SetPortrait(Texture portrait, Func<Rect> readCell) => Assert.IsNull(portrait);
            public IPresentationLineSurfaceView View => null;
            public DialogueBoxKind ResolveKind(in PrinterDirective route) => route.Kind;
            public TMP_Text LineTextTarget => throw new InvalidOperationException();
            public LineSurfaceTraits TraitsOf(in LineAppearance appearance) => new(true, false, false);
            public void ShowLine(in LineSurfaceContent content) => Assert.Fail("unexpected render");
            public void CloseImmediate() { }
            public void SetVisibleImmediate(bool visible) => Assert.IsFalse(visible);
            public TMP_Text GetLineText() => throw new InvalidOperationException();
            public void Render(IReadOnlyList<string> previous, string current) => Assert.Fail("unexpected stack");
            public void Render(MessengerHeader header, IReadOnlyList<MessengerEntry> entries, bool animateLast)
                => Assert.Fail("unexpected chat");
            public void PrepareHidden() => Assert.Fail("unexpected fade");
            public Awaitable FadeInAsync(float duration, CancellationToken token) => throw new InvalidOperationException();
            public Awaitable FadeOutAsync(float duration, CancellationToken token) => throw new InvalidOperationException();
        }

        private sealed class Catalog : IPresentationPrinterCatalog
        {
            public int Releases;
            public IEnumerable<string> PlacedIds => Array.Empty<string>();
            public bool TryGetPlaced(string id, out IPresentationDialogueBoxView view)
            {
                view = null;
                return false;
            }

            public bool TryCreate(string key, string id, out IPresentationDialogueBoxView view)
            {
                view = key == "Dialogue" ? new Window() : null;
                return view != null;
            }

            public void Release(string id) => Releases++;
        }

        private static DialogueBoxPresentationController Controller(DialogueSurfaceState state)
        {
            var table = new LineSurfaceTable(new Window());
            table.Register("Phone", new MessengerSurface(new Window()));
            table.Register("Novel", new StackSurface(new Window()));
            return new DialogueBoxPresentationController(table, state, null, null);
        }

        private static void Replay(DialogueBoxPresentationController controller, string body)
        {
            var episode = EpisodeScriptReader.Read("title: test\n---\n" + body + "\n===\n", "test.yarn").Single();
            Assert.IsTrue(episode.IsBaked, string.Join("\n", episode.Refusals));
            foreach (var step in episode.Steps)
            {
                if (step.Kind == EpisodeStepKind.Immediate)
                    Assert.IsTrue(controller.TryRunPrinterCommand(step.Command));
                else controller.ObservePassThroughLine(step.Line, step.Line.Tags.ToArray());
            }
        }

        [Test]
        public void PhoneHistoryAndDisplayedTextMatchAfterSceneReplay()
        {
            const string script = "A: First #line:a\n" +
                "<<at start actor_move Main 0u 2u 12fr linear>>\n" +
                "B: Message #printer=Phone #msg_me=A #msg_back=keep #keepOthers #line:b\n" +
                "A: Thought #printer=Main #thought #keepOthers #line:c\n" +
                "A: Reply #printer=Phone #keepOthers #line:d";
            var state = new DialogueSurfaceState();
            using var flow = Controller(state);
            for (int i = 0; i < 2; ++i)
            {
                Replay(flow, script);
                Assert.AreEqual("Phone", flow.ActivePrinterId);
                var main = state.Find("Main");
                Assert.IsTrue(main.Appearance.Thought && main.IsVisible);
                Assert.AreEqual("Thought", main.Current.Text);
                Assert.IsTrue(state.Active.IsVisible);
                Assert.AreEqual("Message", state.Active.RunBefore.Single().Text);
                Assert.AreEqual("Reply", state.Active.Current.Text);
                flow.ResetScene();
                Assert.IsNull(state.Find("Phone"));
                Assert.IsNull(state.ActiveId);
            }
        }

        [Test]
        public void ClearHideAndLayoutResetHaveSeparateLifetimes()
        {
            var state = new DialogueSurfaceState();
            using var flow = Controller(state);
            Replay(flow, "<<printer Phone>>\nB: First #line:a\n<<printer_hide Phone>>\n" +
                "<<surface_reset>>\nB: Next #boxhide #line:b");
            Assert.IsFalse(state.Active.IsVisible);
            Assert.AreEqual("First", state.Active.RunBefore.Single().Text);
            Assert.AreEqual("Phone", state.Section);
            Assert.IsTrue(flow.TryRunPrinterCommand(new StageCommand("printer_show", new[] { "Phone" })));
            Assert.IsTrue(state.Active.IsVisible);
            Assert.IsTrue(flow.TryRunPrinterCommand(new StageCommand("printer_clear", new[] { "Phone" })));
            Assert.IsNull(state.Find("Phone"));
            Assert.AreEqual("Phone", state.Section);
            Assert.IsTrue(flow.TryRunPrinterCommand(new StageCommand("printer_reset", Array.Empty<string>())));
            Assert.IsNull(state.Section);
        }

        [Test]
        public void NovelPageBreakAndHiddenLineDoNotLeakIntoTheNextPage()
        {
            var state = new DialogueSurfaceState();
            using var flow = Controller(state);
            Replay(flow, "A #stack #line:a\nB #stack #nvlpage #line:b\nC #stack #line:c");
            Assert.AreEqual("B", state.Active.RunBefore.Single().Text);
            Replay(flow, "Hidden #stack #boxhide #line:d\nD #stack #line:e");
            Assert.IsEmpty(state.Active.RunBefore);
        }

        [Test]
        public void ATemporaryLineDoesNotReplaceTheSectionDefault()
        {
            var state = new DialogueSurfaceState();
            using var flow = Controller(state);
            Replay(flow, "<<printer Phone>>\nA #line:a\nB #printer=Main #line:b\nC #line:c");
            Assert.AreEqual("Phone", state.ActiveId);
            Assert.AreEqual("A", state.Active.RunBefore.Single().Text);
            Assert.IsFalse(state.Find("Main").IsVisible);
        }

        [Test]
        public void DynamicPrinterDoesNotInheritThePreviousInstanceOrSurviveReset()
        {
            var state = new DialogueSurfaceState();
            var catalog = new Catalog();
            var table = new LineSurfaceTable(new Window(), catalog: catalog, make: view => (Window)view);
            using var flow = new DialogueBoxPresentationController(table, state, null, null);
            Replay(flow, "<<printer_spawn Left Dialogue>>\n<<printer Left>>\nOld #line:a");
            Assert.IsTrue(flow.TryGetPrinter("Left", out var old));
            Assert.IsTrue(old.Active && old.Dynamic && old.Visible);
            Assert.AreEqual("Old", old.Body);
            Assert.AreEqual("Dialogue", old.Definition);
            Assert.IsFalse(table.Spawn("Left", "Dialogue"));
            Assert.IsFalse(table.Release("Main"));
            state.SetStyle("Left", "bare_bottom");
            Replay(flow, "<<printer_release Left>>\n<<printer_spawn Left Dialogue>>\nNext #line:b");
            Assert.AreEqual("Main", flow.ActivePrinterId);
            Assert.IsTrue(flow.TryGetPrinter("Left", out var empty));
            Assert.IsFalse(empty.Active || empty.Visible);
            Assert.IsNull(empty.LayoutKey);
            Assert.AreEqual(0, empty.LineCount);
            flow.ResetScene();
            Assert.IsFalse(flow.TryGetPrinter("Left", out _));
            CollectionAssert.AreEquivalent(new[] { "Main" }, flow.PrinterIds);
            Assert.AreEqual(2, catalog.Releases);
        }

        [Test]
        public void SectionKeepsMessagesWithSubtagsWhenInterrupted()
        {
            var state = new DialogueSurfaceState();
            using var flow = Controller(state);
            Replay(flow, "<<printer Phone>>\nFirst #msg=system #line:a\nB #printer=Main #line:b\nReply #msg_now #line:c");
            Assert.IsTrue(flow.TryGetPrinter("Phone", out var result));
            Assert.AreEqual(2, result.LineCount);
            Assert.AreEqual("First", state.Active.RunBefore.Single().Text);
        }

        [Test]
        public void ACustomIdUsesItsOwnPresentationInsteadOfItsName()
        {
            var window = new Window { DefaultKind = DialogueBoxKind.Caption };
            var surface = new DialogueBoxSurface(window, null, null);
            var route = new PrinterDirective(new[] { "printer=Custom" });
            Assert.AreEqual(DialogueBoxKind.Caption, surface.ResolveKind(route));
            window.DefaultKind = DialogueBoxKind.Portrait;
            Assert.AreEqual(DialogueBoxKind.Portrait, surface.ResolveKind(route));
        }

        [Test]
        public void PrinterCommandsCanBeTheOnlyKedSyntaxInAScript()
        {
            const string wire = "<<printer_spawn Left-A Dialogue>>\n<<printer Left-A>>\n" +
                "<<printer_style Left-A bare_bottom>>\nLine #line:example\n<<printer_hide Left-A>>\n" +
                "<<printer_show Left-A>>\n<<printer_clear Left-A>>\n<<printer_reset>>\n<<printer_release Left-A>>";
            string source = KedScript.Format(wire);
            Assert.IsTrue(KedScript.IsSource(source));
            Assert.AreEqual(wire, KedScript.Compile(source));
        }
    }
}
