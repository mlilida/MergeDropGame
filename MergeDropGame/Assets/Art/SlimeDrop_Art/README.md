# Slime Drop! 아트 에셋

Preview/Screens.png에서 타이틀, 게임, 일시정지, 결과창의 조합 예시를 확인할 수 있습니다. 예시의 점수와 골드는 임의로 넣었습니다. 실제 Unity 화면을 캡처한 이미지는 아닙니다.

## 파일 선택

- PNG에는 개별 제작한 게임용 이미지 78개가 있습니다. manifest.csv에 경로와 픽셀 크기, 권장 설정을 기록했습니다.
- Source~ 폴더는 Unity의 SVG 자동 임포트를 피하기 위해 이름 끝에 ~를 붙였습니다. 이 폴더는 같은 폴더 구조의 편집용 SVG입니다. 로고, 종이 배경, 발광 마스크는 PNG만 제공합니다. 라벨 SVG는 Jua 글꼴을 사용합니다.
- Fonts에는 배민 주아체와 SIL Open Font License가 있습니다. 글꼴을 배포할 때 OFL.txt를 함께 둡니다. 출처는 https://github.com/google/fonts/tree/main/ofl/jua 입니다.
- 게임 프로젝트를 자동으로 수정하는 스크립트나 Unity 메타 파일은 포함하지 않았습니다.

## 슬라임

PNG/Slimes의 T00부터 T15까지 단계 번호를 프리팹과 맞춥니다. 512×512, 중심 피벗, Sprite Single, Full Rect, Pixels Per Unit 512를 권장합니다. 현재 Piece가 Visual에 지름만큼 배율을 적용하므로 임포트한 원본 지름을 1유닛으로 맞춥니다. 원본 색을 유지하려면 SpriteRenderer의 Color를 흰색으로 둡니다. 기기별 압축 전에는 원본 크기에서 먼저 확인합니다.

고단계의 외곽 발광은 슬라임 그림에서 분리했습니다. FX/GlowMask는 흰색 알파 마스크입니다. 시안 확인 시 중심을 맞추고 지름을 몸체의 약 1.22배로 둡니다. 10단계부터 흰색, 초록, 빨강, 파랑, 주황, 보라 순으로 착색합니다. 변형된 메시에 맞춰 발광하는 셰이더는 별도 구현 대상입니다. 나머지 FX는 합체 파티클용 흰색 마스크이므로 어두운 바탕에서 확인합니다.

## 컨테이너와 배경

- Wall_Left와 Wall_Right는 각 벽의 로컬 축에 맞춘 세로 원본입니다. 두 벽과 Floor는 PPU 192, 중심 피벗으로 각각 물리 오브젝트의 자식에 배치합니다. 부모에 기울기가 있으므로 추가 회전은 0으로 둡니다.
- 바닥은 양끝 96px을 보존하고 가로로 늘립니다. 폭은 기본 7, 확장 10유닛이며 높이는 0.5유닛입니다. 움직이는 동안 BoxCollider2D.size에 맞추는 연결이 필요합니다.
- Whole_Default와 Whole_Expanded는 한 장으로 확인할 때 쓰는 대안입니다. 분리형과 동시에 표시하지 않습니다. 기존 Outline도 중복 표시되지 않게 합니다.
- Background/Sketchbook은 1080×1920 세로 화면 전체를 채웁니다.

## UI

- Title에는 투명 로고와 정사각형 앱 아이콘이 있습니다. Labeled는 글자가 포함된 시안용 완성 버튼입니다. Disabled는 비활성 표현 예시입니다.
- 실제 가격과 상태가 변하면 Buttons의 빈 바탕에 게임 텍스트를 얹습니다. Green은 시작·재개, Yellow는 흔들기·다시하기, Orange는 확장·타이틀로, Gray는 공통 비활성 상태입니다. Pressed는 눌렀을 때 사용합니다.
- Labels는 별도 글자 이미지입니다. 가격이 바뀌면 Shake50과 Expand150 대신 가격 없는 라벨 및 동적 숫자를 사용합니다.
- 패널과 빈 버튼은 Image Type Sliced를 권장합니다. manifest의 9-slice 수치 순서는 왼쪽, 아래, 오른쪽, 위입니다. Dim은 전체 화면을 덮는 반투명 검은 바탕입니다.
- Sliders의 Track, Fill, Handle은 배경음과 효과음에서 공통으로 사용합니다. Icons의 Music, Sound, Mute로 구분합니다.
