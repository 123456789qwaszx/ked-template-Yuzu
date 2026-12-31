using System.Collections.Generic;
using UnityEngine;

// 템플릿이 씬 참조와 프리팹 수명을 소유한다. 같은 프리팹을 여러 ID로 열 수 있다.
public interface IPresentationPrinterCatalog
{
    IEnumerable<string> PlacedIds { get; }
    bool TryGetPlaced(string id, out IPresentationDialogueBoxView view);
    bool TryCreate(string key, string instanceId, out IPresentationDialogueBoxView view);
    void Release(string instanceId);
}

// 자막·초상화 등 기본 표시 방식은 인스턴스 이름과 무관하게 프리팹을 따른다.
public interface IPresentationPrinterLayout
{
    DialogueBoxKind DefaultKind { get; }
}

// 프리팹의 로컬 배치와 독립적인 장면 연출을 붙일 최상단 UI.
public interface IPresentationActorView
{
    RectTransform ActorRoot { get; }
}
