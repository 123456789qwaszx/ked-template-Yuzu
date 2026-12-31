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
