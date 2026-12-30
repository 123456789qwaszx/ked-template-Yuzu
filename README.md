# KED Studio · Yuzu

원고와 연출 데이터를 교체해 비주얼 노벨을 만드는 Windows x64용 Unity 템플릿입니다. `ked-template-yuzu` 1.0.0은 `ked-template/2`와 `ked-launch/2`를 사용합니다. Launcher 최소 버전은 0.9.1입니다.

| 타이틀 | 본편 |
| --- | --- |
| ![타이틀](docs/screens/title.jpg) | ![대화와 하단 조작](docs/screens/first.jpg) |
| ![분기표](docs/screens/Flow.jpg) | ![감상실](docs/screens/Extra.jpg) |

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

- 1920×1080 기준의 도형 UI입니다. 타이틀의 한국어·영어 전환은 UI에 적용됩니다. 원고는 작품 언어 그대로 표시됩니다.
- 하단 22개 버튼에 포인터를 올리면 기능명이 나타납니다. Q.LOAD, SYSTEM, VOL에서는 빠른 기록, 읽기 설정, 음량을 열 수 있습니다. 빠른 기록의 4×3 칸은 퀵 저장 1개와 수동 기록 최대 11개입니다.
- 분기표는 현재 작품의 에피소드와 선택 연결에서 생성됩니다. 챕터와 노드를 바꾸면 요약, 경로, 미니맵이 갱신됩니다. 열람한 경로에서 선택지를 확인하고, 복원 가능한 기록으로 돌아갈 수 있습니다. 다음 선택으로 이동할 때 선택을 자동으로 확정하지 않습니다.
- 감상실은 그림, 장면, 인물·용어, 음악과 즐겨찾는 음성을 제공합니다. 후일담은 본편 완료 조건에 따라 열립니다. 견본에는 화자 음성이 없습니다.
- 환경 설정 10개 탭에서 표시, 읽기, 음량, 확인 창, 마우스 제스처, 키 20개와 패드 보조 버튼 3개를 설정합니다. 설정 탭은 Tab, 복귀는 Esc입니다.

| 기본 입력 | 동작 |
| --- | --- |
| F5 / F9 · F6 / F8 | 수동 저장 / 로드 · 퀵 저장 / 로드 |
| L · W · Home | 대화 기록 · 분기표 · 음량 |
| B / Q · P / N | 이전 / 다음 선택 · 이전 / 다음 장면 |
| V · Shift+V | 현재 음성 재생 · 음성 보관 |
| Delete | 창 숨김과 복원 |

[49장 화면 분석과 구현 계획](docs/PLAN.ko.md) · [씬과 프리팹 안내](Assets/Classic/README.md) · [Yuzu 화면 코드](Assets/Classic/UI/Runtime/Yuzu)

저장·로드, 기록, 일부 확인창, 엔딩은 KED Classic의 공통 화면을 사용합니다. 영상 감상, 스프라이트 편집, 음성 합성, 음성 재생목록 정렬과 OS 전용 설정은 포함하지 않습니다. 실제 패드와 화자 음원이 있는 작품은 별도 확인이 필요합니다. 참조 화면의 그림과 음원은 패키지에 포함되지 않습니다.

## 소스에서 빌드

Unity 6000.3.16f1의 Windows 빌드 모듈, Python 3.12, Git과 Git Bash를 사용합니다. 저장소를 같은 부모 폴더에 두고 Unity를 닫은 상태에서 실행합니다. 다음 명령은 저장소 루트 기준입니다.

```sh
bash scripts/setup-local-packages.sh
python -X utf8 scripts/build-windows.py --check
python -X utf8 scripts/build-windows.py --output Builds/Release
```

- 준비 스크립트는 없는 `ked-command-executor`, `ked-progression-runtime`, `UIPresentationFlow`, `ked-presentation-runtime`을 고정 커밋으로 가져옵니다. 기존 체크아웃은 그대로 둡니다. Unity에서 열 때는 `Assets/Classic/Scenes/Classic.unity`를 사용합니다.
- Unity 경로가 다르면 `--unity`로 지정합니다. 새 출력 경로를 사용하세요. 공통 런타임이 Git에 등록된 에셋과 견본 자료를 검사하므로 새 파일과 .meta를 먼저 등록합니다.
- 검수용 Player가 화면과 해금 조건을 검사한 뒤 배포용 Player를 따로 빌드합니다. 검수 코드와 저장 위치 재지정은 배포 빌드에서 제외됩니다. 검증을 마친 동일 소스의 캡처를 재사용하려면 `--captures Builds/Release/qa/captures`를 지정합니다.
- 출력의 `template-feed/ked-template-yuzu` 폴더 전체를 Launcher 실행 파일 옆 `template-feed/`에 넣거나, Launcher를 빌드하기 전에 `ked-launcher/artifacts/template-feed/`에 넣습니다. 폴더에는 목록 정보, 8장 미리보기, 버전별 release.json, 지문, 설치 ZIP이 들어갑니다. 바이너리와 로컬 설치본은 Git에서 제외합니다.

### 배포와 호환성

Launcher 9107da9 기준으로 Yuzu의 감상실·후일담·엔딩 자료까지 배포 ZIP에 넣으려면 [Launcher 패치](scripts/launcher-export.patch)를 Launcher **소스에 한 번** 적용해 다시 빌드합니다. 이미 `TemplateContent.Extra`에서 Yuzu를 처리한다면 이 단계는 건너뜁니다. 패치를 포함하지 않은 버전에서도 로컬 플레이는 가능합니다.

```sh
git -C ../ked-launcher apply --check ../ked-template-Yuzu/scripts/launcher-export.patch
git -C ../ked-launcher apply ../ked-template-Yuzu/scripts/launcher-export.patch
```

### 전용 Launcher 만들기

.NET 10 SDK가 설치된 Windows에서 아래 명령을 실행하면 `Builds/Release/Studio/`에 독립 실행형 Launcher, Launcher가 고정한 버전의 Workbench, 배포용 KedStart와 Yuzu 카탈로그가 함께 만들어집니다. 이 폴더를 통째로 보관하고 `KedLauncher.exe`를 실행합니다. 별도 집필 도구는 Launcher에서 설치할 수 있습니다.

```powershell
./scripts/prepare-studio.ps1 -Build Builds/Release
```

### 통합 검증

프로토콜 검사는 공통 런타임과 인접한 `ked-template-classic/tests/PlayerRuntime/GE03`의 대화창 변경 시험 자료를 사용합니다. 설치 검사는 .NET 10 SDK와 인접한 Launcher 및 Workbench 소스를 사용합니다. 마지막 인자로 Launcher용 KedStart.exe를 주면 실제 배포 ZIP도 검사합니다.

```sh
python -X utf8 scripts/verify-player.py Builds/Release/template/Player Builds/Release/protocol
dotnet run --project tests/YuzuSmoke -c Release -- Builds/Release Builds/Release/Studio/export/KedStart.exe
```

검사는 임시 작업 폴더에서 수행합니다. 성공 표시는 각각 `YUZU_PLAYER_OK`, `YUZU_SMOKE_OK`입니다. 후자는 실제 LauncherSession과 WorkbenchSession에서 카탈로그 설치, 프로젝트 생성, 대사 저장, Player 실행, 미리보기 이동과 화면 보고, 대사 교체와 시점 이동을 확인합니다.
