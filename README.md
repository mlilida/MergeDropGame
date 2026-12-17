# Slime Drop!

밤하늘을 배경으로 슬라임을 떨어뜨려 같은 단계끼리 합치고, 바구니 밖으로 튀어나가지 않게 균형을 잡으며 높은 점수에 도전하는 물리 퍼즐 게임입니다.

![슬라임이 쌓인 바구니와 다음 슬라임, 하단 아이템 버튼이 보이는 플레이 화면](docs/images/play.png)

> 화면과 아이템 가격은 Windows 로컬 빌드 0.1.0 기준입니다. 저장소의 Unity 프로젝트는 버튼 배치와 가격이 다를 수 있습니다.

## 조작법

| 입력 | 동작 |
| --- | --- |
| 마우스 좌우 이동 | 떨어뜨릴 위치 선택 |
| 플레이 영역 클릭 | 슬라임 한 개 떨어뜨리기 |
| 오른쪽 위 버튼 또는 Esc | 일시 정지 |
| 일시 정지 메뉴의 재개 버튼 또는 Esc | 게임 재개 |
| 아래쪽 아이템 버튼 클릭 | 골드를 내고 즉시 사용 |

화면의 **다음**을 보고 다음 슬라임이 들어갈 자리도 남겨 두세요. 드롭 간격은 0.5초입니다. 떨어뜨릴 곳이 막혀 있다면 빈 곳으로 마우스를 옮겨 보세요.

## 규칙

- **합치기** — 같은 단계의 슬라임 두 개가 닿으면 한 단계 큰 슬라임 하나가 됩니다. 첫 합체로 64점을 얻고, 이후 만들어지는 단계가 하나 높아질 때마다 합체 점수도 두 배가 됩니다. 11단계 중 마지막인 블랙홀끼리는 더 합쳐지지 않습니다.
- **게임 종료** — 슬라임 하나가 화면 밖으로 완전히 벗어나면 판이 끝납니다. 바구니가 비어 있어도 옆으로 떨어뜨리면 한 번에 끝날 수 있습니다.
- **드롭 종류** — 처음에는 파랑, 보라, 흰색만 나옵니다. 그 판에서 무지개, 공룡, 얼음, 블랙홀을 처음 만들 때마다 떨어뜨릴 수 있는 종류가 하나씩 늘고 등장 확률도 달라집니다.
- **골드** — 판이 끝나면 점수의 10%를 골드로 받습니다. 소수점 이하는 버립니다. 다시 하거나 첫 화면으로 돌아가도 남은 골드는 유지됩니다. 게임을 종료하면 골드는 0이 되고, 최고 점수와 음량 설정은 기기에 남습니다.

| 아이템 | 가격 | 효과 |
| --- | ---: | --- |
| 흔들기 | 3,000골드 | 입구를 막고 5초 동안 바구니를 흔듭니다. 이때는 슬라임을 떨어뜨릴 수 없습니다. |
| 가로 확장 | 10,000골드 | 바구니의 폭을 넓힙니다. 판당 한 번 사용할 수 있습니다. |
| 세로 확장 | 10,000골드 | 양쪽 벽을 높입니다. 가로 확장과 별도로 판당 한 번 사용할 수 있습니다. |

## 실행 방법

**Windows 64비트**에서 실행합니다. 0.1.0 로컬 빌드의 창 크기는 세로 540×960입니다.

- **빌드 폴더가 있다면** 폴더 안의 `Slime Drop!.exe`를 실행하세요. 실행 파일 옆의 데이터 폴더와 DLL도 함께 있어야 합니다.
- **저장소를 내려받았다면** 실행 파일은 포함되어 있지 않습니다. Unity Hub에서 저장소 안의 `MergeDropGame` 폴더를 열고 `Assets/Scenes/Title.unity`를 연 뒤 ▶를 누르세요.
- **실행 파일을 만들려면** Unity의 File → Build Profiles에서 Windows 프로필을 선택하거나 새로 만드세요. Player Settings에서 제품명을 `Slime Drop!`, 창 모드를 Windowed, 해상도를 540×960으로 설정하세요. 씬 순서가 `Title` → `Game`인지 확인하고 Build를 눌러 `MergeDropGame/Builds/Windows/Slime Drop!.exe`로 저장하세요.

## 크레딧

| 리소스 | 출처 | 라이선스 및 제작 정보 |
| --- | --- | --- |
| 배민 주아체 | [The Jua Project Authors](https://github.com/google/fonts/tree/main/ofl/jua) | [SIL OFL 1.1](MergeDropGame/Assets/Art/SlimeDrop_Art/Fonts/OFL.txt) |
| Liberation Sans | [TextMesh Pro에 포함된 글꼴](MergeDropGame/Assets/TextMesh%20Pro/Fonts/) | [SIL OFL 1.1](MergeDropGame/Assets/TextMesh%20Pro/Fonts/LiberationSans%20-%20OFL.txt) |
| 배경 음악 *Graph Paper Hop* 및 효과음 | [음원별 제작 정보](docs/credits.md) | 프로젝트용 자체 합성. 외부 음원과 샘플 팩을 사용하지 않았습니다. |
| 슬라임·배경·인터페이스 | [아트 에셋 안내](MergeDropGame/Assets/Art/SlimeDrop_Art/README.md) | [아트 스타일 가이드](docs/art-style-guide.md) |

## 개발 환경

- Unity 6.3 LTS (`6000.3.26f1`), C#, URP 2D
- Unity Input System, TextMesh Pro
- 개발 도구로 Claude Code와 Codex를 사용했습니다.
