# R08 · 한 캐릭터를 여러 구도로 표시하기

기준 커밋은 package2의 9ea2ea5다. 연기 원본은 기존 리그가 소유한다. 구도는 원본 슬롯, 초점, 확대율과 중심 보정으로 정한다. 표시 위치, 모양, 마스크, 등장·퇴장은 컷인과 대사창이 각자 소유한다.

## 작업 순서와 완료 기준

1. **R08-1 기존 동작과 복원** — 무대와 컷인의 마스크 간섭, 같은 인물의 중복 캐스팅과 종료 시 정리, 본 무대 밖에까지 카메라가 적용되는 미리보기, R07의 시간 미리보기 명령 누락을 고친다. 기존 slot, cast, 독립 컷인과 독립 초상 명령은 유지한다.
2. **R08-2 구도와 상태** — 컷인과 창마다 원본 슬롯을 읽기 전용으로 연결한다. 구도를 바꿔도 원본을 이동하거나 재캐스팅하지 않는다. 명령 파서, 상태 복제, 해제, 시크와 도구 조회에 같은 규칙을 쓴다.
3. **R08-3 2D 표시** — CharacterPortrait_VisualOffset 기준으로 연기 축과 반전, 기본 그림과 표정 전환 그림을 표시한다. 무대의 원근, 이동, 카메라를 중복 적용하지 않는다. 기존 포커스 계산을 사용한다.
4. **R08-4 CutIn** — 판의 중심과 배율에 상대적으로 구도를 배치한다. 기존 상단이 열린 컷인, 네 변을 자르는 큰 카드, 판 교체와 등장 모션을 유지한다. 닫으면 연결만 해제하고 외부 원본은 보존한다.
5. **R08-5 대사창** — 각 프리팹에서 초상 표시 영역을 지정하고 각 창이 다른 대상과 구도를 고를 수 있게 한다. 기존 독립 촬영소는 표시 중에만 촬영하고 표시 영역의 실제 해상도를 고려한다. 재조립과 종료 시 자원을 정리한다.
6. **R08-6 통합** — 재생, 시간 미리보기, 스킵, 재진입, 해제 뒤 ID 재사용을 검사한다. 조작 예와 원본 패키지 역반영 경계, 실행하지 못한 항목을 남긴다.

## 검증 장면

본편에 한 명을 세우고 얼굴 컷인과 가슴 구도의 초상을 동시에 연다. 본편 샷을 이동하는 동안 두 창의 구도는 그대로이고 표정 전환과 몸짓은 이어져야 한다. 한 창의 크기와 위치를 바꾸거나 닫아도 나머지 창과 본편의 캐스팅이 유지되어야 한다. 주인공 전용 리그와 여러 인물을 담은 독립 무대도 예전처럼 사용할 수 있어야 한다.

작업 범위는 저장소 내부의 Ked.Presentation과 Classic이다. 본편 원고, 신규 일러스트, 외부 편집기, 배포, 원본 패키지 저장소는 변경하지 않는다. 여러 인물을 한 장으로 담는 별도 장면은 기존 무대에서 처리한다. 신규 3D 렌더러는 이 작업에 포함하지 않는다.

## 원고에서 사용하는 방법

예시의 `hana`와 `panel`은 교체할 그림 키다. 아래는 기존 시작 노드의 본문에 들어갈 형식이다. 저장소의 `play.yarn`과 그림은 그대로 뒀다.

```text
<<at start slot c1 stage00>>
<<at start cast c1 hana a 01>>
<<at start fade_in c1 0fr>>
<<at start cutin_open stage01 panel 8u 1u 1>>
<<at start cutin_view stage01 c1 face 1.2>>
<<at start portrait_view Portrait c1 bust 0.8>>
하나: 안녕하세요. #portrait #line:r08_01

<<at start face_swap c1 02 12fr>>
하나: 표정이 바뀌었죠? #portrait #line:r08_02

<<at start cutin_close stage01>>
하나: 이제 초상만 남아요. #portrait #line:r08_03

<<at start portrait_view Portrait off>>
여기서부터는 일반 대사창이다. #line:r08_04
```

Unity Editor에서 Project Folder가 비어 있으면 Story Folder 아래의 `assets`를 읽는다. 기본 경로는 `Assets/Classic/Dialogue/assets`다. 기존 외부 프로젝트를 지정한 경우에는 그 프로젝트의 `assets`를 쓴다. 양쪽을 합치지 않는다. 예시에는 이 폴더를 기준으로 `portraits/hana/a/01.png`, `portraits/hana/a/02.png`, `cutin-panels/panel.png`가 필요하다. 캐릭터 설정이 있으면 같은 인물 폴더의 `character.json`에서 읽는다. Unity Play를 시작할 때 그림을 등록한다.

