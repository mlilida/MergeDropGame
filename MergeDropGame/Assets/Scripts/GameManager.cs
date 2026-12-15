using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 한 판의 규칙: 조각 생성, 머지, 점수, 게임오버, 재시작.
/// UI는 직접 다루지 않고 상태·점수 변화를 이벤트로 알린다(ScoreView, GameOverView 등이 구독).
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("설정")]
    [SerializeField] private PieceConfig config;

    [Header("씬 참조")]
    [SerializeField] private InputReader input;
    [SerializeField] private Collider2D leftWall;
    [SerializeField] private Collider2D rightWall;
    [SerializeField] private Transform deadLine;
    [SerializeField] private Transform piecesRoot;

    [Header("게임오버 판정")]
    [Tooltip("생성 후 이 시간이 지나야 경계선 판정 대상이 된다")]
    [SerializeField] private float overflowGraceTime = 1f;
    [Tooltip("윗면이 경계선 위에 이 시간 연속으로 있으면 게임오버")]
    [SerializeField] private float overflowHoldTime = 0.5f;

    private readonly List<Piece> pieces = new();

    public PieceConfig Config => config;
    public int Score { get; private set; }
    public GameState State { get; private set; } = GameState.Playing;
    public IReadOnlyList<Piece> Pieces => pieces;

    /// <summary>드롭 가능한 x 범위(벽 안쪽 면).</summary>
    public float InnerLeft => leftWall.bounds.max.x;
    public float InnerRight => rightWall.bounds.min.x;
    public float DeadLineY => deadLine.position.y;

    /// <summary>상태가 바뀔 때. 인자는 새 상태.</summary>
    public event Action<GameState> StateChanged;
    /// <summary>점수가 바뀔 때. 인자는 현재 점수.</summary>
    public event Action<int> ScoreChanged;
    /// <summary>게임오버가 될 때 한 번. 인자는 최종 점수.</summary>
    public event Action<int> GameEnded;

    private void Start()
    {
        SetState(GameState.Playing);
        SetScore(0);
    }

    private void Update()
    {
        if (input.RestartPressed)
        {
            Restart();
            return;
        }

        if (State == GameState.Playing) CheckOverflow();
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

    public void Merge(Piece a, Piece b)
    {
        if (State != GameState.Playing) return;
        if (a.IsMerging || b.IsMerging || a.Tier != b.Tier) return;
        if (a.Tier >= config.MaxTier) return; // 최고 단계끼리는 합쳐지지 않음

        a.IsMerging = true;
        b.IsMerging = true;

        int newTier = a.Tier + 1;
        Vector2 mid = (a.Rigidbody.position + b.Rigidbody.position) * 0.5f;
        Vector2 vel = (a.Rigidbody.linearVelocity + b.Rigidbody.linearVelocity) * 0.5f;

        RemovePiece(a);
        RemovePiece(b);
        SpawnPiece(newTier, mid, vel);

        SetScore(Score + config.Get(newTier).score);
    }

    private void RemovePiece(Piece piece)
    {
        pieces.Remove(piece);
        Destroy(piece.gameObject);
    }

    private void CheckOverflow()
    {
        float lineY = DeadLineY;
        foreach (var piece in pieces)
        {
            if (piece.IsMerging || piece.Age < overflowGraceTime)
            {
                piece.TimeAboveLine = 0f;
                continue;
            }

            float top = piece.Rigidbody.position.y + piece.Radius;
            piece.TimeAboveLine = top > lineY ? piece.TimeAboveLine + Time.deltaTime : 0f;

            if (piece.TimeAboveLine >= overflowHoldTime)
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

    public void Restart()
    {
        var scene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(scene.name);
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
