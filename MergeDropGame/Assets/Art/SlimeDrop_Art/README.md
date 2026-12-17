# Slime Drop! 아트 에셋

## 게임에서 사용하는 파일

- PNG에는 배경, 발광 마스크와 UI가 있다. 플레이 화면의 버튼과 골드 아이콘은 `Assets/Art/Hud*.png`에 있다. manifest.csv에서 이미지 크기와 임포트 설정을 확인한다.
- 컨테이너는 `ContainerArt.cs`가 벽과 바닥의 충돌 범위에 맞춰 그린다.
- UI 문구와 가격은 TextMeshPro로 표시한다. 버튼과 패널은 9-slice를 사용한다.
- Fonts에는 [배민 주아체](https://github.com/google/fonts/tree/main/ofl/jua)와 라이선스가 있다. 글꼴을 배포할 때 OFL.txt를 함께 둔다.

## 슬라임

../Shader/SlimeSurface/의 Slime_T00부터 Slime_T10까지 같은 번호의 PNG와 머티리얼을 각 프리팹의 Visual에 연결한다. PNG는 256×256, 256 PPU, 중앙 피벗, Full Rect를 사용한다. 실제 몸체와 얼굴은 SlimeSurface.shader가 그린다. Elements.png의 위쪽은 마그마와 얼음, 아래쪽은 태양과 블랙홀이다. 5~10단계의 외곽 발광은 PNG/FX/GlowMask.png를 별도로 사용한다.

## 편집용 원본과 시안

Source~에는 편집용 SVG와 이전 디자인이 있다. Source~/Preview의 화면 예시는 실제 플레이 캡처와 다를 수 있다. Unity는 이름 끝에 ~가 붙은 폴더를 임포트하지 않는다.
