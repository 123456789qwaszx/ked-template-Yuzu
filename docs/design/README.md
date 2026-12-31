# Yuzu 1.2 · 여름 주파수 GUI

[후속 시안 · 바람에 접힌 편지](letter/README.md)에서 현재 본편의 해상도별 실측, 선택지 문제와 새 배치 제안을 볼 수 있다. 아래는 기존 여름 주파수 디자인 기록이다.

[시안 원본](concept.png) · [PNG 56개와 Unity 임포트 설정](../../Assets/Classic/UI/Common/Resources/Yuzu) · [공통 스타일 코드](../../Assets/Classic/UI/Common/Scripts/YuzuSkin.cs) · [화면별 구현](../../Assets/Classic/UI/Runtime/Yuzu)

![타이틀, 본편, 설정, 감상실의 첫 시안](concept.png)

## 두 레퍼런스에서 가져온 기준

[첫 번째 49장 분석](../PLAN.ko.md)의 1920×1080 배치는 기능의 기준으로 삼았다. 왼쪽 시작 메뉴 8개, 본편 하단 조작 22개와 분기표의 왼쪽 요약·가운데 경로·오른쪽 챕터 구성이 여기에 해당한다. 두 번째 묶음은 대략 1456~1460 × 814~823의 창을 캡처한 14장이다. 픽셀을 그대로 늘리면 오른쪽과 하단이 달라져 16:9 화면에서의 상대 위치로 비교했다.

| 두 번째 캡처 | 관찰한 형태와 상태 | 최종 적용 |
| --- | --- | --- |
| 161119, 161126 | 인물 중심 배경, 하단 6개 버튼, 영문 제목과 짧은 부제, 포인터가 닿은 항목만 색 전환 | 여름 주파수 표지의 오른쪽 인물과 왼쪽 바다 사이를 살린다. 왼쪽 8개 버튼에 픽토그램을 붙이고 선택은 산호색과 별, 비활성은 회청색으로 구분한다. |
| 161208 | 이어하기에 포인터를 놓으면 저장 시각·미리보기·대사 일부가 나타난다. | 이어하기의 유효 여부와 복구 상태를 사용한다. 이력 상세는 저장·로드 화면에서 확인한다. 타이틀에 별도 저장 카드가 뜨는 동작은 추가하지 않았다. |
| 161133, 161144 | 감상실 상단 탭, 왼쪽 인물별 필터, 가운데 그림 4열, 오른쪽 스크롤. 잠금과 실제 그림의 밀도가 다르다. | 그림·장면·인물·음성 탭을 위로 옮겼다. 앨범은 4×4, 장면과 인물은 3×2, 후일담은 5열이다. 미해금은 자물쇠, 비어 있는 칸은 반투명 별로 표시한다. |
| 161138 | 음원 목록을 여러 열로 분할하고 재생 중인 항목을 따뜻한 색으로 강조한다. | 첫 레퍼런스처럼 오른쪽 음악실을 유지한다. 여덟 곡씩 표시하고 현재 곡을 강조한다. 등록되지 않은 곡에는 빈 버튼을 만들지 않는다. |
| 161150, 161156 | 밝은 바탕, 상단 활성 탭, 두 열의 옵션, 분홍 선택과 푸른 슬라이더, 원형 손잡이, 하단 도움말과 복귀 | 상단 10개 탭은 유지한다. 활성 분류는 청록, 선택한 값은 산호색, 키보드 포커스는 금색이다. 값과 단위를 별도 배지에 표시한다. |
| 161201 | 화자별 음량·미리듣기·음소거를 작은 카드로 묶는다. | 음성 대사를 읽은 화자만 음량 설정에 표시한다. 현재 견본에 화자 음성은 없으며 별도 시험 음성과 초상 카드가 생성되지는 않는다. |
| 161219 | 선택지마다 독립적인 캡슐 배경, 분홍에서 주황으로 변하는 포커스, 뒤쪽 일러스트는 어둡게 남는다. | 선택은 연한 금색과 남색 글자, 일반은 산호색과 흰 글자를 쓴다. 번호·잠금·부가 효과·줄바꿈·스크롤은 기존 선택 컨트롤이 처리한다. |
| 161225 | 아래 약 1/4에 유리 질감의 밝은 창, 위로 솟은 화자 표식, 맨 아래 별도 조작 띠 | 본문은 남색, 이름표는 산호색이다. 하단 띠는 바다색으로 분리했다. 초상이 없는 화자는 유자 마스코트가 자리를 대신한다. |
| 161231, 161236 | 즐겨찾는 음성은 12칸, 재생 제어와 항목 관리가 분리된다. | 보관한 대사는 왼쪽에 상세, 오른쪽 4×3에 재생과 해제를 배치했다. 원본의 정렬·메모 편집 기능은 포함하지 않았다. |
| 161248 | 투명한 기록창, 화자와 대사 분리, 행별 복귀·음성·즐겨찾기 | 실제 기록의 되감기·음성 동작을 유지하고 화자명과 현재 행을 강조했다. 목소리 보관은 하단 별 버튼이나 Shift+V로 한다. |

