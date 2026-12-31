# UI Presentation Flow

`com.ked.ui-presentation-flow`는 Unity uGUI와 TMP를 사용하는 화면 전환, 스타일, 현지화 및 제작 도구를 제공한다.

- 게임 코드는 `UIPresentationFlow.Runtime`을 참조한다.
- 에디터 도구는 `UIPresentationFlow.Editor`를 참조한다.
- 화면 스크립트가 패키지에 있으면 `new UIScreenUnits(sourceScreens, sourceCommon).WithOutput(outputScreens, outputCommon)`으로 열고, 산출물은 프로젝트의 `Assets` 아래에 저장한다.
- 같은 프로젝트 안에서 스크립트와 프리팹을 함께 관리할 때는 기존 `UIScreenUnits` 생성자만 사용한다.

원본 저장소의 데모와 해당 데모의 UI Kit는 패키지에 포함하지 않는다.

## 버튼

- 일반 uGUI Button은 `ButtonFeedback.Bind(button, onClick)`으로 연결한다. Inspector에서 미리 구성한다면 같은 오브젝트에 ButtonInteraction과 선택 사항인 ButtonAnimation을 붙인다. 확정은 Unity의 onClick을 거치므로 같은 동작을 Inspector와 Bind 양쪽에 등록하지 않는다. 별도 연출이 있으면 `animate: false`를 쓴다.
- `ButtonInteraction.Of(button)`의 State와 Changed로 겹치는 상태를 읽는다. Focused는 현재 탐색 위치, Selected는 탭·토글의 지속 상태다. 선택값은 SetSelected로 반영한다. 부모 CanvasGroup이 입력을 차단하면 Blocked다.
- 잠금은 SetLocked, 비활성은 SetInteractable로 설정한다. 잠금 중 상태를 바꿀 때도 SetInteractable을 거쳐야 해제 시 새 값이 적용된다. Denied는 안내를 위해 클릭을 계속 허용하고 거부음을 낸다. 실제 명령의 허용 여부는 호출자가 판정한다.
- ButtonAnimation의 Visual에는 버튼의 자식 RectTransform을 지정한다. 비우면 기존처럼 버튼이 확대된다. Tracks를 설정하면 스프링 대신 각 자식에 프리셋을 적용한다.
- `Create > UI Presentation Flow > Button Motion`으로 프리셋을 만든다. Poses는 When에 지정한 모든 플래그가 일치하는 첫 항목을 사용한다. 복합 상태를 먼저 두고 Normal을 마지막에 둔다. 위치·회전은 원래 값에 더하고 크기·색은 곱한다. Graphic은 선택 사항이다. 같은 속성을 다른 트랙, 레이아웃이나 Unity Transition과 동시에 제어하지 않는다.
- `ButtonAnimation.MotionEnabled = false`이면 스프링을 멈추고 트랙은 해당 상태에 바로 도달한다. 시간은 게임 속도의 영향을 받지 않는다.

## 효과음

호스트가 직렬화한 UISoundBank를 활성화할 때 Attach(gameObject), 해제할 때 Detach한다. Output에 AudioMixerGroup을 지정하고 필요한 클립만 채운다. Repeat Interval은 동일 클립의 중복 재생을 제한한다. ButtonInteraction에서 개별 버튼의 Confirm Sound와 클립을 바꿀 수 있다. Silent는 항상 무음이다.

외부 사운드 시스템은 `ButtonFeedback.Sounds`에 IUISounds 구현을 할당한다. 기존 IButtonSounds 구현에는 Hover·Navigate와 Confirm만 전달한다. 버튼 외 이벤트는 `UIAudio.Play(UISound.ValueChanged)`처럼 명시적으로 전달한다.

## 모달과 툴팁

- 결과가 있는 Panel은 `IUIModal<TResult>`를 구현하고 승인과 취소 양쪽에서 Resolved를 보낸다. `UIManager.PushModal<T, TResult>`가 최상단 요청을 한 번만 처리하고 Panel을 닫은 뒤 결과를 전달한다. 재표시와 외부 닫힘은 이전 요청을 폐기한다. 어느 경우든 필요한 정리는 WhenClosed에 등록한다.
- 취소 입력은 기존 임시 입력 소유자를 먼저 처리하고 TryCancelModal로 넘긴다. 결과를 보내는 화면에서 별도로 PopPanel을 호출하지 않는다.
- 읽기 전용 툴팁은 `RowTooltip.Show(row, text)`와 `Hide(row)`를 쓴다. 지연 표시나 스크롤 추적이 필요하면 Show의 세 번째 인자에 초 단위 지연을 주고 소유 화면의 LateUpdate에서 `Tick(Time.unscaledDeltaTime)`을 호출한다. 클릭이 필요한 창은 PopupPlacement로 위치만 계산하고 자체 입력 처리를 유지한다.
