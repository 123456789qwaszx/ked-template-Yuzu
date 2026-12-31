# R09 이후 Classic UI 정리

기준은 `package2`의 `be966df` 이후 작업이다. [Classic.unity](../Assets/Classic/Scenes/Classic.unity)의 KedUIHost가 등록하는 화면 키는 25개다. 별도 수명을 쓰는 ClassicOverlay 7종은 이 수에 포함하지 않는다.

## 어디를 편집하는가

| 대상 | 편집 위치 | 실행 중 바뀌는 것 |
| --- | --- | --- |
| 타이틀과 시스템 메뉴 | [Title](../Assets/Classic/UI/Screens/Title/Prefabs), [SystemMenuPanel](../Assets/Classic/UI/Screens/Menu/Prefabs/SystemMenuPanel.prefab) | 진행 상태, 현재 배정한 키와 언어 |
| 설정 | [YuzuSettingsPanel과 10개 Page](../Assets/Classic/UI/Screens/Yuzu/Prefabs) | 탭 선택, 설정값, 충돌 표시와 포커스. 미리보기 크기는 편집한 값을 기준으로 계산한다. |
| 본편 | [Play 화면과 출력기](../Assets/Classic/UI/Screens/Play/Prefabs), [R09](R09-TEXT-PRINTERS.ko.md) | 대사, 화자, 초상, 표시 중인 출력기와 전환 상태 |
| 선택지 | Classic.unity의 CustomOptionItem과 PlayOptionsView의 OptionsContainer | 항목 수, 문구, 활성 상태, 포커스와 확정. 선택된 그림과 비활성 그림은 Inspector에서 지정한다. |
| 저장과 불러오기 | [SavePage와 LoadPage](../Assets/Classic/UI/Screens/Record/Prefabs)의 카드와 More | 미리보기 이미지, 시각, 잠금, 최근 기록과 선택 상태 |
| 백로그 | [BacklogPanel](../Assets/Classic/UI/Screens/Backlog/Prefabs/BacklogPanel.prefab)의 행과 Feather | 보이스 재생, 점프 가능 여부와 포커스 |
| 분기표·감상실·후일담 | [StoryPanel](../Assets/Classic/UI/Screens/Story/Prefabs/StoryPanel.prefab)의 StoryFrame | 제목과 아이콘, 표시할 탭, 아래 목록의 내용 |
| 음악 감상 | StoryFrame/MusicRoom의 8개 곡 버튼, 페이지, 재생 제어, 음량과 StoryPanel의 AudioSource | 곡명, 해금과 재생 상태. 일시정지와 자연 종료를 구분한다. |
| 분기 선택 | [BranchPanel](../Assets/Classic/UI/Screens/Story/Prefabs/BranchPanel.prefab)의 BranchFrame/Rows/Option | 한 페이지에 표시할 행 수만큼 원본을 복제한다. 기본 5행이며 페이지를 넘길 때 재사용한다. |
| 일반 확인·알림 | [ConfirmPanel과 NoticePanel](../Assets/Classic/UI/Screens/Modal/Prefabs) | 모달 스택에서 입력과 선택 복원을 처리한다. 해상도 변경 확인도 같은 경로를 쓴다. |
| 그림 확대와 장면·자료·후일담 읽기 | [ArtworkDialog와 EpilogueDialog](../Assets/Classic/UI/Overlays) | 아래 화면을 유지하고 입력을 잠근다. 후일담 종료를 취소하면 페이지와 스크롤을 복원한다. |

화면의 번역은 [KedUITexts.csv](../Assets/Classic/UI/Texts/KedUITexts.csv)의 화면 타입과 Ref 이름을 따른다. Inspector에서 자식 이름을 바꿀 때는 Refs와 해당 문구 키도 함께 확인한다.

## D01~D07 디자인 편집

