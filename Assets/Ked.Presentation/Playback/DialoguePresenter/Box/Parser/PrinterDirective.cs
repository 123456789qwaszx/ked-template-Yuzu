using System;

// 줄의 출력 대상이 어디에서 왔는지 기록한다. 창 ID는 태그 이름처럼 정규화하지 않는다.
public enum PrinterSelection { Default, Speaker, Link, Section, Tag, Line }

public readonly struct PrinterDirective
{
    public const string Main = "Main";
    public const string Phone = "Phone";
    public const string Novel = "Novel";
    public const string Portrait = "Portrait";
    public const string Subtitle = "Subtitle";

    public readonly string Id;
    public readonly PrinterSelection Selection;
    public bool Explicit => Selection is PrinterSelection.Line or PrinterSelection.Section or PrinterSelection.Link;
    public readonly bool RetainHistory;
    public readonly bool KeepOthers;
    public readonly bool Typewriter;
    public readonly bool Thought;
    public readonly DialogueBoxKind Kind;
    public readonly DialogueBoxTransitionKind? Transition;

    public PrinterDirective(string[] tags, string section = null, DialogueBoxKind? speaker = null,
        string linked = null)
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
            else
            {
                string token = DialogueBoxTagNormalizer.Normalize(tag);
                if (DialogueBoxTransitionParser.TryParseNormalized(token, out var transition))
                    Transition ??= transition;
                else if (DialogueBoxKindParser.TryParseNormalized(token, out var kind))
                {
                    if (kind == DialogueBoxKind.Thought) Thought = true;
                    else if (kind == DialogueBoxKind.Bare) bare = true;
                    else destination ??= kind;
                }
            }
        }

        // 직접 고른 창은 그 창의 기본 배치를 쓴다. #thought와 #bare는 선택한 창에도 적용할 수 있다.
        Selection = single != null ? PrinterSelection.Line :
            destination.HasValue ? PrinterSelection.Tag :
            section != null ? PrinterSelection.Section :
            linked != null ? PrinterSelection.Link :
            !bare && !Thought && speaker.HasValue ? PrinterSelection.Speaker : PrinterSelection.Default;
        Kind = Selection == PrinterSelection.Tag ? destination.Value :
            bare ? DialogueBoxKind.Bare : Thought ? DialogueBoxKind.Thought :
            Selection == PrinterSelection.Speaker ? speaker.Value : DialogueBoxKind.Surface;
        Id = Selection switch
        {
            PrinterSelection.Line => single,
            PrinterSelection.Section => section,
            PrinterSelection.Link => linked,
            _ => DefaultId(Kind)
        };

        // #msg_now 같은 부가 태그가 붙어도 명령으로 연 대화는 같은 이력을 사용한다.
        RetainHistory = Id == single || Id == (section ?? linked);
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

    // #keepOthers로 남은 창은 앞 창이 사라져도 그대로 둔다. 직접 지정한 페이드는 다시 재생한다.
    internal bool ShouldFadeIn(DialogueBoxTransitionKind transition, bool alreadyVisible)
        => (transition is DialogueBoxTransitionKind.FadeIn or DialogueBoxTransitionKind.FadeOutIn) &&
           (!alreadyVisible || Transition.HasValue);
}
