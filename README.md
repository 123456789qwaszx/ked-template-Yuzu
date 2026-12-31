# KED Studio · Yuzu

원고와 연출 데이터를 교체해 비주얼 노벨을 만드는 Windows x64용 Unity 템플릿입니다. `ked-template-yuzu` 1.2.0은 `ked-template/2`와 `ked-launch/2`를 사용합니다. Launcher 최소 버전은 0.9.1입니다.

| 타이틀 | 본편 |
| --- | --- |
| ![타이틀](docs/screens/title.jpg) | ![대화와 하단 조작](docs/screens/first.jpg) |
| ![분기표](docs/screens/Flow.jpg) | ![감상실](docs/screens/Extra.jpg) |

## Unity에서 확인하기

[Open-Yuzu.cmd](Open-Yuzu.cmd)를 실행하면 Unity 6000.3.16f1에서 [Player 씬](Assets/Classic/Scenes/Classic.unity)을 엽니다. 처음 복제한 환경에서는 먼저 아래의 공통 패키지를 준비합니다. 다른 경로에 설치한 경우 UNITY_EDITOR에 Unity.exe의 절대 경로를 지정합니다.

- Unity 프로젝트를 열었다면 **Tools → KED → Yuzu → Open Player Scene**을 선택합니다. Game 뷰에서 Play를 누르면 여름 주파수가 열립니다. 16:9, 1920×1080을 권장합니다.
- **GUI Library**에서 56개 스프라이트를 종류·이름으로 찾아 클릭하면 해당 에셋이 선택됩니다. **Check Art**는 이미지와 9분할 경계를 검사합니다. **Export GUI Package**는 PNG와 임포트 설정을 Unity 패키지로 내보냅니다.
- 대사와 선택지의 원본은 씬과 프리팹에 연결되어 있습니다. 타이틀, 설정, 감상실 등 동적으로 만드는 화면은 재생 중에 나타납니다. [새 시안·화면별 설계와 검토 기록](docs/design/README.md)에서 실제 결과와 수정 위치를 확인할 수 있습니다.

## 첫 작품 만들기

1. Launcher에서 **템플릿 → 카탈로그 → Yuzu → 추가**를 선택합니다. **견본 실행**으로 한 번 플레이해 보세요. 이때 열리는 임시 사본은 편집용 프로젝트와 분리됩니다.
2. **이 템플릿으로 만들기…**에서 새 폴더를 지정합니다. Starter와 견본은 같은 **여름 주파수** 원본에서 출발합니다. 새 작품에서 재생과 분기 조건을 처음부터 확인할 수 있도록 선택지 한 곳과 재합류 지점을 넣었습니다.
3. Workbench에서 등대 방송실의 대사를 바꾸고 저장합니다. 처음부터 미리보기 또는 해당 줄 미리보기로 수정한 문장과 무대를 확인합니다. 미리보기 중에는 슬롯 저장과 불러오기가 잠깁니다.
4. Launcher의 Player를 실행하면 타이틀이 열립니다. **처음부터**로 시작해 양쪽 선택을 진행하고 분기표, 감상실, 후일담에서 읽은 내용과 해금 상태를 확인합니다.

### 작품 데이터

| 작업 | 프로젝트 안의 위치 |
| --- | --- |
| 작품명, 챕터, 선택 연결, 대사 | `story/project.vnproject.json`, `story/chapters/` |
| 줄 단위 연출, 원고 내보내기 | `story/staging/`, `story/exported/` |
| 합성된 재생 대본 | `game/script/` · 편집은 Workbench에서 원고를 수정해 저장 |
| 표지, 배경과 음원 | `assets/` 및 `game/template-assets.json`의 키 |
| 그림 제목, 장면별 초점·확대, 인물 노트, 후일담 | `game/archive.json`의 `album`, `scenes`, `notes`, `epilogues` |
| 완독 시 표시 | `game/ending.json` |
| 작품별 대화창 변경 | `game/ui/overrides.json` · [기본 규격](Editor/dialogue.json) |

[견본 원본](sample-project)을 참고하세요. 줄과 에피소드 ID를 바꿀 때는 연출과 감상실의 참조도 함께 갱신합니다. 도구가 생성한 지문과 합성 결과는 직접 편집하지 않습니다.

## Player

- 1920×1080 기준의 스프라이트 UI입니다. 타이틀의 한국어·영어 전환은 UI에 적용됩니다. 원고는 작품 언어 그대로 표시됩니다.
- 하단 22개 버튼에 포인터를 올리면 기능명이 나타납니다. Q.LOAD, SYSTEM, 스피커 아이콘에서는 빠른 기록, 읽기 설정, 음량을 열 수 있습니다. 빠른 기록의 4×3 칸은 퀵 저장 1개와 수동 기록 최대 11개입니다.
- 분기표는 현재 작품의 에피소드와 선택 연결에서 생성됩니다. 챕터와 노드를 바꾸면 요약, 경로, 미니맵이 갱신됩니다. 열람한 경로에서 선택지를 확인하고, 복원 가능한 기록으로 돌아갈 수 있습니다. 다음 선택으로 이동할 때 선택을 자동으로 확정하지 않습니다.
- 감상실은 그림, 장면, 인물·용어, 음악과 즐겨찾는 음성을 제공합니다. 후일담은 본편 완료 조건에 따라 열립니다. 견본에는 화자 음성이 없습니다.
- 환경 설정 10개 탭에서 표시, 읽기, 음량, 확인 창, 마우스 제스처, 키보드 명령 23개와 패드 보조 버튼 3개를 설정합니다. Tab과 Shift+Tab으로 탭을 이동하고 Esc나 우클릭으로 한 단계 돌아갑니다.

