# 구현 설계 — 머지 드롭 퍼즐

[게임 디자인](game-design.md)의 기획을 Unity 에디터·코드에서 어떻게 만들지 정리한 문서. 규칙·수치의 근거는 기획 문서를 따르고, 여기에는 에셋 구성·컴포넌트·구현 방식만 적는다.

## 게임 상태와 이벤트

`GameManager`는 판 규칙(생성·머지·점수·게임오버 판정·일시정지·재시작)만 맡고 UI를 직접 갱신하지 않는다. 상태·점수 변화는 C# 이벤트로 알리고, UI와 이후 기능(일시정지·결과창·골드·아이템)은 이 이벤트를 구독해 붙인다.

- 상태: `GameState { Playing, Paused, GameOver }`. `GameManager.State`로 읽는다. 시작 시 `Playing`, 화면 밖 판정에 걸리면 `GameOver`. `Pause` 액션(Esc)과 상단 일시정지 버튼이 `TogglePause()`를 불러 `Playing` ↔ `Paused`를 오간다. 일시정지는 `Time.timeScale = 0`으로 물리를 멈추고, 재개·재시작·씬 파괴(`OnDestroy`) 때 1로 되돌린다. `GameOver`에서는 일시정지하지 않는다.
- 판정·입력은 `State == Playing`일 때만 동작한다(경계선 판정, 머지, `DropController`의 조준·드롭). 따라서 `Paused`가 붙으면 별도 처리 없이 드롭·머지가 멈춘다.
- 재시작은 지금처럼 씬을 다시 로드한다. 모든 구독도 씬과 함께 새로 만들어지므로 해제 누락 걱정이 없다.

