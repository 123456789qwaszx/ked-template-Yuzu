# R07 · 대사창과 연출 객체 사용법

아래는 R07 당시의 구현 기록이다. 현재 기본 제공 프리팹과 출력 선택 순서, 이력 보존 및 전환은 [R09](R09-TEXT-PRINTERS.ko.md)를 우선한다.

`package2`의 3e81af8에서 출발한다. 설계와 범위는 [작업 계획](R07-PRESENTATION-ACTOR-PLAN.ko.md)을 참조한다. 여기의 예시는 검증용이며 본편 원고에는 추가하지 않는다.

## R07-3 · 기존 줄을 읽는 규칙

| 기존 종류 | 기본 출력 대상 | 이름과 표시 방식 | 내용 수명 |
|---|---|---|---|
| Surface | Main | 화자가 없으면 이름표 숨김 | 한 줄씩 교체 |
| Speaker | Main | speaker_bottom | 교체 |
| Portrait | Portrait | portrait_narrow와 기존 초상 연결 | 교체 |
| Thought | Portrait | thought_narrow의 기존 속마음 색과 초상 | 교체 |
| Bare | Main | bare_bottom의 선과 본문 | 교체 |
| Caption | Subtitle | caption_bottom, 이름을 본문 앞에 합쳐 즉시 표시 | 교체 |
| OnlyText | Main | full_top_left, `#text`도 허용 | 교체 |
| BlackBook | Main | blackbook_page | 교체 |
| Messenger | Phone | `#msg` 및 하위 태그, 말풍선 단위 | 기본은 연속 구간 |
| Stack | Novel | `#stack`, 원래 화자 접두사 포함 | 기본은 연속 구간 |

- 원고 화자와 화면에 보이는 이름은 구분한다. 화자 정책의 표시명은 이름표와 자막에서 쓴다. 채팅의 발신자는 원래 화자다. `#msg=system`은 채팅 내부의 안내다. 사진, 스티커, `#msg_now`, 입력 지연과 대화방 설정은 기존 MessengerRun에서 해석한다.
- 한 줄의 `#printer=ID`가 가장 먼저 적용된다. 그다음 줄에 지정한 기존 출력 종류, 구간의 `<<printer ID>>`, 화자 정책, 기본 Main 순이다. `#thought`와 `#bare`는 외형에도 쓸 수 있다. 조합하면 순서와 관계없이 Bare 배치와 Thought 색을 쓴다. `#printer=Main #thought`는 기본 창에 색만 적용한다.
- 구간 선택은 `<<printer_reset>>`으로 해제한다. 등록된 ID는 대소문자와 하이픈을 보존한다. 알 수 없는 ID는 경고 후 Main으로 출력한다. 중복 생성으로 기존 창을 교체하지 않는다.
- `#keepOthers`는 이전 창을 함께 보여준다. 없으면 다른 창들을 감춘다. `#printer=Phone` 또는 구간 지정으로 연 대화는 다른 창으로 옮겨도 기록을 보존한다. 기존 `#msg`, `#stack`만 쓰는 원고는 다른 종류가 끼면 새 구간을 시작한다.
- `#boxhide`는 내용과 기록을 처리하고 화면만 숨긴다. 가속과 시간 미리보기에서도 숨김을 유지한다. `#boxcut`, `#boxkeep`, `#boxfade`, `#boxfadein`은 전환만 제어한다. 자막에 `#typewriter`를 붙이면 이름을 보존하면서 본문을 순차 공개한다.
- `<<surface_layout key>>`와 `<<surface_reset>>`은 기존 공용 배치의 지정과 해제다. 해제 시 독립된 대화 이력까지 지우던 결합을 제거한다. 창별 외형은 `<<printer_style ID key>>`로 정하고 `default`로 해제한다. 공용 강제 배치가 있는 동안은 그 배치가 우선한다.
- 스킵과 시크에서도 줄 시작 시점의 출력 대상을 사용한다. 글자·끝 앵커에서 도달한 상태로 이전 줄의 대상을 다시 판정하지 않는다.

## 장면 안의 창

| 명령 | 효과 |
|---|---|
| `<<printer_spawn Aside Dialogue>>` | Dialogue 등록 프리팹으로 독립된 Aside 인스턴스 준비 |
| `<<printer Aside>>` | 이후 줄의 기본 출력 대상으로 사용 |
| `<<printer_hide Aside>>` | 내용 보존, 표시만 끄기 |
| `<<printer_show Aside>>` | 보존한 내용 다시 표시 |
| `<<printer_clear Aside>>` | 표시와 내용 모두 지우기 |
| `<<printer_release Aside>>` | 동적 인스턴스 해제. 사전 배치한 창은 해제하지 않는다. |

시나리오 재생과 편집기 미리보기는 장면 시작부터 같은 명령과 줄을 다시 적용한다. 장면 경계에서 동적 인스턴스와 누적 내용, 출력 대상, 외형 지정을 비운다. 사전 배치 참조는 유지한다.

## Unity에서 창 하나 추가하기