## 시안 검토와 반영

- 첫 시안의 색상과 그림 밀도는 유지했다. 로고는 견본용 영문 부제를 포함해 따로 제작했다. 작품이 제공하는 `assets/title/logo.png`를 우선 사용한다. 다른 작품에서 로고가 없으면 프로젝트 이름을 실제 글자로 출력한다.
- 시안의 설정 탭 여섯 개와 하단 조작 여섯 개만 남기면 기존 기능에 접근하기 어렵다. 본편에서는 긴 기능명을 포인터 설명으로 옮겼고 빠른 저장과 불러오기는 문자로 유지했다. 각 키와 탭은 독립된 Unity Button이다.
- 시안에 그려진 예시 그림 수와 음악 수는 작품 데이터에 맞춰 줄였다. 신규 일러스트는 바다 배경과 로고, 마스코트에 사용했다. 타이틀 인물과 실제 본편 그림은 여름 주파수의 기존 데이터다. 참고 게임의 캐릭터나 캡처는 포함하지 않았다.
- 첫 Player 캡처에서 슬라이더가 오른쪽으로 넘치는 문제를 찾았다. 채움 영역의 여백을 0으로 고정한 뒤 실제 너비가 트랙 길이와 정규화한 값의 곱에 맞는지 검수 코드에서 검사한다.
- 후일담의 화자가 비었을 때는 작품에 등록한 카드 이름을 표시한다. 세로 카드에는 전용 물결 무늬를 사용한다. 분기표의 미니맵에는 같은 단계의 노드를 나란히 놓는다.

## 1.2 입력과 대화 기록

| 참고 화면 | 적용과 검수 |
| --- | --- |
| 164457, 164500 | 같은 행에서 깃털에 진입하면 배경과 인물의 위치, 크기, 회전, 투명도를 대사가 표시된 시점으로 바꾼다. 포인터가 나가면 원래 장면으로 복귀한다. 미리보기에는 음성이나 스토리 명령을 다시 실행하지 않는다. 별도의 마이크 버튼은 해당 줄의 음성을 재생하고 정지한다. |
| 151638 | 자동 연결은 선으로 잇고 실제 선택지는 분기점과 도착 장면 사이에 남색으로 표시한다. 한 줄에 4개 이상이면 분기점별로 묶어 펼친다. 큰 선택지 창은 분기표의 탐색 위치만 바꾼다. |
| 151503 | 왼쪽의 우클릭 드래그 네 방향과 가운데 클릭 하나에 오른쪽 6열 × 4행 명령 중 하나를 배정한다. 드래그와 클릭을 모두 지원한다. 기존 가운데 드래그도 같은 방향 배정을 따른다. |

| 마우스 설정 | 깃털 미리보기 |
| --- | --- |
| ![마우스](../screens/mouse.jpg) | ![미리보기](../screens/preview.jpg) |

[선택 도중 W를 눌렀을 때의 분기표](../screens/decision.jpg)에서는 읽지 않은 장면 제목을 가려도 선택지 문장은 보인다.