| 기본 입력 | 동작 |
| --- | --- |
| 왼쪽·오른쪽 Ctrl 유지 | 누르는 동안 건너뛰기. 선택지에서는 정지하고 선택 후에도 누르고 있으면 재개 |
| F7 · 하단 SKIP 버튼 | 건너뛰기 켜기 / 끄기. 선택지를 만나면 꺼짐 |
| Space · A · D | 다음 면 또는 대사 · 자동 진행 · 저속 재생 전환 |
| R · T | 이전 줄로 이동 · 현재 줄 다시 보기 |
| F5 / F9 · F6 / F8 | 수동 저장 / 로드 · 퀵 저장 / 로드 |
| L · W · Home | 대화 기록 · 분기표 · 음량 |
| B / Q · P / N | 이전 / 다음 선택 · 이전 / 다음 장면 |
| V · Shift+V | 현재 음성 재생 · 음성 보관 |
| 휠 위로 | 대화 기록 열기 |
| 우클릭 · Delete · H | 대화창과 하단 조작 숨기기 / 복원 |
| S | 퀵 저장. 첫 저장에서 교체 방식을 확인한 뒤 같은 슬롯을 사용 |
| 오른쪽 또는 가운데 버튼 드래그 | 위는 자동 진행, 아래는 저장, 왼쪽은 이전 줄, 오른쪽은 건너뛰기 |
| 가운데 클릭 | 설정 |

**건너뛰기**는 환경 설정 → BASIC의 ‘읽은 대사만’ 또는 ‘모든 대사’를 따릅니다. ‘읽은 대사만’에서는 선택한 경로에 처음 읽는 대사가 나오면 Ctrl을 누른 상태여도 멈춥니다. 선택은 직접 확정해야 합니다. 자동 진행의 선택 후 재개 설정은 별도입니다.

**환경 설정 → KEYBOARD**에서 동작 옆의 칸을 선택하고 새 키를 누릅니다. Shift 조합도 사용할 수 있습니다. Backspace는 해당 칸을 비우고 Esc는 편집을 취소합니다. 다른 동작에 배정된 키는 먼저 비워야 합니다. 기본 두 칸 외에 기존 추가 배정이 있으면 세 번째 칸에 표시됩니다. 여러 개라면 이 칸을 반복해서 눌러 선택합니다. 고정 입력은 오른쪽 아래에서 확인할 수 있습니다. 본편 하단 버튼에 포인터를 올리면 현재 배정이 표시됩니다.

**환경 설정 → GAMEPAD**에서 X, Y, RB 중 하나를 누르거나 화면에서 고른 뒤 기능을 선택합니다. MOUSE, KEYBOARD, GAMEPAD의 장치별 초기화는 해당 장치에만 적용됩니다. ‘전체 초기화’는 이 작품의 감상 설정도 초기화합니다.

**대화 기록**에서 깃털에 포인터를 올리면 대사가 표시된 때의 배경, 인물과 카메라 구도를 보여 줍니다. 포인터를 떼면 원래 구도로 돌아갑니다. 되감기 버튼만 읽는 위치를 바꿉니다. 마이크는 음성이 연결된 대사에만 나타나며 다시 누르면 멈춥니다. 연출에서 대사의 시작 앵커에 `<<at start voice seohah_001>>`처럼 작품의 실제 음성 키를 지정하세요.

**환경 설정 → MOUSE**에서 오른쪽 명령을 왼쪽의 네 방향 또는 가운데 클릭 칸에 끌어 놓습니다. 칸을 먼저 클릭하고 명령을 눌러도 됩니다. 드래그를 끄면 가운데 클릭과 우클릭은 그대로 동작합니다. 휠 위로 기록 열기는 별도로 끌 수 있습니다.

**분기표**는 선택지와 도착 장면을 별도 줄로 표시합니다. 선택지가 나온 상태에서도 W로 열 수 있습니다. 선택지 문구를 눌러 경로를 살펴본 뒤 돌아가면 본편의 선택은 아직 대기 중입니다.

기존 프로젝트는 Launcher에서 1.2.0 ZIP을 가져와 **템플릿 변경… → 현재 작품에 이 버전 적용**을 선택합니다. 1.1.0에서 만든 과거 기록은 장면 구도가 저장되어 있지 않아 깃털이 비활성화될 수 있습니다.

