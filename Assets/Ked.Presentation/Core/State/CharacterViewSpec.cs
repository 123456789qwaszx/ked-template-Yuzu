using System;

namespace Ked.Presentation.Core
{
    // 원본 슬롯은 읽기 전용이다. 무대와 출력기는 ID의 이름 공간이 서로 다르다.
    public readonly struct CharacterViewSpec
    {
        public readonly bool IsCutIn;
        public readonly string Id;
        public readonly string Slot;
        public readonly CharacterFocusPreset Focus;
        public readonly float Zoom;
        public readonly Vec2 Offset;
        public bool IsClear => Slot == null;
        public string ChannelKey => IsCutIn ? $"cutin:{Id}:view" : $"portrait:{Id}:view";

        public CharacterViewSpec(bool isCutIn, string id, string slot,
            CharacterFocusPreset focus = CharacterFocusPreset.Face, float zoom = 1f, Vec2 offset = default)
        {
            IsCutIn = isCutIn;
            Id = isCutIn ? id.ToLowerInvariant() : id;
            Slot = slot;
            Focus = focus;
            Zoom = zoom;
            Offset = offset;
        }

        public static bool TryParse(in StageCommand cmd, float width,
            out CharacterViewSpec spec, out string reason)
        {
            spec = default;
            reason = "구도 명령은 표시 대상과 원본 슬롯을 지정한다";
            if (cmd.Name is not ("cutin_view" or "portrait_view") || cmd.Args.Count is < 2 or > 6)
                return false;
            bool cutIn = cmd.Name == "cutin_view";
            string id = cmd.Arg(0);
            string slot = cmd.Arg(1);
            if (!ValidKey(id) || !ValidKey(slot)) return false;
            if (cutIn && !StageRoles.CanOpenCutIn(id.ToLowerInvariant()))
            {
                reason = "본 무대와 초상 촬영소는 컷인 창으로 쓸 수 없다";
                return false;
            }
            if (slot == "off")
            {
                reason = "구도 해제에는 추가 인자가 없다";
                if (cmd.Args.Count != 2) return false;
                spec = new CharacterViewSpec(cutIn, id, null);
                reason = null;
                return true;
            }

            string token = cmd.Arg(2, "face");
            reason = $"알 수 없는 초점 '{token}'";
            if (!Enum.TryParse(token, true, out CharacterFocusPreset focus) ||
                !Enum.IsDefined(typeof(CharacterFocusPreset), focus) ||
                !string.Equals(token, focus.ToString(), StringComparison.OrdinalIgnoreCase)) return false;

            reason = "구도 배율은 양수, 중심 보정은 부호 있는 단위 토큰이어야 한다";
            if (!NumberToken.TryParseFloat(cmd.Arg(3, "1"), out float zoom) || !(zoom > 0) || !Finite(zoom) ||
                !UnitToken.TryParseSignedPixels(cmd.Arg(4, "0u"), width, out float x) || !Finite(x) ||
                !UnitToken.TryParseSignedPixels(cmd.Arg(5, "0u"), width, out float y) || !Finite(y)) return false;
            spec = new CharacterViewSpec(cutIn, id, slot, focus, zoom, new Vec2(x, y));
            reason = null;
            return true;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool ValidKey(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            foreach (char c in value)
                if (char.IsWhiteSpace(c) || char.IsControl(c) || "<>[]%#".IndexOf(c) >= 0) return false;
            return true;
        }
    }
}
