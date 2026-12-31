# Yuzu · Unity

`Scenes/Classic.unity`에서 무대와 화면을 함께 편집한다. 에디터는 [테스트 대본](Dialogue/play.yarn)을 읽는다. [인수인계](../../docs/UNITY-PLAY-HANDOFF.ko.md)를 먼저 확인한다. [빌드와 검수](../../README.md)를 참고한다.

[공통 GUI](UI/Common/Resources/Yuzu)는 **Tools → KED → Yuzu → GUI Library**에서 찾는다. **Open Player Scene**으로 씬을 연 뒤 Play를 누른다.

[설정 패널과 10개 탭](UI/Screens/Yuzu/Prefabs) 및 [본편 하단 조작과 빠른 창](UI/Screens/Play/Prefabs/YuzuHudView.prefab)은 Prefab Mode에서 직접 편집한다. 설정 패널의 `SettingsFrame/PageRoot` 아래에서 확인할 탭 하나만 활성화한다. [화면 동작](UI/Runtime/Yuzu)과 [책임 구분](../../docs/UI-OWNERSHIP.ko.md)을 함께 참고한다.

[StoryPanel.prefab](UI/Screens/Story/Prefabs/StoryPanel.prefab)의 `StoryFrame`에서 제목, 탭, 음악 감상실과 복귀 버튼을 편집한다. 분기 선택은 [BranchPanel.prefab](UI/Screens/Story/Prefabs/BranchPanel.prefab)의 `Rows/Option`을 사용한다. 작품 데이터로 만드는 부분과 검수 순서는 [화면별 안내](../../docs/UI-CLEANUP.ko.md)에 정리했다.

## 타이틀 편집

[TitleScreen.prefab](UI/Screens/Title/Prefabs/TitleScreen.prefab)을 Prefab Mode에서 열어 전체 배치를 편집한다. 아래 경로는 타이틀 루트 기준이다.

| 편집할 항목 | 위치 |
|---|---|
| 배경과 로고 | `Cover`, `SafeAreaRoot/Logo`의 Image → Source Image |
| 로고가 없을 때 표시할 제목 | `SafeAreaRoot/Logo/TitleFallback`의 TMP 텍스트 |
| 하단 명암 | `MenuShade`의 RectTransform과 KedGradient |
| 메뉴 전체 위치, 각 버튼 위치와 크기 | `SafeAreaRoot/Menu`와 그 아래 버튼의 RectTransform |
| 하단 8개 버튼의 공통 글꼴·색상·밑줄 | [TitleMenuButton.prefab](UI/Screens/Title/Prefabs/TitleMenuButton.prefab)의 Caption, Button의 Colors, Underline |
| 언어·음악 버튼 | `SafeAreaRoot/Utilities`와 [TitleUtilityButton.prefab](UI/Screens/Title/Prefabs/TitleUtilityButton.prefab) |
| 메뉴 문구 | [KedUITexts.csv](UI/Texts/KedUITexts.csv)의 `TitleScreen.*` 및 `title.*` |

프리팹의 버튼과 글자 이름은 TitleScreen.Refs에 연결된다. 개별 버튼만 다르게 꾸밀 때는 TitleScreen 안의 해당 인스턴스만 수정한다. 버튼 이름과 문구를 공통 프리팹에 일괄 적용하지 않는다. 음악 버튼은 사용할 타이틀 음악이 있을 때만 표시된다.

## 본편 편집

[PlayScreen](UI/Screens/Play/Prefabs/PlayScreen.prefab)은 진행·복귀 입력과 화면 구성을 담당한다. 아래 프리팹을 개별적으로 열어 수정한다.

| 대상 | 프리팹 |
|---|---|
| 대사창·화자·진행 표시 | [PlayDialogueView](UI/Screens/Play/Prefabs/PlayDialogueView.prefab) |
| 선택지 영역과 스크롤 | [PlayOptionsView](UI/Screens/Play/Prefabs/PlayOptionsView.prefab) |
| 누적 대사 | [PlayStackView](UI/Screens/Play/Prefabs/PlayStackView.prefab) |
| 메신저 | [PlayMessengerView](UI/Screens/Play/Prefabs/PlayMessengerView.prefab) |
| 하단 조작과 빠른 창 | [YuzuHudView](UI/Screens/Play/Prefabs/YuzuHudView.prefab) |

[본편 레이아웃](UI/Screens/Play/Presentation/Ked.PlayScreenLayout.asset)이 DialogueBox, NextMarker, HudControls의 위치와 크기를 적용한다. 본문과 화자의 위치·크기는 [표면 프리셋](Settings/KedSurfaceLayoutPresetDB.asset)에서 정한다. 대사 글꼴은 PlayDialogueView에서, 시스템 글꼴은 KedUIHost의 Shell Font에서 바꾼다.

## 씬과 프로젝트

| 위치 | 편집 대상 |
|---|---|
| Hierarchy의 `[ClassicBootstrap]` | 작품 폴더, 무대, 오디오, 입력과 UI 연결 |
| Hierarchy의 `[StageCanvas]` | 인물과 배경, 화면 효과가 놓이는 무대 |
| `KedUICanvas/RootLayer` | TitleScreen, PlayScreen 프리팹 인스턴스 |
| `KedUICanvas/PanelLayer` | 메뉴와 패널, 각 패널의 하위 페이지 |
| `KedUICanvas/OverlayLayer` | UI/Overlays의 보조창 8개와 자동 저장 알림 프리팹 |
| `KedUICanvas/KedOptionItem` | 선택지 개수에 맞춰 복제하는 비활성 원본 |
| `UI/Screens/<화면>/Presentation` | 화면별 Presentation과 울트라와이드 레이아웃 패치 |
| `UI/Fonts`, `UI/Texts` | 글꼴 묶음과 언어별 UI 문구 |
| `UI/Runtime` | 화면 등록과 동작, 입력 및 게임 흐름 |
| `Scripts` | 초기화, 스토리 진행, 무대와 패키징 |
| `Settings` | 대사창 배치, 화자 정책, 초상화와 오디오 믹서 |

모든 등록 화면은 UI/Screens의 화면별 Prefabs 폴더에 있다. 씬에서 직접 수정한 경우 작업용 위치와 활성 상태를 제외한 디자인 변경만 해당 화면 프리팹에 적용한다. 편집 모드에서 원하는 화면과 부모를 켜고 씬을 저장한다. 실행 시 호스트가 비활성 화면까지 등록하고 표시 상태를 초기화한다. 화면 내 참조는 하위 오브젝트의 이름을 사용하므로 이름을 바꾼 뒤에는 `Tools/KED/Validate UI`로 확인한다.
