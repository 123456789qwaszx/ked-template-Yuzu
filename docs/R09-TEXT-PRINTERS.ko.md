# R09 · Text Printer

기준은 package2의 0b76012다. R07의 창과 R08의 초상 프레임을 그대로 사용한다. Printer Profile, 장면별 자동 규칙과 단어·화자 이벤트 매크로는 이번 작업에서 제외한다.

## 작업 순서

1. **기존 구현 확인** — PrinterDirective가 줄 태그와 구간을 판정하고 DialogueBoxPresentationController.Prepare가 현재 화면과 시크 통과에 공통으로 쓰인다. 화자 정책 DB는 비어 있다. Main, Portrait, Subtitle은 일반 출력 표면, Phone과 Novel은 전용 누적 표면이다. 기존 OnlyText는 Main의 배치 변경이다.
2. **책임 분리** — 원고에서 지정한 창과 그 창이 선택한 기본 배치, 이력 보존 여부를 분리한다. 창을 명시했을 때 다른 창의 태그가 프리팹을 덮어쓰지 않게 한다.
3. **직접 연결 상태** — 구간 고정과 화자별 연결을 따로 보관한다. 화자 키에는 원고의 이름을 사용한다. 표시명과 초상 원본을 바꾸어도 연결은 유지한다.
4. **명령** — 기존 구간 명령을 유지하고 연결과 해제 명령을 원고 및 KED 스크립트에 추가한다.
5. **수명과 복원** — 창 해제, 장면 경계, 재생과 시크가 동일한 결과를 내도록 한다. 실제 프로젝트의 재실행 기반 복원 경로를 확인한다.
6. **일반 대사** — 이름표, 지문, 좌우 초상 구성을 기존 창 프리팹과 Inspector에서 지원한다.
7. **전체 화면** — 한 줄씩 교체하는 전체 화면과 문장을 쌓는 Novel을 별개로 제공한다.
8. **메신저** — 말풍선, 발신자, 표시 방식과 대화 이력을 점검하고 보완한다.
9. **자막과 통합** — 자막과 전환, 설정, 참조 및 회귀 테스트를 확인한다.

공통 동작은 Assets/Ked.Presentation에 둔다. Classic의 화면과 프리팹은 기존 PlayScreen, PlayPrinterCatalog와 UI 프레임워크를 사용한다. 원고 및 일러스트와 상위 도구는 변경하지 않는다.

## 구간 선택과 직접 연결

특정 구간에서 출력할 창은 `<<printer ID>>`로 고른다. 명령은 다음 대사의 출력을 바꾼다. 지금 떠 있는 대사를 다른 창으로 옮기거나 창을 새로 만들지 않는다. 원고 화자와 창을 직접 연결해 두면 구간을 해제한 뒤 해당 연결을 다시 사용한다.

```text
<<printer_link 나 PortraitLeft>>
<<at start portrait_view PortraitLeft c1 bust 1>>
나: 다녀왔어. #line:r09_01
유즈: 어서 와. #line:r09_02

<<printer Fullscreen>>
밖에서 들리던 소리가 멎었다. #line:r09_03
그때 전화가 울렸다. #line:r09_04
<<printer_reset>>

나: 잠시만. #line:r09_05
<<printer_unlink 나>>
```

이 예시는 앞에서 인물 슬롯 `c1`을 준비했다고 가정한다. 창을 선택하는 명령과 초상 원본을 정하는 [구도 명령](R08-CHARACTER-VIEWS.ko.md)은 독립적이다. 주인공 전용 리그는 기존 `<<at start portrait hero a 01>>`도 사용할 수 있다.

| 원고 | KED 스크립트 | 동작 |
|---|---|---|
| `<<printer Phone>>` | `!printer Phone` | 구간의 기본 출력을 Phone으로 지정 |
| `<<printer_reset>>` | `!printer.reset` | 구간 지정만 해제 |
| `<<printer_link "하나 A" PortraitLeft>>` | `!printer.link "하나 A" PortraitLeft` | 화자 한 명과 이미 등록한 창을 연결. 같은 화자에게 다시 지정하면 교체 |
| `<<printer_unlink "하나 A">>` | `!printer.unlink "하나 A"` | 해당 화자의 연결만 해제 |
| `#printer=Subtitle` | 동일 | 현재 한 줄의 목적지만 변경 |