1. [Play 화면 프리팹 폴더](../Assets/Classic/UI/Screens/Play/Prefabs)에서 구조가 가장 가까운 창을 복제한다. 일반 대사는 `PlayDialogueView`, 초상은 `PlayPortraitView`, 자막은 `PlaySubtitleView`에서 시작한다.
2. 복제한 창의 `PlayDialogueView → Default Layout`에서 Surface, Portrait, Caption을 선택한다. 배경, 화자 이름, 본문 영역, 초상 마스크와 다음 표시를 창 안에서 편집한다. 자막처럼 이름이 본문에 들어가는 창은 이름표가 없어도 된다. [R08](R08-CHARACTER-VIEWS.ko.md)부터 초상 표시 위치와 크기는 마스크 안의 `PortraitFrame`에서 정한다.
3. [PlayScreen](../Assets/Classic/UI/Screens/Play/Prefabs/PlayScreen.prefab)을 열고 `PlayScreen → Printers`에서 아래 두 방식 중 하나를 고른다. 하나의 프리팹을 두 방식에 모두 쓸 수도 있다.
4. 첫 재생에서 해당 창에 한 줄을 보내고, 다른 창으로 바꾼 뒤 돌아와 배치와 글자 크기를 확인한다. 처음 등록할 때 중복 ID, 같은 뷰의 이중 연결, 필수 참조 누락과 프리팹 루트 연결을 검사한다.

| 쓰임 | Inspector에 연결할 항목 | 대본에서 여는 방법 |
|---|---|---|
| 항상 한 개 있는 창 | PlayScreen 아래에 배치한 인스턴스를 Placed에 등록하고 ID를 `Aside`로 지정 | 줄 끝에 `#printer=Aside` |
| 여럿을 만들 수 있는 창 | 프로젝트의 프리팹 루트를 Templates에 등록하고 Key를 `Bubble`로 지정 | 먼저 `<<printer_spawn Left Bubble>>`을 실행하고 줄 끝에 `#printer=Left` |

기본 등록 키는 `Dialogue`, `Portrait`, `Subtitle`이다. `Main`, `Phone`, `Novel`은 각 전용 참조로 연결한다. `Portrait`와 `Subtitle`의 사전 배치 ID는 기존 태그가 사용하므로 새 창을 추가할 때 유지한다. ID와 키에 공백, 제어 문자, `< > [ ] % #`를 쓰지 않는다. `popup.`과 `choice.`로 시작하는 ID는 각각 그림 팝업과 선택지에 쓴다.

[KedSurfaceLayoutPresetDB](../Assets/Classic/Settings/KedSurfaceLayoutPresetDB.asset)에서 **Use Prefab Layout**을 켜면 창이 조립될 때 읽은 본문과 화자 배치를 사용한다. 끄면 해당 프리셋의 별도 배치를 적용한다. Bare, OnlyText, BlackBook은 별도 배치를 유지한다. 프레임 종류, 이름 결합, 초상 사용, 명시적으로 활성화한 색상 변경은 프리셋이 정한다. 사용자 글자 크기·불투명도와 프로젝트에서 지정한 교체 자원은 계속 적용한다. 화면 전체 배치 에셋에서는 하단 메뉴를 조절한다.

## 일반 대화와 메시지를 함께 보여 주기

아래는 테스트에 넣은 네 줄이다. 첫 말풍선의 `#msg_me=A`가 답장 쪽을 정하고 `#msg_back=keep`이 뒤의 장면을 유지한다.

```text
A: First #line:a
<<at start actor_move Main 0u 2u 12fr linear>>
B: Message #printer=Phone #msg_me=A #msg_back=keep #keepOthers #line:b
A: Thought #printer=Main #thought #keepOthers #line:c
A: Reply #printer=Phone #keepOthers #line:d
```

마지막 줄에서는 Main에 속마음이 남고 Phone에는 두 말풍선이 남는다. 넘김은 Phone의 현재 줄에만 적용한다. 창을 다시 보여줄 때는 이전 문장을 완성된 상태로 그린다. 보이스와 앵커는 다시 실행하지 않는다.

- 창의 생성, 선택, 숨김, 외형 변경, 해제는 줄 사이에서 실행한다. `printer_show`는 내용이 있는 창만 다시 보여 준다. 비운 뒤에는 새 줄을 보낸다. `printer_clear`는 구간 선택과 창별 스타일을 유지하고, `printer_release`는 둘 다 정리한다.
- 구간 선택은 한 줄짜리 `#printer`가 끝나면 다시 적용된다. `<<printer Phone>>` 구간에서 `#msg=system`처럼 같은 창을 가리키는 하위 태그를 붙여도 대화가 보존된다. 누적 글에서 `#nvlpage`는 새 페이지를 연다. 숨긴 누적 줄은 다음 페이지로 넘기지 않는다.
- `<<printer_style Main bare_bottom>>`으로 이름표 없는 배치를 적용하고 `<<printer_style Main default>>`로 기본 배치로 돌아간다. 메신저와 누적 글은 자체 렌더러를 사용한다.
- KED 표기에서도 같은 명령을 사용할 수 있다. 예를 들어 `!printer.spawn Left Bubble`, `!printer Left`, `!printer.reset`, `!printer.release Left`로 쓴다.