| 연출 의도 | 명령과 동작 |
|---|---|
| 본편과 같은 연기를 컷인에서 확대 | `cutin_open` 또는 `bigcard_open` 다음에 `cutin_view stage01 c1 face 1.2`를 쓴다. 열린 판의 위치·회전·마스크를 따른다. |
| 같은 연기를 대사창에 표시 | `portrait_view Portrait c1 bust 0.8`로 연결하고 `#portrait` 또는 `#printer=Portrait`로 출력한다. 명령만으로 출력기가 바뀌지 않는다. |
| 다른 프리팹이나 여러 창에서 보기 | `<<printer_spawn Aside Portrait>>`로 창을 먼저 등록한다. `portrait_view Aside c1 face 1.4`를 쓰고 해당 줄에 `#printer=Aside`를 붙인다. 이전 창도 보여야 하면 `#keepOthers`를 붙인다. 표시 영역은 각 프리팹에서 정한다. |
| 같은 창의 구도만 변경 | 동일한 대상 ID에 구도 명령을 다시 쓴다. 새 값은 즉시 적용된다. 창 자체의 등장·이동은 기존 컷인 모션과 R07의 `actor_move` 등을 사용한다. |
| 연결만 해제 | `cutin_view stage01 off`는 판을 남긴다. `portrait_view Portrait off`는 그 창의 기본 배치로 복귀한다. 독립 초상이 열려 있고 Use Portrait가 켜져 있으면 그 초상이 보인다. |
| 본편에 없는 주인공 또는 별개의 연기 | `portrait hero a 01`과 `face portrait 02`처럼 전용 슬롯을 쓴다. `portrait_close`는 전용 인물만 감춘다. 다른 인물을 같은 컷인에 세우려면 해당 무대에 별도 슬롯을 만든다. |

### 인자와 수명

- 두 명령은 `대상ID 원본슬롯 [초점] [배율] [가로보정] [세로보정]` 순이다. 기본값은 `face 1 0u 0u`다. 초점은 `face`, `faceAura`, `bust`, `body`, `feet`, `handLeft`, `handRight` 중에서 고른다. 배율은 양수다. 배율 1에서 표시 폭은 리그 기준 800px이다. 가로 보정은 인물이 향한 쪽에 따라 반전되고 양의 세로 보정은 위쪽을 더 보여준다.
- 원본은 실제 슬롯 ID로 지정한다. 인물 이름과 별칭은 해석하지 않는다. 컷인 무대 이름은 소문자로 통일하고 출력기 ID와 슬롯 ID는 대소문자를 구분한다. 원본 자리에 쓰는 `off`는 해제용이다. `stage00`과 촬영소 `studio`는 컷인으로 열 수 없다.
- 같은 슬롯을 재선언하면 해당 슬롯의 새 연기를 따른다. 슬롯이 비어 있는 동안은 그림이 없다. 대사창을 숨기면 연결을 보존하고 동적 창을 제거하면 연결도 제거한다. 컷인 닫기가 끝나면 그 창의 표시와 그 무대에 직접 세운 리그만 사라진다. 외부 슬롯과 다른 창의 연결은 유지된다.
- 같은 인물을 본 무대와 덮는 무대에 따로 캐스팅하면 인물 이름 명령은 본 무대를 우선한다. 독립 연기에는 각자의 슬롯 키를 쓴다. KED 스크립트에서 구도 명령은 `cutin.view`, `portrait.view`로 표기한다.

## Inspector에서 바꾸는 곳

