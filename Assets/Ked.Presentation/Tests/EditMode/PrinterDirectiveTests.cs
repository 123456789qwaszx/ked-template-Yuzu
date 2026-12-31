using NUnit.Framework;

public sealed class PrinterDirectiveTests
{
    [TestCase("surface", "Main", DialogueBoxKind.Surface)]
    [TestCase("#box=speaker", "Main", DialogueBoxKind.Speaker)]
    [TestCase("portrait", "Portrait", DialogueBoxKind.Portrait)]
    [TestCase("thought", "Portrait", DialogueBoxKind.Thought)]
    [TestCase("caption", "Subtitle", DialogueBoxKind.Caption)]
    [TestCase("text", "Main", DialogueBoxKind.OnlyText)]
    [TestCase("black_book", "Main", DialogueBoxKind.BlackBook)]
    [TestCase("bare", "Main", DialogueBoxKind.Bare)]
    [TestCase("msg=system", "Phone", DialogueBoxKind.Messenger)]
    [TestCase("msg_now", "Phone", DialogueBoxKind.Messenger)]
    [TestCase("stack", "Novel", DialogueBoxKind.Stack)]
    public void RoutesLegacyTags(string tag, string id, DialogueBoxKind kind)
    {
        var route = new PrinterDirective(new[] { tag });
        Assert.AreEqual(id, route.Id);
        Assert.AreEqual(kind, route.Kind);
        Assert.IsFalse(route.Explicit);
    }

    [Test]
    public void EmptyBoxTagDoesNotInterruptSubsequentLayoutOrTransition()
    {
        var tags = new[] { "#box=", "#Box: -_", "#box=portrait", "#Box:Fade_In" };
        Assert.IsTrue(DialogueBoxTagResolver.TryResolveBoxKind(tags, out var kind));
        Assert.IsTrue(DialogueBoxTagResolver.TryResolveTransitionKind(tags, out var transition));
        Assert.AreEqual(DialogueBoxKind.Portrait, kind);
        Assert.AreEqual(DialogueBoxTransitionKind.FadeIn, transition);
        var route = new PrinterDirective(tags);
        Assert.AreEqual(kind, route.Kind);
        Assert.AreEqual(transition, route.Transition);
    }

    [Test]
    public void LineThenLegacyDestinationThenSectionThenSpeaker()
    {
        var tags = new[] { "msg", "#printer=Right-A_1", "keepOthers" };
        var route = new PrinterDirective(tags, "B", DialogueBoxKind.Stack);
        Assert.AreEqual("Right-A_1", route.Id);
        Assert.IsTrue(route.Explicit && route.KeepOthers);
        Assert.AreEqual("Phone", new PrinterDirective(new[] { "msg" }, "B").Id);
        Assert.AreEqual("B", new PrinterDirective(null, "B", DialogueBoxKind.Stack).Id);
        Assert.AreEqual("Novel", new PrinterDirective(null, null, DialogueBoxKind.Stack).Id);
        Assert.AreEqual("Main", new PrinterDirective(null).Id);
    }

    [TestCase("printer=Main", "Main", PrinterSelection.Line, DialogueBoxKind.Surface)]
    [TestCase("portrait", "Portrait", PrinterSelection.Tag, DialogueBoxKind.Portrait)]
    [TestCase("thought", "Side", PrinterSelection.Link, DialogueBoxKind.Thought)]
    [TestCase("bare", "Side", PrinterSelection.Link, DialogueBoxKind.Bare)]
    [TestCase("boxkeep", "Side", PrinterSelection.Link, DialogueBoxKind.Surface)]
    public void RoutingKeepsTheSpeakerLinkIndependentOfAppearance(string tag, string id, PrinterSelection source,
        DialogueBoxKind kind)
    {
        var route = new PrinterDirective(new[] { tag }, null, DialogueBoxKind.Stack, "Side");
        Assert.AreEqual(id, route.Id);
        Assert.AreEqual(source, route.Selection);
        Assert.AreEqual(kind, route.Kind);
    }

    [TestCase("portrait")]
    [TestCase("caption")]
    [TestCase("stack")]
    [TestCase("text")]
    public void ExplicitIdKeepsItsOwnLayoutWhenLegacyTagsArePresent(string other)
    {
        var route = new PrinterDirective(new[] { other, "printer=Main" }, "Phone", null, "Portrait");
        Assert.AreEqual(PrinterSelection.Line, route.Selection);
        Assert.AreEqual("Main", route.Id);
        Assert.AreEqual(DialogueBoxKind.Surface, route.Kind);
    }

    [Test]
    public void LegacyMessageDecorationsDoNotChangeTheHistoryLifetimeOfALink()
    {
        var route = new PrinterDirective(new[] { "msg_now" }, null, null, "Phone");
        Assert.AreEqual(PrinterSelection.Tag, route.Selection);
        Assert.IsTrue(route.RetainHistory);
        Assert.IsFalse(new PrinterDirective(new[] { "msg_now" }).RetainHistory);
    }

    [TestCase("keepOthers", false, false, true)]
    [TestCase("keepOthers", true, false, false)]
    [TestCase("boxfade", true, false, true)]
    [TestCase("boxfadein", true, false, true)]
    [TestCase("boxfade", true, true, false)]
    [TestCase("boxhide", false, false, false)]
    [TestCase("boxcut", false, false, false)]
    public void ReturningToAVisiblePrinterDoesNotFlash(string tag, bool visible, bool immediate, bool fade)
    {
        var route = new PrinterDirective(new[] { tag });
        var transition = route.ResolveTransition(immediate, true, false);
        Assert.AreEqual(fade, route.ShouldFadeIn(transition, visible));
    }

    [TestCase("thought", "bare")]
    [TestCase("bare", "thought")]
    public void AppearanceAndVisibilityAreIndependent(string a, string b)
    {
        var route = new PrinterDirective(new[] { a, b, "boxhide" });
        Assert.AreEqual(DialogueBoxKind.Bare, route.Kind);
        Assert.IsTrue(route.Thought);
        Assert.AreEqual(DialogueBoxTransitionKind.Hide, route.ResolveTransition(true, true, false));
        Assert.AreEqual(DialogueBoxTransitionKind.Hide, route.ResolveTransition(false, true, true));
    }
}
