using System;

// 종류 이름과 #text, #msg 등 기존 별칭을 읽는다.
public static class DialogueBoxKindParser
{
    public static bool TryParse(string raw, out DialogueBoxKind kind)
        => TryParseNormalized(DialogueBoxTagNormalizer.Normalize(raw), out kind);

    internal static bool TryParseNormalized(string token, out DialogueBoxKind kind)
    {
        kind = default;

        // `box=surface` 처럼 명시적으로 적은 형태의 접두사를 벗긴다.
        if (token.StartsWith("box=", StringComparison.Ordinal))
            token = token.Substring(4);

        if (token.Length == 0 || char.IsDigit(token[0]))
            return false;

        // 메신저 줄 — #msg로 시작하는 태그(#msg · #msg=system · #msg_now · #msg_me=…)가 하나라도 있으면 메신저다.
        // 정규형에서는 '_'가 빠져 있다(msgnow · msgme=…).
        if (token.StartsWith("msg", StringComparison.Ordinal))
        {
            kind = DialogueBoxKind.Messenger;
            return true;
        }

        switch (token)
        {
            case "surfacebox":
                kind = DialogueBoxKind.Surface;
                return true;

            case "text":
                kind = DialogueBoxKind.OnlyText;
                return true;
        }

        return Enum.TryParse(token, true, out kind);
    }
}