| 이벤트 | 인자 | 발생 시점 | 현재 구독자 |
| --- | --- | --- | --- |
| `StateChanged` | 새 `GameState` | 상태가 실제로 바뀔 때 (같은 상태로의 전환은 무시) | `GameOverView`, `PauseView` |
| `ScoreChanged` | 현재 점수 | 시작 시(0), 머지로 점수가 오를 때 | `ScoreView` |
| `GameEnded` | 최종 점수 | 판이 끝날 때 한 번: 게임오버(`StateChanged` 직후), 또는 게임오버 전 "다시하기"(씬 로드 직전) | `GameOverView`, `GoldManager` (최고 점수 #41에서도 사용) |
| `Merged` | 새 단계, 생성 위치 | 머지로 새 슬라임이 생성될 때 | 없음 (효과음 #43·머지 연출 #47·카메라 흔들림 #48에서 사용) |
| `Dropped` | 단계, 드롭 위치 | 플레이어가 슬라임을 드롭할 때 (`DropPiece`) | 없음 (효과음 #43에서 사용) |

- "다시하기"·"타이틀로"로 판을 끝낼 때도 씬을 로드하기 전에 `GameEnded`를 한 번 발생시킨다. 골드·최고 점수가 판이 끝나는 경로마다 따로 처리하지 않고 이 이벤트 하나로 처리되게 하기 위해서다(#23, #40). `GameManager.Restart()`는 이미 게임오버였으면 다시 보내지 않는다.

UI 컴포넌트:

- `ScoreView` (`Canvas/ScoreText`): `ScoreChanged`를 받아 `Score: N` 텍스트를 갱신한다.
- `GoldView` (`Canvas/GoldText`): `GoldManager.GoldChanged`를 받아 상단 `Gold: N` 텍스트를 갱신한다.
- `GameOverView` (`Canvas`): `StateChanged`를 받아 결과창(`GameOverPanel`: "GAME OVER", 이번 판 점수, 획득 골드, 보유 골드, "다시하기" 버튼)을 `GameOver`일 때만 켜고, `GameEnded`로 점수를, `GoldManager.Earned`로 골드를 채운다(골드 지급과 표시 순서가 구독 순서에 좌우되지 않도록 `GameEnded`가 아니라 `Earned`를 받는다). "다시하기"는 `Restart()`를 부른다. 꺼진 오브젝트에 붙이면 구독이 끊기므로 대상 바깥(항상 켜진 `Canvas`)에 붙인다.
- `PauseView` (`Canvas`): `StateChanged`를 받아 일시정지 메뉴(`PauseMenu`)를 `Paused`일 때만 켜고, 상단 일시정지 버튼(`PauseButton`)을 `GameOver`에서 숨긴다. 일시정지 버튼은 `TogglePause()`, 메뉴의 "재개" 버튼은 `Resume()`, "다시하기" 버튼은 `Restart()`를 부른다.
- 구독은 `OnEnable`/`OnDisable`에서 하고, `Start`에서 현재 값으로 한 번 갱신한다(스크립트 실행 순서와 무관하게 초기 표시가 맞도록).

## 화면 흐름 (씬 구성)

기획: [화면 흐름](game-design.md#화면-흐름).

- 씬 두 개: `Title`(타이틀)과 `Game`(플레이). 지금의 `SampleScene`은 에디터에서 `Game`으로 이름을 바꾼다. 빌드 씬 목록은 `Title`(0) → `Game`(1).
- 일시정지 메뉴와 결과창은 `Game` 씬 안의 UI 패널이다(씬을 나누지 않는다).
- 전환은 `SceneManager.LoadScene`으로 바로 한다. 시작·다시하기 → `Game`, 타이틀로 → `Title`. 씬 이름은 문자열을 흩어 두지 않고 상수 한 곳(`SceneNames`)에 모은다.
- 일시정지 중에 씬을 떠나면 `Time.timeScale`을 1로 되돌린 뒤 로드한다(일시정지가 `timeScale`을 쓰는 경우).
- 타이틀 화면은 `TitleView` 하나가 시작 버튼·최고 점수·보유 골드 표시를 맡는다. 값은 저장 데이터에서 직접 읽는다(`GameManager`가 없는 씬이므로).

## 입력 처리 (Input System)

장치를 직접 읽지 않고 **Input Actions 에셋**으로 동작을 정의한다. 키 바인딩을 코드에서 분리하고, `Pointer` 바인딩 하나로 마우스·터치를 함께 지원하기 위해서다.

- 에셋: `Assets/Settings/MergeDropInput.inputactions` (새로 만든다). 프로젝트 기본 템플릿 `InputSystem_Actions`(Player/UI 맵)는 이 게임에 맞지 않으므로 쓰지 않는다.
- C# 클래스 생성(Generate C# Class)을 켜서 `MergeDropInput` 클래스로 접근한다. 액션 이름을 문자열로 찾지 않아 오타가 컴파일 에러로 드러난다.

| 액션 맵 | 액션 | 타입 | 바인딩 | 쓰는 곳 |
| --- | --- | --- | --- | --- |
| Gameplay | Aim | Value (Vector2) | `<Pointer>/position` | 드롭 위치 (스크린 좌표 → 월드 x) |
| Gameplay | Drop | Button | `<Pointer>/press` | 드롭 |
| Gameplay | Pause | Button | `<Keyboard>/escape` | 일시정지 토글 |

- 읽는 방식: `Aim`은 매 프레임 `ReadValue<Vector2>()`, `Drop`·`Pause`는 `WasPressedThisFrame()`으로 폴링한다. 기존 `Update` 흐름(쿨다운·게임오버 확인 후 드롭)을 그대로 유지할 수 있어 콜백 방식보다 단순하다.
- 소유: 입력 클래스 인스턴스는 한 곳(`GameManager` 또는 별도 `InputReader` 컴포넌트)에서 만들고 `OnEnable`에서 `Enable()`, `OnDisable`에서 `Disable()`·`Dispose()`한다. `DropController`는 이 인스턴스를 참조만 한다.
- 일시정지 중·게임오버 후에는 `Aim`·`Drop`을 무시한다. 일시정지 중에는 `Pause`만 받는다. 맵을 나누기보다는 상태 확인으로 처리한다(액션이 3개뿐이므로).
- 일시정지 메뉴와 결과창의 "다시하기" 버튼, 아이템 버튼은 입력 액션이 아니라 uGUI 버튼이다. EventSystem에 `InputSystemUIInputModule`을 쓴다. UI 위를 클릭할 때 드롭이 같이 일어나지 않도록 `EventSystem.current.IsPointerOverGameObject()`로 거른다.
- 재시작은 씬을 다시 로드한다.

## 슬라임 프리팹

슬라임은 코드에서 오브젝트를 조립하지 않고, **단계별 프리팹을 `Instantiate`해서 떨어뜨린다.** 외형·크기·콜라이더는 프리팹이 결정하고, 코드는 단계 번호와 점수만 다룬다. 단색으로 표현할 수 없는 외형(무지개·미러볼·공룡 등)도 프리팹 안에서 자유롭게 만든다.

### 프리팹 구성

`Assets/Prefabs/Slimes/Slime_T00.prefab` ~ `Slime_T15.prefab`. 공통 베이스 프리팹 `Slime_Base`를 만들고 단계별 프리팹은 그 Prefab Variant로 만든다.

```
Slime_T03 (루트)
├─ Rigidbody2D        Dynamic, Continuous, Interpolate, Use Auto Mass (루트 스케일 1 유지)
├─ Piece              tier = 3, 기준 반지름 = 0.50
├─ SlimeDeform        말랑한 몸체 모양 계산 (아래 변형 참고)
├─ SlimeStick         슬라임·컨테이너에 달라붙기 (아래 달라붙기 참고)
└─ Body (자식)        회전 없이 월드 축에 맞춘다(스케일 1)
   ├─ PolygonCollider2D  꼭짓점 24개 다각형, 모양은 SlimeDeform이 매 물리 스텝 갱신. density 모든 단계 동일, PhysicsMaterial2D `Data/Slime` (bounciness 0)
   ├─ Visual (자식)
   │  └─ SpriteRenderer  단계별 스프라이트. 드롭 표시·NEXT 미리보기가 복제해 쓰고, 떨어진 슬라임에서는 런타임에 끈다
   └─ Blob (런타임 생성)  콜라이더와 같은 모양의 메시. Visual 스프라이트를 중심에서 방사형으로 입혀 그린다
```

- **콜라이더와 외형이 같은 모양이다.** `SlimeDeform`이 꼭짓점별 반지름을 정해 `PolygonCollider2D` 경로와 `Blob` 메시에 같이 넣는다. 스프라이트는 모양을 바꿀 수 없으므로 떨어진 슬라임은 `Blob` 메시로 그린다(재질·정렬·색은 `Visual`의 `SpriteRenderer`에서 복사. 메시 정점 색은 색 공간 변환이 자동으로 되지 않으므로 Linear 프로젝트에서는 `Color.linear`로 바꿔 넣는다).
- Rigidbody2D Angular Damping 3: 슬라임이 굴러가지 않고 액체처럼 멈추게 한다.
- `CircleCollider2D`는 모양을 바꿀 수 없으므로 쓰지 않는다. 꼭짓점을 자유롭게 옮길 수 있는 `PolygonCollider2D`를 쓴다.
- Rigidbody2D는 루트에 두고 루트 스케일은 1로 고정한다. 자식 콜라이더는 부모 Rigidbody2D에 붙은 복합 콜라이더로 동작하므로, 속도는 루트 하나로 유지된다.
- **질량: 모든 슬라임의 밀도가 같다.** Rigidbody2D의 Use Auto Mass를 켜고 콜라이더 density를 모든 단계에서 같은 값으로 둔다(베이스 프리팹에서 정하고 Variant에서는 건드리지 않는다). 질량은 면적, 즉 반지름²에 비례하므로 큰 슬라임이 작은 슬라임에 쉽게 밀리지 않는다.
- 모양이 바뀌어도 면적을 유지하므로 자동 질량도 거의 변하지 않는다.
- `Piece`는 자기 단계(`tier`)와 기준 반지름(찌그러지지 않은 상태)을 직렬화 필드로 가진다. 생성 후 `Init(manager)`로 `GameManager` 참조만 넘긴다.
- `Piece`는 `Visual` 자식 참조도 직렬화 필드로 가진다. 드롭 표시·NEXT 미리보기가 이 참조로 외형을 가져간다(`Find("Body/Visual")` 같은 경로 문자열에 의존하지 않기 위해).
- 기준 반지름이 한곳에서만 정해지도록, `PolygonCollider2D`의 점과 Visual 스케일은 `Piece`의 기준 반지름에서 런타임 `Awake`로 생성한다. 프리팹에는 기준 반지름만 저장하므로, 프리팹마다 반지름과 콜라이더 크기를 따로 맞추다 어긋나는 일이 없고, Prefab Variant에 콜라이더 점 오버라이드가 쌓이지 않아 베이스 프리팹 수정이 그대로 반영된다.
- 콜라이더가 자식에 있으므로 머지 판정에서 상대를 찾을 때 `collision.collider`가 아니라 `collision.rigidbody`(또는 `attachedRigidbody`)에서 `Piece`를 얻는다. 충돌 콜백은 Rigidbody2D가 있는 루트에도 오므로 `Piece`의 `OnCollisionEnter2D/Stay2D`는 그대로 쓴다.

### 변형 (말랑한 몸체)

기획: [슬라임 물리](game-design.md#슬라임-물리).

타원으로 납작해지는 대신, 둘레 꼭짓점 24개가 각자 중심에서의 반지름을 갖고 주변 모양에 맞춰 자유롭게 퍼진다. 매 `FixedUpdate`에서 아래 순서로 계산한다. 꼭짓점 방향은 월드 기준으로 고정이고 `Body`는 회전시키지 않는다.

1. **눌림·부딪힘 (꼭짓점별)**: 직전 스텝의 접점마다 중심→접점 방향과 양을 모은다. 그 방향을 향한 꼭짓점일수록(`contactSharpness` 거듭제곱) 안으로 들어간다.
   - 부딪힘: `OnCollisionEnter2D`의 법선 방향 상대 속도 × `impactSquashPerSpeed`(최대 `maxSquash`). 목표까지 빠르게(`spreadTime`) 들어간 뒤 천천히(`recoverTime`) 돌아온다. `minImpactSpeed` 미만은 무시한다.
   - 눌림: 접촉 힘(`normalImpulse / fixedDeltaTime`) / 자기 무게 × `squashPerWeight`(최대 `maxPressureSquash`).
2. **늘어짐 (`sag`)**: 무언가에 닿아 받쳐져 있으면 위쪽 꼭짓점은 낮아지고 아래·옆쪽은 퍼지려 한다(선호 반지름 비율 `1 − sag × 방향.y`). 닿기 시작하거나 떨어지면 `sagTime`에 걸쳐 켜지고 꺼진다. 잠든(멈춘) 물체는 충돌 콜백이 오지 않으므로 이 상태를 유지한다.
3. **상한 (꼭짓점별 최대 반지름)**:
   - 이웃 슬라임: 두 슬라임의 기준 반지름으로 나눈 경계선(radical line, 중심에서 `(d² + R² − R'²) / 2d`)을 넘지 않는다. 양쪽이 같은 선을 쓰므로 서로 파고들어 밀쳐 내지(튕기지) 않고, 맞닿은 면이 평평해진다.
   - 컨테이너: 꼭짓점 방향으로 레이캐스트해 벽·바닥까지의 거리를 넘지 않는다(슬라임 콜라이더는 무시).
   - 전체: 기준 반지름의 `radiusRange`(0.35 ~ 1.8)배.
4. **면적 유지**: `선호 비율 × k`를 상한으로 자른 모양의 면적이 원래 원의 면적과 같아지는 `k`를 이분 탐색으로 찾는다. 막힌 쪽이 들어간 만큼 막히지 않은 쪽이 부푼다.
5. **다듬기**: 이웃 꼭짓점과 평균(`smoothing`)해 뾰족해지지 않게 한다(상한은 넘지 않음).
6. **적용**: 들어갈 때는 즉시(이웃·벽을 파고들지 않게), 부풀 때는 `growTime`에 걸쳐 천천히 바꾼다. 같은 점으로 `PolygonCollider2D.SetPath`와 `Blob` 메시를 갱신한다.

- 이전 방식(`Body`를 타원으로 비균등 스케일)은 콜라이더가 0.06초 만에 옆으로 크게 늘어나며 닿은 슬라임을 밀쳐 튕겨 냈다(실험: 착지 후 옆으로 1.7m/s, 위로 0.5m/s). 지금은 이웃 쪽으로는 경계선까지만 퍼지므로 밀쳐 내지 않는다.
- 드롭 x 범위 제한·게임오버 판정에는 변형된 모양이 아니라 기준 반지름(`Piece.Radius`)의 원을 쓴다.

### 달라붙기 (`SlimeStick`)

기획: [슬라임 물리](game-design.md#슬라임-물리).

- 닿는 순간(`OnCollisionEnter2D/Stay2D`) 접점에 `FixedJoint2D`를 만들어 상대 슬라임이나 컨테이너(벽·바닥의 Kinematic `Rigidbody2D`)에 고정한다. 컨테이너에 붙을지는 `stickToContainer`로 끈다.
- 붙이기 직전에 상대 속도를 없앤다(슬라임끼리는 운동량을 보존해 같은 속도로, 컨테이너에는 그 속도로). 충돌 속도를 조인트가 그대로 받으면 끊어질 힘을 넘어 바로 떨어지기 때문이다. 접촉 감속·인력만으로는 중력이 계속 끌어내려 둥근 면·기운 벽에서 미끄러져 내려갔다.
- 조인트는 `stickFrequency`(6Hz)·`stickDampingRatio`(1)로 약간 말랑하게 붙고, 자기 무게의 `breakWeight`(4)배를 넘는 힘을 받으면 끊어진다. 끊어진 상대에게는 `restickDelay`(0.5초) 동안 다시 붙지 않는다.
- 같은 단계끼리는 붙이지 않는다(바로 머지). 머지 중인 슬라임도 건드리지 않는다. 슬라임 한 쌍은 인스턴스 ID가 작은 쪽만 조인트를 만든다.
- 상대가 머지로 사라지면 `connectedBody`가 비어 조인트가 월드에 고정되므로, `FixedUpdate`에서 그런 조인트를 끄고 지운다.
- 머지로 사라질 슬라임은 `GameManager.RemovePiece`에서 `Rigidbody2D.simulated = false`로 바로 물리에서 뺀다. `Destroy`는 프레임 끝에 처리되므로, 그 전 물리 스텝에서 새 슬라임·이웃을 밀치거나 조인트로 붙잡지 않게 하기 위해서다.

### 단계 데이터 (`PieceConfig`)

`PieceConfig.Tier`는 다음만 가진다.

| 필드 | 의미 |
| --- | --- |
| `prefab` | 이 단계의 슬라임 프리팹 (`Piece` 컴포넌트 필수) |
| `score` | 이 단계가 머지로 만들어질 때 얻는 점수 |
| `dropWeight` | 드롭 후보 가중치 (0이면 드롭 안 됨) |

- 반지름·색은 `PieceConfig`에서 빠지고 프리팹이 가진다. 드롭 x 범위 제한에 쓰는 반지름은 프리팹 `Piece`의 기준 반지름에서 읽는다(`Piece.Radius`).
- `dropTierCount`는 `dropWeight`로 대체한다.

### 생성 흐름

- 드롭: `GameManager.SpawnPiece(tier, position)` → `Instantiate(config.Get(tier).prefab, position, Quaternion.identity, piecesRoot)` → `Init(this)`.
- 머지: 같은 함수로 `tier + 1` 프리팹을 두 슬라임 중간에 생성하고 속도를 넘긴다. 이미 머지 중인 `Piece`는 플래그로 표시해 중복 머지를 막는다.
- 드롭 표시·NEXT 미리보기: 둘 다 해당 단계 프리팹의 **Visual만** 복제해 보여 준다(물리·`Piece` 없음). 드롭하는 순간 드롭 표시 위치에 실제 프리팹을 `Instantiate`하고, 드롭 표시는 다음 단계의 Visual로 갈아 끼운다. 미리보기에는 콜라이더가 없으므로 컨테이너 안 슬라임과 부딪히거나 머지되는 일이 없다.
- 풀링은 하지 않는다. 한 판에 생기는 슬라임 수가 수백 개 수준이라 `Instantiate`/`Destroy`로 충분하다. 프레임 드랍이 보이면 그때 단계별 풀을 둔다.

## 저장 데이터 (PlayerPrefs)

기획: [골드](game-design.md#골드), [최고 점수](game-design.md#최고-점수), [사운드](game-design.md#사운드).

판이 바뀌어도, 게임을 껐다 켜도 유지할 값은 모두 `PlayerPrefs`에 둔다. 값이 바뀔 때마다 바로 `Save()`한다. 키 문자열은 상수 한 곳(`SaveKeys`)에 모은다.

| 키 | 타입 | 기본값 | 쓰는 곳 |
| --- | --- | --- | --- |
| `Gold` | int | 0 | `GoldManager` (#23) |
| `BestScore` | int | 0 | `BestScoreStore` (#41) |
| `BgmVolume` | float (0~1) | 0.8 | `AudioManager` (#42) |
| `SfxVolume` | float (0~1) | 0.8 | `AudioManager` (#42) |

- `GoldManager` (`GameManager` 오브젝트): `GameEnded`를 받아 `floor(score × rate)`(기본 0.1, 인스펙터에서 조정)를 더하고 `Earned(획득, 보유)`를 알린다. 아이템 구매 때 `TrySpend(가격)`으로 뺀다. 보유 골드가 바뀌면 `GoldChanged`를 알린다. 타이틀처럼 `GameManager`가 없는 씬에서는 정적 `GoldManager.Saved`로 읽는다.
- `BestScoreStore`: `GameEnded`를 받아 점수가 더 크면 갱신하고, 이번 판에 갱신했는지(`IsNewRecord`)를 결과창에 알려 준다.
- 타이틀 씬에는 `GameManager`가 없으므로, 보유 골드·최고 점수는 저장 데이터를 읽는 정적 접근(또는 씬에 상관없이 쓰는 작은 저장 클래스)으로 읽는다.

## 사운드 (`AudioManager`)

기획: [사운드](game-design.md#사운드).

- `AudioManager`는 타이틀 씬에서 한 번 만들고 `DontDestroyOnLoad`로 유지한다. 이미 있으면 새로 생긴 쪽을 지운다. 그래서 씬이 바뀌어도 BGM이 끊기지 않는다.
- AudioMixer `Assets/Audio/MainMixer.mixer`: `Master` 아래 `BGM`·`SFX` 그룹. 각 그룹 볼륨을 `BgmVolume`·`SfxVolume` 파라미터로 노출한다.
- 슬라이더 값(0~1)은 `Mathf.Log10(v) * 20` dB로 바꿔 넣는다. 0이면 −80 dB(음소거).
- BGM: 루프 `AudioSource` 하나(`BGM` 그룹).
- 효과음: `SFX` 그룹 `AudioSource` 몇 개를 돌려 쓰며 `PlayOneShot`. 같은 프레임·짧은 간격의 같은 효과음은 동시 재생 수를 제한한다(머지 연쇄 대비, 임시값 3).
- 머지 효과음 피치: 단계 0 → 1.2, 단계 15 → 0.7로 선형.
- 재생 시점은 이벤트 구독으로 연결한다. 드롭·머지 → `Dropped`·`Merged`, 게임오버 → `StateChanged`(`GameOver`), 신기록 → 결과창, 아이템 → 각 아이템 발동, 버튼 → 공통 버튼 컴포넌트.
- 일시정지가 `Time.timeScale = 0`이어도 `AudioSource`는 계속 재생되므로 BGM·버튼 소리는 그대로 난다. `AudioListener.pause`는 쓰지 않는다.
- 볼륨 패널(`VolumePanel`)은 프리팹 하나로 만들어 타이틀과 일시정지 메뉴에 같이 쓴다.
- 음원은 `Assets/Audio/BGM/`, `Assets/Audio/SFX/`에 두고 출처는 `docs/credits.md`에 기록한다.

## 연출

기획: [연출](game-design.md#연출).

### 머지 연출 (`MergeEffects`)

- `Merged`를 구독해 연출을 띄운다.
- 팝: 새 슬라임의 `Visual`만 스케일을 1.2 → 1로 줄인다. `Body`는 찌그러짐 변형과 콜라이더가 쓰므로 건드리지 않는다. `Visual`의 스케일이 런타임에 반지름으로 정해지므로 그 값을 기준으로 배율을 곱한다.
- 파티클: `ParticleSystem` 프리팹 하나를 머지 위치에 생성하고 시작 색·크기를 단계에 맞게 바꾼다. 끝나면 스스로 사라진다(Stop Action: Destroy).
- 점수 팝업: 월드 공간 텍스트 프리팹. 위로 이동하며 알파를 줄이고 끝나면 삭제한다.

### 카메라 흔들림 (`CameraShake`)

- `Merged`를 구독해 기준 단계(10) 이상이면 흔든다.
- 카메라를 빈 부모(`CameraRig`) 아래 두고 카메라의 로컬 위치만 흔든다. 원래 위치는 부모가 갖고 있으므로 흔들림이 끝나면 정확히 돌아온다.
- 화면 밖 게임오버 판정은 카메라 `transform`이 아니라 시작 시 계산해 둔 고정 영역(중심 (0, 5.5), 높이 30, 폭 = 높이 × 화면비)으로 한다.
- `Time.deltaTime`으로 진행하므로 일시정지(`timeScale` 0) 중에는 멈춘다.

## 아트 적용

기획: [아트](game-design.md#아트).

- 사용자 초안 → 이미지 생성 → `Assets/Art/` 아래(`Slimes/`, `Container/`, `Background/`, `UI/`)에 넣는다.
- 스프라이트 임포트: Sprite (2D and UI), 같은 종류끼리 Pixels Per Unit을 맞춘다. 슬라임은 기준 반지름 1(지름 2유닛)에 맞춰 그리고, 런타임에 `Visual`을 반지름으로 스케일한다.
- 슬라임: 단계별 프리팹의 `Visual` `SpriteRenderer` 스프라이트만 바꾼다. 외형이 기준 반지름 원을 크게 벗어나면 콜라이더와 어긋나 보이므로 원 안에 맞춘다.
- 컨테이너: 벽·바닥 오브젝트의 자식으로 스프라이트를 붙여 콜라이더와 함께 움직이게 한다(흔들기·확장 대응).
- UI: legacy `Text`를 `TextMeshProUGUI`로 바꾸고, 한글이 들어간 폰트로 TMP 폰트 에셋을 만든다. 버튼·패널은 9-slice 스프라이트로 만든다.

## 빌드 설정

- 대상: Windows (Standalone) 로컬 빌드만. 배포는 하지 않는다.
- Build Profiles에서 설정한다(`ProjectSettings/`를 텍스트로 고치지 않는다): 제품명 "Slime Drop!", 버전 0.1.0, 씬 목록 `Title` → `Game`, 창 모드 540×960(9:16, 1080p 모니터에 들어가는 크기), 창 크기 조절 끔.
- 화면비: 세로 9:16 기준. 카메라는 정사영 크기 15(높이 30)를 고정하므로 9:16보다 좁은 화면에서는 폭이 16.9보다 줄어 좌우 여백·확장 컨테이너가 잘린다. 창 크기를 9:16으로 고정하는 이유다. 에디터 Game 뷰도 1080×1920(또는 9:16)으로 맞춰 확인한다.
- 결과물은 `Builds/Windows/`에 두고 git에 올리지 않는다.

## 아이템 구현

### 흔들기 (`ContainerShaker`)

기획: [흔들기](game-design.md#흔들기).

- 컨테이너(벽·바닥)를 Kinematic `Rigidbody2D`로 두고 `MovePosition`으로 x축 사인 운동을 시킨다. 속도가 있는 kinematic 바디라서 슬라임이 마찰·충돌로 같이 흔들린다. 끝나면 원래 위치로 돌아온다.
- 흔드는 동안 컨테이너 입구(위쪽)를 막는 보이지 않는 뚜껑 콜라이더를 켜고, 끝나면 끈다.
- 뚜껑은 입구 높이(y 2.0)에 두께 0.5로 둔다. 입구 위로 삐져나온 슬라임이 뚜껑과 겹치면 물리가 세게 밀어내므로, 기준 반지름 원의 윗면이 y 2.0보다 위인 슬라임이 하나라도 있으면 흔들기 버튼을 비활성으로 둔다.

### 컨테이너 확장 (`ContainerExpander`)

기획: [컨테이너 확장](game-design.md#컨테이너-확장).

- 벽을 Kinematic `Rigidbody2D`로 두고 `MovePosition`으로 0.5초 동안 바깥쪽으로 이동시킨다. 벽에 기대 있던 슬라임이 순간이동한 벽에 끼거나 튕기지 않게 하기 위해서다.

## 조정 가능한 값

| 값 | 위치 | 목표 | 의미 |
| --- | --- | --- | --- |
| 단계별 프리팹·점수 | `PieceConfig` | [슬라임 단계](game-design.md#슬라임-단계) 표 | 단계 정의 |
| 단계별 반지름·외형 | 각 슬라임 프리팹 | [슬라임 단계](game-design.md#슬라임-단계) 표 | `Piece` 기준 반지름, 다각형 콜라이더, Visual 자식 |
| 눌림·퍼짐·복원 시간 | `SlimeDeform` (베이스 프리팹) | 최대 0.4, 부딪힘 1m/s당 0.08(0.3m/s 미만 무시), 눌림 무게 1배당 0.1(최대 0.25), 퍼짐 0.06초, 복원 0.8초, 접점 집중도 2 | 접점 쪽이 들어가는 정도와 속도 |
| 말랑한 몸체 모양 | `SlimeDeform` (베이스 프리팹) | 늘어짐 0.65(0.5초), 부풂 0.4초, 반지름 0.35~1.8배, 다듬기 0.85 | 받쳐졌을 때 퍼지는 정도, 막히지 않은 쪽이 부푸는 속도와 한계 |
| 달라붙기 | `SlimeStick` (베이스 프리팹) | 컨테이너에도 붙음, 6Hz·감쇠비 1, 자기 무게 4배에서 떨어짐, 재부착 0.5초 | 붙는 단단함과 떨어지는 힘 |
| `dropWeight` | `PieceConfig` | 0~4단계만 0보다 큼 | 드롭 후보 가중치 |
| `dropCooldown` | `DropController` | 0.2초 | 드롭 간격 |
| 컨테이너 치수 | 씬 | [컨테이너 치수](game-design.md#컨테이너-치수-임시값) 표 | 역사다리꼴 크기 |
| 골드 비율 | `GoldManager` | 0.1 | 판 점수 → 골드 |
| 아이템 가격 | `ItemConfig` | 흔들기 50, 확장 150 | 골드 소모량 |
| 흔들기 지속·진폭·진동 수 | `ContainerShaker` | 1초, ±0.3, 초당 4회 | 흔들기 세기 |
| 확장 치수·이동 시간 | `ContainerExpander` | 위 12 / 아래 9, 0.5초 | 확장 크기 |
| BGM·효과음 기본 볼륨 | `AudioManager` | 0.8 / 0.8 | 저장값이 없을 때 |
| 머지 효과음 피치 범위 | `AudioManager` | 0단계 1.2 → 15단계 0.7 | 단계별 묵직함 |
| 효과음 동시 재생 수 | `AudioManager` | 3 | 연쇄 머지 때 겹침 제한 |
| 머지 팝 배율·시간 | `MergeEffects` | 1.2배, 0.15초 | 새 슬라임 외형 팝 |
| 점수 팝업 시간·거리 | `MergeEffects` | 0.6초, 0.5 | "+점수" 떠오름 |
| 흔들림 기준 단계·진폭·시간 | `CameraShake` | 10단계 이상, 0.1 ~ 0.25, 0.25초 | 고단계 머지 카메라 흔들림 |

## 현재 구현과의 차이

코어 구현(커밋 `828691c`)에 슬라임 프리팹화(#9), Input Actions 전환(#10), 게임 상태·이벤트 분리(#34), 머지·드롭 이벤트(#39), 슬라임 변형(#20), 세로 화면(#55), 슬라임 질량(#14), 슬라임 달라붙기(#60), 일시정지(#15), 재시작 방식(#16), 골드(#23), 점수 2배율(#13), 5~15단계 외형(#21)까지 반영한 기준. 아래쪽 화면 흐름부터 빌드까지는 M3·M4 항목이다. 이 차이를 메우는 작업은 이슈로 따로 진행한다.

| 항목 | 현재 구현 | 목표 |
| --- | --- | --- |
| 단계 데이터 | `PieceConfig.Tier` = 프리팹, 점수, 드롭 가중치(`dropWeight`) | `PieceConfig.Tier` = 프리팹, 점수, 드롭 가중치 |
| 외형 | 0~7단계는 `Circle` 스프라이트에 단색, 8~15단계는 코드로 그린 임시 스프라이트(`Assets/Art/Slimes/Slime_*.png`, 최종 아트는 M3 #44) | 단계별 슬라임 외형(무지개·미러볼 포함) |
| 드롭 확률 | `dropWeight` 가중치 (0~4단계 30, 25, 20, 15, 10) | `dropWeight` 가중치 |
| 입력 | Input Actions 에셋 `MergeDropInput`(Aim, Drop, Pause)을 `InputReader`가 소유. Pause는 `GameManager`가 읽어 일시정지 토글. EventSystem은 `InputSystemUIInputModule`, `DropController`는 `IsPointerOverGameObject()`로 UI 위 클릭을 드롭에서 거름. | Input Actions 에셋 (Aim, Drop, Pause) |
| 게임 상태 | `GameState`(Playing, Paused, GameOver)와 `StateChanged`·`ScoreChanged`·`GameEnded` 이벤트, UI는 `ScoreView`·`GameOverView`·`PauseView`가 구독. Esc·상단 일시정지 버튼으로 `Playing` ↔ `Paused` 전환(`timeScale` 0), 일시정지 메뉴("재개"·"다시하기") | Pause 액션·일시정지 메뉴로 `Playing` ↔ `Paused` 전환 |
| 재시작 | 일시정지 메뉴·결과창(점수 표시)의 "다시하기" 버튼으로만, 씬 다시 로드. 결과창의 최고 점수 표시는 #41에서 추가 | 일시정지 메뉴·결과창의 "다시하기" 버튼으로만 |
| 질량 | `Slime_Base`에서 Use Auto Mass, 콜라이더 density 1(Variant 오버라이드 없음), 물리 재질 `Data/Slime.physicsMaterial2D`(bounciness 0, friction 0.4). 질량 ∝ 반지름² | 밀도 동일(Use Auto Mass), 질량 ∝ 반지름² |
| 1~10단계 점수 | 2, 4, 8, 16, 32, 64, 128, 256, 512, 1024 (0단계 1, 연쇄 보너스 없음) | 2, 4, 8, 16, 32, 64, 128, 256, 512, 1024 |
| 5~10단계 색 | 파랑, 보라, 흰색, 검은색(밝은 테두리), 무지개(각도별 색상환), 미러볼(타일 격자) | 파랑, 보라, 흰색, 검은색, 무지개, 미러볼 |
| 물리 | 꼭짓점 24개 `PolygonCollider2D`(`Body` 자식)와 같은 모양의 메시. `SlimeDeform`이 매 스텝 이웃 슬라임과의 경계선·컨테이너 벽·바닥에 맞춰 꼭짓점별 반지름을 정하고 면적 유지(막힌 쪽이 들어간 만큼 다른 쪽이 부풂). 받쳐지면 자기 무게로 늘어지고, 부딪힘·눌림은 접점 쪽이 들어갔다가 천천히 복원. `SlimeStick`이 닿는 순간 슬라임·컨테이너에 조인트로 달라붙음 | 튕김 없이 주변 모양에 맞춰 퍼지고(콜라이더도 같은 모양), 슬라임·컨테이너에 달라붙음 |
| 드롭 쿨다운 | 0.5초 | 0.2초 |
| 컨테이너 | 윗면이 열린 역사다리꼴(위 9, 아래 6, 높이 6.5, 벽 두께 0.5, 기울기 약 13°). 벽·바닥은 Kinematic `Rigidbody2D` | 윗면이 열린 역사다리꼴(위 9, 아래 6, 높이 6.5) |
| 드롭 x 범위 | 화면 좌우 끝에서 반지름만큼 제한 (`DropController`가 카메라 영역 기준으로 계산) | 화면 좌우 끝에서 반지름만큼 제한 |
| 화면 | 세로 9:16. 카메라 정사영 크기 15, 중심 (0, 5.5)(컨테이너가 화면 폭의 약 60%). `CanvasScaler` 기준 해상도 1080×1920, 폭 기준(Match 0). 점수 왼쪽 위, NEXT 오른쪽 위 | 세로 9:16, 아이템 버튼은 컨테이너 아래 여백 |
| 단계 수 | 0~15단계 (16단계). 11~15 공룡·마그마·얼음·태양·블랙홀 임시 외형, 반지름 1.72~3.02, 점수 2048~32768. 15단계끼리는 합쳐지지 않음 | 0~15단계 (16단계, 공룡~블랙홀 추가) |
| 골드·아이템 | 판이 끝날 때(게임오버·다시하기) 점수의 10% 골드 지급, `PlayerPrefs` 저장, 상단·결과창 표시 (`GoldManager`). 아이템 없음 | 판 점수의 10% 골드, 흔들기·컨테이너 확장 |
| 게임오버 | 기준 반지름 원이 카메라 영역과 전혀 겹치지 않으면 즉시 (`GameManager.CheckOffscreen`, 상하좌우 모두) | 기준 반지름 원이 화면 밖으로 완전히 벗어나면 즉시 |
| 머지·드롭 이벤트 | `GameManager`의 `Merged`(머지 후 새 단계·위치)·`Dropped`(`DropPiece`로 드롭 시 단계·위치). 아직 구독자 없음 | `Merged`·`Dropped` 이벤트 |
| 화면 흐름 | 씬 하나(`SampleScene`), 켜면 바로 플레이 | `Title` → `Game` 씬, 결과창·일시정지 메뉴에 "타이틀로" |
| 최고 점수 | 없음 | `PlayerPrefs` 저장, 타이틀·결과창 표시, 갱신 시 "NEW!" |
| 사운드 | 없음 | BGM·효과음, AudioMixer, 볼륨 슬라이더(타이틀·일시정지) |
| 아트 | 원 스프라이트 단색, 컨테이너·배경은 기본 도형, UI는 legacy `Text` | 초안 기반 최종 아트, `TextMeshProUGUI` |
| 머지 연출 | 없음 | 팝·파티클·점수 팝업 |
| 카메라 흔들림 | 없음 | 10단계 이상 머지 때 흔들림 |
| 빌드 | 없음 | Windows 로컬 빌드 |

## 다음 변경 계획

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
11. **골드** (#23) — 게임오버·재시작 때 점수의 10%를 골드로 받고 `PlayerPrefs`에 저장한다. 상단·결과창에 표시한다.
12. **아이템: 흔들기** (#24) — 골드로 즉시 사서 컨테이너를 흔든다. 흔드는 동안 입구 뚜껑을 켜고 드롭을 막는다. 6번 컨테이너 교체 이후 진행한다.
13. **아이템: 컨테이너 확장** (#25) — 골드로 즉시 사서 그 판 동안 컨테이너 폭을 넓힌다. 6번 컨테이너 교체 이후 진행한다.
14. **슬라임 질량** (#14) — 모든 단계 질량 1 대신 밀도를 같게 두어(Use Auto Mass) 질량이 반지름²에 비례하게 한다. 1번 프리팹화 이후 진행한다.
15. **게임 상태·이벤트 분리** (#34) — `IsGameOver` bool을 `GameState` enum으로 바꾸고, 점수·게임오버 UI를 `GameManager` 밖(`ScoreView`, `GameOverView`)으로 옮겨 이벤트 구독으로 갱신한다. 규칙·수치는 바꾸지 않는다. 2번 일시정지, 3번 재시작 방식, 11~13번 골드·아이템이 이 구조 위에 붙는다. 상세는 [게임 상태와 이벤트](#게임-상태와-이벤트).
16. **머지·드롭 이벤트** (#39) — `GameManager`에 `Merged`·`Dropped` 이벤트를 추가한다. 규칙·수치는 바꾸지 않는다. 20번 효과음, 24번 머지 연출, 25번 카메라 흔들림이 구독한다.
17. **타이틀 화면과 화면 흐름** (#40) — `Title` 씬을 추가하고 `SampleScene`을 `Game`으로 바꾼다. 결과창·일시정지 메뉴에 "타이틀로" 버튼. 2·3번 일시정지·재시작과 11번 골드 이후 진행한다. 상세는 [화면 흐름 (씬 구성)](#화면-흐름-씬-구성).
18. **최고 점수 저장** (#41) — `BestScoreStore`가 판이 끝날 때 갱신하고 타이틀·결과창에 표시한다. 17번 이후.
19. **사운드 시스템과 볼륨** (#42) — `AudioManager`, AudioMixer, 볼륨 패널(타이틀·일시정지). 17번 이후. 상세는 [사운드](#사운드-audiomanager).
20. **BGM·효과음 적용** (#43) — 무료 음원을 넣고 `docs/credits.md`에 출처를 기록한다. 16·18·19번과 12·13번 아이템 이후.
21. **슬라임 아트** (#44) — 사용자 초안 기반으로 0~15단계 외형을 교체한다. 7·10번 외형·단계, 8번 변형 이후. 상세는 [아트 적용](#아트-적용).
22. **컨테이너·배경 아트** (#45) — 사용자 초안 기반. 6번 컨테이너, 13번 확장 이후.
23. **UI 아트와 TextMeshPro 전환** (#46) — 사용자 초안 기반. UI 텍스트를 TMP로 바꾼다. 17~19번과 11~13번 이후.
24. **머지 연출** (#47) — 팝·파티클·점수 팝업. 16번 이벤트, 8번 변형 이후. 상세는 [연출](#연출).
25. **고단계 머지 카메라 흔들림** (#48) — 16번 이벤트, 6번 화면 밖 게임오버 이후.
26. **Windows 로컬 빌드** (#49) — M3 전체 이후 마지막에 진행한다. 상세는 [빌드 설정](#빌드-설정).
