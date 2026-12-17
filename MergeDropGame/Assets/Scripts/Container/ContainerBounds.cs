using UnityEngine;

/// <summary>
/// 슬라임이 바구니 벽·바닥을 뚫고 나가지 않게 한다.
/// 머지로 커진 슬라임은 벽 안쪽에 맞춰 생성하고(ClampInside), 그래도 더미에 눌려
/// 중심이 벽 속까지 들어간 슬라임은 매 물리 스텝 안쪽 면으로 되돌린다.
/// 벽 위 끝을 넘어 흘러넘친 슬라임은 건드리지 않는다(게임오버 판정은 GameManager).
/// </summary>
public class ContainerBounds : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [Tooltip("콜라이더가 Rigidbody2D와 같은 오브젝트에 있고 스케일이 1이어야 한다")]
    [SerializeField] private BoxCollider2D leftWall;
    [SerializeField] private BoxCollider2D rightWall;
    [SerializeField] private BoxCollider2D floor;
    [Tooltip("되돌릴 때 안쪽 면에서 더 들어가는 거리")]
    [SerializeField, Min(0f)] private float skin = 0.02f;
    [Tooltip("벽 바깥 면을 넘어서도 이 비율(반지름 대비)까지는 뚫고 나가는 중으로 본다. 바깥에 닿아 눌린 슬라임과 구분할 수 있게 최대 찌그러짐보다 작게 둔다")]
    [SerializeField, Range(0f, 0.4f)] private float escapeMargin = 0.25f;

    /// <summary>벽·바닥 상자를 안쪽 법선(n)과 길이 방향(t) 기준으로 본 것.</summary>
    private readonly struct Slab
    {
        public readonly Vector2 Center, Normal, Tangent;
        public readonly float HalfThickness, HalfLength;

        public Slab(BoxCollider2D box, bool thicknessAlongX, Vector2 interior)
        {
            var rb = box.attachedRigidbody;
            // 보간 중인 Transform이 아니라 물리 자세를 기준으로 한다
            Center = rb.GetRelativePoint(box.offset);
            Vector2 n = rb.GetRelativeVector(thicknessAlongX ? Vector2.right : Vector2.up);
            if (Vector2.Dot(interior - Center, n) < 0f) n = -n;
            Normal = n;
            Tangent = new Vector2(-n.y, n.x);
            HalfThickness = (thicknessAlongX ? box.size.x : box.size.y) * 0.5f;
            HalfLength = (thicknessAlongX ? box.size.y : box.size.x) * 0.5f;
        }

        /// <summary>안쪽 면에서 잰 거리. 양수면 바구니 안쪽.</summary>
        public float Inner(Vector2 p) => Vector2.Dot(p - Center, Normal) - HalfThickness;

        public bool Spans(Vector2 p) => Mathf.Abs(Vector2.Dot(p - Center, Tangent)) <= HalfLength;
    }

    private readonly Slab[] slabs = new Slab[3];

    private void RefreshSlabs()
    {
        // 벽은 흔들기·확장 때 움직이므로 매번 다시 계산한다
        Vector2 interior = (leftWall.attachedRigidbody.position + rightWall.attachedRigidbody.position) * 0.5f;
        slabs[0] = new Slab(leftWall, true, interior);
        slabs[1] = new Slab(rightWall, true, interior);
        slabs[2] = new Slab(floor, false, interior);
    }

    /// <summary>반지름 r인 원이 벽·바닥과 겹치지 않도록 중심을 안쪽으로 옮긴다.</summary>
    public Vector2 ClampInside(Vector2 p, float r)
    {
        RefreshSlabs();
        // 기울어진 벽과 바닥이 만나는 모서리에서는 한 번에 안 풀릴 수 있어 몇 번 반복한다
        for (int iter = 0; iter < 3; iter++)
        {
            foreach (var s in slabs)
            {
                if (!s.Spans(p)) continue;
                float inner = s.Inner(p);
                if (inner < r) p += s.Normal * (r - inner);
            }
        }
        return p;
    }

    private void FixedUpdate()
    {
        if (game.State != GameState.Playing) return;
        RefreshSlabs();

        foreach (var piece in game.Pieces)
        {
            if (piece.IsMerging) continue;
            var rb = piece.Rigidbody;
            Vector2 p = rb.position;
            Vector2 v = rb.linearVelocity;
            bool moved = false;

            foreach (var s in slabs)
            {
                if (!s.Spans(p)) continue;
                float inner = s.Inner(p);
                // 중심이 안쪽이면 정상, 바깥 면보다 한참 밖이면 이미 바깥에 있던 슬라임
                if (inner >= 0f || inner < -(2f * s.HalfThickness + piece.Radius * escapeMargin)) continue;

                p += s.Normal * (skin - inner);
                float outward = Vector2.Dot(v, s.Normal);
                if (outward < 0f) v -= s.Normal * outward;
                moved = true;
            }

            if (!moved) continue;
            rb.position = p;
            rb.linearVelocity = v;
        }
    }
}