| 항목 | 편집 위치 |
|---|---|
| 초상 위치·크기와 잘리는 모양 | [PlayPortraitView.prefab](../Assets/Classic/UI/Screens/Play/Prefabs/PlayPortraitView.prefab), [PlayDialogueView.prefab](../Assets/Classic/UI/Screens/Play/Prefabs/PlayDialogueView.prefab)의 마스크와 그 자식 `PortraitFrame`. 기존 좌측 357×350 영역에 맞췄다. 프레임이 없는 기존 창은 독립 초상 배치만 지원한다. |
| 캐릭터별 초점 | [CharacterFocusTuningDB.asset](../Assets/Ked.Presentation/Stage/Presets/CharacterFocusTuningDB.asset)의 기본 위치와 인물별 보정. 무대 포커스에도 쓰이므로 특정 구도만 바꾸려면 명령의 보정값을 사용한다. |
| 컷인 판과 모션 | [CutInPreset.asset](../Assets/Classic/CutInPreset.asset)의 판 크기, 꼭짓점, 측면 잘림, 등장·퇴장. 큰 카드는 네 점을 감싸는 사각형을 기준으로 확대한다. |
| 독립 초상 카메라 | [PortraitFramePreset.asset](../Assets/Classic/Settings/PortraitFramePreset.asset)의 Focus, Center Offset, Size, Texture Scale. 얼굴을 가운데 두도록 Y 보정을 400에서 0으로 바꿨다. Cell Offset과 Cell Scale은 표시 영역이 없는 기존 창의 배치에만 쓴다. |

## 구현과 역반영 범위

- **Ked.Presentation**의 `CharacterViewSpec`이 슬롯과 구도를 표현하고 `CharacterViewRegistry`가 각 표시 영역에 연결한다. `CharacterProjection`은 VisualOffset 아래에서 필요한 UI 축, 그림, 알파를 동기화한다. 표정 전환 그림, 반전, 동적 이모지와 머티리얼 변경을 반영한다. 원본 슬롯의 이동, 깊이, 본 무대의 카메라는 화면마다 다시 적용하지 않는다. 공유 구도마다 추가 카메라나 RenderTexture를 만들지 않는다. 창 수에 따라 그림과 UI 갱신 비용은 늘어난다.
- **독립 촬영소**는 창이 보이고 전용 인물이 있을 때만 촬영한다. 여러 창 중 가장 큰 표시 수요를 기준으로 텍스처 해상도를 잡는다. 컷인 모양과 `stage_mask` 전환은 별도로 유지해 `stage_mask_reset`으로 판이 사라지지 않는다.
- **복원과 도구**는 `StageState.CutInViews`, `PortraitViews`, `PreviewFrame.State`, `PreviewFrame.StudioPortrait`, 런타임의 `stage.views.ActiveViews`에서 읽는다. 대사 시간 미리보기는 재생과 같은 명령표를 사용하고 소리는 재생하지 않는다. 생성·파괴를 포함해 되감기용 초기값을 얻지 못한 경우 기존 장면 재실행 경로를 사용한다. 외부 편집기의 렌더러, 패널과 통신 형식은 유지했다.
- 공통 파서, 상태, 시간 평가, 명령, 표시, 마스크, 인터페이스와 패키지 테스트는 원본 패키지로 함께 역반영할 대상이다. Classic의 그림 경로, 프리팹, 표시 설정, 구도 프리셋과 UI 테스트는 템플릿에 둔다. UIPresentationFlow 공통 구성은 변경하지 않았다.

## 확인 결과와 남은 확인

Unity 6000.3.16f1의 참조와 컴파일 설정으로 에디터용 13개, 플레이어용 8개 어셈블리를 별도 컴파일했다. 관리 코드 테스트 216개가 통과했다. 이 중 새 구도와 상태 15개, 실제 대사 파서와 미리보기 명령 3개가 포함된다. 메타데이터, 프리팹 참조와 Git 공백 검사를 별도로 수행했다.

격리된 Unity 배치 실행은 라이선스 클라이언트 재연결이 실패해 EditMode 결과를 얻지 못했다. Unity 객체가 필요한 CharacterProjectionTests 5건, CharacterViewIntegrationTests 4건, Classic 프리팹 추가 검사 3건은 컴파일만 확인했다. 실기에서는 위 예시를 기준으로 다음을 확인한다.

1. 서로 다른 화면비에서 본편 카메라를 이동해도 각 창의 초점이 유지되는지, 표정 전환 두 장과 반전·몸짓·이모지가 같은 프레임에 따라오는지 본다.
2. 컷인 전환 중 마스크를 초기화하고 닫은 뒤 같은 ID로 다시 연다. 판 경계가 남고 이전 연결은 사라져야 한다. 스킵, 앞뒤 시크, 롤백과 장면 재진입에서 비교한다.
3. 독립 초상과 공유 표시를 전환하고 설정에서 초상을 끈다. 대사창을 감추거나 전용 인물을 닫으면 촬영이 멈춰야 한다. 창을 다시 켰을 때 위치와 종횡비가 프리팹 설정과 같아야 한다.
