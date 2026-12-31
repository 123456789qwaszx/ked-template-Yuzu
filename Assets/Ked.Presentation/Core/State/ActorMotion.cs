using System;

namespace Ked.Presentation.Core
{
    // 프리팹의 배치, 그림 자체의 배율, 기본 UI 페이드는 그대로 두고 그 위에 더하는 연출이다.
    public enum ActorMotionChannel { Move, Scale, Rotate, Alpha }

    public readonly struct ActorMotionState
    {
        public static readonly ActorMotionState Identity = new(Vec2.Zero, 1, 0, 1);

        public readonly Vec2 Offset;
        public readonly float Scale, Rotation, Alpha;

        public ActorMotionState(Vec2 offset, float scale, float rotation, float alpha)
        {
            Offset = offset;
            Scale = scale;
            Rotation = rotation;
            Alpha = alpha;
        }

        // 같은 시각에 여러 채널을 평가해도 자기 채널만 덮는다.
        public ActorMotionState Sample(ActorMotionChannel channel, ActorMotionState from,
            ActorMotionState to, float progress)
        {
            float Mix(float a, float b) => progress == 1 ? b : a + (b - a) * progress;
            return channel switch
            {
                ActorMotionChannel.Move => new ActorMotionState(
                    new Vec2(Mix(from.Offset.X, to.Offset.X), Mix(from.Offset.Y, to.Offset.Y)), Scale, Rotation, Alpha),
                ActorMotionChannel.Scale => new ActorMotionState(Offset, Mix(from.Scale, to.Scale), Rotation, Alpha),
                ActorMotionChannel.Rotate => new ActorMotionState(Offset, Scale, Mix(from.Rotation, to.Rotation), Alpha),
                ActorMotionChannel.Alpha => new ActorMotionState(Offset, Scale, Rotation,
                    Math.Max(0f, Math.Min(1f, Mix(from.Alpha, to.Alpha)))),
                _ => throw new ArgumentOutOfRangeException(nameof(channel))
            };
        }
    }

    // 무대의 actor(배역 별칭)와 독립적인 표시 객체 ID. 팝업 이름만 기존 무대 키의 소문자 규칙을 따른다.
    public readonly struct ActorMotion
    {
        public readonly string Id;
        public readonly ActorMotionChannel Channel;
        public readonly ActorMotionState Target;
        public readonly float Duration;
        public readonly EaseKind Ease;
        public string ChannelKey => Key(Id, Channel);

        public static string Key(string id, ActorMotionChannel channel) => $"actor:{id}:{channel}";
        public static string PopupId(string name) => "popup." + name.Trim().ToLowerInvariant();

        private ActorMotion(string id, ActorMotionChannel channel, ActorMotionState target,
            float duration, EaseKind ease)
        {
            Id = id;
            Channel = channel;
            Target = target;
            Duration = duration;
            Ease = ease;
        }

        public static bool IsMotion(string name)
            => name is "actor_move" or "actor_scale" or "actor_rotate" or "actor_alpha";

        public static bool TryParse(in StageCommand command, float width,
            out ActorMotion motion, out string reason)
        {
            motion = default;
            string id = command.Arg(0)?.Trim();
            reason = "표시 객체 ID가 없다";
            if (string.IsNullOrEmpty(id)) return false;
            if (id.StartsWith("popup.", StringComparison.Ordinal))
            {
                string name = id.Substring("popup.".Length);
                if (string.IsNullOrWhiteSpace(name)) return false;
                id = PopupId(name);
            }

            ActorMotionState target;
            ActorMotionChannel channel;
            int timeIndex = 2;
            if (command.Name == "actor_move")
            {
                reason = "이동량 x, y는 부호 있는 단위 토큰이어야 한다";
                if (!UnitToken.TryParseSignedPixels(command.Arg(1), width, out float x) || !Finite(x) ||
                    !UnitToken.TryParseSignedPixels(command.Arg(2), width, out float y) || !Finite(y)) return false;
                target = new ActorMotionState(new Vec2(x, y), 1, 0, 1);
                channel = ActorMotionChannel.Move;
                timeIndex = 3;
            }
            else
            {
                reason = "배율은 양수, 회전은 각도, 알파는 0~1 범위의 숫자여야 한다";
                if (!NumberToken.TryParseFloat(command.Arg(1), out float value) || !Finite(value)) return false;
                switch (command.Name)
                {
                    case "actor_scale" when value > 0:
                        channel = ActorMotionChannel.Scale;
                        target = new ActorMotionState(Vec2.Zero, value, 0, 1);
                        break;
                    case "actor_rotate":
                        channel = ActorMotionChannel.Rotate;
                        target = new ActorMotionState(Vec2.Zero, 1, value, 1);
                        break;
                    case "actor_alpha" when value >= 0 && value <= 1:
                        channel = ActorMotionChannel.Alpha;
                        target = new ActorMotionState(Vec2.Zero, 1, 0, value);
                        break;
                    default: return false;
                }
            }

            reason = "시간 또는 이징 이름이 올바르지 않다";
            string nameToken = command.Arg(timeIndex + 1, "Linear");
            if (command.Args.Count > timeIndex + 2 ||
                !DurationToken.TryParseSeconds(command.Arg(timeIndex, "12fr"), out float seconds) || !Finite(seconds) ||
                !Enum.TryParse(nameToken, true, out EaseKind ease) ||
                !string.Equals(nameToken, ease.ToString(), StringComparison.OrdinalIgnoreCase) ||
                !Enum.IsDefined(typeof(EaseKind), ease)) return false;

            motion = new ActorMotion(id, channel, target, seconds, ease);
            reason = null;
            return true;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
