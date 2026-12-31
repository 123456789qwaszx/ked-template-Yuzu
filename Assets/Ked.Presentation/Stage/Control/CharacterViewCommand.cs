using System.Collections;
using Ked.Presentation.Core;
using UnityEngine;

public sealed class CharacterViewCommandSpec : CommandSpecBase
{
    public readonly CharacterViewSpec View;
    public CharacterViewCommandSpec(in CharacterViewSpec view) => View = view;
}

public sealed class CharacterViewCommand : CommandBase
{
    private readonly CharacterViewRegistry _views;
    private readonly CharacterViewSpec _view;

    public CharacterViewCommand(CharacterViewRegistry views, CharacterViewCommandSpec spec)
    {
        _views = views;
        _view = spec.View;
    }

    protected override IEnumerator ExecuteInner(CommandRunScope scope)
    {
        Apply();
        yield break;
    }

    protected override void OnSkip() => Apply();

    private void Apply()
    {
        if (!_views.Apply(_view))
            Debug.LogWarning($"[구도] {_view.ChannelKey} 표시 영역이 없습니다. 컷인 열기 또는 초상 프레임 연결을 확인하세요.");
    }
}
