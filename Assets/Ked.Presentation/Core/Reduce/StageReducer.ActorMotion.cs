using System;

namespace Ked.Presentation.Core
{
    public static partial class StageReducer
    {
        private static bool ApplyActorMotion(StageState state, in StageCommand cmd,
            StageReducerTuning tuning, out string reason)
        {
            if (!ActorMotion.TryParse(cmd, tuning.ReferenceStageWidth, out var motion, out reason))
                return false;

            if (motion.Id.StartsWith("popup.", StringComparison.Ordinal) &&
                (!state.TryGetPopup(motion.Id.Substring("popup.".Length), out var popup) || !popup.IsOpen))
            {
                reason = $"{motion.Id} 팝업이 열려 있지 않다";
                return false;
            }

            var pose = state.GetActorMotion(motion.Id);
            state.SetActorMotion(motion.Id, pose.Sample(motion.Channel, pose, motion.Target, 1f));
            return true;
        }

        // ID 재사용 시 이전 창의 오프셋이 남지 않도록 동적 생성·해제 경계에서만 잊는다.
        private static bool ResetPrinterMotion(StageState state, in StageCommand cmd, out string reason)
        {
            string id = cmd.Arg(0);
            reason = "출력기 ID가 없다";
            if (string.IsNullOrWhiteSpace(id)) return false;
            state.ResetActorMotion(id);
            state.ClearCharacterView(false, id);
            reason = null;
            return true;
        }
    }
}