1. 줄에서 직접 지정한 ID가 가장 우선한다. 이어서 이전 원고의 목적지 태그(`#portrait`, `#msg`, `#stack` 등), 구간 지정, 직접 연결, 기존 화자 정책, Main 순서다. `#thought`와 `#bare`는 명시적으로 선택한 창에도 적용할 수 있는 외형 지시다.
2. 표시명으로 바꾸기 전 원고 화자를 기준으로 찾는다. 화자 키의 앞뒤 공백과 영문 대소문자는 무시한다. 창 ID는 대소문자를 구분한다. 공백이 있는 화자 키는 따옴표로 묶는다. 지문에는 화자 연결을 적용하지 않는다.
3. 출력기 명령은 줄 앞에서 실행한다. `at start` 등 앵커에 넣으면 경고 후 제외한다. 미등록 창에 연결을 요청하면 기존 연결을 지킨다. 동적 창은 먼저 `printer_spawn`으로 등록한다.
4. `printer_hide`는 표시만 끈다. `printer_clear`는 이력을 지워 새 대화를 시작한다. 둘 다 구간 지정과 화자 연결은 보존한다. `printer_release`는 동적 창을 제거하고 그 창의 연결까지 해제한다. ID를 재사용해도 예전 연결이 살아나지 않는다.
5. 출력기 지정과 연결은 런타임의 장면이 끝날 때 초기화한다. 에피소드 들름마다 초기화하지 않는다. 로드·롤백은 기존 장면 시작점부터 명령과 대사를 다시 실행한다. 화면을 그리지 않는 통과 경로도 같은 화자와 이력 규칙을 쓴다.
6. 입력과 타자기는 현재 줄의 창만 소유한다. `#keepOthers`는 다른 창도 화면에 남긴다. 명시적으로 선택하거나 남겨 둔 누적 창은 다른 창에 갔다 와도 이력을 보존한다. 기존 `#msg`, `#stack`만 쓰는 구간은 다른 출력으로 끊으면 새로 시작한다.

## 기본 제공 출력기

| ID | 화면 | 동작 |
|---|---|---|
| `Main` | 기본 하단 창 | 화자가 있으면 이름표를 표시하고 지문이면 감춘다. 초상은 사용하지 않는다. |
| `Narration` | 하단 지문 창 | 화자가 있는 대사도 본문만 보여준다. |
| `PortraitLeft`, `PortraitRight` | 좌측 또는 우측에 초상을 둔 하단 창 | 이름표는 Main과 같은 규칙으로 표시한다. 각 창의 초상 구도를 따로 지정할 수 있다. |
| `Portrait` | 기존 좁은 초상 창 | 기존 `#portrait`와 `#thought` 원고를 지원한다. |
| `Fullscreen` | 전체 화면 | 본문 한 줄을 표시하고 다음 대사에서 교체한다. 긴 대사 하나는 여러 면으로 나눈다. |
| `Novel` | 전체 화면 누적 본문 | 앞 문단과 새 문단을 함께 보여준다. `#nvlpage`가 붙은 줄부터 새 면에서 시작한다. |
| `Phone` | 메신저 | 발신자별 말풍선과 대화방 설정을 유지한다. 스크롤할 수 있는 목록 위에서 휠과 드래그로 앞 메시지를 읽는다. |
| `Subtitle` | 화면 아래 중앙 자막 | 화자와 본문을 합쳐 즉시 표시한다. `#typewriter`를 붙이면 순서대로 공개한다. 긴 자막은 일반 대사와 같은 방식으로 넘긴다. |

`#text`는 이전처럼 Main의 `full_top_left` 배치를 사용한다. Fullscreen은 별도 프리팹을 편집하고 독립적으로 이동시킬 때 사용한다. Novel은 표시 가능한 크기를 TMP에서 측정한다. 앞 문단이 새 문단과 함께 들어가지 않으면 새 면으로 넘어간다.

### 메신저와 자막을 오가는 예시

```text
<<printer_clear Phone>>
<<printer Phone>>
유즈: 도착했어? #msg_room=유즈 #msg_me=나 #msg_back=keep #line:r09_10
나: 응. #msg_now #line:r09_11
잠시 후 #printer=Subtitle #keepOthers #line:r09_12
유즈: 여기야. #msg_typing=0.6 #line:r09_13
<<printer_reset>>
```

