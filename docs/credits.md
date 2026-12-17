# Slime Drop! 음원 크레딧

아래 10개 음원은 이 프로젝트를 위해 Codex와 Claude로 작곡하고 합성했다. 외부 음원, 샘플 팩, 사운드폰트는 사용하지 않았다. 모든 파일은 44.1kHz, 16비트 PCM WAV다.

| 파일 및 원본 URL | 제목 | 제작 | 사용 장면 |
| --- | --- | --- | --- |
| [BGM/GraphPaperHop.wav](https://github.com/mlilida/MergeDropGame/blob/main/MergeDropGame/Assets/Audio/BGM/GraphPaperHop.wav) | Graph Paper Hop | Codex | 타이틀과 플레이 공통 루프 |
| [SFX/Click.wav](https://github.com/mlilida/MergeDropGame/blob/main/MergeDropGame/Assets/Audio/SFX/Click.wav) | Ink Tap | Codex | 버튼 클릭 |
| [SFX/Drop.wav](https://github.com/mlilida/MergeDropGame/blob/main/MergeDropGame/Assets/Audio/SFX/Drop.wav) | Dot | Codex | 드롭 |
| [SFX/Merge.wav](https://github.com/mlilida/MergeDropGame/blob/main/MergeDropGame/Assets/Audio/SFX/Merge.wav) | Double Bounce | Codex | 머지 |
| [SFX/Shake.wav](https://github.com/mlilida/MergeDropGame/blob/main/MergeDropGame/Assets/Audio/SFX/Shake.wav) | Pencil Rattle | Codex | 흔들기 |
| [SFX/Expand.wav](https://github.com/mlilida/MergeDropGame/blob/main/MergeDropGame/Assets/Audio/SFX/Expand.wav) | Stretch | Codex | 확장 |
| [SFX/GameOver.wav](https://github.com/mlilida/MergeDropGame/blob/main/MergeDropGame/Assets/Audio/SFX/GameOver.wav) | Last Line | Codex | 게임 오버 |
| [SFX/Record.wav](https://github.com/mlilida/MergeDropGame/blob/main/MergeDropGame/Assets/Audio/SFX/Record.wav) | Gold Star | Codex | 신기록 |
| [SFX/Showcase.wav](https://github.com/mlilida/MergeDropGame/blob/main/MergeDropGame/Assets/Audio/SFX/Showcase.wav) | Spotlight | Claude | 고단계 등장 연출 (`compose.cjs`의 `Showcase`) |
| [SFX/Construct.wav](https://github.com/mlilida/MergeDropGame/blob/main/MergeDropGame/Assets/Audio/SFX/Construct.wav) | Hammer Time | Claude | 컨테이너 확장 공사 (`compose.cjs`의 `Construct`) |

## 라이선스와 표기

전곡 자체 제작. 이 게임의 상업 배포에 별도로 적용되는 외부 음원 라이선스나 제3자 저작자 표시 조건은 없다. 이 문서는 음원 파일의 독립 배포를 위한 별도 공개 라이선스를 부여하지 않는다.

## 다시 만들기

저장소 루트에서 `node Tools/compose.cjs`를 실행하면 기존 WAV 10개를 같은 경로에 다시 쓴다. 별도 폴더에 먼저 만들려면 `node Tools/compose.cjs <출력폴더>`를 사용한다. 추가 패키지는 필요 없다.

[악보와 합성 코드](../Tools/compose.cjs)의 `bars` 배열은 16마디의 베이스, 화음, 선율을 담는다. 112.5 BPM으로 64박을 재생하며, 끝을 넘는 음과 반사음은 첫 마디에 더한다. 효과음 길이와 음량은 각 `effect` 호출에서 조정한다.
