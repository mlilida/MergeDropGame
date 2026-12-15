# 구현 설계 — 머지 드롭 퍼즐

[게임 디자인](game-design.md)의 기획을 Unity 에디터·코드에서 어떻게 만들지 정리한 문서. 규칙·수치의 근거는 기획 문서를 따르고, 여기에는 에셋 구성·컴포넌트·구현 방식만 적는다.

## 게임 상태와 이벤트

`GameManager`는 판 규칙(생성·머지·점수·게임오버 판정·재시작)만 맡고 UI를 직접 갱신하지 않는다. 상태·점수 변화는 C# 이벤트로 알리고, UI와 이후 기능(일시정지·결과창·골드·아이템)은 이 이벤트를 구독해 붙인다.

- 상태: `GameState { Playing, Paused, GameOver }`. `GameManager.State`로 읽는다. 시작 시 `Playing`, 경계선 판정에 걸리면 `GameOver`. `Paused`는 정의만 있고 전환은 일시정지(#15)에서 넣는다.
- 판정·입력은 `State == Playing`일 때만 동작한다(경계선 판정, 머지, `DropController`의 조준·드롭). 따라서 `Paused`가 붙으면 별도 처리 없이 드롭·머지가 멈춘다.
- 재시작은 지금처럼 씬을 다시 로드한다. 모든 구독도 씬과 함께 새로 만들어지므로 해제 누락 걱정이 없다.

| 이벤트 | 인자 | 발생 시점 | 현재 구독자 |
| --- | --- | --- | --- |
| `StateChanged` | 새 `GameState` | 상태가 실제로 바뀔 때 (같은 상태로의 전환은 무시) | `GameOverView` |
| `ScoreChanged` | 현재 점수 | 시작 시(0), 머지로 점수가 오를 때 | `ScoreView` |
| `GameEnded` | 최종 점수 | 게임오버가 될 때 한 번 (`StateChanged` 직후) | 없음 (결과창 #16·골드 #23에서 사용) |

UI 컴포넌트:

- `ScoreView` (`Canvas/ScoreText`): `ScoreChanged`를 받아 `Score: N` 텍스트를 갱신한다.
- `GameOverView` (`Canvas`): `StateChanged`를 받아 게임오버 UI(`GameOverText`)를 `GameOver`일 때만 켠다. 꺼진 오브젝트에 붙이면 구독이 끊기므로 대상 바깥(항상 켜진 `Canvas`)에 붙인다.
- 구독은 `OnEnable`/`OnDisable`에서 하고, `Start`에서 현재 값으로 한 번 갱신한다(스크립트 실행 순서와 무관하게 초기 표시가 맞도록).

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
├─ SlimeDeform        찌그러짐 계산 (아래 변형 참고)
└─ Body (자식)        찌그러짐 변형은 이 자식을 스케일한다
   ├─ PolygonCollider2D  원을 근사한 다각형 (예: 24각형), density 모든 단계 동일, PhysicsMaterial2D bounciness 0
   └─ Visual (자식)
      └─ SpriteRenderer  단계별 스프라이트/애니메이션
```

- **콜라이더도 외형과 함께 찌그러진다.** 콜라이더와 Visual을 같은 `Body` 자식 아래 두고 `Body`를 스케일하므로 둘이 항상 같은 모양이다.
- `CircleCollider2D`는 비균등 스케일에서 타원이 되지 않고 큰 축 기준 원으로 유지되므로 쓰지 않는다. 비균등 스케일이 그대로 반영되는 `PolygonCollider2D`를 쓴다.
- Rigidbody2D는 루트에 두고 루트 스케일은 1로 고정한다. 자식 콜라이더는 부모 Rigidbody2D에 붙은 복합 콜라이더로 동작하므로, 속도는 루트 하나로 유지된다.
- **질량: 모든 슬라임의 밀도가 같다.** Rigidbody2D의 Use Auto Mass를 켜고 콜라이더 density를 모든 단계에서 같은 값으로 둔다(베이스 프리팹에서 정하고 Variant에서는 건드리지 않는다). 질량은 면적, 즉 반지름²에 비례하므로 큰 슬라임이 작은 슬라임에 쉽게 밀리지 않는다.
- 찌그러질 때 면적을 유지하므로(`scaleX × scaleY = 1`) 자동 질량도 변형 중에 거의 변하지 않는다.
- `Piece`는 자기 단계(`tier`)와 기준 반지름(찌그러지지 않은 상태)을 직렬화 필드로 가진다. 생성 후 `Init(manager)`로 `GameManager` 참조만 넘긴다.
- `Piece`는 `Visual` 자식 참조도 직렬화 필드로 가진다. 드롭 표시·NEXT 미리보기가 이 참조로 외형을 가져간다(`Find("Body/Visual")` 같은 경로 문자열에 의존하지 않기 위해).
- 기준 반지름이 한곳에서만 정해지도록, `PolygonCollider2D`의 점과 Visual 스케일은 `Piece`의 기준 반지름에서 런타임 `Awake`로 생성한다. 프리팹에는 기준 반지름만 저장하므로, 프리팹마다 반지름과 콜라이더 크기를 따로 맞추다 어긋나는 일이 없고, Prefab Variant에 콜라이더 점 오버라이드가 쌓이지 않아 베이스 프리팹 수정이 그대로 반영된다.
- 콜라이더가 자식에 있으므로 머지 판정에서 상대를 찾을 때 `collision.collider`가 아니라 `collision.rigidbody`(또는 `attachedRigidbody`)에서 `Piece`를 얻는다. 충돌 콜백은 Rigidbody2D가 있는 루트에도 오므로 `Piece`의 `OnCollisionEnter2D/Stay2D`는 그대로 쓴다.

### 변형 (squash & stretch)

기획: [슬라임 물리](game-design.md#슬라임-물리).

- 방향: 충돌 접점의 법선(normal) 방향으로 눌리고 그 수직 방향으로 늘어난다. `Body`를 법선 방향으로 회전시킨 뒤 로컬 축으로 비균등 스케일한다. 루트 회전과 분리하기 위해 `Body`의 월드 회전을 직접 지정한다.
- 크기: 충격량(`collision.GetContact(i).normalImpulse`)과 눌림(쌓인 무게)에 비례하고 최대 변형률로 제한한다. 면적을 유지하도록 `scaleX × scaleY = 1`.
- 복원: 감쇠 스프링으로 원래 원형(스케일 1)으로 돌아간다. 튕김(바운스)은 없으므로 오버슈트는 작게 둔다.
- 주의: 콜라이더 모양이 바뀌면 주변 슬라임을 밀어내는 힘이 생긴다. 변형률이 크거나 복원이 빠르면 쌓인 더미가 떨리거나 밀려 나갈 수 있으므로 최대 변형률을 작게(예: 15~20%) 시작해 플레이 테스트로 조정한다.
- 드롭 x 범위 제한·게임오버 판정에는 변형된 모양이 아니라 기준 반지름(`Piece.Radius`)의 원을 쓴다.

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

## 골드 저장

기획: [골드](game-design.md#골드).

- `GoldManager`가 보유 골드를 `PlayerPrefs`에 정수로 저장한다. 받을 때·쓸 때마다 바로 `Save()`한다.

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
| 최대 변형률·복원 스프링 | `SlimeDeform` (베이스 프리팹) | 15~20%에서 시작 | 찌그러짐 정도와 복원 속도 |
| `dropWeight` | `PieceConfig` | 0~4단계만 0보다 큼 | 드롭 후보 가중치 |
| `dropCooldown` | `DropController` | 0.2초 | 드롭 간격 |
| 컨테이너 치수 | 씬 | [컨테이너 치수](game-design.md#컨테이너-치수-임시값) 표 | 역사다리꼴 크기 |
| 골드 비율 | `GoldManager` | 0.1 | 판 점수 → 골드 |
| 아이템 가격 | `ItemConfig` | 흔들기 50, 확장 150 | 골드 소모량 |
| 흔들기 지속·진폭·진동 수 | `ContainerShaker` | 1초, ±0.3, 초당 4회 | 흔들기 세기 |
| 확장 치수·이동 시간 | `ContainerExpander` | 위 12 / 아래 9, 0.5초 | 확장 크기 |

## 현재 구현과의 차이

코어 구현(커밋 `828691c`)에 슬라임 프리팹화(#9), Input Actions 전환(#10), 게임 상태·이벤트 분리(#34)까지 반영한 기준. 이 차이를 메우는 작업은 이슈로 따로 진행한다.

| 항목 | 현재 구현 | 목표 |
| --- | --- | --- |
| 단계 데이터 | `PieceConfig.Tier` = 프리팹, 점수 / `dropTierCount` | `PieceConfig.Tier` = 프리팹, 점수, 드롭 가중치 |
| 외형 | 프리팹마다 원 스프라이트 하나에 단색 (11~15단계 프리팹은 회색 임시값) | 단계별 슬라임 외형(무지개·미러볼 포함) |
| 드롭 확률 | 0~4단계 균등 | `dropWeight` 가중치 |
| 입력 | Input Actions 에셋 `MergeDropInput`(Aim, Drop, Pause)을 `InputReader`가 소유. Pause는 정의만 있고 미사용, R 키 재시작은 `InputReader`에서 `Keyboard.current`로 임시 유지 (#16에서 제거) | Input Actions 에셋 (Aim, Drop, Pause) |
| 게임 상태 | `GameState`(Playing, Paused, GameOver)와 `StateChanged`·`ScoreChanged`·`GameEnded` 이벤트, UI는 `ScoreView`·`GameOverView`가 구독. `Paused`로 전환하는 경로 없음 | Pause 액션·일시정지 메뉴로 `Playing` ↔ `Paused` 전환 (#15) |
| 재시작 | R 키로 언제든 즉시 재시작 | 일시정지 메뉴·결과창의 "다시하기" 버튼으로만 |
| 질량 | 모든 단계 질량 1 | 밀도 동일(Use Auto Mass), 질량 ∝ 반지름² |
| 1~10단계 점수 | 3, 6, 10, 15, 21, 28, 36, 45, 55, 66 | 2, 4, 8, 16, 32, 64, 128, 256, 512, 1024 |
| 5~10단계 색 | 청록 → 보라 색상환 | 파랑, 보라, 흰색, 검은색, 무지개, 미러볼 |
| 물리 | 원을 근사한 24각형 `PolygonCollider2D`(`Body` 자식), 변형 없음 | 튕김 없이 콜라이더째 찌그러지는 변형(`PolygonCollider2D`) |
| 드롭 쿨다운 | 0.5초 | 0.2초 |
| 컨테이너 | 수직 좌우 벽(0.5 × 9) + 바닥(폭 7) | 윗면이 열린 역사다리꼴(위 9, 아래 6, 높이 6.5) |
| 드롭 x 범위 | 수직 벽 안쪽에서 반지름만큼 제한 | 화면 좌우 끝에서 반지름만큼 제한 |
| 단계 수 | 0~10단계 (11단계) | 0~15단계 (16단계, 공룡~블랙홀 추가) |
| 골드·아이템 | 없음 | 판 점수의 10% 골드, 흔들기·컨테이너 확장 |
| 게임오버 | 경계선(DeadLine) 방식: 생성 1초 후부터, 윗면이 경계선 위에 0.5초 연속 머물면 (`overflowGraceTime`, `overflowHoldTime`) | 기준 반지름 원이 화면 밖으로 완전히 벗어나면 즉시 |

## 다음 변경 계획

플레이 테스트(`docs/playtest-notes.md`)와 기획 문서의 목표 설계에서 나온 항목. 진행 상황과 순서(선행 이슈)는 각 이슈와 M2 마일스톤에서 관리한다.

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