- 대화의 첫 줄에서 `#msg_me`로 오른쪽에 놓을 원고 화자를 지정한다. `#msg_room`, `#msg_status`, `#msg_avatar`, `#msg_back`도 첫 줄에서 읽는다. 새 방을 시작할 때는 `printer_clear Phone`으로 앞 방의 기록을 비운다.
- `#msg_me`는 원고 화자의 영문 대소문자까지 일치해야 한다. 이 비교는 창을 선택하는 `printer_link`와 독립적이다.
- `#msg=system`은 안내 메시지다. `#msg=sticker:키`, `#msg=photo:키`에 해당하는 그림이 없으면 본문을 표시한다. `#msg_now`는 입력과 등장 연출을 생략한다. 이전에는 `#msg_now #msg_typing=2` 조합에서 2초를 기다렸지만 이제는 즉시 표시한다.
- 말풍선이 나타나는 동안 서두르기 입력을 받으면 즉시 완성한다. 자동 진행 대기는 내용을 표시한 뒤 시작한다. 시크 통과 중에는 입력 표시를 재생하지 않는다.

## Unity에서 바꾸는 위치

- `Assets/Classic/UI/Screens/Play/Prefabs/PlayScreen.prefab`의 Printers에서 Main, Placed, Templates를 관리한다. 생성용 키는 `Dialogue`, `Narration`, `Portrait`, `PortraitLeft`, `PortraitRight`, `Fullscreen`, `Subtitle`이다. 예를 들어 `<<printer_spawn Aside Dialogue>>`로 기본 창을 복제한다. Phone과 Novel은 전용 패널을 사용한다.
- 같은 폴더의 `Play*View.prefab`에서 본문 영역, 글꼴, 크기와 초상 프레임을 조정한다. 이름표를 쓰지 않을 창은 Speaker 오브젝트를 비활성화한다. 기본 배치의 `usePrefabLayout`을 켜 두면 등록 시점의 프리팹 값을 기준으로 사용한다.
- `PlayStackView`에서 문단 간격과 넘김 표시를, `PlayMessengerView`에서 말풍선의 여백·입력 시간·등장 시간과 Avatars, Pictures를 편집한다. 그림은 Inspector의 키를 먼저 찾고 기존 `Resources/Messenger/Avatars`, `Resources/Messenger/Images`도 지원한다.
- 받은 메시지의 색은 Messenger Row Template의 Balloon, Text, Dots에서, 보낸 메시지와 시스템 글의 색은 Layout의 Outgoing & System에서 편집한다.
- `Assets/Classic/Settings/KedSurfaceLayoutPresetDB.asset`의 Printer Transitions에서 표시·숨김 시간을 초 단위로 바꾼다. 기본값은 0.25초와 0.1초이며 각각 0으로 끌 수 있다. 남겨 둔 창은 재선택할 때 다시 페이드 인하지 않는다. `#boxfade`, `#boxfadein`, `#boxcut`으로 한 줄의 전환을 명시할 수 있다.

## 검증 기록

- Unity 6000.3.16f1의 프로젝트 참조와 Roslyn으로 Editor용 13개, Player용 8개 어셈블리를 컴파일했다.
- Unity 네이티브 호출이 필요 없는 NUnit 테스트를 별도 .NET 프로세스에서 실행했다. 13개 테스트 클래스에서 259건이 통과했다. 위의 메신저·자막 예제도 원고 파서와 장면 재실행 경로로 두 차례 검증했다.
- Play 폴더의 프리팹 12개에서 로컬 참조 2,749건과 중첩 프리팹 참조 141건을 확인했다. 새 파일의 메타와 GUID, `git diff --check`도 통과했다.
- 별도 프로젝트 복사본의 Unity 배치 실행은 라이선스 클라이언트에 연결하지 못했다. EditMode 결과 파일이 생성되지 않았다. 프리팹을 불러와 TMP로 조판하는 테스트와 실제 플레이 화면은 미확인이다.

### Unity에서 남은 확인

1. Test Runner의 EditMode에서 `PlayPrinterCatalogTests`, `PlayNovelTests`, `PlayMessengerTests`, `PlaySubtitleTests`를 실행한다.
2. 좌우 초상의 이름표와 본문 간격, 긴 지문 및 자막의 페이지 표시를 기본 배율과 130%에서 확인한다. 선택지나 메뉴가 열린 동안 뒤쪽 창이 입력을 받지 않는지 확인한다.
3. Phone의 긴 이력을 위로 드래그한 뒤 클릭, 서두르기, 자동 진행, 스킵을 확인한다. 메신저에서 자막으로 전환한 지점을 로드하거나 롤백해 방과 발신자, 말풍선 순서를 비교한다.