최근 300개 장면의 스프라이트 경로와 배치는 로컬 저장 폴더의 `classic/log-scenes.json`에 보관한다. 장면 전체를 이미지로 복제하지 않는다. 임시 검수 사본은 음성이 없는 견본의 마이크 동작을 확인하기 위해 첫 대사에 짧은 시험 음원을 연결한다.

## 실제 Player

[실제 Player 네 화면을 한 장으로 보기](../screens/player.jpg)

| 타이틀 | 본편 |
| --- | --- |
| ![타이틀](../screens/title.jpg) | ![본편](../screens/first.jpg) |
| ![선택지](../screens/choice.jpg) | ![분기표](../screens/Flow.jpg) |
| ![설정](../screens/settings.jpg) | ![감상실](../screens/Extra.jpg) |
| ![대화 기록](../screens/backlog.jpg) | ![후일담](../screens/epilogue.jpg) |

## Hierarchy에서 실제 화면 찾기

[현재 설정·HUD 구조](../UI-OWNERSHIP.ko.md) · [이전 UI 구조 조사와 화면 흐름](../UI-ARCHITECTURE.ko.md) · [49장 대조표와 단축키 배정](../UI-REFERENCE.ko.md)

Play 모드에서 `KedUICanvas`를 펼친다. [KedUIHost](../../Assets/Classic/UI/Runtime/KedUIHost.cs)가 씬에 배치된 화면을 UIPresentationFlow에 등록한다. `RootLayer`에는 타이틀과 본편이 번갈아 표시되고, `PanelLayer`에는 메뉴가 쌓인다. `OverlayLayer`에는 확인창과 알림이 있다.

| 찾는 화면 | 실행 중 살펴볼 곳 | 화면을 만드는 코드 |
| --- | --- | --- |
| 타이틀 버튼 | `RootLayer → TitleScreen → Yuzu` | [DrawTitle](../../Assets/Classic/UI/Runtime/Yuzu/YuzuShell.cs)가 기존 자식들을 끄고 버튼을 생성한다. |
| 대사와 선택지 | `RootLayer → PlayScreen`, 씬의 `KedOptionItem` | [PlayScreenAdapters](../../Assets/Classic/UI/Screens/Play/Playback/PlayScreenAdapters.cs)가 프리팹의 대사창과 선택지 상자를 재생·진행 런타임에 연결한다. |
| 하단 조작과 빠른 설정 | `RootLayer → PlayScreen → YuzuHudView` | [HUD 프리팹](../../Assets/Classic/UI/Screens/Play/Prefabs/YuzuHudView.prefab)에 22개 버튼이 있다. QuickPopup 아래에는 퀵 로드, 설정, 음량, 저장과 음성의 보조 명령에 쓰는 창이 있다. [YuzuHud](../../Assets/Classic/UI/Runtime/Yuzu/YuzuHud.cs)가 명령·상태와 빠른 창을 연결한다. |
| 설정 | `PanelLayer → YuzuSettingsPanel → SettingsFrame → PageRoot` | [전용 프리팹](../../Assets/Classic/UI/Screens/Yuzu/Prefabs)의 공통 프레임과 10개 탭을 편집한다. [탭 선택과 설정값](../../Assets/Classic/UI/Runtime/Yuzu/YuzuSettings.cs), [키 배정](../../Assets/Classic/UI/Runtime/Yuzu/YuzuShortcuts.cs)을 분리한다. |
| 분기표·감상실·후일담 | `PanelLayer → StoryPanel → Yuzu` | [OpenSheet와 DrawSheet](../../Assets/Classic/UI/Runtime/Yuzu/YuzuShell.cs)가 같은 패널에서 표시할 내용을 바꾼다. |
| 저장·불러오기와 대화 기록 | `PanelLayer`의 `RecordPanel`, `BacklogPanel` | [기록 화면](../../Assets/Classic/UI/Runtime/Flow/KedUIFlow.Record.cs)과 [백로그](../../Assets/Classic/UI/Runtime/Flow/KedUIFlow.Backlog.cs)가 기존 프리팹과 동작을 연결한다. |

