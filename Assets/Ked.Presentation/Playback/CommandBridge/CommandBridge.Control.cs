using Ked.Presentation.Core;

public sealed partial class StageCommandBridge
{
    private void EnqueueCharacterView(StageCommand command)
    {
        if (CharacterViewSpec.TryParse(command, UnitToken.DefaultReferenceStageWidth, out var view, out var reason))
            Collect(new CharacterViewCommandSpec(view));
        else
            UnityEngine.Debug.LogWarning($"[StageCommandBridge] {command} — {reason}");
    }

    private void EnqueueActorMotion(StageCommand command)
    {
        if (ActorMotion.TryParse(command, UnitToken.DefaultReferenceStageWidth, out var motion, out var reason))
            Collect(new ActorMotionCommandSpec(motion));
        else
            UnityEngine.Debug.LogWarning($"[StageCommandBridge] {command} — {reason}");
    }

    private const float DefaultPauseSeconds = 0.18f;

    // <<pause 시간>> — 다른 커맨드와 같은 시간 토큰(12fr · 0.5s · 0.5). 전경이다 — 그 앵커의 뒤 명령을 붙잡는다(docs/PLAN_line-anchor.md A7).
    private void EnqueueWaitSpec(string durationToken)
        => Collect(new WaitCommandSpec
        {
            duration = YarnDurationParser.Parse(durationToken, DefaultPauseSeconds),
            wait = true,
        });

    private void EnqueuePresentationActorAliasSpec(string aliasSymbol, string roleKey)
        => Collect(new SetPresentationActorAliasCommandSpec
        {
            aliasSymbol = aliasSymbol,
            roleKey = roleKey
        });
}