- 시스템 메뉴는 왼쪽 패널에 메뉴 이름과 단축키를 정렬한다. 백로그는 긴 본문과 오른쪽 조작 영역을 분리한다. 일반 배경색은 LogPanel의 Image에 두고, 장면을 복원했을 때의 불투명도 배율만 BacklogPanel의 Preview Opacity로 조절한다.
- 일반·지문·초상 창은 1600×900 기준 본문 31, 화자 28로 맞췄다. 각 창 프리팹에서 DialogueTextViewport와 입력 영역 DialogueTextInput을 함께 조정한다. 넘김 표시는 NextMarker에서 교체한다.
- [YuzuHudView.prefab](../Assets/Classic/UI/Screens/Play/Prefabs/YuzuHudView.prefab)의 Control Bounds에서 하단 버튼 배치 영역을, Hint Delay와 Hint Gap에서 안내 시간과 간격을 바꾼다. 버튼의 상태별 색은 YuzuButton의 ‘하단 메뉴 · 빠른 창’에서 편집한다. 기본 순서는 컴포넌트 메뉴의 ‘기본 버튼 순서로 배치’로 확인한다. 플레이어가 저장한 순서가 있으면 그 순서를 우선한다.
- 하단에 마우스가 닿으면 조작부가 나타난다. READ와 재생 중인 모드, 음성 진행률은 조작부가 닫혀도 표시할 수 있다. 자동 진행·스킵·역방향 탐색 중이거나 빠른 창과 도움말이 보이면 넘김 표시를 숨긴다.

## 유지한 경계

- 입력과 반응은 UIPresentationFlow의 ButtonInteraction, ButtonFeedback, UIAudio를 사용한다. KedButton과 YuzuButton은 각 프리팹에 맞는 외형을 담당한다. 메뉴의 저장·불러오기·백로그 표시는 YuzuBindings에서 현재 키를 읽는다.
- 이전 SettingsPanel과 4개 Page, ExtraPanel과 2개 Page, StoryChapterCard, ConfirmDialog와 ResolutionDialog는 제거했다. 음성 창에서 쓰는 포커스·미리듣기 컴포넌트는 Common/Scripts에 있다.
- StoryFrame 아래의 Content는 분기 노드와 선, 갤러리 카드, 보관 음성 목록을 그릴 기준점이다. [분기표](../Assets/Classic/UI/Runtime/Yuzu/YuzuFlowchart.cs)와 [감상 목록](../Assets/Classic/UI/Runtime/Yuzu/YuzuGallery.cs)의 좌표 계산은 코드에 남아 있다. 새로 그릴 때는 실행 중 만든 Items만 교체한다.
- 출력기 전환은 [KedPrinterView](../Assets/Classic/UI/Screens/Play/Playback/KedPrinterView.cs)가 맡는다. 출력기 선택 규칙·명령·복원은 Ked.Presentation에 둔다. 매크로와 Printer Profile은 보류 중이다.
- 외부 프로젝트의 기존 견본 분기와 검수용 진입점은 동작 조건이 남아 있어 유지했다. 기본 3줄 대본에는 모든 해금 상태와 선택지가 들어 있지 않다.

## D01~D07 확인 결과

Unity 6000.3.16f1의 Validate UI에서 화면 25개와 보조 화면 7개, 참조 검사 50개가 통과했다. EditMode에서 Classic UI 40건과 UIPresentationFlow 37건이 통과했다. Classic 씬에서 기본 대본으로 메뉴와 대화 기록을 여닫고, 하단 메뉴의 음량 창에서 AUTO로 마우스를 옮겨 안내가 복원되는 것을 확인했다. 기본 대본에 없는 실제 음성과 초상 장면은 별도 확인이 필요하다.

## 이전 정리 단계의 검수 기록

Unity 6000.3.16f1의 컴파일러로 Editor 구성 15개와 Player 구성 8개 어셈블리를 확인했다. Unity 네이티브 기능 없이 실행할 수 있는 런타임 테스트 13개 묶음, 262건을 통과했다. 씬 등록, 로컬 파일 ID, 외부 GUID와 번역 키는 정적으로 확인했다. 별도 프로젝트에서 실행한 Unity는 라이선스 연결에 실패해 다음 항목은 실기 확인이 남아 있다.

1. **Tools → KED → Validate UI**와 EditMode 테스트를 실행한다. [StoryPanelTests](../Assets/Classic/Tests/EditMode/StoryPanelTests.cs)는 탭 문구 보존, 음악 조작부, 분기 모달과 해상도 대응을 검사한다.
2. 16:9와 4:3에서 선택지가 여러 개인 장면과 하단 HUD를 확인한다. 설정에서 키를 바꾼 뒤 시스템 메뉴를 열고 주 키, 보조 키, 배정 해제를 확인한다.
3. 감상실 탭과 음악 페이지를 바꾼다. 재생, 일시정지, 자연 종료, 닫기 후 타이틀 음악 재개와 포커스를 확인한다. 후일담의 긴 페이지를 읽다가 종료를 취소한다.
4. 분기 선택을 취소하고 다시 연다. 저장·불러오기에서 빈 슬롯, 최근 기록, 잠긴 카드의 표시와 조작을 확인한다.
