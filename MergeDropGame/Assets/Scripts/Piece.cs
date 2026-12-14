using UnityEngine;

/// <summary>
/// 떨어진 조각 하나. 같은 단계 조각과 닿으면 GameManager에 머지를 요청한다.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D), typeof(SpriteRenderer))]
public class Piece : MonoBehaviour
{
    public int Tier { get; private set; }
    public float Radius { get; private set; }
    public bool IsMerging { get; set; }

    /// <summary>생성 후 지난 시간. 게임오버 판정 유예에 쓴다.</summary>
    public float Age { get; private set; }

    /// <summary>윗면이 경계선 위에 연속으로 머문 시간.</summary>
    public float TimeAboveLine { get; set; }

    public Rigidbody2D Body { get; private set; }

    private GameManager manager;

    public void Init(GameManager owner, int tier, float radius, Color color, Sprite sprite)
    {
        manager = owner;
        Tier = tier;
        Radius = radius;

        var sr = GetComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        // 원 스프라이트는 지름 1 유닛 기준
        transform.localScale = Vector3.one * (radius * 2f);

        // 로컬 반지름 0.5 × 스케일(지름) = 월드 반지름
        GetComponent<CircleCollider2D>().radius = 0.5f;

        Body = GetComponent<Rigidbody2D>();
        Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        Body.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    private void Update()
    {
        Age += Time.deltaTime;
    }

    private void OnCollisionEnter2D(Collision2D collision) => TryMerge(collision);
    private void OnCollisionStay2D(Collision2D collision) => TryMerge(collision);

    private void TryMerge(Collision2D collision)
    {
        if (IsMerging || manager == null) return;
        if (!collision.collider.TryGetComponent(out Piece other)) return;
        if (other.IsMerging || other.Tier != Tier) return;
        // 두 조각 모두 콜백을 받으므로 한쪽만 요청한다
        if (GetInstanceID() > other.GetInstanceID()) return;

        manager.Merge(this, other);
    }
}
