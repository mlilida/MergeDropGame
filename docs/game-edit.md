# 구현 설계 — 머지 드롭 퍼즐

[게임 디자인](game-design.md)의 기획을 Unity 에디터·코드에서 어떻게 만들지 정리한 문서. 규칙·수치의 근거는 기획 문서를 따르고, 여기에는 에셋 구성·컴포넌트·구현 방식만 적는다.

## 게임 상태와 이벤트

`GameManager`는 판 규칙(생성·머지·점수·게임오버 판정·일시정지·재시작)만 맡고 UI를 직접 갱신하지 않는다. 상태·점수 변화는 C# 이벤트로 알리고, UI와 이후 기능(일시정지·결과창·골드·아이템)은 이 이벤트를 구독해 붙인다.

- 상태: `GameState { Playing, Paused, GameOver, Guide }`. `GameManager.State`로 읽는다. 시작 시 `Playing`, 화면 밖 판정에 걸리면 `GameOver`. `Pause` 액션(Esc)과 상단 일시정지 버튼이 `TogglePause()`를 불러 `Playing` ↔ `Paused`를 오간다. 게임 방법·도감 창은 `BeginGuide()`로 `Guide`(`timeScale` 0)에 들어가고 `CloseGuide()`로 돌아온다. `Guide`에서 Esc(`TogglePause`)는 창을 닫는다. 고단계 연출 중(`Showcasing`)에는 일시정지·안내 창을 열 수 없다. 일시정지는 `Time.timeScale = 0`으로 물리를 멈추고, 재개·재시작·씬 파괴(`OnDestroy`) 때 1로 되돌린다. `GameOver`에서는 일시정지하지 않는다.
- 판정·입력은 `State == Playing`일 때만 동작한다(경계선 판정, 머지, `DropController`의 조준·드롭). 따라서 `Paused`가 붙으면 별도 처리 없이 드롭·머지가 멈춘다.
- 재시작은 지금처럼 씬을 다시 로드한다. 모든 구독도 씬과 함께 새로 만들어지므로 해제 누락 걱정이 없다.

| 이벤트 | 인자 | 발생 시점 | 현재 구독자 |
| --- | --- | --- | --- |
| `StateChanged` | 새 `GameState` | 상태가 실제로 바뀔 때 (같은 상태로의 전환은 무시) | `GameOverView`, `PauseView`, `ItemShop`, `GameGuide` |
| `ScoreChanged` | 현재 점수 | 시작 시(0), 머지로 점수가 오를 때 | `ScoreView`, `GoldManager` |
| `GameEnded` | 최종 점수 | 판이 끝날 때 한 번: 게임오버(`StateChanged` 직후), 또는 게임오버 전 "다시하기"·"타이틀로"(씬 전환 직전) | `GameOverView`, `GoldManager`(이번 판 획득 골드 합계 알림), `GameAudio`(최고 점수 갱신·결과음) |
| `Merged` | 새 단계, 생성 위치 | 머지로 새 슬라임이 생성될 때 | `MergeEffects`, `CameraShake`, `GameAudio` |
| `Dropped` | 단계, 드롭 위치 | 플레이어가 슬라임을 드롭할 때 (`DropPiece`) | `GameAudio` |
| `Discovered` | 단계 | 머지로 만든 단계가 도감(`SlimeJournal`)에 처음 등록될 때 | `HighTierShowcase` |

