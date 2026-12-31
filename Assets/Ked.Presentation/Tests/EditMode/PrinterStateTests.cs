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
        private sealed class Reveal : IPresentationLineReveal
        {
            public bool IsRevealing { get; set; } = true;
            public int Completed { get; private set; }

            public void CompleteReveal()
            {
                Completed++;
                IsRevealing = false;
            }
        }

        [TestCase("natural")]
        [TestCase("hurry")]
        [TestCase("next")]
        [TestCase("skip")]
        [TestCase("immediate")]
        [TestCase("stale")]
        [TestCase("abandoned")]
        public void MessengerRevealDefersDisplayAndOnlyItsOwnLineMayFinishIt(string reason)
        {
            var reveal = new Reveal();
            var ctx = new LinePresentationContext { Run = new LinePresentationRun(CancellationToken.None) };
            Assert.IsTrue(LinePresentationFlow.AwaitingReveal(ctx, reveal));
            ctx.Run = new LinePresentationRun(new CancellationToken(reason == "stale"));
            ctx.IsAbandoned = () => reason == "abandoned";
            ctx.IsRapidSkip = reason == "skip";
            ctx.ShouldUseImmediateTransition = reason == "immediate";
            ctx.Token = new LineAdvanceTokens(
                new CancellationToken(reason == "next"),
                new CancellationToken(reason is "hurry" or "stale" or "abandoned"));
            reveal.IsRevealing = reason != "natural";

            Assert.IsFalse(LinePresentationFlow.AwaitingReveal(ctx, reveal));
            Assert.IsFalse(LinePresentationFlow.AwaitingReveal(ctx, reveal));
            Assert.AreEqual(reason is "natural" or "stale" or "abandoned" ? 0 : 1, reveal.Completed);
            Assert.AreEqual(reason is "stale" or "abandoned", reveal.IsRevealing);
        }

        [TestCase("Infinity")]
        [TestCase("NaN")]
        [TestCase("1e400")]
        public void InvalidTypingDelayUsesTheDefault(string seconds)
        {
            MessengerLineTag.Parse(new[] { "msg_typing=" + seconds }, out _, out _, out _, out float delay);
            Assert.AreEqual(-1f, delay);
        }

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
        public void SpeakerLinksRebuildSeparateHistoriesOnSceneReplay()
        {
            const string script = "!printer.link A Phone\n!printer.link B Novel\n" +
                "A: First #line:a\nB: Chapter #line:b\nNarration #line:c\n" +
                "a: Reply #msg_now #line:d\nB: End #keepOthers #line:e";
            var state = new DialogueSurfaceState();
            using var flow = Controller(state);
            for (int pass = 0; pass < 2; pass++)
            {
                Replay(flow, script);
                Assert.AreEqual("Novel", flow.ActivePrinterId);
                Assert.AreEqual("Chapter", state.Active.RunBefore.Single().Text);
                Assert.AreEqual("End", state.Active.Current.Text);
                Assert.AreEqual("Narration", state.Find("Main").Current.Text);
                var phone = state.Find("Phone");
                Assert.IsTrue(phone.IsVisible);
                Assert.AreEqual("First", phone.RunBefore.Single().Text);
                Assert.AreEqual("Reply", phone.Current.Text);
                flow.ResetScene();
                Assert.IsNull(flow.LinkedPrinter("A"));
                Assert.IsNull(flow.LinkedPrinter("B"));
                Assert.IsNull(state.Find("Phone"));
            }
        }

        [Test]
        public void LineAndTagOverrideSectionAndResetRestoresTheSpeakerLink()
        {
            var state = new DialogueSurfaceState();
            using var flow = Controller(state);
            Replay(flow, "<<printer_link A Phone>>\n<<printer Main>>\nA: Section #line:a");
            Assert.AreEqual("Main", flow.ActivePrinterId);
            Replay(flow, "A: Tag #stack #line:b");
            Assert.AreEqual("Novel", flow.ActivePrinterId);
            Replay(flow, "A: Line #msg #printer=Novel #line:c");
            Assert.AreEqual("Novel", flow.ActivePrinterId);
            Assert.AreEqual("Main", flow.SectionPrinterId);
            Replay(flow, "<<printer_reset>>\nA: Link #line:d");
            Assert.IsNull(flow.SectionPrinterId);
            Assert.AreEqual("Phone", flow.ActivePrinterId);
            Replay(flow, "<<printer_hide Phone>>\n<<printer_clear Phone>>\nA: Fresh #line:e");
            Assert.AreEqual("Phone", flow.ActivePrinterId);
            Assert.IsEmpty(state.Active.RunBefore);
            Replay(flow, "<<printer_link A Novel>>\nA: Changed #line:f");
            Assert.AreEqual("Novel", flow.ActivePrinterId);
            Replay(flow, "<<printer_unlink A>>\nA: Default #line:g");
            Assert.AreEqual("Main", flow.ActivePrinterId);
            Assert.IsNull(flow.LinkedPrinter("A"));
        }

        [Test]
        public void ReusingReleasedPrinterIdDoesNotReconnectFormerSpeakers()
        {
            var state = new DialogueSurfaceState();
            var table = new LineSurfaceTable(new Window(), catalog: new Catalog(), make: view => (Window)view);
            using var flow = new DialogueBoxPresentationController(table, state, null, null);
            Replay(flow, "!printer.spawn Left Dialogue\n!printer.link A Left\n!printer.link B Left\n" +
                "!printer.link C Main\nA: Old #line:a");
            Assert.AreEqual("Left", flow.ActivePrinterId);
            Replay(flow, "!printer.release Left\n!printer.spawn Left Dialogue\nB: New #line:b");
            Assert.IsNull(flow.LinkedPrinter("A"));
            Assert.IsNull(flow.LinkedPrinter("B"));
            Assert.AreEqual("Main", flow.LinkedPrinter("C"));
            Assert.AreEqual("Main", flow.ActivePrinterId);
            Assert.IsNull(state.Find("Left"));
        }

        [Test]
        public void QuotedSpeakerNamesRoundTripWithoutChangingPrinterId()
        {
            var state = new DialogueSurfaceState();
            using var flow = Controller(state);
            const string link = "<<printer_link \"Yuzu A\" Phone>>";
            const string unlink = "<<printer_unlink \"Yuzu A\">>";
            foreach (string wire in new[] { link, unlink })
            {
                string source = KedScript.Format(wire);
                Assert.IsTrue(KedScript.IsSource(source));
                Assert.AreEqual(wire, KedScript.Compile(source));
            }

            Replay(flow, KedScript.Format(link) + "\nyuzu a: Hello #line:a");
            Assert.AreEqual("Phone", flow.LinkedPrinter(" Yuzu A "));
            Assert.AreEqual("Phone", flow.ActivePrinterId);
            Replay(flow, KedScript.Format(unlink) + "\nYuzu A: Bye #line:b");
            Assert.AreEqual("Main", flow.ActivePrinterId);
            Assert.IsNull(flow.LinkedPrinter("Yuzu A"));
        }

        [TestCase("printer_link A")]
        [TestCase("printer_link Yuzu A Phone")]
        [TestCase("printer_link \" \" Phone")]
        [TestCase("printer_unlink")]
        [TestCase("printer_unlink A Phone")]
        public void InvalidSpeakerArgumentsRefuseTheEpisode(string command)
        {
            string script = $"title: test\n---\n<<{command}>>\nA: Hello #line:a\n===";
            var episode = EpisodeScriptReader.Read(script, "test.yarn").Single();
            Assert.IsFalse(episode.IsBaked);
            Assert.IsNotEmpty(episode.Refusals);
            Assert.IsFalse(episode.Steps.Any(step => step.Kind == EpisodeStepKind.Immediate));
        }

        [TestCase("printer Phone")]
        [TestCase("printer_link A Phone")]
        [TestCase("printer_unlink A")]
        public void PrinterCommandsCannotRunInsideLineAnchors(string command)
        {
            var warnings = new List<string>();
            string script = $"title: test\n---\n<<at start {command}>>\nA: Hello #line:a\n===";
            var episode = EpisodeScriptReader.Read(script, "test.yarn", warnings).Single();
            Assert.IsTrue(warnings.Any(warning => warning.Contains(command)));
            Assert.IsEmpty(episode.Lines.Single().Anchors.SelectMany(anchor => anchor.Commands));
            Assert.IsFalse(episode.Steps.Any(step => step.Kind == EpisodeStepKind.Immediate));
        }

        [Test]
        public void EpisodeControlAndStageCommandsNeverChangePrinterState()
        {
            var state = new DialogueSurfaceState();
            using var flow = Controller(state);
            Replay(flow, "<<printer Phone>>\n나: 시작 #line:a");
            foreach (string command in new[] { "if", "endif", "detour", "actor_move", "unknown" })
            {
                Assert.IsFalse(YarnCommandTextExtractor.IsImmediate(command));
                Assert.IsFalse(flow.TryRunPrinterCommand(new StageCommand(command, new[] { "Phone" })));
            }
            Assert.IsTrue(state.Active.IsVisible);
            Assert.AreEqual("Phone", state.Section);
        }

        [Test]
        public void ATemporaryCaptionLeavesTheRoomAndSenderIntactOnReplay()
        {
            var state = new DialogueSurfaceState();
            var table = new LineSurfaceTable(new Window());
            table.Register("Phone", new MessengerSurface(new Window()));
            table.Register("Subtitle", new Window());
            using var flow = new DialogueBoxPresentationController(table, state, null, null);
            var bubbles = new List<MessengerEntry>();
            for (int replay = 0; replay < 2; replay++)
            {
                Replay(flow, "<<printer_clear Phone>>\n<<printer Phone>>\n" +
                    "유즈: 도착했어? #msg_room=유즈 #msg_me=나 #msg_back=keep #line:r09_10\n" +
                    "나: 응. #msg_now #line:r09_11\n잠시 후 #printer=Subtitle #keepOthers #line:r09_12");
                Assert.AreEqual("Subtitle", flow.ActivePrinterId);
                Assert.IsTrue(flow.TryGetPrinter("Phone", out var phone));
                Assert.IsTrue(phone.Visible && phone.SelectedForSection && !phone.Active);
                Assert.AreEqual(2, phone.LineCount);
                Replay(flow, "유즈: 여기야. #msg_typing=0.6 #line:r09_13\n<<printer_reset>>");
                Assert.IsNull(flow.SectionPrinterId);
                Assert.AreEqual("Phone", flow.ActivePrinterId);
                Assert.IsFalse(state.Find("Subtitle").IsVisible);
                Assert.IsTrue(MessengerRun.Build(state.RunBefore, state.Active.Current, bubbles, out var room));
                Assert.AreEqual("유즈", room.Title);
                Assert.AreEqual(MessengerBackdrop.Keep, room.Backdrop);
                Assert.AreEqual(3, bubbles.Count);
                Assert.AreEqual(MessengerSide.Right, bubbles[1].Side);
                Assert.IsTrue(bubbles[1].Instant);
                Assert.AreEqual(.6f, bubbles[2].TypingSeconds);
                flow.ResetScene();
            }
        }

        [Test]
        public void PreparingOrDiscardingANovelPageLeavesTheCommittedHistoryUntouched()
        {
            var state = new DialogueSurfaceState();
            var appearance = new LineAppearance(DialogueBoxKind.Stack, null, false, false);
            DialogueBoxCurrentState Prepare(string text, params string[] tags) =>
                state.Prepare("Novel", appearance, new SurfaceRunLine("", text, text, tags),
                    "", false, true, true, true, false);

            state.Commit("Novel", Prepare("one"), false);
            state.Commit("Novel", Prepare("two"), false);
            var discarded = Prepare("discarded");
            Assert.AreEqual(2, discarded.RunBefore.Count);
            var next = Prepare("new", "nvlpage");
            Assert.IsEmpty(next.RunBefore);
            Assert.AreEqual("two", state.Active.Current.Text);
            Assert.AreEqual("one", state.RunBefore.Single().Text);
            state.Commit("Novel", next, false);
            Assert.AreEqual("new", state.Active.Current.Text);
            Assert.IsTrue(state.Active.Persistent);
        }

        [Test]
        public void FullscreenReplacesEachLineAndNeverJoinsNovelHistory()
        {
            var state = new DialogueSurfaceState();
            var table = new LineSurfaceTable(new Window());
            table.Register("Fullscreen", new Window());
            table.Register("Novel", new StackSurface(new Window()));
            using var flow = new DialogueBoxPresentationController(table, state, null, null);
            const string script = "<<printer Novel>>\nA: One #line:a\n<<printer Fullscreen>>\n" +
                "Card one #line:b\nCard two #line:c\n<<printer Novel>>\nB: Two #line:d";
            for (int replay = 0; replay < 2; replay++)
            {
                Replay(flow, script);
                Assert.IsTrue(flow.TryGetPrinter("Fullscreen", out var full));
                Assert.AreEqual(1, full.LineCount);
                Assert.IsFalse(full.Active || full.Visible || full.SelectedForSection);
                Assert.AreEqual("Card two", full.Body);
                Assert.IsTrue(flow.TryGetPrinter("Novel", out var novel));
                Assert.IsTrue(novel.Active && novel.Visible && novel.SelectedForSection);
                Assert.AreEqual(2, novel.LineCount);
                Assert.AreEqual("A: One", state.Active.RunBefore.Single().FullText);
                Replay(flow, "Fresh #nvlpage #line:e");
                Assert.IsEmpty(state.Active.RunBefore);
                flow.ResetScene();
            }
        }

        [Test]
        public void KeepingAnImplicitStackVisibleAlsoKeepsItsPage()
        {
            var state = new DialogueSurfaceState();
            using var flow = Controller(state);
            Replay(flow, "First #stack #line:a\nAside #keepOthers #line:b\nSecond #stack #line:c");
            Assert.AreEqual("First", state.Active.RunBefore.Single().Text);
        }

        [Test]
        public void KeepOthersDoesNotReopenAnAlreadyInterruptedLegacyConversation()
        {
            var state = new DialogueSurfaceState();
            using var flow = Controller(state);
            Replay(flow, "A: Old #msg #line:a\nNarration #line:b\nA: New #msg #keepOthers #line:c");
            Assert.IsTrue(state.Find("Main").IsVisible);
            Assert.IsEmpty(state.Active.RunBefore);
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
