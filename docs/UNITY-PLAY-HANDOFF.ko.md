# Yuzu Unity Play · 다음 채팅 인수인계

공통 버튼·모션·효과음과 모달·빠른 창의 변경 사항은 [R01~R06 기록](UI-R01-R06.ko.md)을 먼저 확인한다. 이 문서의 이전 구현 설명은 해당 기록과 대조한다.

출력기와 창의 수명은 [R07](R07-PRINTERS.ko.md), 하나의 캐릭터를 본편·컷인·초상에 동시에 표시하는 방법과 검증 상태는 [R08](R08-CHARACTER-VIEWS.ko.md)을 확인한다.

현재 출력기 목록, 구간 지정과 화자 직접 연결, Novel·Phone·Subtitle의 입력과 Inspector 설정은 [R09](R09-TEXT-PRINTERS.ko.md)를 기준으로 한다. Printer Profile과 이벤트 매크로는 보류했다.

## UI와 런타임 수정 위치

Unity Play는 이 저장소 안의 소스를 사용한다. 새 화면 전용 코드를 추가하기 전에 `Assets/Classic/UI/Common`과 아래 두 폴더에서 기존 구현과 호출부를 확인한다.

| Yuzu와 원본의 공통 경로 | 원본 저장소 | 반입 기준 커밋 |
|---|---|---|
| `Assets/UIPresentationFlow` | `UIPresentationFlow` | `ac305a9ae40b57b7b480b47a7d818eb7447773ee` |
| `Assets/Ked.Presentation` | `ked-presentation-runtime` | `ce37406b95bd6ae44cf173d019c476a60f98e4a5` |

각 폴더의 `package.json`과 그 메타 파일만 제외했다. 템플릿이 완성되면 위 커밋의 같은 경로와 비교해 공통 변경분만 원본 저장소에 반영한다. 원본에서 그동안 바뀐 내용도 확인하고 패키지 정의는 유지한다.

## 다음 채팅에서 먼저 할 일

사용자가 **새로 첨부할 여러 레퍼런스**를 기다린다. 자료가 오면 장면별로 직접 확인하고, 여러 작품에서 반복되는 특징과 각 작품에만 해당하는 표현을 구분한다. 사용자가 요청한 첫 결과물은 비주얼 노벨 UI의 공통점과 지켜야 할 원칙이다. 그 판단의 근거가 된 자료를 함께 제시한다. 레퍼런스를 받기 전에 원칙, 모티브, 화면 치수, 시안을 미리 정하지 않는다.

대상은 여러 제작자가 서로 다른 작품에 쓸 수 있는 **범용 비주얼 노벨 Unity 템플릿**이다. 작업과 검증의 기준은 `ked-template-Yuzu` 프로젝트에서 **Unity Editor의 Play 버튼**을 눌렀을 때 나타나는 화면이다. 런처의 작업공간에서 실행되는 실제 게임 화면도 이 Unity 쪽이 맡는다. 원고와 데이터 제작은 Workbench가 맡는다. 이번 작업 범위에서 Launcher, Workbench, 별도 작품, 패키징, 배포는 제외한다.

## 이전 답변에서 잘못 전제한 것

1. 내가 테스트를 위해 임시로 채운 이야기와 등장인물을 제품의 기획으로 오인했다. 임시 원화 속 인물이 오른쪽에 있다는 이유로 왼쪽에 선택지를 고정했다. 특정 그림에 맞춘 위치를 범용 템플릿의 기본값으로 제안한 것이 잘못이었다.
2. 사용자가 정하지 않은 편지지, 종이비행기, 색상, 계절을 내가 먼저 정했다. 캐릭터와 대사가 들어간 두 그림으로 범용성을 검증했다고 판단한 것도 잘못이었다. **이전 컨셉샷, 모티브, 800×88 선택지와 배치 수치 제안은 모두 폐기했다.**
3. 사용자가 Unity에서 직접 보는 화면을 정리하라고 했을 때 새 프로젝트 생성과 외부 도구의 흐름까지 조사하며 범위를 넓혔다. 새 채팅에서는 외부 프로그램을 실행하거나 원고를 만들 필요가 없다.
4. 기존 단축키와 조작감에 대한 긍정적인 평가는 그 당시의 외형과 레이아웃에 대한 승인으로 해석할 수 없다. 앞선 조사 문서와 Git 이력의 이미지는 새 디자인의 요구사항이 아니다.

## 현재 Unity 상태

