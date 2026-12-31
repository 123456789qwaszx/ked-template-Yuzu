public enum DialogueBoxKind
{
    Portrait = 0,
    Speaker = 1,

    // 가운데 자막 — 줄 태그 #caption. 대사창 그림 없이 화면 아래 가운데에 「화자 : 글」로 한 번에 선다(배치의 frame · nameInLine).
    // 위아래의 검은 띠는 글의 모양이 아니라 화면 연출이다(screen_bars — docs/PLAN_screen-cover.md §8).
    Caption = 2,

    OnlyText = 3,
    BlackBook = 4,
    Surface = 5,

    // 속말 — 줄 태그 #thought. 종류는 "어느 배치인가"다: 초상 칸을 켜는지 · 창 색 · 글자색은 그 배치 항목의 값이다
    // (DialogueSurfaceLayoutPresetDBSO.Entry — docs/PLAN_portrait-capture.md §1.5).
    Thought = 6,

    // 메신저(Phone)와 누적 본문(Novel)은 전용 표면을 쓰며, 등록하지 않은 호스트에서는 Main으로 표시한다.
    Messenger = 7,

    // 화자 이름까지 본문에 쌓는다. #stack의 연속 구간과 직접 지정한 창의 이력 수명은 DialogueSurfaceState에서 정한다.
    Stack = 8,

    // 판 없는 대사 — 줄 태그 #bare. 대사창 그림 · 이름표 판 없이 이름, 가는 선, 글만 선다 — 화면 전체 그림 위의 대사.
    // 타자기와 넘김은 보통 대사와 같다. 모양은 그 배치 항목의 값이다(frame = Rule).
    Bare = 9,
}
