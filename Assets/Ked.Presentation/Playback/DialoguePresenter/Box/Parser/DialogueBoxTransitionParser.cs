using System;

// #hide 등의 다른 태그와 구분하기 위해 전환에는 box 접두사를 요구한다.
public static class DialogueBoxTransitionParser
{
    private const string LongPrefix = "boxtransition=";
    private const string ShortPrefix = "box";

    public static bool TryParse(string raw, out DialogueBoxTransitionKind transition)
        => TryParseNormalized(DialogueBoxTagNormalizer.Normalize(raw), out transition);

    internal static bool TryParseNormalized(string token, out DialogueBoxTransitionKind transition)
    {
        transition = default;

        if (!TryStripBoxPrefix(token, out string name))
            return false;

        // FadeOutIn의 저작 표기가 `fade`다 — 열거형 이름과 달라 여기서 받는다.
        if (name == "fade")
        {
            transition = DialogueBoxTransitionKind.FadeOutIn;
            return true;
        }

        // Enum.TryParse는 "0" 같은 숫자 문자열도 받는다 — 종류 파서와 같은 이유로 막는다.
        if (char.IsDigit(name[0]))
            return false;

        return Enum.TryParse(name, true, out transition);
    }

    private static bool TryStripBoxPrefix(string token, out string name)
    {
        name = null;

        if (token.StartsWith(LongPrefix, StringComparison.Ordinal))
        {
            name = token.Substring(LongPrefix.Length);
            return name.Length > 0;
        }

        if (token.StartsWith(ShortPrefix, StringComparison.Ordinal))
        {
            name = token.Substring(ShortPrefix.Length);

            // `box=fade` 처럼 명시 표기로 적은 경우.
            if (name.StartsWith("=", StringComparison.Ordinal))
                name = name.Substring(1);

            return name.Length > 0;
        }

        return false;
    }
}
