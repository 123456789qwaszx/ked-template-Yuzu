using System;

// 원고의 한 줄에서 얻는 정보. 창 ID는 태그 이름처럼 정규화하지 않는다.
public readonly struct PrinterDirective
{
    public const string Main = "Main";
    public const string Phone = "Phone";
    public const string Novel = "Novel";
    public const string Portrait = "Portrait";
    public const string Subtitle = "Subtitle";

    public readonly string Id;
    public readonly bool Explicit;
    public readonly bool KeepOthers;
    public readonly bool Typewriter;
    public readonly bool Thought;
    public readonly DialogueBoxKind Kind;
    public readonly DialogueBoxTransitionKind? Transition;

    public PrinterDirective(string[] tags, string section = null, DialogueBoxKind? speaker = null)
    {
        string single = null;
        DialogueBoxKind? destination = null;
        bool bare = false;
        Thought = KeepOthers = Typewriter = false;
        Transition = null;
        foreach (string raw in tags ?? Array.Empty<string>())
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            string tag = raw.Trim().TrimStart('#');
            if (tag.StartsWith("printer=", StringComparison.OrdinalIgnoreCase) ||
                tag.StartsWith("printer:", StringComparison.OrdinalIgnoreCase))
            {
                if (tag.Length > 8) single ??= tag.Substring(8);
            }
            else if (tag.Equals("keepOthers", StringComparison.OrdinalIgnoreCase)) KeepOthers = true;
            else if (tag.Equals("typewriter", StringComparison.OrdinalIgnoreCase)) Typewriter = true;
            else if (DialogueBoxTransitionParser.TryParse(tag, out var transition))
                Transition ??= transition;
            else if (DialogueBoxKindParser.TryParse(tag, out var kind))
            {
                if (kind == DialogueBoxKind.Thought) Thought = true;
                else if (kind == DialogueBoxKind.Bare) bare = true;
                else destination ??= kind;
            }
        }

        Explicit = single != null || (section != null &&
            (destination == null || section == DefaultId(destination.Value)));
        Kind = destination ?? (bare ? DialogueBoxKind.Bare : Thought ? DialogueBoxKind.Thought :
            Explicit ? DialogueBoxKind.Surface : speaker ?? DialogueBoxKind.Surface);
        Id = single ?? (destination == null ? section : null) ?? DefaultId(Kind);
    }

    public static string DefaultId(DialogueBoxKind kind) => kind switch
    {
        DialogueBoxKind.Messenger => Phone,
        DialogueBoxKind.Stack => Novel,
        DialogueBoxKind.Caption => Subtitle,
        DialogueBoxKind.Portrait or DialogueBoxKind.Thought => Portrait,
        _ => Main
    };

    public DialogueBoxTransitionKind ResolveTransition(bool immediate, bool visible, bool samePrinter)
    {
        if (Transition == DialogueBoxTransitionKind.Hide) return DialogueBoxTransitionKind.Hide;
        if (immediate) return DialogueBoxTransitionKind.Cut;
        if (Transition.HasValue) return Transition.Value;
        if (!visible) return DialogueBoxTransitionKind.FadeIn;
        return samePrinter ? DialogueBoxTransitionKind.Keep : DialogueBoxTransitionKind.FadeOutIn;
    }
}
