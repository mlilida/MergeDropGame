using UnityEngine;

/// <summary>
/// 떨어진 슬라임 하나. 단계별 프리팹의 루트에 붙는다.
/// 같은 단계 슬라임과 닿으면 GameManager에 머지를 요청한다.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Piece : MonoBehaviour
{
    [Tooltip("이 프리팹의 단계 번호")]
    [SerializeField, Min(0)] private int tier;
    [Tooltip("찌그러지지 않은 상태의 반지름. 콜라이더와 Visual 크기가 이 값에서 만들어진다")]
    [SerializeField, Min(0.05f)] private float radius = 0.5f;
    [Tooltip("원을 근사하는 콜라이더 다각형의 꼭짓점 수")]
    [SerializeField, Min(8)] private int colliderSegments = 24;

    [Header("자식 참조")]
    [SerializeField] private PolygonCollider2D bodyCollider;
    [Tooltip("외형. 스프라이트는 지름 1 유닛 기준으로 만든다")]
    [SerializeField] private Transform visual;

    public int Tier => tier;
    public float Radius => radius;
    public Transform Visual => visual;
    /// <summary>콜라이더와 Visual의 부모. 찌그러짐 변형은 이 Transform을 회전·스케일한다.</summary>
    public Transform Body => bodyCollider.transform;
    public PolygonCollider2D BodyCollider => bodyCollider;
    public int ColliderSegments => colliderSegments;

    /// <summary>Visual에 적용할 균등 스케일(지름).</summary>
    public float VisualScale => radius * 2f;

    public bool IsMerging { get; set; }

    public Rigidbody2D Rigidbody { get; private set; }

    private GameManager manager;
    public Piece GazeTarget => manager != null ? manager.LastDropped : null;

    private void Awake()
    {
        Rigidbody = GetComponent<Rigidbody2D>();
        BuildShape();
    }

    public void Init(GameManager owner)
    {
        manager = owner;
    }

    /// <summary>기준 반지름으로 콜라이더 다각형과 Visual 스케일을 만든다.</summary>
    private void BuildShape()
    {
        var points = new Vector2[colliderSegments];
        for (int i = 0; i < colliderSegments; i++)
        {
            float a = i * Mathf.PI * 2f / colliderSegments;
            points[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
        }
        bodyCollider.pathCount = 1;
        bodyCollider.SetPath(0, points);

        visual.localScale = Vector3.one * VisualScale;
    }

    private void OnCollisionEnter2D(Collision2D collision) => TryMerge(collision);
    private void OnCollisionStay2D(Collision2D collision) => TryMerge(collision);

    private void TryMerge(Collision2D collision)
    {
        if (IsMerging || manager == null) return;
        // 콜라이더가 자식에 있으므로 상대 Piece는 Rigidbody2D(루트)에서 찾는다
        if (collision.rigidbody == null || !collision.rigidbody.TryGetComponent(out Piece other)) return;
        if (other.IsMerging || other.Tier != Tier) return;
        // 두 슬라임 모두 콜백을 받으므로 한쪽만 요청한다
        if (GetInstanceID() > other.GetInstanceID()) return;

        manager.Merge(this, other);
    }
}
