# Yuzu 화면과 입력 책임

이 문서는 [구조 검토](UI-TRADEOFFS.ko.md) 이후 첫 적용 범위를 정의한다. [이전 구조](UI-ARCHITECTURE.ko.md)와 [레퍼런스](UI-REFERENCE.ko.md)는 비교 자료로 보존한다.

| 소유자 | 결정하는 것 |
| --- | --- |
| UIPresentationFlow | 화면 등록, 화면 스택, Page 교체, 닫힐 때 해제할 작업, 임시 입력과 프레임별 소비 기록 |
| Yuzu 설정 Panel | 공통 제목, 탭, 도움말, 초기화와 복귀. 탭 선택과 복귀 요청을 전달 |
| 설정 Page | 자기 본문, 각 컨트롤의 표시, 키 배정 행과 포커스 표시 |
| PlayScreen의 HUD | 22개 조작과 모드 표시, 단축키 반응, 힌트 및 빠른 창 |
| Yuzu 앱 | 화면 전환, 명령 ID와 허용 조건, 편집 상태, 장치별 저장과 초기화, 대사 진행과 UI 조작 중재 |
| 재생 런타임 | 대사 진행, 스킵 허용과 실제 재생 상태 변경 |

## 화면 전환

```mermaid
flowchart TD
  Title[TitleScreen] --> Settings[YuzuSettingsPanel]
  Play[PlayScreen] --> HUD[본편 조작 띠]
  HUD --> Settings
  HUD --> Popup[퀵 로드 · 설정 · 음량]
  HUD --> Record[RecordPanel / BacklogPanel]
  Play --> Menu[SystemMenuPanel]
  Menu --> Settings
  Settings --> Pages[PageRoot 아래 10개 중 하나]
  Pages --> Keys[키 배정 대기]
  Keys -->|배정 또는 취소| Pages
  Settings -->|닫기| Caller[열었던 화면과 선택 복구]
  Title --> Story[분기표 · 감상실 · 후일담]
  HUD --> Story
```

분기표·감상실·후일담은 다음 적용 범위로 두고 기존 StoryPanel에서 유지한다. 설정과 본편 HUD는 이 경로에 의존하지 않는다. 확인·저장 재시도는 기존 대화창의 승인·취소 규칙을 유지한다.

## 입력 순서

1. 확인창·전환·비활성 상태를 먼저 확인한다. 임시 입력이 있으면 해당 소유자가 처리한다. Esc는 편집이나 열린 작은 창을 먼저 닫는다.
2. 설정 탭 전환은 소유 Panel의 Page만 교체한다. 키 입력 대기 중에는 게임 명령을 실행하지 않는다. 같은 입력으로 아래 화면을 조작하지 않는다.
3. HUD·키보드·마우스·패드는 위치와 무관한 명령 ID를 전달한다. 기존 0~23의 의미와 작품별 저장 영역을 유지한다. 기기별 초기화는 해당 기기만 갱신한다.
4. 선택지에서는 진행과 스킵을 막고 선택 후 Ctrl을 계속 누르고 있으면 다시 판정한다. 토글과 유지 입력을 구별한다. 퀵 창을 조작하는 클릭이 대사를 넘기지 않게 한다.

## 편집과 생명주기

- [설정 프리팹](../Assets/Classic/UI/Screens/Yuzu/Prefabs/YuzuSettingsPanel.prefab) 안의 `SettingsFrame/PageRoot`에 탭별 Page 프리팹이 있다. 공통 프레임, 옵션 쌍, 슬라이더, 화자 네 칸, 명령 목록, 키 입력 칸을 편집 모드에서 확인할 수 있다. 화면과 탭은 각각 Presentation을 가진다.
- [설정 연결](../Assets/Classic/UI/Runtime/Yuzu/YuzuSettings.cs)은 탭에 들어갈 때 해당 페이지에 값과 동작을 연결한다. [페이지](../Assets/Classic/UI/Screens/Yuzu/Scripts/YuzuSettingsPage.cs)는 값을 표시하고 닫힐 때 등록한 리스너를 해제한다. 같은 탭을 다시 눌러도 기존 구독을 먼저 정리한다. [키보드](../Assets/Classic/UI/Runtime/Yuzu/YuzuShortcuts.cs)는 변경된 명령 행만 갱신한다. 이전 배정과 추가 키는 [키 저장소](../Assets/Classic/UI/Common/Scripts/YuzuBindings.cs)에서 불러온다.
- [본편 HUD](../Assets/Classic/UI/Screens/Play/Prefabs/YuzuHudView.prefab)는 PlayScreen 안에서 재사용한다. [버튼](../Assets/Classic/UI/Common/Scripts/YuzuButton.cs)은 글자와 아이콘만 움직이고 판정 영역을 유지한다. [빠른 창](../Assets/Classic/UI/Runtime/Yuzu/YuzuPopupState.cs)은 열기 대기, 이탈 유예와 드래그를 관리한다. [퀵 로드·음량·간단 설정](../Assets/Classic/UI/Screens/Play/Scripts/YuzuQuickPopupView.cs)은 HUD 프리팹의 QuickPopup 아래에 있다. 열 때 현재 값과 동작을 연결하고 닫을 때 구독과 입력을 해제한다.
- [입력 어댑터](../Assets/Classic/UI/Screens/Play/Playback/PlayScreenControls.cs)는 매 프레임 UI 처리 후 `UpdatePlaybackInput`에서 읽기와 Ctrl 상태를 갱신한다. 공통 폴러가 호출하는 `IsInputBlocked`는 그 결과와 뒤늦게 바뀐 UI 상태를 조회한다. 스킵·자동 진행의 허용 조건과 미독 정책은 기존 재생 런타임과 Yuzu 설정에 둔다.

## 검증 경로

[에디터 테스트](../Assets/Classic/Scripts/Editor/YuzuEditorTests.cs)는 편집 가능한 10개 페이지, 중복 없는 명령 목록, CanvasRenderer, 실제 포인터 판정, 설정 재진입과 배정 보존을 확인한다. [검수 전용 Player](../Assets/Classic/UI/Runtime/Yuzu/YuzuCapture.cs)는 본편에서 설정에 진입해 키를 바꾸고 취소한 뒤 같은 줄로 복귀하는 경로, 마우스 드래그, 장치별 초기화, 팝업, 두 선택지와 토글 스킵을 확인한다. 키 조합과 패드 입력은 코드로 검증하므로 실제 장치의 동시 입력은 따로 확인한다.
