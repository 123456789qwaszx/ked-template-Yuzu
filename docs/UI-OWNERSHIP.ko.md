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
  HUD --> Popup[퀵 로드 · 설정 · 음량 · 직접 저장 · 음성 목록]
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

분기표·감상실·후일담은 다음 적용 범위로 두고 기존 StoryPanel에서 유지한다. 설정과 본편 HUD는 이 경로에 의존하지 않는다. 일반 확인과 알림은 ModalControls와 UIManager의 Panel 스택을 사용한다. 저장 재시도는 기존 대화창의 승인·취소 규칙을 유지한다. [공통 UI 개선 기록](UI-R01-R06.ko.md)에 적용 범위와 점검 방법을 정리했다.

## 입력 순서

1. 확인창·전환·비활성 상태를 먼저 확인한다. 임시 입력이 있으면 해당 소유자가 처리한다. Esc는 편집이나 열린 작은 창을 먼저 닫는다.
2. 설정 탭 전환은 소유 Panel의 Page만 교체한다. 키 입력 대기 중에는 게임 명령을 실행하지 않는다. 같은 입력으로 아래 화면을 조작하지 않는다.
3. HUD·키보드·마우스·패드는 위치와 무관한 명령 ID를 전달한다. 기존 0~23의 의미와 작품별 저장 영역을 유지한다. 기기별 초기화는 해당 기기만 갱신한다.
4. 선택지에서는 대사 진행과 스킵을 막는다. 진행·확정 입력은 선택한 항목에만 보내고, 선택 후 Ctrl을 계속 누르고 있으면 유지 스킵을 다시 판정한다. 토글과 유지 입력을 구별한다. 퀵 창을 조작하는 클릭이 대사를 넘기지 않게 한다.

## 단축키와 저장

- [레퍼런스 대조표](UI-REFERENCE.ko.md)의 배정을 새 기본값으로 사용한다. [명령 목록](../Assets/Classic/UI/Common/Scripts/YuzuCommand.cs)은 키보드 27행, 마우스 24칸, 패드 30칸의 순서를 각각 정의한다. 표시 문구, 저장용 번호, 화면 위치를 독립적으로 유지한다. F4는 DISPLAY 탭, 마우스와 패드의 전체 화면은 기존 전환 명령이다.
- [입력 처리](../Assets/Classic/UI/Runtime/Yuzu/YuzuShortcuts.cs)는 저장된 키·열과 해제를 먼저 적용한 다음 나머지 기본 배정을 채운다. Shift 조합은 정확히 일치할 때만 실행한다. 구버전에서 별도로 배정한 고정·편집·전체 화면 키는 해제 버튼을 표시한다. 장치 초기화는 해당 장치의 배정만 지운다.
- [본편](../Assets/Classic/UI/Runtime/Yuzu/YuzuHud.cs)은 현재 화면과 선택지 상태로 명령을 거른다. 본편 씬에서 재생 폴러의 키 배정은 비워 둔다. 선택지 포커스와 마우스 클릭은 Unity가 처리한다. 키보드와 패드는 선택한 항목의 확정을 명령 경로에서 한 번만 요청한다. Ctrl만으로는 선택하지 않는다.
- [재생 입력](../Assets/Classic/UI/Screens/Play/Playback/PlayScreenControls.cs)은 토글과 물리적인 누름을 구별한다. 처음에는 이전 미독 제한을 양쪽에 적용한다. 이후에는 각각 바꿀 수 있다. 토글 재개는 기본으로 끄며 유지 입력은 선택 후 누름 여부를 다시 확인한다. 역방향 반복은 이전 되감기가 끝나고 이력 위치가 감소한 경우에만 다음 요청을 보낸다.
- [저장](../Assets/Classic/UI/Runtime/Flow/KedUIFlow.SpecialRecords.cs)에서 S는 새 수동 기록을 추가한다. [퀵 기록](../Assets/Classic/Scripts/ProgressionHost/ClassicQuickSave.cs)은 기존 `classic/quick.json`의 최신 한 건과 이전 기록 최대 11건을 한 파일에 쓴다. 최초 저장은 확인하고 이후의 확인 여부는 DIALOG에서 바꾼다. F12와 일반 LOAD 화면은 최신 기록을, 본편 Q.LOAD는 선택한 기록을 연다. 확인 중 기록이 교체되면 요청을 거절한다.
- [빠른 창](../Assets/Classic/UI/Runtime/Yuzu/YuzuPopupState.cs)의 호버 대기는 160ms, 이탈 유예는 140ms, 페이드 인은 90ms다. DISPLAY에서 열기 방식과 버튼·빠른 창 애니메이션을 바꾼다. 이 시간과 S의 저장 위치, 퀵 기록 순환, D의 반복 간격은 정지 화면에서 확인할 수 없어 Yuzu에 맞춰 정했다.