[설정과 HUD의 책임·흐름](docs/UI-OWNERSHIP.ko.md) · [49장 화면 분석과 구현 계획](docs/PLAN.ko.md) · [씬과 프리팹 안내](Assets/Classic/README.md) · [Yuzu 화면 코드](Assets/Classic/UI/Runtime/Yuzu)

저장·로드, 기록과 확인 창은 KED Classic의 공통 화면에 새 버튼과 패널을 연결합니다. 엔딩은 기존 공통 연출을 사용합니다. 영상 감상, 스프라이트 편집, 음성 합성, 음성 재생목록 정렬과 OS 전용 설정은 포함하지 않습니다. 실제 패드와 화자 음원이 있는 작품은 별도 확인이 필요합니다. 참조 화면의 그림과 음원은 패키지에 포함되지 않습니다.

## 소스에서 빌드

Unity 6000.3.16f1의 Windows 빌드 모듈, Python 3.12, Git과 Git Bash를 사용합니다. 저장소를 같은 부모 폴더에 두고 Unity를 닫은 상태에서 실행합니다. 다음 명령은 저장소 루트 기준입니다.

```sh
bash scripts/setup-local-packages.sh
python -X utf8 scripts/build-windows.py --check
python -X utf8 scripts/build-windows.py --output Builds/1.2.0
```

- 준비 스크립트는 없는 `ked-command-executor`, `ked-progression-runtime`, `UIPresentationFlow`, `ked-presentation-runtime`을 고정 커밋으로 가져옵니다. 기존 체크아웃은 그대로 둡니다. Unity에서 열 때는 `Assets/Classic/Scenes/Classic.unity`를 사용합니다.
- Unity 경로가 다르면 `--unity`로 지정합니다. 새 출력 경로를 사용하세요. 공통 런타임이 Git에 등록된 에셋과 견본 자료를 검사하므로 새 파일과 .meta를 먼저 등록합니다.
- 검수용 Player가 화면과 해금 조건을 검사한 뒤 배포용 Player를 따로 빌드합니다. 검수 코드와 저장 위치 재지정은 배포 빌드에서 제외됩니다. 검증을 마친 동일 소스의 캡처를 재사용하려면 `--captures Builds/1.2.0/qa/captures`를 지정합니다.
- 출력의 `template-feed/ked-template-yuzu` 폴더 전체를 Launcher 실행 파일 옆 `template-feed/`에 넣거나, Launcher를 빌드하기 전에 `ked-launcher/artifacts/template-feed/`에 넣습니다. 폴더에는 목록 정보, 8장 미리보기, 버전별 release.json, 지문, 설치 ZIP이 들어갑니다. 바이너리와 로컬 설치본은 Git에서 제외합니다.

### 배포와 호환성

감상실·후일담·엔딩 자료를 배포 ZIP에 포함하려면 [Launcher 3723a91](https://github.com/123456789qwaszx/ked-launcher/commit/3723a91ecd418035bbaf605358b7f265753c0099)이 반영된 빌드를 사용합니다. 전용 Launcher 빌드 스크립트가 이 기능의 유무를 확인합니다.

### 전용 Launcher 만들기

.NET 10 SDK가 설치된 Windows에서 아래 명령을 실행하면 `Builds/1.2.0/Studio/`에 독립 실행형 Launcher, Launcher가 고정한 버전의 Workbench, 배포용 KedStart와 Yuzu 카탈로그가 함께 만들어집니다. 이 폴더를 통째로 보관하고 `KedLauncher.exe`를 실행합니다. 별도 집필 도구는 Launcher에서 설치할 수 있습니다.

```powershell
./scripts/prepare-studio.ps1 -Build Builds/1.2.0
```

### 통합 검증

프로토콜 검사는 공통 런타임과 인접한 `ked-template-classic/tests/PlayerRuntime/GE03`의 대화창 변경 시험 자료를 사용합니다. 설치 검사는 .NET 10 SDK와 인접한 Launcher 및 Workbench 소스를 사용합니다. 마지막 인자로 Launcher용 KedStart.exe를 주면 실제 배포 ZIP도 검사합니다.

```sh
python -X utf8 scripts/verify-player.py Builds/1.2.0/template/Player Builds/1.2.0/protocol
dotnet run --project tests/YuzuSmoke -c Release -- Builds/1.2.0 Builds/1.2.0/Studio/export/KedStart.exe
```

검사 명령 끝에 이전 버전 Yuzu 설치 ZIP 경로를 추가하면 구버전으로 만든 작품의 원고 보존과 새 Player 적용도 시험합니다. 검사는 임시 작업 폴더에서 수행합니다. 성공 표시는 각각 `YUZU_PLAYER_OK`, `YUZU_SMOKE_OK`입니다. 후자는 실제 LauncherSession과 WorkbenchSession에서 카탈로그 설치, 프로젝트 생성, 대사 저장, Player 실행, 미리보기 이동과 화면 보고, 대사 교체와 시점 이동을 확인합니다.