타이틀과 본편의 설정은 `OpenYuzuSettings → PushPanel<YuzuSettingsPanel> → SelectSettingsPage → SwitchPage`로 들어간다. Classic의 `SettingsPanel`은 별개의 화면이다. 탭을 바꿀 때 해당 페이지의 구독을 교체하고, 기존 프리팹의 버튼과 슬라이더를 사용한다.

[YuzuUI](../../Assets/Classic/UI/Common/Scripts/YuzuUI.cs)는 1920×1080 기준으로 부품을 배치한다. 설정과 HUD는 프리팹을 편집해 저장한다. 새 구성을 만들 때만 배치 전용 [제작 코드](../../Assets/Classic/UI/Editor/YuzuScreenAuthoring.cs)를 사용한다. 재생성하면 수동으로 편집한 내용이 덮어써진다.

## Unity에서 바꾸는 위치

1. 저장소 루트의 [Open-Yuzu.cmd](../../Open-Yuzu.cmd)를 실행하거나 Unity에서 **Tools → KED → Yuzu → Open Player Scene**을 선택한다. 기존 프리팹 연결을 유지하기 위해 씬 이름은 `Classic.unity`로 두었다. Game 뷰에서 Play를 누른다.
2. **Tools → KED → Yuzu → GUI Library**에서 그림, 조작부, 아이콘을 검색한다. 항목을 클릭해 원본을 선택한다. **Export GUI Package**는 GUI 스프라이트와 .meta를 저장한다. 별도 프로젝트에 가져가면 그림을 쓸 수 있다. 동작까지 확인하려면 원래 Yuzu 프로젝트를 연다.
3. 씬의 `KedOptionItem`과 [PlayScreen 프리팹](../../Assets/Classic/UI/Screens/Play/Prefabs/PlayScreen.prefab)에 선택지와 기본 대화창이 연결된다. 대화창은 1600×900 좌표를 기준으로 [프리셋](../../Assets/Classic/Settings/KedSurfaceLayoutPresetDB.asset)과 프리팹을 함께 맞춘다. 작품별 이미지·여백·폰트 크기는 실행 중에 덮어쓴다.
4. 타이틀과 메뉴는 실행 중 데이터에 맞춰 생성한다. `YuzuShell.cs`는 상단 제목과 타이틀, `YuzuUI.cs`와 `YuzuButton.cs`는 공통 버튼·슬라이더, `YuzuHud.cs`는 본편, `YuzuGallery.cs`와 `YuzuFlowchart.cs`는 감상실과 분기표를 담당한다.
5. GUI를 직접 교체할 때는 기존 .meta를 유지한다. 9분할 경계는 [YuzuArtwork.cs](../../Assets/Classic/UI/Editor/YuzuArtwork.cs)에 정의되어 있다. [GuiArt](../../scripts/GuiArt/Program.cs)는 3개 일러스트를 제외한 53개 PNG의 원본 그리기 코드다. 저장소 루트에서 `dotnet run --project scripts/GuiArt -c Release`를 실행하면 이 53개를 다시 쓴다. 손수 수정한 PNG가 있다면 재생성 전에 보관한다.

| 구성 | 파일 |
| --- | --- |
| 삽화 3개 | `frequency`, `citrus`, `sea` |
| 제목 및 배경 3개 | `film`, `pulse`, `dock` |
| 대화와 선택 4개 | `dialogue`, `nameplate`, `choice`, `choiceOn` |
| 버튼·패널·카드 14개 | `pearl`, `navy`, `coral`, `lagoon`, `focus`, `disabled`, `ring`, `panel`, `inset`, `tile`, `empty`, `emptyTall`, `tab`, `tabOn` |
| 슬라이더 3개 | `rail`, `progress`, `handle` |
| 마우스 2개 | `mouse-right`, `mouse-middle` 버튼별 강조 상태 |
| 아이콘 27개 | `icon-*` · 제목 메뉴, 이동, 음성, 기록, 화면 전환에 공용으로 사용 |
