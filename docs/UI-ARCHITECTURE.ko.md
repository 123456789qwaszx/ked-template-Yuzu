# Yuzu UI 구조 조사

> 설정·HUD 개편 전의 조사 기록이다. 현재 구현은 [화면과 입력 책임](UI-OWNERSHIP.ko.md)에서 확인한다.

조사 기준은 Yuzu `36e9039`, UIPresentationFlow `273aa92`, Feed-A-Blackhole-Client 팀 `dev` `27c09ab`, ked-presentation-runtime `ce37406`이다. 코드와 프리팹, 제공된 49장의 캡처를 대조했다. 아래에서 **관찰**과 **다음 설계 후보**를 구분한다. 실행 시간, 키 입력 지연, 애니메이션 길이는 측정하지 않았다.

[구조의 장단점과 공통 개선 후보](UI-TRADEOFFS.ko.md) · [49장 대조표와 키 배정](UI-REFERENCE.ko.md) · [현재 Hierarchy](design/README.md#hierarchy에서-실제-화면-찾기) · [최초 배치 조사](PLAN.ko.md)

## 먼저 보이는 차이

Yuzu에도 화면을 등록하고 쌓고 닫는 `UIManager`와 화면별 이벤트를 정리하는 `KedUIFlow`가 있다. 그런데 설정·분기표·감상실·후일담을 열면 네 경우 모두 관리자가 보는 화면은 `StoryPanel` 하나다. 탭, 키 편집, 읽기 화면을 구별하려면 `KedUIFlow` 내부 변수까지 들여다봐야 한다. **어떤 화면이 열려 있고 어느 입력을 받아야 하는지 Hierarchy와 코드가 서로 다르게 설명한다.**

블랙홀은 열고 닫는 단위를 화면 타입으로 잡고, 그 안에서 바뀌는 행·노드·수치는 해당 화면이 갱신한다. VN 데모는 이 방식을 탭에도 적용한다. Yuzu에서 우선 가져올 부분은 이 경계다.

## 1. UIPresentationFlow가 제공하는 범위

| 단위 | 실제 동작 | 흐름 코드에 남는 결정 |
| --- | --- | --- |
| [Root](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.Root.cs) | 현재 화면 하나. 교체 시 이전 Root의 Page를 닫는다. 같은 Root는 다시 표시할 수 있다. | 타이틀로 나갈 때 남은 Panel을 언제 정리할지 결정한다. |
| [Panel](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.Panel.cs) | 스택 최상단이 활성 입력 대상이다. A → B → C에서 B를 다시 열면 C를 닫고 B로 돌아온다. | 닫기 전 저장, 닫은 뒤 실행할 작업, 재생 중지와 재개를 정한다. |
| [Page](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.Page.cs) | 열린 `IUIPageOwner`마다 현재 Page 하나. `PageRoot`의 직계 자식이어야 한다. 교체하거나 소유자를 닫으면 이전 Page의 종료 처리가 호출된다. | 탭 선택, 내부 스크롤·포커스 복구, 돌아갈 위치를 정한다. |
| [Overlay](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.Overlay.cs) | Panel과 독립적으로 여러 개를 표시할 수 있다. 노출만으로 `HasPanel`이 참이 되지 않는다. | 알림을 통과시킬지, 엔딩 중 입력을 제한할지 정한다. |
| 화면 내부 위젯 | 버튼·행·게이지 같은 부품은 화면의 참조나 템플릿으로 관리할 수 있다. | 재사용, 값 변경, 선택 표시와 효과는 부품이나 소유 화면이 처리한다. |

- [작성 규약](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/docs/AUTHORING.md)대로 에디터에서 명세로 프리팹을 만들고 검사하거나 손으로 만든 프리팹을 등록할 수 있다. [Register](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.cs)는 화면 타입과 `UIViewKey`를 검사하고 초기화한다. `OnInitialize`에서 내부 부품을 한 번 연결하고, 열릴 때마다 바뀌는 게임 쪽 구독은 별도로 관리할 수 있다.
- [ApplyPresentation / SetContext](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.Presentation.cs)는 화면별 명세, 사용자 설정과 디스플레이 정보를 바탕으로 표시 규칙을 적용한다. Page는 소유자의 영역을 쓴다. 언어·테마·글자 크기가 바뀌면 보이는 화면에 다시 적용하며, 화면은 `OnPresented`에서 동적 부품에 테마를 전할 수 있다.
- [PanelInput](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.PanelInput.cs)은 기본적으로 아래 Root의 `CanvasGroup.interactable`을 끄고 선택 대상을 기억·복원한다. 코드가 직접 읽는 `Input.GetKey`와 자동 진행은 이 설정만으로 멈추지 않는다. [ButtonFeedback](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/Animations/ButtonFeedback.cs)은 개별 버튼의 포인터 반응과 소리를 묶는다.

### 두 데모에서 가져올 근거

- [BlackHole 데모](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/README.md#블랙홀-키우기-ui-데모--assetsdemoblackhole)는 타이틀·모드 선택·설정·일시 정지·확인·알림·엔딩 7개를 옮겼다. [별도 DemoFlow](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/Demo/BlackHole/Scripts/Demo/BlackHoleDemoFlow.Settings.cs)로 동작한다. 전투 HUD와 노드 트리 구조는 아래 팀 클라이언트에서 확인했다.
- [VisualNovel 데모](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/Demo/VisualNovel/App/Runtime/VNDemoFlow.Settings.cs)는 `SettingsPanel` 바깥 틀을 유지하고 오디오·텍스트·재생·화면 네 Page를 `SwitchPage`로 바꾼다. Yuzu 10개 탭의 공통 헤더와 하단 버튼을 어디에 둘지 판단하기 좋은 예다. 설정 영속화는 별도로 다뤄야 한다.

## 2. Feed-A-Blackhole 팀 클라이언트

[팀 버전의 Esc 처리](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenFlow.InputKey.cs)는 `TopPanel`을 본다. [개인 저장소의 이전 구현](https://github.com/123456789qwaszx/Feed-A-Blackhole-Client/blob/db83de6e90db36af5322bbfd4b345090f48761df/Assets/Scripts/UI/Flow/ScreenFlow.InputKey.cs)은 `_settingsOpen`과 `_pauseOpen`을 따로 추적한다. 아래 그림은 팀 버전을 기준으로 한다.

[GameBootstrap](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/App/GameBootstrap.cs#L176-L210)이 UI, 설정 동기화, 언어별 문구, 버튼 소리, 전환, 키 입력과 `ScreenFlow`를 조립한다. [화면 등록](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/App/GameBootstrap.cs#L332-L356)과 [ScreenPresentations](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenPresentations.cs)는 게임 흐름이 사용할 화면과 각 표시 명세를 정한다.

```text
Root      TitleScreen   BattleScreen   SettlementScreen   UpgradeScreen
                                                          └─ PageRoot
                                                             └─ NodeTreeView
Panel     ModeSelectPanel   PausePanel   SettingsPanel   ConfirmPanel
Overlay   NoticeOverlay     EndingOverlay
```

같은 줄에는 등록된 화면들을 나열했다. 실제 Panel을 쌓는 순서는 진입 경로에 따라 달라진다.

```mermaid
flowchart LR
  Key["KeyInput"] -->|키 이벤트| Flow["ScreenFlow"]
  View["Screen / Panel / Page"] -->|클릭·선택 이벤트| Flow
  Flow -->|열기·닫기| Mgr["UIManager"]
  Mgr -->|표시 규칙 적용| View
  Flow -->|게임 명령| Game["전투 상태"]
  Game -->|현재 수치| Hud["BattleHud"]
  Hud -->|Show / ShowIdle| Battle["BattleScreen"]
  Battle -->|PauseClicked| Flow
  Flow -->|설정 변경| Prefs["GameSettings"]
  Prefs --> Sync["UISettingsSync"]
  Sync -->|SetContext| Mgr
```

### 열기와 닫기

[TitleScreen](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Screens/TitleScreen.cs#L48-L58)은 설정 버튼을 누르면 `SettingsClicked`를 보낸다. [ScreenFlow.Title](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenFlow.Title.cs)가 이 이벤트를 `OpenSettings`에 연결한다. [BindView](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenFlow.cs#L75-L127)는 재표시할 때 남은 구독을 먼저 풀고 `AddBinding`이 해제 함수를 화면별로 모은다. 닫거나 폐기할 때 역순으로 해제한다.

```mermaid
sequenceDiagram
    participant B as BattleScreen
    participant F as ScreenFlow
    participant U as UIManager
    participant P as PausePanel
    participant S as SettingsPanel
    participant G as GameSettings
    B->>F: PauseClicked
    F->>F: CanPause 확인 후 전투 정지
    F->>U: PushPanel(PausePanel)
    P->>F: SettingsClicked
    F->>U: PushPanel(SettingsPanel)
    F->>S: BindView 후 Build(SettingItems)
    S->>F: SliderChanged(id, level)
    F->>G: SetLevel(id, level)
    S->>F: BackClicked
    F->>G: Save()
    F->>U: PopPanel(Unbind)
    Note over B,P: PausePanel로 복귀, 전투 정지 유지
    P->>F: ResumeClicked
    F->>U: PopPanel(Unbind)
    F->>F: 전투 재개
```

- [Pause](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenFlow.Pause.cs)에서 설정을 닫는 동작과 전투 재개가 분리되어 있다. Esc는 전투에서 `PausePanel`이 맨 위일 때만 재개한다. 설정이 위에 있으면 이 경로로 재개되지 않는다.
- [Confirm](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenFlow.Confirm.cs)은 확인 시 콜백을 꺼내 비우고 창을 닫은 다음 한 번 실행한다. [Notice](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenFlow.Notice.cs)와 [Ending](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenFlow.Ending.cs)은 각각 Overlay이며 엔딩은 키 처리에서 별도로 보호한다.

### 동적 UI는 어디까지 만드는가

| 사례 | 구성 시점 | 이후 갱신과 종료 |
| --- | --- | --- |
| [설정 흐름](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenFlow.Settings.cs)과 [SettingsPanel](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Screens/Settings/SettingsPanel.cs#L105-L145) | 열 때 `Build`가 기존 행을 지우고 종류별 [SettingRow](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Screens/Settings/SettingRow.cs) 템플릿을 복제한다. | 언어 변경은 `Relabel`이 ID로 행을 찾아 표시만 바꾼다. 스크롤을 보존한다. [UISettingsSync](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Theme/UISettingsSync.cs)가 관련 설정을 UIContext에 반영한다. |
| [BattleHud](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Screens/Battle/BattleHud.cs#L24-L52)와 [BattleScreen](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Screens/Battle/BattleScreen.cs) | [전투 진입](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenFlow.Battle.cs)에서 버튼 이벤트를 잇고 초기 상태를 표시한다. | 매 프레임 현재 Root를 확인해 전투 값을 표시 값으로 바꾼다. 화면은 수치와 연출을 갱신한다. 일시 정지와 종료는 이벤트로 보낸다. |
| [노드 트리 흐름](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenFlow.NodeTreeView.cs)과 [NodeTreeView](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Screens/Upgrade/NodeTreeView.cs) | UpgradeScreen의 Page로 열고 `Build`로 노드·선·영역을 만든다. | `Show`로 상태를 입힌다. 이동과 선택은 뷰에서 처리하고 구매 등 의도를 전달한다. Page 종료 시 구독과 툴팁을 정리한다. |

## 3. Yuzu가 지금 실제로 여는 화면

[KedUIHost.Prepare](../Assets/Classic/UI/Runtime/KedUIHost.cs)는 씬의 화면을 등록하고 보조 화면은 별도 사전으로 넘긴다. `Screens`에 Root 2개, Panel 9개, Page 10개 프리팹이 있고 필수 `ClassicOverlay`는 9종이다. 아래는 주요 진입 경로다.

```text
KedUICanvas
├─ RootLayer
│  ├─ TitleScreen      기존 자식을 끄고 Yuzu 아래 타이틀 버튼을 생성
│  └─ PlayScreen       기존 대사·선택지 + Yuzu 두 개(HUD, 빠른 팝업)
├─ PanelLayer
│  ├─ StoryPanel       Yuzu 아래에 설정 / 분기표 / 감상실 / 후일담 중 하나
│  ├─ SettingsPanel    기존 5개 탭 참조와 4개 Page가 남아 있음
│  ├─ RecordPanel      SavePage / LoadPage / TipsPage / CharactersPage
│  ├─ BacklogPanel     대화 기록
│  └─ 그 밖의 Panel   메뉴, 확인, 안내, 감상, 에피소드 종료
└─ OverlayLayer        ConfirmDialog, RetryDialog, AutoSaveWarning 등
```

### 같은 설정 버튼이 두 경로에 존재한다

```mermaid
flowchart TD
    Title["RefreshTitle"] --> Present["TitleScreen.Present"]
    Present --> Draw["DrawTitle"]
    Draw --> Replace["기존 자식 비활성화 · Yuzu 버튼 생성"]
    Replace -->|설정 클릭| YS["YuzuSettings"]
    Menu["본편 SYSTEM / 메뉴"] --> YS
    YS --> Sheet["OpenSheet → PushPanel StoryPanel"]
    Four["분기표 · 감상실 · 후일담"] --> Sheet
    Sheet --> Clear["DrawSheet → Clear"]
    Clear --> Section["section과 tab에 맞춰 하위 UI 생성"]
    Section -->|탭 전환 · 키 배정| Clear
    Legacy["기존 TitleScreen.SettingsClicked 구독"] -.-> Old["OpenSettings → SettingsPanel → SwitchPage"]
```

- [RefreshTitle](../Assets/Classic/UI/Runtime/Flow/KedUIFlow.Title.cs)는 `root.Present(model)` 뒤에 [DrawTitle](../Assets/Classic/UI/Runtime/Yuzu/YuzuShell.cs)을 호출한다. [YuzuUI](../Assets/Classic/UI/Common/Scripts/YuzuUI.cs)는 `replace=true`이면 기존 직계 자식 전체를 끈 뒤 1920×1080 기준 컨테이너를 만든다. 기존 `SettingsClicked → OpenSettings` 구독을 따라가면 실행 중 보이는 버튼을 놓치게 된다.
- 실제 [설정 탭](../Assets/Classic/UI/Runtime/Yuzu/YuzuSettings.cs)과 [키 배정](../Assets/Classic/UI/Runtime/Yuzu/YuzuShortcuts.cs)은 `DrawSheet`를 다시 부른다. `Clear`는 컨테이너를 유지하고 자식들을 비활성화한 뒤 `Destroy`한다. 슬라이더를 움직일 때마다 일어나는 현상은 아니다. 탭과 버튼을 새로 만든 뒤 포커스를 다시 잡아야 하고, 누르던 버튼의 애니메이션은 이어지기 어렵다.
- [기존 SettingsPanel](../Assets/Classic/UI/Screens/Settings/Scripts/SettingsPanel.cs)은 탭 참조 5개를 가지며 [OpenSettings](../Assets/Classic/UI/Runtime/Flow/KedUIFlow.Settings.cs)가 연결하는 Page는 4개다. 레퍼런스의 10개 탭을 수용하려면 프리팹과 참조도 바꿔야 한다. [RecordPanel](../Assets/Classic/UI/Runtime/Flow/KedUIFlow.Record.cs)은 이미 Page 전환을 쓰므로 같은 프로젝트에서 참고할 수 있다.
- `StoryPanel`이 열린 채 다른 종류의 Sheet로 진입하면 관리자는 같은 Panel을 재표시한다. `section` 변경 전 상태가 스택에 한 층 더 저장되지 않는다. 내부 뒤로 가기는 `BackInYuzu`, `readerBack`, `editShortcut` 등으로 처리한다.

### HUD와 입력

| 경로 | 관찰한 책임 |
| --- | --- |
| [ShowHud / TickHud / RunHud](../Assets/Classic/UI/Runtime/Yuzu/YuzuHud.cs) | 본편 진입 시 버튼 22개를 만들고, 실행 중 표시·잠금·힌트와 팝업을 관리한다. `RunHud(int)`가 차단 판단, 버튼 효과, 저장·이동·재생 호출까지 맡는다. `ShowPopup`은 별도 자식을 지우고 다시 만든다. |
| [YuzuButton](../Assets/Classic/UI/Common/Scripts/YuzuButton.cs) · [YuzuPlate](../Assets/Classic/UI/Common/Scripts/YuzuPlate.cs) | 버튼이 선택·눌림·고정 표시와 애니메이션을 처리한다. `Plate`는 `MaskableGraphic`이며 `CanvasRenderer`를 필수로 선언했다. 이 컴포넌트 조건과 화면 소유권 문제는 별도로 검증한다. |
| [TickClassic](../Assets/Classic/UI/Runtime/Flow/KedUIFlow.Classic.cs) · [TickYuzu](../Assets/Classic/UI/Runtime/Yuzu/YuzuShell.cs) | 키 편집, 팝업, 패널, 읽기, 게임 상태에 따라 여러 곳에서 입력을 거른다. `Ask`가 쓰는 `ConfirmDialog`는 별도 `ClassicOverlay`다. `HasPanel` 외에 `_dialog` 검사가 필요한 이유다. |
| [TryShortcut](../Assets/Classic/UI/Runtime/Yuzu/YuzuShortcuts.cs) · [MousePage](../Assets/Classic/UI/Runtime/Yuzu/YuzuMouse.cs) | 키·패드·제스처를 번호로 바꾸고 `RunHud`를 호출한다. 이 번호가 버튼 위치, 아이콘, 힌트, 팝업 종류, 저장된 배정에 함께 쓰인다. |
| [PlayScreenControls](../Assets/Classic/UI/Screens/Play/Playback/PlayScreenControls.cs#L66-L94) · [AdvanceInputPoller](https://github.com/123456789qwaszx/ked-presentation-runtime/blob/ce37406b95bd6ae44cf173d019c476a60f98e4a5/Assets/Ked.Presentation/Playback/FeatureController/AdvanceInputPoller.cs) | 공통 폴러가 `InputBlocked`를 호출할 때 Yuzu가 Ctrl 유지 여부를 검사하고 실제 스킵을 시작·종료한다. 차단 여부를 묻는 함수에서 재생 상태도 바뀐다. |
| [분기표와 경계 이동](../Assets/Classic/UI/Runtime/Yuzu/YuzuFlowchart.cs) | 다음 장면·선택까지 이동은 `RequestSkipCurrentEpisode`와 `ContinueSkip`을 쓴다. Ctrl 유지 및 일반 스킵과 시작·정지 조건이 다르다. |

### 유지할 Ctrl 동작

[씬 배정](../Assets/Classic/Scenes/Classic.unity#L1575-L1578)에서 공통 Ctrl 감지를 끄고 [ConfigurePlay](../Assets/Classic/UI/Runtime/Flow/KedUIFlow.Play.cs)가 좌우 Ctrl을 읽는다. 선택지가 뜨면 유지 상태를 풀고 스킵을 멈춘다. 선택 후에도 누르고 있으면 다시 허용된 시점에 한 번 시작을 시도한다. 선택 중 손을 떼면 재개하지 않는다. 일반 Panel 차단과 미독 정지는 이 재시작 조건으로 취급하지 않는다.

[ClassicBootstrap](../Assets/Classic/Scripts/Bootstrap/ClassicBootstrap.cs#L550)이 설정한 `AllowRapidSkip`은 일반 스킵과 Ctrl에 같은 `OnlyRead`를 적용한다. 선택 후 자동 진행은 `ResumeAutoAfterChoice`를 쓴다. [선택지 표시](../Assets/Classic/UI/Screens/Play/Playback/ChapterOptionsView.cs)와 실제 스킵 허용 판단을 구별해야 한다.

## 4. 다음 설계에서 확정할 후보

아래는 조사 결과를 토대로 한 초안이다. 구현과 기본 키 변경은 아직 하지 않았다.

| 대상 | 소유 후보 | 지켜야 할 경계 |
| --- | --- | --- |
| 타이틀과 본편 | 기존 `TitleScreen`, `PlayScreen` Root | 보이는 버튼을 프리팹과 참조로 추적할 수 있게 한다. 대사·선택지·타자기 연결은 유지한다. |
| 본편 조작 띠와 미니 창 | PlayScreen 소유 위젯과 HUD 표시 값 변환 코드 | 화면은 포커스·호버·누름·현재 모드를 표시한다. 입력이 들어오면 명령 의도를 보낸다. 미니 창 위에서 대사 진행이 함께 발생하지 않도록 한다. |
| 설정 | 설정 전용 Panel과 PageRoot 아래 10개 탭 | 공통 헤더·도움말·초기화·복귀는 유지한다. 키 배정은 바뀐 행만 갱신한다. 행·화자·슬롯은 템플릿으로 만든다. |
| 분기표·감상실·후일담 | 독립적으로 열고 닫는 Panel, 각 화면 내부 Page 또는 위젯 | 타이틀과 본편에서 연 분기표의 복귀 목적지를 구별한다. 노드 생성과 선택 표시를 분리한다. |
| 확인과 안내 | 입력을 독점하는 확인은 Panel 후보, 병행 표시할 알림은 Overlay 후보 | 현재 `ClassicOverlay`의 저장 재시도·취소·해상도 복구부터 조사해 이중 실행과 입력 누수를 막는다. |
| 단축키·입력 설정 | 위치와 무관한 명령 ID, 장치별 배정, 화면별 허용 조건 | 화면 버튼·키보드·패드·마우스가 같은 명령을 요청한다. Ctrl 유지, 스킵 토글, 경계 이동은 구분한다. 공통 런타임은 실제 재생 가능 여부를 판정한다. |

### 먼저 검증할 흐름

1. 타이틀과 본편 양쪽에서 **설정에 들어가 키 하나를 바꾸고 돌아온다**. 키 편집 중 Esc는 편집만 취소하고 그다음 Esc는 이전 화면으로 돌아가야 한다. 패널을 닫은 키로 대사가 넘어가면 실패다.
2. **키보드·마우스·패드와 HUD에서 같은 명령을 실행한다.** 입력 한 번에 실행과 피드백이 한 번씩 나와야 한다. 설정을 다시 열어도 구독이 늘지 않아야 한다. 키 한 칸 변경 시 다른 행의 인스턴스·스크롤·포커스를 확인한다.
3. **선택지가 보호되는지 확인한다.** 좌우 Ctrl 유지·해제, 읽은 줄·미독 줄, 일반 스킵, 자동 진행, 다음 선택 이동, 확인창 취소를 따로 검사한다. Ctrl을 누른 채 선택해도 선택지 자체를 자동 확정해서는 안 된다.
4. **화면을 늘리기 전에 참조를 검사한다.** [화면 어셈블리](../Assets/Classic/UI/Screens/Ked.Samples.UI.asmdef)에서 앱 흐름을 역참조하지 않는다. [씬 검사](../Assets/Classic/UI/Editor/ClassicSceneUI.cs)의 `Tools/KED/Validate UI`로 화면 타입·Refs·명세 연결을 확인하고, Play 모드에서 반복 열기와 포인터 Raycast를 확인한다. 캡처와 실제 동작 검사는 [대조표](UI-REFERENCE.ko.md)의 미확정 항목을 나눠 기록한다.