- "다시하기"·"타이틀로"로 판을 끝낼 때도 씬을 로드하기 전에 `GameEnded`를 한 번 발생시킨다. 결과 골드 표시·최고 점수가 판이 끝나는 경로마다 따로 처리하지 않고 이 이벤트 하나로 처리되게 하기 위해서다(#23, #40). `GameManager.LeaveRound()`는 이미 게임오버였으면 다시 보내지 않는다.

UI 컴포넌트:

- `ScoreView` (`Canvas/ScoreText`): `ScoreChanged`를 받아 `점수  N` 텍스트를 갱신한다.
- `GoldView` (`Canvas/GoldText`): `GoldManager.GoldChanged`를 받아 상단 코인 옆 숫자 텍스트를 갱신한다.
- `GameOverView` (`Canvas`): `StateChanged`를 받아 결과창(`GameOverPanel`: "GAME OVER", 이번 판 점수, 획득 골드, 보유 골드, "다시하기"·"타이틀로" 버튼)을 `GameOver`일 때만 켜고, `GameEnded`로 점수를, `GoldManager.Earned`로 이번 판 획득 골드 합계와 보유 골드를 받는다. 켜질 때 `Reveal` 코루틴(약 0.95초, `unscaledDeltaTime`)으로 배경을 어둡게 하고 패널을 아래에서 튀어 오르게(back-out) 키우며, 버튼을 차례로 키우고 점수·획득 골드를 0부터 올린다. 0.75초 전에는 버튼을 막는다. 같은 때 `ResultSlimes`가 그 판의 슬라임 외형(최대 9개, 모자라면 0~3단계)을 캔버스 좌표의 자체 원 충돌(1/120초 고정 스텝)로 떨어뜨려 쌓는다. 기절 표정은 머티리얼 복제본의 `_KnockedOut` = 1로 그리고, 복제본은 `OnDestroy`에서 지운다. "다시하기"는 `Restart()`, "타이틀로"는 `ReturnToTitle()`을 부른다. 꺼진 오브젝트에 붙이면 구독이 끊기므로 대상 바깥(항상 켜진 `Canvas`)에 붙인다.
- `PauseView` (`Canvas`): `StateChanged`를 받아 일시정지 메뉴(`PauseMenu`)를 `Paused`일 때만 켜고, 상단 일시정지 버튼(`PauseButton`)을 `GameOver`에서 숨긴다. 일시정지 버튼은 `TogglePause()`, 메뉴의 "재개" 버튼은 `Resume()`, "다시하기" 버튼은 `Restart()`, "타이틀로" 버튼은 `ReturnToTitle()`을 부른다.
- `GameGuide` (`Canvas`, 실행 순서 100): 게임 방법 창과 슬라임 도감 창을 런타임에 코드로 만든다(둥근 모서리 스프라이트와 `Jua.ttf` 기반 TMP 폰트도 런타임 생성, `OnDestroy`에서 정리). `HelpButton`(?)은 게임 방법, `JournalBar`(아이콘 줄)는 도감을 연다. 둘 다 `BeginGuide()`가 성공할 때만 열리고, 확인·닫기는 `CloseGuide()`를 부른다. 실행 후 첫 플레이(`SlimeJournal.HelpRead` false)면 시작할 때 게임 방법을 연다. 도감은 `SlimeJournal.Changed`마다 다시 만들고, 발견한 단계 + 미발견 한 칸("?")을 3열 카드로, 아이콘 줄은 같은 개수만큼 너비를 맞춘다. 첫 신규 등록 뒤 플레이로 돌아오면 아이콘 줄 위에 사용법 말풍선을 4초 띄운다. 두 버튼은 `Playing`에서만 보인다.
- 구독은 `OnEnable`/`OnDisable`에서 하고, `Start`에서 현재 값으로 한 번 갱신한다(스크립트 실행 순서와 무관하게 초기 표시가 맞도록).

## 화면 흐름 (씬 구성)

기획: [화면 흐름](game-design.md#화면-흐름).

- 씬 두 개: `Title`(타이틀)과 `Game`(플레이). 빌드 씬 목록은 `Title`(0) → `Game`(1).
- 일시정지 메뉴와 결과창은 `Game` 씬 안의 UI 패널이다(씬을 나누지 않는다).
- 전환은 `SceneTransition.Load(씬 이름, PieceConfig)`로 한다(#124). 시작·다시하기 → `Game`, 타이틀로 → `Title`. 씬 이름은 문자열을 흩어 두지 않고 상수 한 곳(`SceneNames`)에 모은다.
  - `DontDestroyOnLoad` 오버레이 캔버스(정렬 순서 `short.MaxValue`)에 `Graphic`을 상속한 `SceneTransition`을 전체 화면 크기로 만든다. 머티리얼은 0단계 슬라임 Visual의 머티리얼(`SlimeSurface`)을 그대로 써서 기본 파랑 슬라임 얼굴로 그린다.
  - `OnPopulateMesh`가 48줄 가로 띠 메시를 만든다. 진행도 0→1(0.52초) 동안 위에서 내려오며 커져 네 모서리를 덮고, 덮인 동안 `LoadSceneAsync`가 끝나고 최소 0.3초가 지나면 1→2(0.40초) 동안 아래로 빠진 뒤 스스로 파괴된다. 얼굴이 있는 가운데는 비율을 유지하고 위·아래 끝만 늘린다(셰이더 `_FaceUVScale`). 시간은 `unscaledDeltaTime`(프레임당 최대 0.05초)으로 센다.
  - 전환 중(`SceneTransition.Active`)에는 전체 Rect가 포인터를 막고, `GameManager`(일시정지·화면 밖 판정·`LeaveRound`), `DropController`(드롭), `TitleView`(시작·종료)도 입력을 무시한다. 시작할 때 선택된 UI를 해제한다.
- 일시정지 중에 씬을 떠나도 `GameManager.OnDestroy`가 `Time.timeScale`을 1로 되돌린다.
- 타이틀 화면은 `TitleView` 하나가 시작 버튼·종료 버튼과 확인창(#125)·보유 골드 표시를 맡는다. 보유 골드는 정적 `GoldManager.Held`로 읽는다(`GameManager`가 없는 씬이므로). 종료 버튼은 확인창(`QuitDialog`)을 열고 "취소"를 선택해 두며, "취소"·Esc로 닫는다. "종료"는 볼륨을 저장한 뒤 `Application.Quit()`(에디터에서는 플레이 중지)를 부른다. 최고 점수는 표시하지 않는다.

## 입력 처리 (Input System)

장치를 직접 읽지 않고 **Input Actions 에셋**으로 동작을 정의한다. 키 바인딩을 코드에서 분리하고, `Pointer` 바인딩 하나로 마우스·터치를 함께 지원하기 위해서다.

- 에셋: `Assets/Settings/MergeDropInput.inputactions` (새로 만든다). 프로젝트 기본 템플릿 `InputSystem_Actions`(Player/UI 맵)는 이 게임에 맞지 않으므로 쓰지 않는다.
- C# 클래스 생성(Generate C# Class)은 끈다. 자동 생성 코드(약 400줄)가 읽기 어렵고 액션이 3개뿐이므로, `InputReader`가 에셋을 직접 참조해 `FindAction("Gameplay/Aim", true)`로 찾는다. 이름이 틀리면 시작할 때 바로 예외가 난다(#63).

| 액션 맵 | 액션 | 타입 | 바인딩 | 쓰는 곳 |
| --- | --- | --- | --- | --- |
| Gameplay | Aim | Value (Vector2) | `<Pointer>/position` | 드롭 위치 (스크린 좌표 → 월드 x) |
| Gameplay | Drop | Button | `<Pointer>/press` | 드롭 |
| Gameplay | Pause | Button | `<Keyboard>/escape` | 일시정지 토글 |

- 읽는 방식: `Aim`은 매 프레임 `ReadValue<Vector2>()`, `Drop`·`Pause`는 `WasPressedThisFrame()`으로 폴링한다. 기존 `Update` 흐름(쿨다운·게임오버 확인 후 드롭)을 그대로 유지할 수 있어 콜백 방식보다 단순하다.
- 소유: `InputReader`(`GameManager` 오브젝트)가 인스펙터의 `actions`에 에셋을 받아 `OnEnable`에서 `Enable()`, `OnDisable`에서 `Disable()`한다. `GameManager`·`DropController`는 `InputReader`를 참조만 한다.
- 일시정지 중·게임오버 후에는 `Aim`·`Drop`을 무시한다. 일시정지 중에는 `Pause`만 받는다. 맵을 나누기보다는 상태 확인으로 처리한다(액션이 3개뿐이므로).
- 일시정지 메뉴와 결과창의 "다시하기" 버튼, 아이템 버튼은 입력 액션이 아니라 uGUI 버튼이다. EventSystem에 `InputSystemUIInputModule`을 쓴다. UI 위를 클릭할 때 드롭이 같이 일어나지 않도록 `DropController`가 포인터 위치로 `EventSystem.current.RaycastAll`을 해서 맞은 UI가 있으면 거른다.
- 재시작은 씬을 다시 로드한다.

## 슬라임 프리팹

슬라임은 코드에서 오브젝트를 조립하지 않고, **단계별 프리팹을 `Instantiate`해서 떨어뜨린다.** 외형·크기·콜라이더는 프리팹이 결정하고, 코드는 단계 번호와 점수만 다룬다. 단색으로 표현할 수 없는 외형(무지개·미러볼·공룡 등)도 프리팹 안에서 자유롭게 만든다.

### 프리팹 구성

`Assets/Prefabs/Slimes/Slime_T00.prefab` ~ `Slime_T10.prefab`. 파일 번호가 단계 번호와 같다(#105). 공통 베이스 프리팹 `Slime_Base`를 만들고 단계별 프리팹은 그 Prefab Variant로 만든다.

```
Slime_T03 (루트)
├─ Rigidbody2D        Dynamic, Continuous, Interpolate, 질량은 SlimeDeform이 고정 (루트 스케일 1 유지)
├─ Piece              tier = 3, 기준 반지름 = 0.50
├─ SlimeDeform        접점 쪽 눌림 계산 (아래 변형 참고)
└─ Body (자식)        루트와 같이 회전(스케일 1)
   ├─ PolygonCollider2D  꼭짓점 24개 다각형, 모양은 SlimeDeform이 매 물리 스텝 갱신. density 모든 단계 동일, PhysicsMaterial2D `Data/Slime` (bounciness 0, friction 0.4)
   ├─ Visual (자식)
   │  └─ SpriteRenderer  단계별 스프라이트. 드롭 표시·NEXT 미리보기가 복제해 쓰고, 떨어진 슬라임에서는 런타임에 끈다
   └─ Blob (런타임 생성)  콜라이더와 같은 모양의 메시. Visual 스프라이트를 중심에서 방사형으로 입혀 그린다
```

- **콜라이더와 외형이 같은 모양이다.** `SlimeDeform`이 꼭짓점별 반지름을 정해 `PolygonCollider2D` 경로와 `Blob` 메시에 같이 넣는다. 스프라이트는 모양을 바꿀 수 없으므로 떨어진 슬라임은 `Blob` 메시로 그린다(재질·정렬·색은 `Visual`의 `SpriteRenderer`에서 복사. 메시 정점 색은 색 공간 변환이 자동으로 되지 않으므로 Linear 프로젝트에서는 `Color.linear`로 바꿔 넣는다).
- Rigidbody2D Angular Damping 0.5: 슬라임이 굴러갈 수 있게 한다(아래 구르기).
- `CircleCollider2D`는 모양을 바꿀 수 없으므로 쓰지 않는다. 꼭짓점을 자유롭게 옮길 수 있는 `PolygonCollider2D`를 쓴다.
- Rigidbody2D는 루트에 두고 루트 스케일은 1로 고정한다. 자식 콜라이더는 부모 Rigidbody2D에 붙은 복합 콜라이더로 동작하므로, 속도는 루트 하나로 유지된다.
- **질량: 모든 슬라임의 밀도가 같다.** 콜라이더 density를 모든 단계에서 같은 값으로 두고(베이스 프리팹에서 정하고 Variant에서는 건드리지 않는다), `SlimeDeform`이 시작할 때 `density × 기준 원(24각형) 면적`으로 질량을 정해 고정한다(`useAutoMass` 끔). Use Auto Mass는 눌림으로 콜라이더 모양이 바뀔 때마다 질량을 다시 계산해 흔들리므로 쓰지 않는다(#63). 질량은 면적, 즉 반지름²에 비례하므로 큰 슬라임이 작은 슬라임에 쉽게 밀리지 않는다.
- 모양이 바뀌어도 면적을 유지하므로 자동 질량도 거의 변하지 않는다.
- `Piece`는 자기 단계(`tier`)와 기준 반지름(찌그러지지 않은 상태)을 직렬화 필드로 가진다. 생성 후 `Init(manager)`로 `GameManager` 참조만 넘긴다.
- `Piece`는 `Visual` 자식 참조도 직렬화 필드로 가진다. 드롭 표시·NEXT 미리보기가 이 참조로 외형을 가져간다(`Find("Body/Visual")` 같은 경로 문자열에 의존하지 않기 위해).
- 기준 반지름이 한곳에서만 정해지도록, `PolygonCollider2D`의 점과 Visual 스케일은 `Piece`의 기준 반지름에서 런타임 `Awake`로 생성한다. 프리팹에는 기준 반지름만 저장하므로, 프리팹마다 반지름과 콜라이더 크기를 따로 맞추다 어긋나는 일이 없고, Prefab Variant에 콜라이더 점 오버라이드가 쌓이지 않아 베이스 프리팹 수정이 그대로 반영된다.
- 콜라이더가 자식에 있으므로 머지 판정에서 상대를 찾을 때 `collision.collider`가 아니라 `collision.rigidbody`(또는 `attachedRigidbody`)에서 `Piece`를 얻는다. 충돌 콜백은 Rigidbody2D가 있는 루트에도 오므로 `Piece`의 `OnCollisionEnter2D/Stay2D`는 그대로 쓴다.

### 변형 (접점 눌림)

기획: [슬라임 물리](game-design.md#슬라임-물리).

둘레 꼭짓점 24개가 각자 반지름 `기준 반지름 × (1 − 눌림)`을 갖는다. 접점을 향한 꼭짓점만 안으로 들어가고 바깥으로는 부풀지 않는다. 꼭짓점 방향은 슬라임 로컬 기준이라 구르면 같이 돈다.

1. **접점 모으기**: 직전 스텝의 충돌 콜백에서 접점마다 중심→접점 방향과 눌림 양을 모은다.
   - 착지(`OnCollisionEnter2D`): 법선 방향 상대 속도가 `minImpactSpeed`(1m/s) 이상이면 `(1 + 속도 × impactWeightPerSpeed) × pressPerWeight`. 빠르게 떨어질수록 그 순간 더 무거운 것처럼 본다.
   - 무게(`OnCollisionStay2D`): 접촉 힘(`normalImpulse / fixedDeltaTime`) / 자기 무게 × `pressPerWeight`.
   - 한 충돌의 여러 접점은 충격량으로 가중 평균해 물체당 접촉면 하나로 합친다. 눌림 양은 `limit × (1 − e^(−x/limit))`로 최대값에 부드럽게 포화시킨다.
   - 접촉 평면(중심에서 `1 − 눌림` 거리)을 넘어간 꼭짓점만 그 평면까지 깎아, 닿은 쪽은 평평하고 나머지는 둥근 윤곽을 남긴다.
2. **착지 눌림 (`impact`)**: 그 스텝에 바로 들어가고(`maxImpactPress`까지), `impactRecoverTime`에 걸쳐 0으로 줄어든다. 한 번만 들어오는 값이라 닿아 있어도 줄어든다. 잠든 물체도 착지 눌림이 남아 있으면 마저 돌아온다.
3. **무게 눌림 (`press`)**: 받는 힘에서 구한 깊이가 목표다. 들어갈 때는 `pressTime`(0.3초), 돌아올 때는 `recoverTime`(0.3초) 시간 상수로 지수적으로 따라간다. 바닥에 닿아 있는 동안에도 하중이 줄면 복원한다. 잠든 물체는 목표를 바꾸지 않는다.
4. **적용**: 꼭짓점 반지름 `기준 반지름 × (1 − max(무게 눌림, 착지 눌림))`으로 `PolygonCollider2D.SetPath`를 갱신한다(바뀐 꼭짓점이 없으면 건너뜀). 잠든(멈춘) 물체는 착지 눌림이 남아 있지 않으면 계산을 건너뛴다.
5. **외형 부풂**: `Blob` 메시만 눌린 양(합)에 비례해 최대 8% 부풀린다. 눌린 꼭짓점 근처는 부풀지 않는다. 콜라이더는 부풀지 않으므로 이웃을 밀어내지 않는다.
6. **시선**: `LateUpdate`에서 `Piece.GazeTarget`(`GameManager.LastDropped`)을 향하는 로컬 방향을 `MaterialPropertyBlock`의 `_Gaze`로 넘겨 눈동자가 마지막 드롭 슬라임을 본다.

- 이전 방식(#60)은 늘어짐·면적 유지·이웃 경계선·벽 레이캐스트로 주변 모양에 맞춰 크게 퍼졌다. 변형이 과하고 코드가 복잡해 접점 눌림만 남겼다(#63). 충돌 모양은 바깥으로 부풀지 않으므로 이웃 경계 계산 없이도 밀쳐 내지 않는다.
- 벽 뚫림 방지(`ContainerBounds`, 바구니에 붙음): 머지로 커진 슬라임은 `ClampInside`로 벽·바닥 안쪽에 맞춰 생성하고, 매 물리 스텝 중심이 벽 속에 들어간 슬라임을 안쪽 면으로 되돌리며 바깥 방향 속도를 없앤다. 벽 바깥에 이미 있던(넘친) 슬라임은 `escapeMargin`으로 구분해 건드리지 않는다. 벽은 흔들기·확장으로 움직이므로 Rigidbody 자세에서 매번 다시 계산한다.
- 드롭 x 범위 제한·게임오버 판정에는 변형된 모양이 아니라 기준 반지름(`Piece.Radius`)의 원을 쓴다.

### 구르기

기획: [슬라임 물리](game-design.md#슬라임-물리).

- 물리 재질 `Data/Slime`: bounciness 0(튕기지 않음), friction 0.4.
- Rigidbody2D Angular Damping 0.5: 굴러갈 수 있게 낮게 둔다.
- `Body`(콜라이더·메시)는 루트와 같이 돈다. `SlimeDeform`은 꼭짓점 방향을 로컬로 두고 접점 방향을 로컬로 바꿔 쓰므로, 구르는 동안에도 닿은 쪽이 눌리고 무늬도 같이 돈다.
- 이전의 달라붙기(`SlimeStick`, #60)는 구르기와 맞지 않아 뺐다(#63).
- 머지로 사라질 슬라임은 `GameManager.RemovePiece`에서 `Rigidbody2D.simulated = false`로 바로 물리에서 뺀다. `Destroy`는 프레임 끝에 처리되므로, 그 전 물리 스텝에서 새 슬라임·이웃을 밀치거나 조인트로 붙잡지 않게 하기 위해서다.

### 단계 데이터 (`PieceConfig`)

`PieceConfig.Tier`는 다음만 가진다. 드롭 확률은 단계와 따로 `PieceConfig.dropStages`(해금 단계 `unlockTier`, 0단계부터의 가중치 `weights`)에 둔다(#111).

| 필드 | 의미 |
| --- | --- |
| `prefab` | 이 단계의 슬라임 프리팹 (`Piece` 컴포넌트 필수) |
| `score` | 이 단계가 머지로 만들어질 때 얻는 점수 |

- 반지름·색은 `PieceConfig`에서 빠지고 프리팹이 가진다. 드롭 x 범위 제한에 쓰는 반지름은 프리팹 `Piece`의 기준 반지름에서 읽는다(`Piece.Radius`).
- `dropTierCount`는 `dropWeight`(단계별 가중치, #12)를 거쳐 `dropStages`(해금 단계별 가중치, #111)로 대체했다.

### 생성 흐름

- 드롭: `GameManager.SpawnPiece(tier, position)` → `Instantiate(config.Get(tier).prefab, position, Quaternion.identity, piecesRoot)` → `Init(this)`.
- 머지: 같은 함수로 `tier + 1` 프리팹을 두 슬라임 중간에 생성하고 속도를 넘긴다. 이미 머지 중인 `Piece`는 플래그로 표시해 중복 머지를 막는다.
- 드롭 공간 검사(#72): 쿨다운이 끝나도 실제 생성 좌표와 기존 슬라임 중심 사이의 거리가 두 기준 반지름과 양쪽 접촉 여유 거리의 합 이하면 드롭 표시를 숨기고 입력을 무시한다. 현재 단계와 NEXT는 유지하며, 빈 곳으로 옮기면 바로 다시 누를 수 있다.
- 드롭 표시·NEXT 미리보기: 둘 다 해당 단계 프리팹의 **Visual만** 복제해 보여 준다(물리·`Piece` 없음). NEXT는 모든 단계의 몸체 지름을 1.65유닛으로 고정한다(#81). 드롭 표시는 해당 단계의 실제 지름을 사용한다. 드롭하는 순간 드롭 표시 위치에 실제 프리팹을 `Instantiate`하고, 드롭 표시는 다음 단계의 Visual로 갈아 끼운다. 미리보기에는 콜라이더가 없으므로 컨테이너 안 슬라임과 부딪히거나 머지되는 일이 없다.
- 풀링은 하지 않는다. 한 판에 생기는 슬라임 수가 수백 개 수준이라 `Instantiate`/`Destroy`로 충분하다. 프레임 드랍이 보이면 그때 단계별 풀을 둔다.

## 저장 데이터 (PlayerPrefs)

기획: [최고 점수](game-design.md#최고-점수), [사운드](game-design.md#사운드).

판이 바뀌어도, 게임을 껐다 켜도 유지할 값은 모두 `PlayerPrefs`에 둔다. 키 문자열은 쓰는 클래스 안의 상수로 둔다(`BestScoreStore.Key`, `AudioManager.BgmKey`·`SfxKey`). 최고 점수는 갱신할 때 바로 `Save()`한다. 볼륨은 슬라이더를 움직이는 동안 `SetFloat`만 하고, 볼륨 패널이 닫힐 때·앱이 일시정지될 때·종료 버튼·`AudioManager` 파괴 때 한 번에 `Save()`한다.

| 키 | 타입 | 기본값 | 쓰는 곳 |
| --- | --- | --- | --- |
| `BestScore` | int | 0 | `BestScoreStore` (#41) |
| `BgmVolume` | float (0~1) | 0.8 | `AudioManager` (#42) |
| `SfxVolume` | float (0~1) | 0.8 | `AudioManager` (#42) |

- 골드는 저장 데이터가 아니다(`PlayerPrefs`에 두지 않음). `GoldManager` (`GameManager` 오브젝트): `ScoreChanged`를 받을 때마다 그 판 누적 지급량이 `floor(score × rate)`(0.15, 인스펙터에서 조정)가 되도록 차이만큼 바로 더한다(#118). `GameEnded`를 받으면 `Earned(이번 판 합계, 보유)`를 알린다. 아이템 구매 때 `TrySpend(가격)`으로 뺀다. 보유 골드가 바뀌면 `GoldChanged`를 알린다. 보유 골드는 정적 값이라 씬이 바뀌어도 유지되고 게임을 끄면 0이 된다(플레이 시작 때 `RuntimeInitializeOnLoadMethod`로 0으로 초기화). 타이틀처럼 `GameManager`가 없는 씬에서는 정적 `GoldManager.Held`로 읽는다.
- `BestScoreStore`(정적 클래스): `GameAudio`가 `GameEnded`를 받으면 `UpdateIfHigher(score)`를 불러 점수가 더 크면 갱신하고, 이번 판의 갱신 여부를 받는다. 게임오버였고 갱신했으면 결과음 뒤에 팡파르를 예약한다. 최고 점수를 화면에 표시하는 곳은 없다.
- 슬라임 도감(`SlimeJournal.Current`)과 안내 표시 여부도 저장하지 않는다. 정적 값이라 실행 중에만 유지되고, 플레이 시작 때 `RuntimeInitializeOnLoadMethod`(SubsystemRegistration)로 새로 만든다.

## 사운드 (`AudioManager`)

기획: [사운드](game-design.md#사운드), [사운드 스타일 가이드](sound-style-guide.md).

- `AudioManager`는 타이틀과 게임 씬에 같은 프리팹으로 배치한다. 먼저 로드한 인스턴스를 `DontDestroyOnLoad`로 유지한다. 이미 있으면 새로 생긴 쪽을 지운다. 그래서 씬이 바뀌어도 BGM이 끊기지 않는다.
- AudioMixer `Assets/Audio/MainMixer.mixer`: `Master` 아래 `BGM`·`SFX` 그룹. 각 그룹 볼륨을 `BgmVolume`·`SfxVolume` 파라미터로 노출한다.
- 슬라이더 값(0~1)은 `Mathf.Log10(v) * 20` dB로 바꿔 넣는다. 0이면 −80 dB(음소거).
- BGM: 루프 `AudioSource` 하나(`BGM` 그룹).
- 효과음: `SFX` 그룹 `AudioSource` 몇 개를 돌려 쓰며 `PlayOneShot`. 게임 효과음은 최대 3개까지 재생하며, 버튼은 별도 채널을 사용한다.
- 머지 효과음 피치: 단계 0 → 1.2, 최고 단계(10) → 0.7로 선형.
- 재생 시점은 이벤트 구독으로 연결한다. 드롭·머지 → `Dropped`·`Merged`, 게임오버·신기록 → `GameEnded`(상태가 `GameOver`일 때만), 아이템 → `ItemShop.ShakeStarted`·`ExpandStarted`, 새 슬라임 등장 → `HighTierShowcase.Shown`, 버튼 → 공통 `ButtonSound` 컴포넌트(코드로 만든 안내 창 버튼에도 붙임).
- `GameAudio`는 `AudioManager` 프리팹에 같이 붙어 씬을 넘어 살아남으므로, `SceneManager.sceneLoaded`마다 이전 구독을 풀고 새 씬의 `GameManager`·`ItemShop`·`HighTierShowcase`를 찾아 다시 구독한다.
- `PlayEffect`는 빈 채널이 없으면 소리를 생략한다. `PlayImportant`(등장음)는 빈 채널이 없으면 첫 채널을 끊고 재생한다. `PlayResult`는 남은 효과음을 모두 멈추고 BGM 볼륨을 0.18로 줄인 뒤 결과음을 재생하고, 팡파르는 `PlayScheduled`로 결과음 길이만큼 뒤에 예약한다. `StopEffects`(씬 로드 때)가 BGM 볼륨을 1로 되돌린다.
- 일시정지가 `Time.timeScale = 0`이어도 `AudioSource`는 계속 재생되므로 BGM·버튼 소리는 그대로 난다. `AudioListener.pause`는 쓰지 않는다.
- 볼륨 패널(`VolumePanel`)은 프리팹 하나로 만들어 타이틀과 일시정지 메뉴에 같이 쓴다.
- `GameAudio`는 게임 씬에서 드롭·머지와 구매 성공 이벤트를 구독한다. 머지 피치 배율은 새 단계에 따라 1.2에서 0.7까지 낮춘다. 결과음은 연쇄 효과음을 중단하고 재생한다. 씬이 바뀌면 남은 게임 효과음과 예약을 취소한다.
- 음원은 `Assets/Audio/BGM/`, `Assets/Audio/SFX/`에 두고 출처는 `docs/credits.md`에 기록한다.

## 연출

기획: [연출](game-design.md#연출).

### 머지 연출 (`MergeEffects`)

- `GameManager` 오브젝트에 붙인다. `Merged`를 구독하고, 새 슬라임은 `GameManager.LastMerged`로 찾는다.
- 팝: 새 슬라임의 그려지는 몸체만 스케일을 1.2 → 1로 0.15초 동안 줄인다(ease-out). 플레이 중 슬라임은 `Visual`의 스프라이트를 끄고 `SlimeDeform`이 `Body` 아래에 만든 `Blob` 메시(발광 링 포함)로 그려지므로 `SlimeDeform.Blob`을 스케일한다(없으면 `Visual`). `Body`는 찌그러짐 변형과 콜라이더가 쓰므로 건드리지 않는다.
- 파티클: 런타임에 만든 `ParticleSystem` 하나(월드 공간, 방출 모듈 끔)에 `Emit`으로 내보낸다. 연쇄 머지에서도 오브젝트를 새로 만들지 않는다. 개수 10 + 단계 × 3, 크기·속도는 새 슬라임 반지름에 비례(크기 0.3배, 속도 3.5m/s × 반지름), 수명 0.5초, 끝으로 갈수록 작아진다. 머티리얼은 URP `Sprite-Unlit-Default`, 모양은 `Art/Circle.png` 스프라이트(Texture Sheet Animation). 정렬 순서 5로 슬라임 위에 그린다.
- 파티클 색: `tierColors`(단계별 Gradient, Fixed 모드)에서 파티클마다 무작위로 고른다. 팔레트는 아트 가이드를 따르고, 흰 배경에 묻히는 흰색 단계(2)는 회색을 섞고, 무지개(4)는 무지개 6색, 5단계 이상은 외형색과 발광색을 섞는다.
- 점수 팝업: 월드 공간 `TextMeshPro`(주아체, 크기 6, 검정 글자에 흰 외곽선, 정렬 순서 10)를 풀에서 꺼내 쓴다. 0.6초 동안 0.5만큼 떠오르며(ease-out) 알파가 줄고, 끝나면 풀로 돌아간다.
- 모두 `Time.deltaTime`·스케일된 시간으로 진행하므로 일시정지 중에는 멈춘다. 수치는 인스펙터에서 조정한다.

### 카메라 흔들림 (`CameraShake`)

- `Main Camera`에 붙인다. `Merged`를 구독해 기준 단계(`minTier` 5, 미러볼) 이상이면 흔든다.
- 진폭은 기준 단계 0.1에서 최고 단계 0.25까지 단계에 비례하고, 0.25초 동안 선형으로 줄어든다. 매 프레임 진폭 안의 무작위 오프셋을 준다. 흔드는 도중 새 머지가 오면 지금 남은 세기와 비교해 더 센 쪽으로 다시 시작한다.
- 시작할 때 카메라의 로컬 위치를 기억해 두고 그 위에 오프셋만 더하므로 흔들림이 끝나면 정확히 돌아온다(카메라를 옮기는 다른 코드가 없어 부모 리그는 두지 않음).
- 화면 밖 게임오버 판정은 카메라 `transform`이 아니라 `GameManager`가 `Awake`에서 고정한 중심(0, 5.5)과 카메라 크기로 한다.
- `Time.deltaTime`으로 진행하므로 일시정지(`timeScale` 0) 중에는 멈춘다.
- 배경 모눈(`PaperBackground`)은 카메라 자식이라 함께 움직이고, 슬라임·컨테이너만 흔들려 보인다.
- 기준 단계·진폭·시간은 인스펙터에서 조정한다.

### 고단계 등장 연출 (`HighTierShowcase`)

- `SlimeJournal.Current`는 실행 중에만 발견 단계(비트마스크)와 안내 여부를 유지하고 SubsystemRegistration에서 초기화한다. 초기값 `0b111`은 파랑·보라·흰색이다. `GameManager.Merge`가 `Journal.Register`로 처음 등록된 단계에만 `Discovered`를 내고, 이를 구독한 `HighTierShowcase`가 큐에 넣는다. `minTier`(기본 5, 미러볼)부터 `DiscoveryBurst`(코드로 생성한 14갈래 광선 스프라이트가 회전하고 반짝이 별 22개가 맥동)를 더한다. 게임 방법·도감 창은 `GameGuide`([게임 상태와 이벤트](#게임-상태와-이벤트))가 맡는다.
- 시작하면 `GameManager.Showcasing`을 켜고 `Time.timeScale`을 0으로 둔다. 물리·머지·파티클·카메라 흔들림이 멈추고, 연출은 `Time.unscaledDeltaTime`으로 진행한다. `Showcasing` 동안 `TogglePause`는 무시하고, `DropController`는 드롭하지 않으며, `ItemShop` 버튼은 비활성이다. 끝나면 `Showcasing`을 끄고 `timeScale`을 1로 돌린다.
- 순서: 정지 0.12초(`freezeTime`) → 어두운 막이 0.2초 동안 알파 0.5까지 → 슬라임이 0.35초 동안 ease-out-back(넘침 1.6)으로 0에서 지름 7까지 커짐 → 나타나고 1.2초(`showTime`) 뒤 0.15초 동안 작아지며 사라짐 → 큐에 남은 단계가 있으면 막을 유지한 채 다음 슬라임, 없으면 막이 0.2초 동안 사라짐.
- 나타나고 0.2초(`skipDelay`)가 지나면 `InputReader.DropPressed`로 바로 사라지는 단계로 넘긴다.
- 어두운 막: 런타임에 만든 1×1 흰 텍스처 스프라이트를 카메라 중심에 60×60으로 깔고 색을 검정·알파로 바꾼다. 머티리얼은 URP `Sprite-Unlit-Default`, 정렬 순서 100.
- 슬라임: 드롭 표시·NEXT처럼 단계 프리팹의 `Visual`만 복제해 카메라 중심(0, 5.5)에 둔다(물리·`Piece` 없음). 복제본의 SpriteRenderer 정렬 순서에 102를 더해 막 위에 그린다.
- 문구: `banner`(`UI/Title/NewSlime.png`, 1536×512, PPU 256)를 SpriteRenderer 하나로 슬라임 윗면에서 0.4 위에 가로 7.5로 띄운다. 정렬 순서는 막 + 20(슬라임과 발광 위), 슬라임과 같은 배율로 커졌다 작아진다. 이미지는 `Source~/UI/Title/NewSlime.ps1`로 주아체 글자를 노랑 `#F6EF0F`·검은 외곽선·흰 하이라이트로 그려 만든다.
- 슬라임 하나를 보여 줄 때마다 `Shown(tier)` 이벤트를 낸다. `GameAudio`가 구독해 `Showcase.wav`를 `AudioManager.PlayImportant`로 재생한다(채널이 모두 차 있으면 첫 채널을 끊고 재생).
- 시간·알파·지름·정렬 순서는 인스펙터에서 조정한다.

## 아트 적용

기획: [아트](game-design.md#아트).

- 배경·컨테이너·UI·발광 마스크는 `Assets/Art/SlimeDrop_Art/PNG/`에 둔다. 편집 원본과 시안은 `Source~/`에서 관리한다.
- 슬라임은 `Assets/Art/Shader/SlimeSurface/`의 단계별 PNG와 같은 번호의 머티리얼을 프리팹 `Visual`의 `SpriteRenderer`에 지정한다. PNG는 256×256, PPU 256, Full Rect, 중앙 피벗으로 지름 1유닛에 맞춘다.
- 몸체와 표정은 `SlimeSurface.shader`가 그린다. 7~10단계(마그마·얼음·태양·블랙홀)의 원소 무늬는 `Elements.png`에서 가져온다. `SlimeDeform`은 같은 머티리얼을 변형 메시에 적용하고 최근 드롭 대상을 향한 시선 벡터를 전달한다.
- 컨테이너: `Floor/ContainerArt`의 `ContainerArt`가 왼쪽 벽·바닥·오른쪽 벽 `BoxCollider2D`를 읽어 바구니 그림을 매 프레임 메시(`MeshRenderer`, URP `Sprite-Unlit-Default`, 정렬 순서 3)로 그린다. 모양은 원본 SVG(`Source~/Container/Container_Default.svg`)와 같다. 파랑 `#0E6FB7` 몸체(외곽선 포함 두께 0.98)와 검은 외곽선(약 0.10), 둥근 모서리·끝, 양 위 끝과 왼쪽 아래의 흰 하이라이트. 각 콜라이더의 안쪽 면에서 바깥쪽으로만 두껍게 그려 슬라임이 닿는 경계와 같고, 벽 선과 바닥 선의 교점을 모서리로 이어 틈이 없다. 콜라이더를 그대로 따라가므로 흔들기·가로 확장·세로 확장 중에도 그림을 따로 맞출 필요가 없고, 벽·바닥 위치나 두께를 바꿔도 다시 구울 그림이 없다. 선형 색 공간이라 정점 색은 `Color.linear`로 넣는다. 컨테이너는 별도의 PNG나 SpriteRenderer를 사용하지 않는다. `ContainerShaker`·`ContainerExpander`의 `lid`는 `Floor`의 두 번째 BoxCollider2D(입구 뚜껑, 오프셋 y 7)를 가리켜야 한다. 바닥 콜라이더를 가리키면 시작할 때 꺼져서 슬라임이 바닥을 통과한다.
- UI: 두 씬에서 `TextMeshProUGUI`와 주아체 정적 폰트 `Fonts/Jua SDF.asset`을 사용한다. 새 문구를 추가할 때는 글리프 포함 여부를 확인한다. 정적 폰트라 없는 글자는 □로 보인다. 글자를 더할 때는 에디터 스크립트로 `m_SourceFontFile`에 `Jua.ttf`를 잠시 연결하고 Dynamic으로 바꿔 `TryAddCharacters`로 넣은 뒤 다시 Static으로 돌리고 연결을 끊는다(#113에서 "가"·"세" 추가). 버튼·패널은 9-slice이며 아이템 버튼은 Sprite Swap으로 눌림 및 회색 비활성 상태를 표시한다. 가격은 `ItemConfig`에서 읽는다.

## 빌드 설정

- 대상: Windows (Standalone) 로컬 빌드만. 배포는 하지 않는다.
- Build Profiles에서 설정한다(`ProjectSettings/`를 텍스트로 고치지 않는다): 제품명 "Slime Drop!", 버전 0.1.0, 씬 목록 `Title` → `Game`, 창 모드 540×960(9:16, 1080p 모니터에 들어가는 크기), 창 크기 조절 끔.
- 화면비: 세로 9:16 기준. 카메라는 정사영 크기 15(높이 30)를 고정하므로 9:16보다 좁은 화면에서는 폭이 16.9보다 줄어 좌우 여백·확장 컨테이너가 잘린다. 창 크기를 9:16으로 고정하는 이유다. 에디터 Game 뷰도 1080×1920(또는 9:16)으로 맞춰 확인한다.
- 결과물은 `Builds/Windows/`에 두고 git에 올리지 않는다.

## 아이템 구현

### 흔들기 (`ContainerShaker`)

`ItemShop`은 `ItemConfig`의 가격과 보유 골드·게임 상태·사용 조건을 확인한 후 `TrySpend`가 성공하면 즉시 실행한다. 버튼을 누를 때도 조건을 다시 확인한다.

기획: [흔들기](game-design.md#흔들기).

- 컨테이너(벽·바닥)를 Kinematic `Rigidbody2D`로 두고 `MovePosition`으로 x축 사인 운동을 시킨다. 속도가 있는 kinematic 바디라서 슬라임이 마찰·충돌로 같이 흔들린다. 끝나면 원래 위치로 돌아온다.
- 흔드는 동안 컨테이너 입구(위쪽)를 막는 보이지 않는 뚜껑 콜라이더를 켜고, 끝나면 끈다.
- 뚜껑은 입구 높이(y 2.0)에 두께 0.5로 둔다. 입구 위로 삐져나온 슬라임이 뚜껑과 겹치면 물리가 세게 밀어내므로, 시작할 때 가장 높은 슬라임(기준 반지름 원의 윗면)보다 `lidClearance`(0.05) 위로 뚜껑을 올린다. 끝나면 원래 높이로 되돌린다. 그래서 흔들기는 슬라임 높이와 상관없이 언제든 쓸 수 있다(#100).
- 흔드는 동안 `CameraShake`가 `ContainerShaker.Remaining`을 읽어 카메라도 진폭 0.08로 흔들고, 끝나기 0.3초 전부터 줄여 멈춘다. 머지 흔들림과 겹치면 더 센 쪽을 쓴다.

### 컨테이너 확장 (`ContainerExpander`)

기획: [컨테이너 확장](game-design.md#컨테이너-확장).

- `ItemShop`이 버튼(`WideExpandButton`·`TallExpandButton`)에 따라 `Begin(ExpandKind.Wide)`·`Begin(ExpandKind.Tall)`을 부른다. 종류마다 `UsedWide`·`UsedTall`로 한 판에 한 번씩만 허용하고, `Active` 동안에는 흔들기와 다른 확장을 막는다. 두 종류 모두 `ExpandStarted`·`Finished` 이벤트를 같이 써서 연기와 소리가 똑같이 나온다.
- 가로 확장: 벽을 Kinematic `Rigidbody2D`로 두고 `MovePosition`으로 1.2초 동안 바깥쪽으로 이동시킨다. 벽에 기대 있던 슬라임이 순간이동한 벽에 끼거나 튕기지 않게 하기 위해서다. 바닥 콜라이더와 뚜껑은 `extraWidth`(3)만큼 넓힌다.
- 세로 확장: 벽 `BoxCollider2D`의 길이(`size.y`)를 1.2초 동안 늘리고 같은 양의 절반만큼 `offset`을 벽 위쪽으로 옮겨 아래 끝은 그대로 두고 위로만 자라게 한다. 벽 위 끝이 `extraHeight`(3)만큼 올라가도록 길이는 `extraHeight / cos(기울기)`만큼 늘린다. 뚜껑은 시작할 때 입구 높이로 `extraHeight`만큼 올리고 넓어진 입구만큼 늘린다. `ContainerShaker`는 뚜껑 기본 위치를 흔들기를 시작할 때마다 다시 읽는다.
- 공사 연기(`ExpandDust`, `Container_Default`에 붙음): 확장 중 바닥 `BoxCollider2D` 아랫면을 따라(양쪽으로 2씩 더 넓게) 무작위 위치에서 지름 2.5~4.5의 연기를 초당 28개 위로 `Emit`해 컨테이너 전체를 덮는다. 가운데서 먼 연기일수록 바깥으로 퍼진다. `ContainerExpander.Finished`에 22개를 1.3배 크기로 한 번 더 터뜨린다. 파티클은 `Art/Circle.png`·URP `Sprite-Unlit-Default`, 회색 `#C9C9C9`·모눈색 `#D8D8D8`·흰색(알파 0.3~0.35, 반투명) 중 무작위, 커지면서 흐려진다. 정렬 순서 6(슬라임·머지 파티클 위). 그림일 뿐이라 슬라임 물리에 영향이 없다. 세로 확장으로 컨테이너가 높아지면 (바닥 아랫면~벽 위 끝 높이) / (시작 때 높이)만큼 상승 속도를 키워 위까지 덮는다.
- 공사 소리: `GameAudio`가 `ExpandStarted`에 확장음(`Expand.wav`)과 망치 소리(`Construct.wav`, 1.3초)를 함께 재생한다.

## 조정 가능한 값

값을 바꾸면 전후와 이유를 [튜닝 로그](tuning-log.md)에 함께 기록한다.

| 값 | 위치 | 목표 | 의미 |
| --- | --- | --- | --- |
| 단계별 프리팹·점수 | `PieceConfig` | [슬라임 단계](game-design.md#슬라임-단계) 표 | 단계 정의 |
| 단계별 반지름·외형 | 각 슬라임 프리팹 | [슬라임 단계](game-design.md#슬라임-단계) 표 | `Piece` 기준 반지름, 다각형 콜라이더, Visual 자식 |
| 무게 눌림 | `SlimeDeform` (베이스 프리팹) | 최대 0.3, 무게 1배당 0.12, 눌림 0.3초, 복원 0.3초 | 받는 힘만큼 찌그러지는 정도와 속도 |
| 착지 눌림 | `SlimeDeform` (베이스 프리팹) | 속도 1m/s당 무게 +0.3배, 1m/s 미만 무시, 최대 0.45, 복원 0.2초 | 떨어질 때 한 번 팍 찌그러지는 정도 |
| `dropStages` | `PieceConfig` | 시작 40·30·30, 4단계 머지 35·30·25·10, 6단계 머지 30·25·20·15·10, 8단계 머지 25·25·20·15·10·5, 10단계 머지 20·20·20·15·12·8·5 | 드롭 확률 단계 |
| `dropCooldown` | `DropController` | 0.5초 | 드롭 간격 |
| 컨테이너 치수 | 씬 | [컨테이너 치수](game-design.md#컨테이너-치수-임시값) 표 | 역사다리꼴 크기 |
| 골드 비율 | `GoldManager` | 0.15 | 판 점수 → 골드 (머지마다 실시간 지급) |
| 아이템 가격 | `ItemConfig` | 흔들기 2,000, 가로 확장 5,000, 세로 확장 5,000 | 골드 소모량 |
| 흔들기 지속·진폭·진동 수 | `ContainerShaker` | 5초, ±0.3, 초당 4회 | 흔들기 세기 |
| 흔들기 카메라 진폭·감쇠 | `CameraShake` | 0.08, 마지막 0.3초 | 흔들기 중 화면 흔들림 |
| 확장 치수·이동 시간 | `ContainerExpander` | 가로 `extraWidth` 3(위 12 / 아래 9), 세로 `extraHeight` 3(높이 9.5), 1.2초 | 확장 크기 |
| 확장 연기 양·크기·속도 | `ExpandDust` | 초당 28개, 끝날 때 22개, 지름 2.5~4.5, 상승 5.5m/s, 수명 1.5초 | 공사 연기 세기 |
| BGM·효과음 기본 볼륨 | `AudioManager` | 0.8 / 0.8 | 저장값이 없을 때 |
| 머지 효과음 피치 범위 | `GameAudio` | 0단계 1.2 → 최고 단계(10) 0.7 (`MaxTier` 기준) | 단계별 묵직함 |
| 효과음 동시 재생 수 | `AudioManager` | 3 | 연쇄 머지 때 겹침 제한 |
| 머지 팝 배율·시간 | `MergeEffects` | 1.2배, 0.15초 | 새 슬라임 외형 팝 |
| 점수 팝업 시간·거리 | `MergeEffects` | 0.6초, 0.5 | "+점수" 떠오름 |
| 머지 파티클 개수·크기·속도 | `MergeEffects` | 10 + 단계 × 3, 반지름 × 0.3, 반지름 × 3.5m/s, 0.5초 | 단계별 파티클 세기 |
| 흔들림 기준 단계·진폭·시간 | `CameraShake` | 5단계(미러볼) 이상, 0.1 ~ 0.25, 0.25초 | 고단계 머지 카메라 흔들림 |
| 고단계 등장 기준 단계·시간·크기 | `HighTierShowcase` | 검정부터 최초 등록 시 1회, 미러볼부터 별빛, 문구 폭 7.5·간격 0.4, 정지 0.12초, 표시 1.2초, 넘김 0.2초 후, 지름 7, 막 알파 0.5 | 고단계 등장 연출 |
| 장면 전환 시간 | `SceneTransition` (코드 상수) | 덮기 0.52초, 최소 유지 0.30초, 걷기 0.40초 | 씬 전환 슬라임 |

## 현재 구현과의 차이

코어 구현(커밋 `828691c`)에 슬라임 프리팹화(#9), Input Actions 전환(#10), 게임 상태·이벤트 분리(#34), 머지·드롭 이벤트(#39), 슬라임 변형(#20), 세로 화면(#55), 슬라임 질량(#14), 슬라임 달라붙기(#60), 일시정지(#15), 재시작 방식(#16), 골드(#23), 점수 2배율(#13), 5~15단계 외형(#21), 무게로 찌그러지고 구르는 물리(#63), 화면 흐름(#40)까지 반영한 기준. 아래쪽 화면 흐름부터 빌드까지는 M3·M4 항목이다. 이 차이를 메우는 작업은 이슈로 따로 진행한다.

| 항목 | 현재 구현 | 목표 |
| --- | --- | --- |
| 단계 데이터 | `PieceConfig.Tier` = 프리팹, 점수. 드롭 확률은 `PieceConfig.dropStages` | `PieceConfig.Tier` = 프리팹, 점수 |
| 외형 | 0~10단계 전용 스프라이트와 5단계(미러볼) 이상 발광(#44). 발광은 `SlimeDeform`이 몸체 윤곽에 붙인 링 메시(`BlobGlow`, 마스크 `FX/GlowMask`)로 그려 변형을 따라감. 링은 4겹 단면(윤곽에서 폭의 0·35·70·100% 위치, 세기 1·0.8·0.35·0)으로 윤곽 근처를 진하게 유지함. 폭 `glowWidth`(기준 반지름 대비 0.17, 0.26, 0.38, 0.53, 0.74, 1.00)와 세기(`Glow` 스프라이트 색·알파 0.80~1.00, 10단계는 노랑)는 단계 프리팹에서 단계마다 키움(#96). 맥동 없음. NEXT·드롭 미리보기는 `Glow` 스프라이트 그대로 | 단계별 슬라임 외형(무지개·미러볼 포함) |
| 드롭 확률 | `dropStages` 단계별 가중치. `GameManager.HighestMerged`(그 판에서 머지로 만든 최고 단계)가 `unlockTier` 이상인 마지막 단계를 `DropController`가 다음 슬라임을 뽑을 때 적용(#111). 시작 0~2단계 40·30·30 → 4단계 머지 0~3단계 35·30·25·10 → 6단계 머지 0~4단계 30·25·20·15·10 → 8단계 머지 0~5단계 25·25·20·15·10·5 → 10단계 머지 0~6단계 20·20·20·15·12·8·5 | 판 진행에 따라 드롭 후보 해금 |
| 입력 | Input Actions 에셋 `MergeDropInput`(Aim, Drop, Pause)을 `InputReader`가 직접 참조(C# 클래스 생성 끔). Pause는 `GameManager`가 읽어 일시정지 토글. EventSystem은 `InputSystemUIInputModule`, `DropController`는 `EventSystem.RaycastAll`로 UI 위 클릭을 드롭에서 거름. 장면 전환 중에는 입력 무시. | Input Actions 에셋 (Aim, Drop, Pause) |
| 게임 상태 | `GameState`(Playing, Paused, GameOver, Guide)와 `StateChanged`·`ScoreChanged`·`GameEnded`·`Discovered` 이벤트, UI는 `ScoreView`·`GameOverView`·`PauseView`·`GameGuide`가 구독. Esc·상단 일시정지 버튼으로 `Playing` ↔ `Paused` 전환(`timeScale` 0), 일시정지 메뉴("재개"·"다시하기"·"타이틀로"). 게임 방법·도감 창은 `Guide`(#120, #121) | Pause 액션·일시정지 메뉴로 `Playing` ↔ `Paused` 전환 |
| 재시작 | 일시정지 메뉴·결과창의 "다시하기" 버튼으로만, 슬라임 장면 전환으로 씬 다시 로드 | 일시정지 메뉴·결과창의 "다시하기" 버튼으로만 |
| 질량 | 콜라이더 density 1(Variant 오버라이드 없음), `SlimeDeform`이 기준 원 면적 × density로 질량 고정(Use Auto Mass 대신), 물리 재질 `Data/Slime.physicsMaterial2D`(bounciness 0, friction 0.4). 질량 ∝ 반지름² | 밀도 동일(Use Auto Mass), 질량 ∝ 반지름² |
| 단계 점수 | 0~10단계 32, 64, 128, 256, 512, 1024, 2048, 4096, 8192, 16384, 32768 (연쇄 보너스 없음) | 0단계 32부터 2배 |
| 0~5단계 외형 | 파랑, 보라, 흰색, 검은색(밝은 테두리), 무지개(각도별 색상환), 미러볼(타일 격자) | 파랑, 보라, 흰색, 검은색, 무지개, 미러볼 |
| 물리 | 꼭짓점 24개 `PolygonCollider2D`(`Body` 자식)와 같은 모양의 메시. `SlimeDeform`이 착지 속도로 한 번 팍(최대 45%), 그 뒤 받는 힘(무게)만큼 점점(최대 30%) 접점 쪽 꼭짓점을 안으로 누름(부풀지 않음). 바운스 0, Angular Damping 0.5로 구름(외형도 회전). 달라붙기 없음 | 튀지 않고 굴러가며, 착지 때 팍 찌그러지고 쌓일수록 무게로 점점 찌그러짐(콜라이더도 같은 모양) |
| 드롭 쿨다운 | 0.5초. 생성 위치가 겹치면 공간이 생길 때까지 드롭 제한(#72) | 0.5초 (#11에서 0.2초를 검토했으나 0.5초 유지) |
| 컨테이너 | 윗면이 열린 역사다리꼴(위 9, 아래 6, 높이 6.5, 벽 두께 0.5, 기울기 약 13°). 벽·바닥은 Kinematic `Rigidbody2D`. 가로 확장 후 위 12, 아래 9. 세로 확장 후 높이 9.5 | 윗면이 열린 역사다리꼴(위 9, 아래 6, 높이 6.5) |
| 드롭 x 범위 | 화면 좌우 끝에서 반지름만큼 제한 (`DropController`가 카메라 영역 기준으로 계산) | 화면 좌우 끝에서 반지름만큼 제한 |
| 화면 | 세로 9:16. 카메라 정사영 크기 15, 중심 (0, 5.5)(컨테이너가 화면 폭의 약 60%). `CanvasScaler` 기준 해상도 1080×1920, Expand 모드(세로 9:16, 가로 16:9·16:10에서 기준 영역 확보). 점수와 골드는 왼쪽 위, 다음 슬라임은 왼쪽 중앙, 일시 정지는 오른쪽 위 | 세로 9:16, 아이템 버튼은 컨테이너 아래 여백 |
| 단계 수 | 0~10단계 (11단계, 파랑~블랙홀). 예전 빨강~초록 5단계는 템포를 위해 빼고 번호만 다시 매김(#99), 크기·점수는 그대로. 예전 5단계의 프리팹·머티리얼·PNG는 삭제하고 남은 파일을 `Slime_T00`~`T10`으로 다시 매겨 파일 번호와 단계 번호가 같음(#105, GUID 유지). 10단계끼리는 합쳐지지 않음 | 0~10단계 (11단계) |
| 골드·아이템 | 플레이 중 점수가 오를 때마다 누적 점수의 15% 골드 실시간 지급(#118), 저장하지 않음(게임을 끄면 0), 상단·결과창 표시 (`GoldManager`). 흔들기 2,000골드(#119). 입구를 막고 5초 동안 이동하며 화면도 흔들리고 드롭 차단. 슬라임 높이와 상관없이 사용 가능(#100). 가로 확장 5,000골드, 세로 확장 5,000골드(#119), 각각 판당 1회. 흔들기·확장은 동시에 실행할 수 없음 | 판 점수의 15% 골드 실시간 지급, 흔들기·컨테이너 확장 |
| 게임오버 | 기준 반지름 원이 카메라 영역과 전혀 겹치지 않으면 즉시 (`GameManager.CheckOffscreen`, 상하좌우 모두) | 기준 반지름 원이 화면 밖으로 완전히 벗어나면 즉시 |
| 머지·드롭 이벤트 | `GameManager`의 `Merged`(머지 후 새 단계·위치)·`Dropped`(`DropPiece`로 드롭 시 단계·위치). `GameAudio`가 두 이벤트를 구독 | `Merged`·`Dropped` 이벤트 |
| 화면 흐름 | `Title`(보유 골드·시작·종료 확인창 #125) → `Game`, 결과창·일시정지에서 타이틀 복귀. 씬 전환은 슬라임이 화면을 덮는 `SceneTransition`(#124) | `Title` → `Game` 씬, 결과창·일시정지 메뉴에 "타이틀로" |
| 최고 점수 | `PlayerPrefs` 저장과 비교, 게임오버 때 갱신하면 신기록 팡파르. 화면 표시 없음 | `PlayerPrefs` 저장, 신기록 팡파르 |
| 사운드 | 공용 AudioManager·MainMixer, 타이틀·일시정지 볼륨 패널과 설정 저장(#42). 공통 루프 1곡 및 효과음 7종 연결(#43) | BGM·효과음, AudioMixer, 볼륨 슬라이더(타이틀·일시정지) |
| 아트 | 시선 추적과 원소 셰이더를 적용한 11단계 슬라임(#88, #99), 파란 바구니와 밤하늘 모눈 배경(#45), 타이틀·HUD·버튼·패널은 Jua SDF와 `TextMeshProUGUI`(#46) | 초안 기반 최종 아트, `TextMeshProUGUI` |
| 머지 연출 | 새 슬라임 몸체 팝(1.2배 → 1, 0.15초), 단계 색 파티클(단계가 높을수록 크고 많음), "+점수" 팝업(0.6초, 0.5 상승) (`MergeEffects`, #47) | 팝·파티클·점수 팝업 |
| 카메라 흔들림 | 5단계(미러볼) 이상 머지 때 0.25초, 진폭 0.1~0.25(`CameraShake`, #48). 화면 밖 판정은 고정 영역 | 5단계(미러볼) 이상 머지 때 흔들림 |
| 고단계 등장 연출 | 도감에 새 단계를 등록할 때 정지 → 화면 어둡게 → 중앙에 새 슬라임과 "새 슬라임!" 문구 표시, 등장음, 1.2초 자동 종료·탭으로 넘김, 연쇄는 차례로 (`HighTierShowcase`, #105) | 도감 등록 시 한 번만 연출 (#121) |
| 빌드 | Windows x64 로컬 프로필 `SlimeDropWindows`, Slime Drop! 0.1.0, Title → Game, 540×960 고정 창, 앱 아이콘 적용. 결과물은 `Builds/Windows/`에 생성 | Windows 로컬 빌드 (#49) |

## 다음 변경 계획

아래 1~26번은 모두 완료되어 이슈가 닫혔다(4번 #11은 0.5초 유지로 닫힘, 18번 최고 점수는 표시 없이 저장·팡파르만 구현). 남은 계획은 GitHub 프로젝트 보드에서 관리한다. 아래 목록은 진행 기록으로 남겨 둔다.

플레이 테스트(`docs/playtest-notes.md`)와 기획 문서의 목표 설계에서 나온 항목. 진행 상황과 순서(선행 이슈)는 각 이슈와 마일스톤(1~15번 M2(단 4번 #11은 M4), 16~23번 M3, 24~26번 M4)에서 관리한다.

1. **슬라임 프리팹화** (#9) — 데이터로 오브젝트를 조립하는 방식을 단계별 프리팹을 드롭하는 방식으로 바꾼다. `PieceConfig.Tier`의 반지름·색을 프리팹 참조로 대체하고, 크기·외형·콜라이더는 프리팹이 결정한다. 드롭 표시·NEXT도 프리팹의 Visual을 쓰도록 함께 바꾼다. 상세는 [슬라임 프리팹](#슬라임-프리팹).
2. **일시정지** (#15) — 게임 중단 기능 추가. Input Actions 전환과 함께 `Pause` 액션으로 연결한다.
3. **재시작 방식 변경** (#16) — R 키 재시작을 없애고, 일시정지 메뉴와 결과창의 "다시하기" 버튼으로만 재시작한다. 2번 일시정지와 함께 진행한다.
4. **드롭 간격 단축** (#11) — `dropCooldown`을 0.5초에서 0.2초로 줄여 템포를 올린다.
5. **단계별 드롭 확률** (#12) — 균등 확률 대신 단계마다 가중치를 둔다(작은 단계일수록 자주). `PieceConfig.Tier`의 `dropWeight`로 처리하며, 1번 프리팹화와 함께 진행한다.
6. **역사다리꼴 컨테이너와 화면 밖 게임오버** (#17, #18, #19) — 컨테이너를 역사다리꼴로 바꾸고, 드롭 범위를 화면 x축 전체로 넓히고, 경계선 방식을 화면 밖 판정으로 교체한다.
7. **점수·외형 수치 반영** (#13, #21) — `PieceConfig`의 점수를 2배율로, 5~10단계 외형을 기획 문서 표대로 바꾼다.
8. **슬라임 변형** (#20) — 튕김 없이 콜라이더째 찌그러지는 변형을 넣는다(`Body` 스케일, `PolygonCollider2D`). 1번 프리팹화와 함께 진행한다.
9. **Input Actions 전환** (#10) — 장치 직접 읽기를 `MergeDropInput` 에셋으로 바꾼다. 마우스·터치 동시 지원. 상세는 [입력 처리](#입력-처리-input-system).
10. **11~15단계 추가** (#21) — 공룡·마그마·얼음·태양·블랙홀 단계와 프리팹(`Slime_T11` ~ `Slime_T15`)을 추가하고 최고 단계를 15로 올린다. 1번 프리팹화 이후 진행한다.
11. **골드** (#23, #118) — 플레이 중 점수가 오를 때마다 누적 점수의 15%가 되도록 골드를 바로 받는다. 저장하지 않는다. 상단·결과창에 표시한다.
12. **아이템: 흔들기** (#24) — 골드로 즉시 사서 컨테이너를 흔든다. 흔드는 동안 입구 뚜껑을 켜고 드롭을 막는다. 컨테이너 아래에 가격을 표시한다.
13. **아이템: 컨테이너 확장** (#25) — 골드로 즉시 사서 그 판 동안 컨테이너 폭을 넓힌다. 벽이 양쪽으로 1.5씩 이동하고 바닥과 뚜껑도 3만큼 넓어진다.
14. **슬라임 질량** (#14) — 모든 단계 질량 1 대신 밀도를 같게 두어(Use Auto Mass) 질량이 반지름²에 비례하게 한다. 1번 프리팹화 이후 진행한다.
15. **게임 상태·이벤트 분리** (#34) — `IsGameOver` bool을 `GameState` enum으로 바꾸고, 점수·게임오버 UI를 `GameManager` 밖(`ScoreView`, `GameOverView`)으로 옮겨 이벤트 구독으로 갱신한다. 규칙·수치는 바꾸지 않는다. 2번 일시정지, 3번 재시작 방식, 11~13번 골드·아이템이 이 구조 위에 붙는다. 상세는 [게임 상태와 이벤트](#게임-상태와-이벤트).
16. **머지·드롭 이벤트** (#39) — `GameManager`에 `Merged`·`Dropped` 이벤트를 추가한다. 규칙·수치는 바꾸지 않는다. 20번 효과음, 24번 머지 연출, 25번 카메라 흔들림이 구독한다.
17. **타이틀 화면과 화면 흐름** (#40) — 완료. 타이틀에서 시작하고 결과창·일시정지 메뉴에서 돌아갈 수 있다. 상세는 [화면 흐름 (씬 구성)](#화면-흐름-씬-구성).
18. **최고 점수 저장** (#41) — `BestScoreStore`가 판이 끝날 때 갱신하고 타이틀·결과창에 표시한다. 17번 이후.
19. **사운드 시스템과 볼륨** (#42) — `AudioManager`, AudioMixer, 볼륨 패널(타이틀·일시정지). 17번 이후. 상세는 [사운드](#사운드-audiomanager).
20. **BGM·효과음 적용** (#43) — 무료 음원을 넣고 `docs/credits.md`에 출처를 기록한다. 16·18·19번과 12·13번 아이템 이후.
21. **슬라임 아트** (#44) — 사용자 초안 기반으로 0~15단계 외형을 교체한다. 7·10번 외형·단계, 8번 변형 이후. 상세는 [아트 적용](#아트-적용).
22. **컨테이너·배경 아트** (#45) — 사용자 초안 기반. 6번 컨테이너, 13번 확장 이후.
23. **UI 아트와 TextMeshPro 전환** (#46) — 사용자 초안 기반. UI 텍스트를 TMP로 바꾼다. 17~19번과 11~13번 이후.
24. **머지 연출** (#47) — 팝·파티클·점수 팝업. 16번 이벤트, 8번 변형 이후. 상세는 [연출](#연출).
25. **고단계 머지 카메라 흔들림** (#48) — 16번 이벤트, 6번 화면 밖 게임오버 이후.
26. **Windows 로컬 빌드** (#49) — M3 전체 이후 마지막에 진행한다. 상세는 [빌드 설정](#빌드-설정).
