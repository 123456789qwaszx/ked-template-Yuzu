using System;
using System.Collections.Generic;
using Ked.Presentation.Core;
using UnityEngine;

// 창의 내부 배치, 기본 페이드와 독립인 연출 층. 사전 배치한 창은 장면 경계에서 값만 초기화한다.
// 창을 제거하거나 조립을 해제할 때 등록 토큰을 Dispose하면 원래 부모와 형제 순서로 돌아간다.
public sealed class ActorMotionRegistry
{
    private readonly Dictionary<string, Target> _targets = new(StringComparer.Ordinal);

    public IDisposable Register(string id, RectTransform target)
    {
        Check(id, target);
        var rect = (RectTransform)new GameObject(id + "_Motion", typeof(RectTransform), typeof(CanvasGroup)).transform;
        rect.SetParent(target.parent, false);
        rect.SetSiblingIndex(target.GetSiblingIndex());
        // 원래 부모와 같은 크기를 쓴다. 대상의 앵커 기준점에 피벗을 두면 창 크기가 변해도
        // 회전·배율의 중심 보정에 대상의 anchoredPosition만 필요하다.
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = target.anchorMin + Vector2.Scale(target.anchorMax - target.anchorMin, target.pivot);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        target.SetParent(rect, false);
        return Add(id, rect, target);
    }

    // 이미 연출 전용으로 만든 부모가 있으면 그 자리를 쓴다.
    public IDisposable RegisterWrapper(string id, RectTransform wrapper)
    {
        Check(id, wrapper);
        return Add(id, wrapper, null);
    }

    private void Check(string id, RectTransform target)
    {
        if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("표시 대상 ID가 비어 있다.", nameof(id));
        if (!target) throw new ArgumentNullException(nameof(target));
        if (!_targets.TryGetValue(id, out var previous)) return;
        if (previous.Alive) throw new InvalidOperationException($"표시 대상 '{id}'의 ID가 중복된다.");
        Unregister(id);
    }

    private Target Add(string id, RectTransform wrapper, RectTransform child)
    {
        var target = new Target(this, id, wrapper, child);
        _targets.Add(id, target);
        return target;
    }

    public void Unregister(string id)
    {
        if (!_targets.Remove(id, out var target)) return;
        target.Stop();
        target.Unwrap();
    }

    // 닫히는 팝업은 현재 위치에서 사라진다. 퇴장 중 같은 ID를 재사용할 수 있도록 연결만 먼저 끊는다.
    internal GameObject DetachForExit(string id)
    {
        if (!_targets.Remove(id, out var target)) return null;
        target.Stop();
        return target.Wrapper ? target.Wrapper.gameObject : null;
    }

    public void Reset()
    {
        foreach (var target in _targets.Values)
        {
            target.Stop();
            target.Apply(ActorMotionState.Identity);
        }
    }

    public bool TryGet(string id, out ActorMotionState state)
    {
        var target = Find(id);
        state = target?.State ?? ActorMotionState.Identity;
        return target != null;
    }

    public void CopyTo(StageState state)
    {
        foreach (var pair in _targets)
            if (pair.Value.Alive) state.SetActorMotion(pair.Key, pair.Value.State);
    }

    internal Target Find(string id) =>
        _targets.TryGetValue(id, out var target) && target.Alive ? target : null;

    internal Action Capture(string id)
    {
        Target target = Find(id);
        if (target == null) return null;
        var initial = target.State;
        return () =>
        {
            if (Find(id) != target)
                throw new InvalidOperationException($"표시 대상 '{id}'가 교체됐다.");
            target.Stop();
            target.Apply(initial);
        };
    }

    internal sealed class Target : IDisposable
    {
        private readonly ActorMotionRegistry _owner;
        private readonly string _id;
        private readonly RectTransform _child;
        private readonly CanvasGroup _group;
        private readonly Vector2 _position;
        private readonly Vector3 _scale;
        private readonly Quaternion _rotation;
        private readonly float _alpha;
        private readonly ActorMotionCommand[] _owners = new ActorMotionCommand[4];

        public RectTransform Wrapper { get; }
        public bool Alive => Wrapper && (ReferenceEquals(_child, null) || _child);
        public ActorMotionState State { get; private set; } = ActorMotionState.Identity;

        public Target(ActorMotionRegistry owner, string id, RectTransform wrapper, RectTransform child)
        {
            _owner = owner;
            _id = id;
            Wrapper = wrapper;
            _child = child;
            _position = wrapper.anchoredPosition;
            _scale = wrapper.localScale;
            _rotation = wrapper.localRotation;
            _group = wrapper.GetComponent<CanvasGroup>() ?? wrapper.gameObject.AddComponent<CanvasGroup>();
            _alpha = _group.alpha;
        }

        // 명령 자체가 트윈 키다. 교체 또는 해제된 명령의 늦은 완료가 같은 래퍼에 쓰지 못하게 한다.
        public void Claim(ActorMotionChannel channel, ActorMotionCommand owner)
        {
            int index = (int)channel;
            var previous = _owners[index];
            _owners[index] = owner;
            if (previous != null) CommandTweens.Stop(previous);
        }

        public bool Owns(ActorMotionChannel channel, ActorMotionCommand owner) => _owners[(int)channel] == owner;

        public void Release(ActorMotionChannel channel, ActorMotionCommand owner)
        {
            if (Owns(channel, owner)) _owners[(int)channel] = null;
        }

        public void Stop()
        {
            for (int i = 0; i < _owners.Length; ++i)
            {
                var previous = _owners[i];
                _owners[i] = null;
                if (previous != null) CommandTweens.Stop(previous);
            }
        }

        public void Apply(ActorMotionState state)
        {
            if (!Alive) return;
            State = state;
            var delta = Quaternion.Euler(0, 0, state.Rotation);
            var offset = new Vector2(state.Offset.X, state.Offset.Y);
            if (_child)
            {
                // 원본 위치까지 확대·회전하지 않도록 피벗 기준 보정.
                Vector2 pivot = _child.anchoredPosition;
                offset += pivot - (Vector2)(delta * (Vector3)(pivot * state.Scale));
            }
            Wrapper.anchoredPosition = _position + offset;
            Wrapper.localScale = Vector3.Scale(_scale, new Vector3(state.Scale, state.Scale, 1));
            Wrapper.localRotation = _rotation * delta;
            _group.alpha = _alpha * state.Alpha;
        }

        public void Dispose()
        {
            if (_owner._targets.TryGetValue(_id, out var current) && current == this)
                _owner.Unregister(_id);
        }

        public void Unwrap()
        {
            if (!Wrapper) return;
            if (ReferenceEquals(_child, null))
            {
                Apply(ActorMotionState.Identity);
                return;
            }
            if (_child && _child.parent == Wrapper)
            {
                int index = Wrapper.GetSiblingIndex();
                _child.SetParent(Wrapper.parent, false);
                _child.SetSiblingIndex(index);
            }
            if (Application.isPlaying) UnityEngine.Object.Destroy(Wrapper.gameObject);
            else UnityEngine.Object.DestroyImmediate(Wrapper.gameObject);
        }
    }
}
