# Yuzu에서 본 UIPresentationFlow의 장단점과 개선 후보

> 설정·HUD 개편 전의 조사 기록이다. 현재 구현은 [화면과 입력 책임](UI-OWNERSHIP.ko.md)에서 확인한다.

[현재 화면 구조와 호출 경로](UI-ARCHITECTURE.ko.md) · [49장 대조표와 입력 설정](UI-REFERENCE.ko.md)

**권장 방향은 고정된 화면 골격과 데이터에 따라 바뀌는 부품을 분리하고, 양쪽의 입력과 종료 규칙을 맞추는 것이다.** 기존 `UIManager`를 유지하면서 Yuzu의 좌표 기반 제작 방식과 버튼 반응을 살릴 수 있다. 공통 패키지는 여러 앱이 각각 해결하고 있는 문제부터 개선한다. 아래 제안은 구현 전 검토안이다.

## 1. Yuzu가 이 구조를 택한 배경

### 기록으로 확인되는 사실

- [최초 계획](https://github.com/123456789qwaszx/ked-template-Yuzu/blob/3ed1a3c501b458b8950dbc2fb961b5aa33188d25/docs/PLAN.ko.md)은 Classic의 씬과 재생·저장 어댑터 위에 공통 도형으로 만든 화면을 연결하고, Launcher·Workbench까지 검증하는 것을 목표로 했다. [씬 안내](../Assets/Classic/README.md)에도 기존 참조를 유지하려고 이름을 보존했다고 적혀 있다.
- [UIPresentationFlow 제작 규약](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/docs/AUTHORING.md)은 명세가 원본인 화면에서 에디터가 프리팹을 재생성한다. [Classic의 작업 방식](https://github.com/123456789qwaszx/ked-template-classic/blob/44cd7563acaa5bd9770e93096aa8f98c073f0953/Assets/Classic/README.md)은 씬에서 직접 조정한 디자인을 프리팹에 적용한다. Yuzu의 동적 화면은 C#이 원본이고 Play 모드에서 만들어진다. **세 방식은 수정할 위치와 변경을 보존하는 방법이 다르다.**
- Classic `44cd756`, Yuzu 최초 `3ed1a3c`, 조사 기준 `36e9039`의 `Assets/Classic/UI/Screens`를 Git 파일 경로와 blob ID로 대조했다. 두 시점 모두 화면 프리팹 21개 중 20개가 Classic과 동일하다. 차이는 `PlayScreen.prefab` 한 개다. 화면별 Presentation 폴더의 에셋 22개도 두 시점 모두 Classic과 동일하다. 씬 인스턴스의 오버라이드와 실행 중 변경은 이 비교에서 제외했다.
- [KedUIHost](../Assets/Classic/UI/Runtime/KedUIHost.cs#L59-L103)는 글꼴을 넘기고 공통 팔레트·스프라이트 세트는 비워 둔다. [타이틀 명세](../Assets/Classic/UI/Screens/Title/Presentation/Ked.TitleScreenPresentation.asset)와 [StoryPanel 명세](../Assets/Classic/UI/Screens/Story/Presentation/Ked.StoryPanelPresentation.asset)는 비어 있다. 본편은 화면비 Variant가 있고, [대화 기록](../Assets/Classic/UI/Screens/Backlog/Scripts/BacklogPanel.cs)은 실제로 동적 행의 글자를 `Styled`에 등록한다. 프레임워크 활용 정도가 화면마다 다르다.

### 구현에서 추론한 이점

당시 저장소 기록에는 `StoryPanel`을 네 용도로 공유하기로 결정한 직접적인 이유가 없다. 다음은 설계상 얻는 이점이다.

1. **기존 연결을 유지하기 쉽다.** 등록된 패널을 쓰면 새 화면마다 타입·프리팹·표시 명세·씬 배치·검사를 추가하는 작업을 줄일 수 있다. [ClassicSceneUI](../Assets/Classic/UI/Editor/ClassicSceneUI.cs)의 폴더·연결 규칙 중 일부는 이 템플릿이 정한 것이다.
2. **시안을 빠르게 옮길 수 있다.** [YuzuUI](../Assets/Classic/UI/Common/Scripts/YuzuUI.cs)의 `Key`, `Range`, `Stamp`, `Beam`은 1920×1080 좌표로 외형을 정한다. 반복되는 22개 버튼이나 6×4 명령 목록을 한 곳에서 조정할 수 있다.
3. **작품별 데이터 차이를 처리하기 쉽다.** [분기표](../Assets/Classic/UI/Runtime/Yuzu/YuzuFlowchart.cs)는 경로와 선택지 수가, [감상실](../Assets/Classic/UI/Runtime/Yuzu/YuzuGallery.cs)은 해금 목록과 음악·음성 수가 작품과 진행 상황에 따라 바뀐다. 이 값들은 실행 중에 결정된다.
4. **VN 조작감을 바로 조정할 수 있다.** [YuzuButton](../Assets/Classic/UI/Common/Scripts/YuzuButton.cs)은 판정 영역을 고정하고 글자·그림만 움직인다. [HUD](../Assets/Classic/UI/Runtime/Yuzu/YuzuHud.cs)는 마우스가 버튼에서 팝업으로 넘어가는 시간과 단축키 점멸을 직접 제어한다.

좌표 기반 제작, 동적 목록과 버튼 반응은 전용 패널에서도 유지할 수 있다. 설정 한 칸을 바꿀 때는 해당 행과 그 설정을 표시하는 부품만 갱신하면 된다.

## 2. 같은 기준에서 비교

| 판단 기준 | UIPresentationFlow를 활용한 블랙홀·VN 데모 | 현재 Yuzu | Yuzu에서 택할 방식 |
| --- | --- | --- | --- |
| 화면 추가와 수정 | 프리팹·참조·명세를 검증하고 Hierarchy에서 찾을 수 있다. 첫 화면을 연결하는 단계가 많다. | 코드로 위치와 동작을 한 번에 작성한다. 편집 모드에서 결과를 보기 어렵다. | 고정 틀은 에디터에서 보이게 한다. 기존 프리팹은 직접 편집하고, 명세로 만들 새 화면은 원본을 명시한다. |
| 화면 이동과 복귀 | Panel 스택과 Page 소유 관계가 명시적이다. 같은 타입은 한 인스턴스이며 소유자당 현재 Page는 하나다. | `section`과 `tab`만 바꾸면 화면이 바뀐다. 관리자에게 네 목적지가 같은 패널로 보이므로 복귀 상태를 직접 관리한다. | 독립적으로 열고 닫는 단위는 Panel, 한 자리에서 바뀌는 탭은 Page, 동시에 보이는 목록과 상세는 위젯으로 둔다. |
| 동적 데이터 | 블랙홀은 설정 행과 노드를 구성한 뒤 필요한 값만 바꾼다. 생성·갱신·제거 경계를 앱이 정해야 한다. | `Clear → DrawSheet`로 이전 상태를 쉽게 버릴 수 있다. 새로 만든 버튼에서 포커스와 연출을 이어 가려면 복구가 필요하다. | 설정 키 한 칸은 해당 행과 연결된 힌트만 갱신한다. 구조가 바뀐 목록만 다시 구성한다. |
| 외형과 화면비 | 테마·언어·글자 배율·Variant를 재적용한다. 부품마다 역할·원본 값을 연결해야 한다. | 시안 비율을 한 번에 유지한다. 화면비와 긴 번역문에 따른 재배치는 직접 처리한다. | 기준 화면에서 배치를 먼저 맞추고 로고·본문·도구막대별로 배율 규칙을 구분한다. |
| 입력과 애니메이션 | Panel 아래의 선택과 복귀를 지원한다. 직접 폴링하는 키, 입력 대기 중인 컨트롤, 자동 진행의 충돌은 앱에 남는다. | 마우스·패드·단축키 반응을 개별 조율한다. 차단 조건이 분산되고 버튼 순번이 저장 데이터에 연결된다. | 입력을 받을 대상을 먼저 정하고, 그 대상에서 명령 ID를 해석한다. 클릭 실행과 시각 효과는 분리한다. |
| 검증과 성능 | 편집 단계에서 누락과 중복을 잡는다. 유지되는 화면은 초기화·메모리 비용이 있고 런타임 부품에는 추가 검사가 필요하다. | 필요 시 구성이 가능하다. 탭 전환 등에서 생성·파괴가 반복되고, 기존 프리팹만 검사하면 새 UI를 놓친다. | 화면 표시 전 참조 검사와 표시 후 Raycast·구독·포커스 검사를 병행한다. 첫 열기와 반복 수정 비용을 따로 측정한다. |

위 비교는 코드에서 확인한 작업량과 수명 차이다. 프레임 시간, GC 할당량, 메모리 사용량, 제작 시간은 실측하지 않았다.

## 3. 이미 지원하는 기능

| 필요 | 기존 근거 | 적용할 때 주의할 점 |
| --- | --- | --- |
| 좌표 기반 제작 | [UINodes](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Editor/Authoring/UINodes.cs)와 [VN 화면 키트](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/Demo/VisualNovel/KedUI/Common/Editor/KedUIKit.cs), [설정 명세](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/Demo/VisualNovel/KedUI/Screens/Settings/Editor/SettingsSpec.cs) | Yuzu 부품의 좌표·간격·모양을 전용 키트로 유지할 수 있다. [프리팹 저장](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Editor/Authoring/UIPrefabs.cs)은 같은 경로를 덮어쓰므로 수동 편집 중인 원본을 재생성 대상으로 지정하지 않는다. |
| 런타임 부품과 스타일 | [UIParts](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/Widgets/UIParts.cs), [UIStyledElements](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/Presentation/Styled/UIStyledElements.cs), `OnPresented` | 복제한 행도 생성 직후 스타일을 적용할 수 있다. 삭제 시 `RemoveUnder`, `Prune` 등을 쓴다. 행을 식별하고 갱신하는 일은 별개다. |
| 화면 조합과 입력 | [PanelInput](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.PanelInput.cs), [Page](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.Page.cs), [Overlay](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.Overlay.cs) | 포커스는 기존 오브젝트가 유효할 때 복구한다. Overlay는 여러 개를 함께 보일 수 있으므로 일괄 차단하면 알림까지 게임을 멈춘다. |
| 버튼과 부가 조작 | [ButtonFeedback](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/Animations/ButtonFeedback.cs), [RowTooltip](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/Widgets/RowTooltip.cs), [PanZoomView](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/Widgets/PanZoomView.cs) | 툴팁은 보는 용도다. 슬라이더를 잡고 조작하는 창의 수명은 더 길다. [기존 KedButton](../Assets/Classic/UI/Common/Scripts/KedButton.cs)처럼 `Button.onClick`에 실행을 연결했다면 같은 동작을 포인터 콜백에 다시 연결하지 않는다. |

## 4. 공통 패키지 개선 후보

### 우선 1 — 입력을 누가 소유하는지 조회하는 공통 방법

[Panel 차단](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.PanelInput.cs)은 uGUI의 `interactable`과 선택을 관리한다. Yuzu의 [TickClassic](../Assets/Classic/UI/Runtime/Flow/KedUIFlow.Classic.cs), [TickYuzu](../Assets/Classic/UI/Runtime/Yuzu/YuzuShell.cs), [RunHud](../Assets/Classic/UI/Runtime/Yuzu/YuzuHud.cs), [PlayScreenControls](../Assets/Classic/UI/Screens/Play/Playback/PlayScreenControls.cs)는 확인창·포커스·선택지·전환 상태를 각자 확인한다. [공통 폴러](https://github.com/123456789qwaszx/ked-presentation-runtime/blob/ce37406b95bd6ae44cf173d019c476a60f98e4a5/Assets/Ked.Presentation/Playback/FeatureController/AdvanceInputPoller.cs)는 차단되면 입력과 재생 Tick을 함께 건너뛴다.

**제안**은 현재 입력 대상, 뒤로 가기를 받을 대상, 이번 프레임에 이미 처리한 입력을 조회할 수 있게 하는 것이다. 키 입력 대기나 팝업 드래그처럼 잠시 입력을 맡는 부품은 소유 화면과 함께 등록·해제한다. 기존 패널과 포커스 정보를 재사용한다. 앱이 입력을 받아 처리한 결과와 실제 재생 중지 여부를 구분한다.

| 상황 | 공통 계층에서 알려 줄 사실 | Yuzu와 재생 런타임의 결정 |
| --- | --- | --- |
| 키 배정 중 F7 | 키 입력 대기 부품이 입력을 받았음 | 배정으로 처리하고 스킵이나 뒤쪽 버튼을 실행하지 않음 |
| 확인창에서 Enter | 확인창이 확정 입력을 처리했음 | 승인 동작만 한 번 실행하고 같은 키로 아래 대사를 넘기지 않음 |
| 음량 슬라이더 드래그 | 해당 포인터를 조작부가 사용 중 | 드래그를 끝까지 유지하고 대사 클릭을 막음. 자동 진행 정책은 별도 결정 |
| 알림만 표시 | 알림이 입력을 요구하지 않음 | 본편 조작 유지 |
| 선택지에서 Ctrl 유지 | 선택지가 진행 입력을 맡고 있음 | 선택을 자동 확정하지 않음. 선택 후 실제 유지 상태와 미독 정책을 확인하고 스킵 재개 판단 |

공통 UI가 `Ctrl`, 미독, 저장, 자동 진행의 뜻까지 알 필요는 없다. 현재 `InputBlocked` 조회 안에서 스킵을 시작·종료하는 처리는 Yuzu 재생 어댑터에서 명시적인 상태 갱신으로 분리할 후보이다.

### 우선 2 — 화면을 열 때 등록한 정리 작업을 닫을 때 보장

블랙홀의 [ScreenFlow](https://github.com/Anyway-WeMadeIt/Feed-A-Blackhole-Client/blob/27c09ab32d1f0a42c7c98919b614f3eaf5416385/Assets/Scripts/UI/Flow/ScreenFlow.cs#L75-L127)와 Yuzu의 [KedUIFlow](../Assets/Classic/UI/Runtime/Flow/KedUIFlow.cs#L223-L269)가 모두 `BindView → AddBinding → AddCleanup → Unbind`를 구현한다. [Page](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.Page.cs)는 열 때 종료 콜백을 저장한다. [Panel](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIManager.Panel.cs)의 `PushPanel(afterClosed)`는 기존 패널로 돌아가며 제거되는 패널을 처리하며, 나중에 닫을 때는 `PopPanel`이나 `PopAllPanels` 쪽에서 콜백을 다시 넘긴다. Yuzu는 이를 [ModalControls](../Assets/Classic/UI/Screens/Modal/Scripts/ModalControls.cs)에 연결한다.

**제안**은 표시 중인 화면에 구독 해제·임시 입력 해제 작업을 묶고, 닫힘 경로가 달라도 한 번만 정리하는 공용 도우미다. 가려짐·표시 규칙 재적용·실제 종료를 구분한다. 특히 `A → B → C → B`에서 C만 정리되고, B가 중복 구독되지 않으며, 전체 닫기에는 남은 작업만 실행되어야 한다. 저장·취소·복귀 판단은 앱에 둔다.

### 후속 후보 — 반복 위젯, 팝업, 제작 검증

- **반복 위젯**은 [UIBase](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Runtime/UI/UIBase.cs)의 최초 이름 검색과 참조 캐시를 고려해 부모가 목록 컨테이너만 참조하고, 각 행이 내부 부품을 소유하도록 한다. 키 배정 행과 갤러리 등에서 같은 생성·갱신·해제 코드가 반복되면 ID별 갱신 도우미로 추출한다. 풀링과 가상화는 측정 후 판단한다.
- **조작 가능한 팝업**은 버튼에서 창으로 넘어갈 때의 유예, 드래그 유지, 원래 버튼이 사라질 때 닫기, 포커스 복귀를 퀵 로드와 음량 창에서 먼저 검증한다. 노출 시간과 모양은 Yuzu 설정으로 둔다.
- **제작 검증**은 [UIScreenValidation](https://github.com/123456789qwaszx/UIPresentationFlow/blob/273aa925bf83642adc74ca2cd3a65bf7baa40d7e/Assets/UIPresentationFlow/Editor/Authoring/UIScreenValidation.cs)의 정적 검사에 실행 중 만들어진 하위 트리 검사도 연결하는 방향이다. [YuzuEditorTests](../Assets/Classic/Scripts/Editor/YuzuEditorTests.cs)의 `CanvasRenderer` 및 실제 포인터 검사처럼 생성 직후 오류도 잡아야 한다. 이 검사는 [Plate의 필수 컴포넌트 선언](../Assets/Classic/UI/Common/Scripts/YuzuPlate.cs)을 보완한다.

## 5. 첫 적용 범위

**본편 → 설정 → 키보드 → 한 칸 변경 → 복귀**를 먼저 완성한다. 이 한 경로에서 전용 패널과 Page, 동적 행, 키 입력 대기, 저장, 포커스, HUD 피드백을 함께 검증할 수 있다.

1. Yuzu가 관리할 명령 ID와 장치별 배정을 먼저 분리한다. 기존 번호 9가 가리키는 대화 기록이 버튼 이동 뒤에도 유지되어야 한다. 기존 배정이 두 칸을 넘으면 이관 전까지 보존한다.
2. 설정 바깥 틀과 키보드 Page를 편집 모드에서 확인하고, 키 하나를 바꿔도 다른 행의 오브젝트·포커스·스크롤이 유지되는지 확인한다. 10개 탭 모두를 동시에 새로 만들 필요는 없다.
3. 키 배정 취소, 팝업 닫기, 확인창 승인, 선택지에서 Ctrl 유지·해제, 입력 장치 전환을 검사한다. 입력 1회에 명령과 피드백이 각각 한 번 나와야 한다.
4. 같은 경로를 반복해 구독 수와 살아 있는 행 수, 첫 열기 및 한 칸 수정의 할당량을 비교한다. 일반화할 코드는 블랙홀 또는 VN 데모에서도 기존 동작을 유지하는지 확인하고 공통 패키지에 반영한다.
