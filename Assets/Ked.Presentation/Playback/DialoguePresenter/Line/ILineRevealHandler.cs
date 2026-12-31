using System.Threading;
using UnityEngine;

// 타자기가 글을 보이는 동안 부르는 쪽 — 글자 자리의 앵커(InlineCommandTrack) · 자동 진행(AutoAdvanceScheduler).
// 글자 번호는 TMP에 표시되는 위치다. 본문 앵커는 InlineCommandTrack에서 원문 위치로 바꾼다.
public interface ILineRevealHandler
{
    /// <summary>글자를 보이기 시작한다.</summary>
    void OnLineDisplayBegin();

    /// <summary>characterIndex번째 글자가 드러나기 직전. 돌려준 작업이 끝날 때까지 그 글자는 기다린다.</summary>
    Awaitable OnCharacterWillAppear(int characterIndex, CancellationToken cancellationToken);

    /// <summary>글이 다 보였다.</summary>
    void OnLineDisplayComplete();
}
