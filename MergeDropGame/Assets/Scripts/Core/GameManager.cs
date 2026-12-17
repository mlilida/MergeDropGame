using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 한 판의 규칙: 조각 생성, 머지, 점수, 게임오버, 일시정지, 재시작.
/// UI는 직접 다루지 않고 상태·점수 변화를 이벤트로 알린다(ScoreView, GameOverView 등이 구독).
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("설정")]
    [SerializeField] private PieceConfig config;

    [Header("씬 참조")]
    [SerializeField] private InputReader input;
    [SerializeField] private Transform piecesRoot;
    [Tooltip("게임오버 판정 영역. 이 정사영 카메라가 보는 영역 밖으로 슬라임이 완전히 나가면 게임오버")]
    [SerializeField] private Camera cam;
    [Tooltip("머지로 커진 슬라임을 벽 안쪽에 맞춰 생성한다")]
    [SerializeField] private ContainerBounds bounds;

    private readonly List<Piece> pieces = new();

    public SlimeJournal Journal { get; private set; }
    public event Action<int> Discovered;
    public Piece LastDropped { get; private set; }
    /// <summary>가장 최근 머지로 생긴 슬라임. Merged 구독자가 새 슬라임을 찾을 때 쓴다.</summary>
    public Piece LastMerged { get; private set; }
    /// <summary>이번 판에서 머지로 만든 최고 단계. 아직 없으면 -1. 드롭 확률 단계를 정한다.</summary>
    public int HighestMerged { get; private set; } = -1;
    public PieceConfig Config => config;
    public int Score { get; private set; }
    public GameState State { get; private set; } = GameState.Playing;
    public IReadOnlyList<Piece> Pieces => pieces;
    /// <summary>고단계 머지 연출(HighTierShowcase) 중. 이때는 timeScale 0이고 일시정지·드롭·아이템을 막는다.</summary>
    public bool Showcasing { get; set; }

    /// <summary>상태가 바뀔 때. 인자는 새 상태.</summary>
    public event Action<GameState> StateChanged;
    /// <summary>점수가 바뀔 때. 인자는 현재 점수.</summary>
    public event Action<int> ScoreChanged;
    /// <summary>판이 끝날 때 한 번(게임오버, 또는 게임오버 전 다시하기·타이틀 복귀). 인자는 최종 점수.</summary>
    public event Action<int> GameEnded;
    /// <summary>머지로 새 슬라임이 생성될 때. 인자는 새 단계, 생성 위치.</summary>
    public event Action<int, Vector2> Merged;
    /// <summary>플레이어가 슬라임을 드롭할 때. 인자는 단계, 드롭 위치.</summary>
    public event Action<int, Vector2> Dropped;

    // 화면 밖 판정 영역의 중심. 카메라 흔들림에 영향받지 않게 시작할 때 고정한다
    private Vector2 screenCenter;

    private void Awake()
    {
        Journal = SlimeJournal.Current;
        screenCenter = cam.transform.position;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        SetState(GameState.Playing);
        SetScore(0);
    }

    private void OnDestroy()
    {
        // 일시정지 중에 씬을 떠나도 다음 씬이 멈춘 채 시작하지 않게 되돌린다
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (SceneTransition.Active) return;
        if (input.PausePressed) TogglePause();

        if (State == GameState.Playing) CheckOffscreen();
    }

    /// <summary>플레이 중이면 일시정지, 일시정지 중이면 재개. 게임오버 후에는 아무것도 하지 않는다.</summary>
    public void TogglePause()
    {
        // 연출이 timeScale을 쓰는 동안 일시정지가 끼어들면 재개할 때 연출 중에 물리가 다시 돈다
        if (Showcasing) return;
        if (State == GameState.Guide) { CloseGuide(); return; }
        if (State == GameState.Playing) Pause();
        else if (State == GameState.Paused) Resume();
    }

    /// <summary>물리·드롭을 멈춘다. timeScale 0으로 FixedUpdate(물리)가 돌지 않는다.</summary>
    public void Pause()
    {
        if (State != GameState.Playing) return;
        Time.timeScale = 0f;
        SetState(GameState.Paused);
    }

    public bool BeginGuide()
    {
        if (State != GameState.Playing || Showcasing) return false;
        Time.timeScale = 0f;
        SetState(GameState.Guide);
        return true;
    }

    public void CloseGuide()
    {
        if (State != GameState.Guide) return;
        Time.timeScale = 1f;
        SetState(GameState.Playing);
    }

    public void Resume()
    {
        if (State != GameState.Paused) return;
        Time.timeScale = 1f;
        SetState(GameState.Playing);
    }

    /// <summary>단계 프리팹을 생성한다. 드롭과 머지가 모두 이 함수를 쓴다.</summary>
    public Piece SpawnPiece(int tier, Vector2 position, Vector2 velocity = default)
    {
        var piece = Instantiate(config.Get(tier).prefab, position, Quaternion.identity, piecesRoot);
        piece.Init(this);
        piece.Rigidbody.linearVelocity = velocity;
        pieces.Add(piece);
        return piece;
    }

    /// <summary>플레이어 드롭. 슬라임을 생성하고 Dropped를 알린다.</summary>
    public Piece DropPiece(int tier, Vector2 position)
    {
        var piece = SpawnPiece(tier, position);
        LastDropped = piece;
        Dropped?.Invoke(tier, position);
        return piece;
    }

    public void Merge(Piece a, Piece b)
    {
        if (State != GameState.Playing) return;
        if (a.IsMerging || b.IsMerging || a.Tier != b.Tier) return;
        if (a.Tier >= config.MaxTier) return; // 최고 단계끼리는 합쳐지지 않음

        a.IsMerging = true;
        b.IsMerging = true;

        int newTier = a.Tier + 1;
        Vector2 mid = (a.Rigidbody.position + b.Rigidbody.position) * 0.5f;
        // 두 슬라임 중간에 더 큰 슬라임이 생기면 벽과 깊이 겹쳐 바깥으로 밀려날 수 있다
        if (bounds != null) mid = bounds.ClampInside(mid, config.Get(newTier).prefab.Radius);
        Vector2 vel = (a.Rigidbody.linearVelocity + b.Rigidbody.linearVelocity) * 0.5f;

        RemovePiece(a);
        RemovePiece(b);
        var merged = SpawnPiece(newTier, mid, vel);
        if (LastDropped == a || LastDropped == b) LastDropped = merged;
        LastMerged = merged;
        if (newTier > HighestMerged) HighestMerged = newTier;

        SetScore(Score + config.Get(newTier).score);
        Merged?.Invoke(newTier, mid);
        if (Journal.Register(newTier)) Discovered?.Invoke(newTier);
    }

    private void RemovePiece(Piece piece)
    {
        pieces.Remove(piece);
        // Destroy는 프레임 끝에 처리되므로, 그 사이 물리 스텝에서 새 슬라임·이웃을 밀치지 않게 바로 물리에서 뺀다
        piece.Rigidbody.simulated = false;
        Destroy(piece.gameObject);
    }

    /// <summary>기준 반지름 원이 카메라 영역과 전혀 겹치지 않는 슬라임이 있으면 즉시 게임오버.</summary>
    private void CheckOffscreen()
    {
        Vector2 center = screenCenter;
        float halfH = cam.orthographicSize;
        Vector2 half = new(halfH * cam.aspect, halfH);

        foreach (var piece in pieces)
        {
            if (piece.IsMerging) continue;

            // 화면 사각형에서 원 중심에 가장 가까운 점까지의 거리가 반지름보다 크면 겹치지 않음
            Vector2 p = piece.Rigidbody.position;
            Vector2 closest = new(
                Mathf.Clamp(p.x, center.x - half.x, center.x + half.x),
                Mathf.Clamp(p.y, center.y - half.y, center.y + half.y));
            if ((p - closest).sqrMagnitude > piece.Radius * piece.Radius)
            {
                GameOver();
                return;
            }
        }
    }

    private void GameOver()
    {
        SetState(GameState.GameOver);
        GameEnded?.Invoke(Score);
    }

    public void Restart() => LeaveRound(SceneNames.Game);
    public void ReturnToTitle() => LeaveRound(SceneNames.Title);

    private bool leaving;

    private void LeaveRound(string destination)
    {
        if (leaving || SceneTransition.Active) return;
        leaving = true;
        // 결과창에서는 이미 보상을 지급했다.
        if (State != GameState.GameOver) GameEnded?.Invoke(Score);
        SceneTransition.Load(destination, config);
    }

    private void SetState(GameState state)
    {
        if (State == state) return;
        State = state;
        StateChanged?.Invoke(state);
    }

    private void SetScore(int score)
    {
        Score = score;
        ScoreChanged?.Invoke(score);
    }
}
