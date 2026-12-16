using UnityEngine;

/// <summary>
/// 왼쪽 벽 → 바닥 → 오른쪽 벽을 끊김 없는 한 줄(바구니 모양)로 그린다.
/// 벽·바닥 콜라이더의 안쪽 면을 따라가므로 흔들기·확장으로 움직여도 매 프레임 모양이 맞는다.
/// 그림은 안쪽 면에서 바깥쪽으로만 두꺼워져 슬라임이 닿는 경계는 콜라이더와 같다.
/// </summary>
public class ContainerOutline : MonoBehaviour
{
    [SerializeField] private BoxCollider2D leftWall;
    [SerializeField] private BoxCollider2D rightWall;
    [SerializeField] private BoxCollider2D floor;
    [Tooltip("몸체 두께(월드 단위). 콜라이더 두께와 상관없이 바깥쪽으로 그린다")]
    [SerializeField, Min(0.05f)] private float thickness = 0.6f;
    [Tooltip("검은 외곽선 두께(월드 단위)")]
    [SerializeField, Min(0f)] private float outline = 0.07f;
    [SerializeField] private Color fillColor = new(0.055f, 0.435f, 0.718f); // #0E6FB7
    [SerializeField] private Color outlineColor = Color.black;
    [SerializeField] private int sortingOrder = 3;
    [Tooltip("선을 그릴 재질. 슬라임·UI 스프라이트와 같은 Sprite-Lit-Default")]
    [SerializeField] private Material material;

    private LineRenderer fill, ink;
    private readonly Vector3[] path = new Vector3[4];

    private void Awake()
    {
        var mat = material;
        ink = CreateLine("Outline", mat, outlineColor, thickness + outline * 2f, sortingOrder - 1);
        fill = CreateLine("Fill", mat, fillColor, thickness, sortingOrder);
    }

    private LineRenderer CreateLine(string name, Material mat, Color color, float width, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = mat;
        line.useWorldSpace = true;
        line.positionCount = path.Length;
        line.widthMultiplier = width;
        line.startColor = line.endColor = color;
        line.numCornerVertices = 8;
        line.numCapVertices = 8;
        line.alignment = LineAlignment.TransformZ;
        line.sortingOrder = order;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }

    private void LateUpdate()
    {
        // 안쪽 면: 왼쪽 벽은 로컬 +x, 오른쪽 벽은 로컬 -x, 바닥은 로컬 +y
        InnerEdge(leftWall, 1f, out var lTop, out var lBottom);
        InnerEdge(rightWall, -1f, out var rTop, out var rBottom);
        Vector2 floorTop = floor.transform.TransformPoint(floor.offset + Vector2.up * floor.size.y * 0.5f);

        // 벽 안쪽 면과 바닥 윗면이 만나는 점이 안쪽 모서리다
        Vector2 lCorner = AtY(lTop, lBottom, floorTop.y);
        Vector2 rCorner = AtY(rTop, rBottom, floorTop.y);

        // 선의 중심을 안쪽 면에서 바깥쪽으로 반 두께만큼 옮긴다
        float d = thickness * 0.5f;
        Vector2 nL = Outward(lTop, lCorner), nB = Vector2.down, nR = Outward(rCorner, rTop);
        path[0] = lTop + nL * d;
        path[1] = Meet(lTop + nL * d, lCorner + nL * d, lCorner + nB * d, rCorner + nB * d);
        path[2] = Meet(lCorner + nB * d, rCorner + nB * d, rCorner + nR * d, rTop + nR * d);
        path[3] = rTop + nR * d;

        fill.SetPositions(path);
        ink.SetPositions(path);
    }

    private static void InnerEdge(BoxCollider2D box, float side, out Vector2 top, out Vector2 bottom)
    {
        Vector2 half = box.size * 0.5f;
        top = box.transform.TransformPoint(box.offset + new Vector2(half.x * side, half.y));
        bottom = box.transform.TransformPoint(box.offset + new Vector2(half.x * side, -half.y));
    }

    private static Vector2 AtY(Vector2 a, Vector2 b, float y)
    {
        float t = Mathf.Approximately(a.y, b.y) ? 1f : (y - a.y) / (b.y - a.y);
        return Vector2.LerpUnclamped(a, b, t);
    }

    // a→b 진행 방향의 오른쪽 법선. 경로가 바구니 안쪽을 왼쪽에 두고 돌기 때문에 바깥쪽이 된다
    private static Vector2 Outward(Vector2 a, Vector2 b)
    {
        Vector2 dir = (b - a).normalized;
        return new Vector2(dir.y, -dir.x);
    }

    private static Vector2 Meet(Vector2 a1, Vector2 a2, Vector2 b1, Vector2 b2)
    {
        Vector2 r = a2 - a1, s = b2 - b1;
        float den = r.x * s.y - r.y * s.x;
        if (Mathf.Abs(den) < 1e-6f) return a2;
        float t = ((b1.x - a1.x) * s.y - (b1.y - a1.y) * s.x) / den;
        return a1 + r * t;
    }
}