## 편집과 생명주기

- [설정 프리팹](../Assets/Classic/UI/Screens/Yuzu/Prefabs/YuzuSettingsPanel.prefab) 안의 `SettingsFrame/PageRoot`에 탭별 Page 프리팹이 있다. 공통 프레임, 옵션 쌍, 슬라이더, 화자 네 칸, 명령 목록, 키 입력 칸을 편집 모드에서 확인할 수 있다. 화면과 탭은 각각 Presentation을 가진다.
- [설정 연결](../Assets/Classic/UI/Runtime/Yuzu/YuzuSettings.cs)은 탭에 들어갈 때 해당 페이지에 값과 동작을 연결한다. [페이지](../Assets/Classic/UI/Screens/Yuzu/Scripts/YuzuSettingsPage.cs)는 값을 표시하고 닫힐 때 등록한 리스너를 해제한다. 같은 탭을 다시 눌러도 기존 구독을 먼저 정리한다. [키보드](../Assets/Classic/UI/Runtime/Yuzu/YuzuShortcuts.cs)는 변경된 명령 행만 갱신한다. 이전 배정과 추가 키는 [키 저장소](../Assets/Classic/UI/Common/Scripts/YuzuBindings.cs)에서 불러온다.
- [본편 HUD](../Assets/Classic/UI/Screens/Play/Prefabs/YuzuHudView.prefab)는 PlayScreen 안에서 재사용한다. [버튼](../Assets/Classic/UI/Common/Scripts/YuzuButton.cs)은 글자와 아이콘만 움직이고 판정 영역을 유지한다. [빠른 창](../Assets/Classic/UI/Runtime/Yuzu/YuzuPopupState.cs)은 열기 대기, 이탈 유예와 드래그를 관리한다. [퀵 로드·음량·간단 설정·보조 명령](../Assets/Classic/UI/Screens/Play/Scripts/YuzuQuickPopupView.cs)은 HUD 프리팹의 QuickPopup 아래에 있다. 열 때 현재 값과 동작을 연결하고 닫을 때 구독과 입력을 해제한다.
- [입력 어댑터](../Assets/Classic/UI/Screens/Play/Playback/PlayScreenControls.cs)는 매 프레임 UI 처리 후 `UpdatePlaybackInput`에서 읽기와 Ctrl 상태를 갱신한다. 공통 폴러가 호출하는 `IsInputBlocked`는 그 결과와 뒤늦게 바뀐 UI 상태를 조회한다. 스킵·자동 진행의 허용 조건과 미독 정책은 기존 재생 런타임과 Yuzu 설정에 둔다.

## 검증 경로

[에디터 테스트](../Assets/Classic/Scripts/Editor/YuzuEditorTests.cs)는 편집 가능한 10개 페이지, 중복 없는 명령 목록, CanvasRenderer, 실제 포인터 판정, 설정 재진입과 배정 보존을 확인한다. [검수 전용 Player](../Assets/Classic/UI/Runtime/Yuzu/YuzuCapture.cs)는 본편에서 설정에 진입해 키를 바꾸고 취소한 뒤 같은 줄로 복귀하는 경로, 마우스 드래그, 장치별 초기화, 팝업, 두 선택지, 토글 스킵 재개 양쪽 설정을 확인한다. 퀵 저장 13건을 만들고 두 차례 되감은 뒤 12번째 기록을 불러온다. 패드는 Unity 가상 장치로 눌림과 해제를 확인한다. 실제 키보드와 패드의 동시 입력은 별도 실기 확인 대상이다.

### 빠른 창 반응 시간

구현 커밋 `7013eab`을 별도 Windows Player로 빌드했다. 측정용 사본에서 수직 동기화를 끄고 각 프레임 제한마다 15프레임 대기 후 4회 측정했다. `Hover` 호출부터 `Tick`이 창을 요청할 때까지, 창을 활성화한 후 CanvasGroup의 알파가 0.999 이상이 될 때까지, 열자마자 포인터를 바깥에 둔 상태에서 캡처를 해제할 때까지의 시간이다. 페이드와 이탈 유예는 동시에 시작한다.

| 프레임 제한 | 열기 요청 | 페이드 완료 | 이탈 후 닫힘 |
| --- | --- | --- | --- |
| 30fps | 166.7ms | 100.0ms | 166.7ms |
| 60fps | 166.7ms | 100.0~100.2ms | 150.0~150.2ms |
| 120fps | 166.7ms | 91.7ms | 141.7ms |

12회 모두 스킵 버튼 누름 색은 호출한 프레임에 반영됐다. 이 수치는 Yuzu 내부 상태의 변화만 측정했다. 실제 장치 입력부터 모니터 표시까지의 지연과 레퍼런스 게임의 시간값은 포함하지 않는다.
