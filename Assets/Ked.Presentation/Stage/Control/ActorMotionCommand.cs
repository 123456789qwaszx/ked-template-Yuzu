using Ked.Presentation.Core;
using UnityEngine;

// CommandBridge가 같은 코어 파서로 읽은 명령이다.
public sealed class ActorMotionCommandSpec : CommandSpecBase
{
    public ActorMotion Motion { get; }
    public ActorMotionCommandSpec(ActorMotion motion) => Motion = motion;
}

public sealed class ActorMotionCommand : ClaimTweenCommandBase
{
    private readonly ActorMotionRegistry _registry;
    private readonly ActorMotion _motion;
    private ActorMotionRegistry.Target _target;
    private ActorMotionState _from;

    public ActorMotionCommand(ActorMotionRegistry registry, ActorMotionCommandSpec spec)
    {
        _registry = registry;
        _motion = spec.Motion;
        WaitForCompletion = spec.wait;
    }

    public override bool WaitForCompletion { get; }
    protected override float TweenDuration => _target == null ? 0f : _motion.Duration;

    protected override void ResolveRefs()
    {
        _target = _registry.Find(_motion.Id);
        if (_target == null) Debug.LogWarning($"[ActorMotion] 표시 대상 '{_motion.Id}'가 없다.");
    }

    protected override void ClaimTarget()
    {
        if (_target == null) return;
        // 시간 미리보기처럼 현재 보이는 값에서 다음 키로 잇는다. 다른 채널은 그대로 진행한다.
        _target.Claim(_motion.Channel, this);
        _from = _target.State;
    }

    protected override CommandTween CreateTween(float duration) =>
        CommandTweens.Play(this, duration,
            progress => Write(EaseFunctions.Evaluate(_motion.Ease, progress)));

    protected override void OnCommitFinalState()
    {
        Write(1);
        _target?.Release(_motion.Channel, this);
    }

    private void Write(float progress)
    {
        if (_target == null || !_target.Owns(_motion.Channel, this)) return;
        _target.Apply(_target.State.Sample(_motion.Channel, _from, _motion.Target, progress));
    }
}