- [Classic.unity](../Assets/Classic/Scenes/Classic.unity)에서 ClassicBootstrap의 Project Folder를 비워 두면 Unity 에셋을 사용한다. Story Folder는 `Assets/Classic/Dialogue`다.
- [play.yarn](../Assets/Classic/Dialogue/play.yarn)의 start 노드에 대사와 연출 명령을 쓴다. 기존 줄을 수정할 때는 `#line:` ID를 유지하고 추가한 줄에는 고유 ID를 준다. [play.progression.json](../Assets/Classic/Dialogue/play.progression.json)은 시작 노드를 지정한다.
- [PlayScreen.prefab](../Assets/Classic/UI/Screens/Play/Prefabs/PlayScreen.prefab)의 PlayScreen → Printers에서 Main과 사전 배치 창(Placed), 동적 생성용 프리팹(Templates)을 연결한다. [PlayDialogueView.prefab](../Assets/Classic/UI/Screens/Play/Prefabs/PlayDialogueView.prefab)에서 배경, 본문 칸(DialogueTextViewport), 화자(Speaker), 글자 크기와 NextMarker를 편집한다. 초상과 자막은 같은 폴더의 PlayPortraitView와 PlaySubtitleView에서 편집한다. 각 창의 PlayDialogueView → Default Layout에서 Surface(일반), Portrait(초상), Caption(자막) 중 하나를 고른다. 창 ID나 프리팹 키를 바꿔도 이 설정은 유지된다.
- [Ked.PlayScreenLayout.asset](../Assets/Classic/UI/Screens/Play/Presentation/Ked.PlayScreenLayout.asset)에는 하단 조작 메뉴 HudControls 배치만 남겨 두었다.
- [KedSurfaceLayoutPresetDB.asset](../Assets/Classic/Settings/KedSurfaceLayoutPresetDB.asset)의 Use Prefab Layout이 켜진 항목은 창에서 글자 배치를 읽는다. Bare, OnlyText, BlackBook은 기존 별도 배치를 사용한다. 초상 마스크와 표시 위치·크기는 창 프리팹의 PortraitFrame에서, 독립 촬영 구도는 [PortraitFramePreset.asset](../Assets/Classic/Settings/PortraitFramePreset.asset)에서 조정한다.
- 이전 로고, 배경, 마스코트, 고정 문구, 작품 전용 음악과 표지 처리, 지난 시안 및 화면 캡처를 제거했다. 기본 판은 기존 프리팹 연결과 입력 상태를 구분하기 위한 단색 자원이다. 일부 조작 아이콘, 설정의 글꼴 확인용 문자, 기존 화면 구조와 좌표는 남아 있다. 현재 외형은 확정 시안이 아니다.
- 창 크기별 검토에서 발견한 4:3 대사와 HUD 겹침, 선택지 4개일 때 위아래가 잘리는 현상은 이전 구현에서의 관찰이다. 이번 제거 작업은 그 배치를 수정하지 않았다.
- [입력과 화면 책임](UI-OWNERSHIP.ko.md), [설정 및 HUD 프리팹 안내](../Assets/Classic/README.md)를 기능 파악에 쓸 수 있다. 편집할 위치는 [타이틀](../Assets/Classic/UI/Runtime/Yuzu/YuzuShell.cs), [설정](../Assets/Classic/UI/Screens/Yuzu/Prefabs), [본편](../Assets/Classic/UI/Screens/Play/Prefabs)이다.
- 별도 배포 검수 코드인 `YuzuCapture.cs`의 `KED_YUZU_CHECK` 경로와 `scripts/verify-player.py`는 이전 임시 작품의 줄과 자산을 요구한다. 이 경로는 세 줄 테스트 대본에 대응하지 않는다. Unity Play의 기준으로 쓰지 않는다. 사용자 작업 중인 폰트 파일과 IDE 설정은 그대로 둔다.

## 확인 방법

Unity 6000.3.16f1에서 위 씬을 열고 Play를 누른다. 설정 탭 전환과 복귀를 확인한다. 기존에 열려 있던 씬의 직렬화 상태가 다르면 디스크에 저장된 씬 경로부터 확인한다. 공통 Unity 패키지는 [Packages/manifest.json](../Packages/manifest.json)을 따른다. 외부 데이터 제작 도구를 실행할 필요는 없다.

Unity Test Runner의 EditMode에서 `Ked.Samples.UI.Tests.EditMode`와 `Ked.Presentation.Tests.EditMode`를 확인한다. 출력기와 프리팹 연결은 [PlayPrinterCatalogTests.cs](../Assets/Classic/Tests/EditMode/PlayPrinterCatalogTests.cs)에서 검사한다. 이전 Play 진입 시험은 56e63cd에서 제거됐다.

이전 단계에서는 `sample-project`가 없는 별도 Unity 프로젝트 사본에서 에디터 테스트 105개가 통과했다. 그중 Play 진입 시험에서 타이틀과 설정, 탭 10개, 키 배정 취소, 포커스 복귀를 확인했다. 그래픽 출력 없이 실행한 과거 기록이다. 현재 구도 기능의 확인 범위는 [R08 검증 결과](R08-CHARACTER-VIEWS.ko.md)를 참조한다.
