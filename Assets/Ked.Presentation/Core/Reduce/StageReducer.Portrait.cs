namespace Ked.Presentation.Core
{
    /// <summary>
    /// 초상 축 — 변형(pose)과 표정(face·face_swap), 그리고 그 결과인 사이징.
    ///
    /// 어느 커맨드가 어느 축을 건드리는지가 이 묶음의 전부다:
    ///
    ///   커맨드                          변형    표정    사이징
    ///   cast (slot, char, var, emo)     갱신    인자    다시 계산
    ///   face / face_swap (target, emo)  유지    인자    다시 계산
    ///   pose (target, variant)          갱신    —       안 함   (역할 앵커는 다시 놓는다 — 옷마다 배율 · 자리)
    ///
    /// **pose가 사이징을 다시 계산하지 않는 것은 런타임 실동작이다** —
    /// SetPortraitPoseCommandCharR의 스프라이트 교체가 지금 비활성이라 이 시점엔
    /// 아무것도 바뀌지 않고, 다음 face/face_swap이 새 변형으로 resolver를 부를 때 바뀐다.
    ///
    /// 연결된 창도 같은 표정을 조회하도록 마지막 표정 키를 슬롯에 보관한다.
    /// </summary>
    public static partial class StageReducer
    {
        // 전용 촬영소의 독립 연기. 캐스팅과 앵커는 일반 리그를 따르고 카메라 샷은 받지 않는다.
        private static bool ApplyStudioPortrait(
            StageState state, in StageCommand cmd, StageReducerTuning tuning, out string reason)
        {
            const string slot = StageRoles.PortraitSlotKey;
            string characterKey = cmd.Arg(0);
            if (string.IsNullOrWhiteSpace(characterKey))
            {
                reason = "초상 인물이 없다";
                return false;
            }
            if (!SpawnSlot(state, slot, tuning, StageRoles.StudioStageKey, null, DepthLevelLabels.Mid,
                    depthDrivesSize: true, out reason)) return false;
            var cast = new StageCommand("cast", new[] { slot, characterKey, cmd.Arg(1, "a"), cmd.Arg(2, "1") }, cmd.Source);
            if (!ApplyCast(state, cast, tuning, out reason)) return false;
            state.Apply(NodeTargets.FadeIn(StageState.NodeKeyOf(slot, NodeTargets.PortraitParentNodeId)));
            return true;
        }

        /// <summary>
        /// pose (target, variant) — 변형을 갱신하고 그 옷의 역할 앵커로 다시 선다(되돌리기 없이 — 런타임 브리지가
        /// pose 뒤에 SetAnchor(리셋 꺼짐)를 건다). 사이징은 다음 표정 커맨드의 몫이다.
        /// </summary>
        private static bool ApplyPose(
            StageState state, in StageCommand cmd, StageReducerTuning tuning, out string reason)
        {
            if (!TryGetSpawnedSlot(state, cmd, out string slotKey, out reason))
                return false;

            state.SetVariant(slotKey, cmd.Arg(1, PortraitDimensionsFileDto.DefaultVariantKey));
            ApplyRoleAnchorOnly(state, cmd, slotKey, tuning);
            return true;
        }

        /// <summary>face / face_swap (target, emotion) — 표정을 인자로 받아 사이징을 다시 접는다.</summary>
        private static bool ApplyFace(
            StageState state, in StageCommand cmd, StageReducerTuning tuning, out string reason)
        {
            if (!TryGetSpawnedSlot(state, cmd, out string slotKey, out reason))
                return false;

            return ApplyPortraitSizing(state, slotKey, cmd.Arg(1), tuning, out reason);
        }

        /// <summary>
        /// 표정 하나에 대한 사이징 폴드. cast도 같은 자리를 지난다 —
        /// 브리지가 cast를 SetPortraitSprite로 팬아웃하기 때문이다.
        /// </summary>
        private static bool ApplyPortraitSizing(
            StageState state, string slotKey, string emotionKey,
            StageReducerTuning tuning, out string reason)
        {
            state.SetEmotion(slotKey, emotionKey ?? "1");
            if (!NodeTargets.TryPortraitSizing(
                    state, slotKey, emotionKey, tuning.PortraitDimensions,
                    out NodeTarget target, out reason))
            {
                return false;
            }

            state.Apply(target);
            return true;
        }
    }
}
