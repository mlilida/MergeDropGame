using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 한 판의 상태: 조각 생성, 머지, 점수, 게임오버, 재시작.
/// 컨테이너·경계선·UI는 씬에 배치된 오브젝트를 참조만 한다.
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("설정")]
    [SerializeField] private PieceConfig config;

    [Header("씬 참조")]
    [SerializeField] private Collider2D leftWall;
    [SerializeField] private Collider2D rightWall;
    [SerializeField] private Transform deadLine;
    [SerializeField] private Transform piecesRoot;
    [SerializeField] private Text scoreText;
    [SerializeField] private GameObject gameOverRoot;

    [Header("게임오버 판정")]
    [Tooltip("생성 후 이 시간이 지나야 경계선 판정 대상이 된다")]
    [SerializeField] private float overflowGraceTime = 1f;
    [Tooltip("윗면이 경계선 위에 이 시간 연속으로 있으면 게임오버")]
    [SerializeField] private float overflowHoldTime = 0.5f;

    private readonly List<Piece> pieces = new();

    public PieceConfig Config => config;
    public int Score { get; private set; }
    public bool IsGameOver { get; private set; }
    public IReadOnlyList<Piece> Pieces => pieces;

    /// <summary>드롭 가능한 x 범위(벽 안쪽 면).</summary>
    public float InnerLeft => leftWall.bounds.max.x;
    public float InnerRight => rightWall.bounds.min.x;
    public float DeadLineY => deadLine.position.y;

    private void Start()
    {
        Score = 0;
        IsGameOver = false;
        if (gameOverRoot != null) gameOverRoot.SetActive(false);
        RefreshScore();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
        {
            Restart();
            return;
        }

        if (!IsGameOver) CheckOverflow();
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
        if (IsGameOver) return;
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

        Score += config.Get(newTier).score;
        RefreshScore();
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
        IsGameOver = true;
        if (gameOverRoot != null) gameOverRoot.SetActive(true);
    }

    public void Restart()
    {
        var scene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(scene.name);
    }

    private void RefreshScore()
    {
        if (scoreText != null) scoreText.text = $"Score: {Score}";
    }
}