## 시간 연출과 조회

| 시작 시점에 실행할 명령 | 결과 |
|---|---|
| `<<at start actor_move Main 0u 2u 12fr linear>>` | 프리팹 기준 위치보다 위로 2u 이동. 기준 폭 1920에서는 0.2초에 40, 0.4초에 80 |
| `<<at start actor_scale Phone 1.1 0.2s>>` | 기준 배율의 1.1배로 확대 |
| `<<at start actor_rotate popup.photo -5 0.2s>>` | 열려 있는 photo 팝업을 기준 각도에서 -5도로 회전 |
| `<<at start actor_alpha choice.Default 0.5 0.2s>>` | 선택지의 연출 알파를 절반으로 변경. 선택 입력은 별도로 제어 |

이동량은 기준 위치에서의 목표 오프셋이다. 같은 값을 두 번 지정해도 두 번 더하지 않는다. 생략한 시간과 이징은 12fr와 Linear다. 한 속성을 다시 지정하면 그 시점의 값에서 새 연출을 시작한다. 이동 중에 배율과 회전을 따로 바꿀 수 있다. 창을 숨겨도 연출값은 남는다. 다음 장면이나 새 인스턴스에서는 기본값으로 시작한다.

- `AssembledPresentation.PrinterIds`, `TryGetPrinter`로 사전 배치·동적 창, 활성 여부, 표시 상태, 현재 본문과 누적 줄 수를 읽는다. 퀵 메뉴의 HUD 숨김과 연출 알파는 창의 표시 상태를 변경하지 않는다.
- `Stage.actorMotion.TryGet`으로 Unity의 현재 오프셋, 배율, 회전, 알파를 읽는다. 시간 평가는 `StageCue.TryCreateActorMotion`, `StageTimeline.Sample`과 `StageState.GetActorMotion`을 사용한다. 변경 전후 값과 채널은 `StageTimeline.Inspector.ReadLine`의 Before, Goal, Channels에서 확인한다.
- 선택지 미리보기는 `PlayScreenAdapters.ShowChoicePreview`와 `HideChoicePreview`로 열고 닫는다. 실제 선택 대기 중에는 미리보기를 열 수 없다. 실제 선택 결과와 분기는 기존 Progression이 맡는다.

## 역반영 범위와 검증 기록

| 위치 | 반영한 내용 |
|---|---|
| Ked.Presentation의 Core·Preview | 명령과 단위 해석, 시간별 상태 계산, 같은 채널 교체와 ID 재사용 |
| Ked.Presentation의 Stage·Playback | 출력기 등록 계약, 줄 공개와 앵커, 이력 재구성, 연출 대상 등록, 팝업과 선택지의 연출 연결 |
| Classic | 실제 프리팹과 등록 목록, 레이아웃과 사용자 설정 적용, 페이지·본문 편집, 선택지 입력과 미리보기 |

원본 패키지에 역반영할 때는 등록 계약과 조립 코드, 테스트를 함께 옮긴다. 다른 템플릿은 사용 중인 뷰에서 기본 배치와 연출 루트를 제공하고 자신의 프리팹을 연결한다. Classic 자산과 디자인은 이 저장소에 둔다. 캐릭터·배경·카메라 리그, CutIn과 초상 촬영, Workbench 패널은 이번 변경 범위에서 제외했다.

Unity 6000.3.16f1의 컴파일러와 프로젝트 참조로 에디터용 13개, 플레이어용 8개 어셈블리의 C# 컴파일을 확인했다. 엔진 호출이 필요 없는 NUnit 사례 198건은 별도 .NET 실행기에서 통과했다. 출력기와 이력 26건, 연출값과 본문 공개 17건, 팝업 8건, 대본·메신저·앵커 53건, 무대 상태 94건이다. 프리팹 7개의 로컬 참조 682개와 중첩 참조 78개도 점검했다.

별도 프로젝트의 Unity 배치 실행은 라이선스 클라이언트 연결 단계에서 멈춰 Unity Test Runner 결과가 없다. 빌드 산출물과 실기 화면은 확인하지 않았다.

Unity에서 남은 확인 사항은 아래와 같다.

1. EditMode에서 `Ked.Presentation.Tests.EditMode`와 `Ked.Samples.UI.Tests.EditMode`를 실행한다. 실제 프리팹 등록, 원래 부모와 위치 복귀, 팝업 교체, 선택지 취소 직후 재진입을 확인한다.
2. 본편 세 줄에서 기존 디자인, 글자 크기, 스크롤, 하단 메뉴와 넘김을 확인한다. 별도 테스트 장면에서 위 네 줄을 실행하고 일반 재생과 시각 미리보기의 중간값, 스킵의 끝값을 비교한다.
3. 마지막 줄에서 저장한 뒤 불러오고 앞선 줄로 되감거나 백로그로 이동한다. 각 줄에서 보이는 창, 본문, 말풍선 수, 위치가 첫 재생과 일치해야 한다. 장면에 재진입했을 때 임시 창과 이전 선택 대기가 남아 있지 않아야 한다.
