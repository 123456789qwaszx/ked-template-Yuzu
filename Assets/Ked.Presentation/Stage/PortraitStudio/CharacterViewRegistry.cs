using System;
using System.Collections.Generic;
using Ked.Presentation.Core;
using UnityEngine;

// 창이 준비한 표시 자리와 읽기 전용 슬롯 참조를 연결한다. 등록을 해제해도 원본은 건드리지 않는다.
public sealed class CharacterViewRegistry : IDisposable
{
    private readonly PresentationStage _stage;
    private readonly CharacterFocusTuningDBSO _focus;
    private readonly Dictionary<(bool, string), Destination> _targets = new();

    public CharacterViewRegistry(PresentationStage stage, CharacterFocusTuningDBSO focus)
    {
        _stage = stage;
        _focus = focus;
    }

    public IDisposable Register(bool cutIn, string id, RectTransform frame,
        Func<bool> visible, Action<bool> onSourceChanged = null)
    {
        if (!frame) throw new ArgumentNullException(nameof(frame));
        var key = (cutIn, id);
        var target = new Destination(this, key, frame, visible, onSourceChanged);
        _targets.Add(key, target);
        return target;
    }

    public bool TryGet(bool cutIn, string id, out CharacterViewSpec view)
    {
        view = _targets.TryGetValue((cutIn, id), out var target) ? target.View : default;
        return !view.IsClear;
    }

    public bool Apply(in CharacterViewSpec view)
    {
        if (!_targets.TryGetValue((view.IsCutIn, view.Id), out var target) || !target.Frame)
            return false;
        target.Bind(view);
        return true;
    }

    // 원본의 몸짓과 표정이 모두 평가된 프레임을 사용한다. 정지 미리보기에도 같은 경로를 쓴다.
    public void Refresh()
    {
        foreach (var target in _targets.Values) target.Refresh();
    }

    public void CopyTo(StageState state)
    {
        foreach (var target in _targets.Values)
            if (!target.View.IsClear) state.SetCharacterView(target.View);
    }

    public IEnumerable<CharacterViewSpec> ActiveViews
    {
        get
        {
            foreach (var target in _targets.Values)
                if (!target.View.IsClear) yield return target.View;
        }
    }

    // 생성·해제와 컷인 열고 닫기는 화면을 재구성한다. 구도만 바꾼 경우는 이전 연결을 복원한다.
    internal Action Capture(in CharacterViewSpec view)
    {
        var key = (view.IsCutIn, view.Id);
        if (!_targets.TryGetValue(key, out var target)) return null;
        var previous = target.View;
        return () =>
        {
            if (!_targets.TryGetValue(key, out var current) || current != target)
                throw new InvalidOperationException("미리보기의 표시 창이 교체되었습니다.");
            current.Bind(previous);
        };
    }

    public void Reset()
    {
        foreach (var target in _targets.Values)
            if (!target.View.IsClear) target.Bind(default);
    }

    public void Dispose()
    {
        foreach (var target in _targets.Values) target.Release();
        _targets.Clear();
    }

    private sealed class Destination : IDisposable
    {
        private readonly CharacterViewRegistry _owner;
        private readonly (bool, string) _key;
        private readonly Func<bool> _visible;
        private readonly Action<bool> _changed;
        private CharacterProjection _projection;
        private bool _showing;

        public CharacterViewSpec View { get; private set; }
        public RectTransform Frame { get; }

        public Destination(CharacterViewRegistry owner, (bool, string) key, RectTransform frame,
            Func<bool> visible, Action<bool> changed)
        {
            _owner = owner;
            _key = key;
            Frame = frame;
            _visible = visible;
            _changed = changed;
        }

        public void Bind(in CharacterViewSpec view)
        {
            View = view;
            _changed?.Invoke(!view.IsClear);
            _showing = false;
            if (view.IsClear)
            {
                Release();
                return;
            }
            Refresh();
        }

        public void Refresh()
        {
            if (View.IsClear) return;
            if (!Frame || !Frame.gameObject.activeInHierarchy || (_visible != null && !_visible()))
            {
                _projection?.Hide();
                _showing = false;
                return;
            }

            _projection ??= new CharacterProjection(Frame, _owner._stage, _owner._focus);
            if (_showing) _projection.Refresh();
            else _projection.Show(View);
            _showing = true;
        }

        public void Release()
        {
            _projection?.Dispose();
            _projection = null;
        }

        public void Dispose()
        {
            if (_owner._targets.TryGetValue(_key, out var current) && current == this)
                _owner._targets.Remove(_key);
            Release();
        }
    }
}
