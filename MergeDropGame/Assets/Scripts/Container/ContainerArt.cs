using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 벽·바닥 콜라이더를 따라 바구니 그림을 매 프레임 메시로 그린다. 가로·세로 확장과 흔들기 중에도 충돌면을 따라가고
/// 벽과 바닥이 만나는 모서리가 끊기지 않는다.
/// 모양은 원본 SVG(Source~/Container)와 같다: 둥근 끝·이음의 검은 외곽선 위에 파란 몸체, 양 위 끝과 왼쪽 아래에 흰 하이라이트.
/// 오브젝트는 바닥(Floor)의 자식이어야 한다.
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class ContainerArt : MonoBehaviour
{
    // 원본 SVG는 192px = 1유닛
    private const float Px = 1f / 192f;

    [SerializeField] private BoxCollider2D leftWall;
    [SerializeField] private BoxCollider2D rightWall;
    [SerializeField] private BoxCollider2D floor;
    [Tooltip("정점 색을 쓰는 스프라이트 머티리얼 (Sprite-Unlit-Default)")]
    [SerializeField] private Material material;
    [SerializeField] private int sortingOrder = 3;
    [SerializeField] private Color outlineColor = Color.black;
    [SerializeField] private Color bodyColor = new(0x0E / 255f, 0x6F / 255f, 0xB7 / 255f);
    [SerializeField] private Color highlightColor = Color.white;
    [Tooltip("가장자리를 부드럽게 하는 폭(월드 단위). 화면에서 약 1px")]
    [SerializeField, Min(0f)] private float feather = 0.015f;

    private const float OutlineWidth = 188.16f * Px;
    private const float BodyWidth = 150.16f * Px;
    private const float HighlightWidth = 14f * Px;
    private const int CircleSegments = 40;

    private Mesh mesh;
    private readonly List<Vector3> verts = new();
    private readonly List<Color> colors = new();
    private readonly List<int> tris = new();
    private readonly Vector2[] line = new Vector2[4];
    private readonly Vector2[] curve = new Vector2[13];

    // 에디터(플레이 전)에서도 그려서 씬·게임 뷰에 컨테이너가 보이게 한다. 메시는 저장하지 않는다
    private void OnEnable()
    {
        if (mesh == null)
        {
            mesh = new Mesh { name = "ContainerArt", hideFlags = HideFlags.HideAndDontSave };
            mesh.MarkDynamic();
        }
        GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = GetComponent<MeshRenderer>();
        if (material != null && r.sharedMaterial != material) r.sharedMaterial = material;
        if (r.sortingOrder != sortingOrder) r.sortingOrder = sortingOrder;
        Rebuild();
    }

    private void OnDisable()
    {
        if (mesh == null) return;
        if (Application.isPlaying) Destroy(mesh);
        else DestroyImmediate(mesh);
        mesh = null;
    }

    private void LateUpdate() => Rebuild();

    private void Rebuild()
    {
        if (mesh == null || leftWall == null || rightWall == null || floor == null) return;
        // 보간된 Transform 기준으로 그려 물리 스텝 사이에도 부드럽게 따라간다
        Vector2 interior = (Center(leftWall) + Center(rightWall)) * 0.5f;
        float half = OutlineWidth * 0.5f;
        ArtLine(floor, false, interior, half, out var floorP, out var floorDir);
        ArtLine(leftWall, true, interior, half, out var leftP, out var leftDir);
        ArtLine(rightWall, true, interior, half, out var rightP, out var rightDir);

        line[0] = WallTop(leftWall, leftP, leftDir);
        line[1] = Intersect(leftP, leftDir, floorP, floorDir);
        line[2] = Intersect(rightP, rightDir, floorP, floorDir);
        line[3] = WallTop(rightWall, rightP, rightDir);
        for (int i = 0; i < line.Length; i++) line[i] = transform.InverseTransformPoint(line[i]);

        verts.Clear(); colors.Clear(); tris.Clear();
        Stroke(line, line.Length, OutlineWidth, outlineColor);
        Stroke(line, line.Length, BodyWidth, bodyColor);
        // 양 위 끝의 하이라이트는 같은 모양(SVG에서 좌우 반전 없음)
        Highlight(line[0], new(-51, 9), new(-44, 43), new(-10, 50), new(10, 51), 6.5f);
        Highlight(line[3], new(-51, 9), new(-44, 43), new(-10, 50), new(10, 51), 6.5f);
        Highlight(line[1], new(-57, -5), new(-50, -49), new(-10, -49), new(10, -49), 6f);

        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetColors(colors);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
    }

    private static Vector2 Center(BoxCollider2D box) => box.transform.TransformPoint(box.offset);

    /// <summary>
    /// 상자의 안쪽 면에서 바깥으로 half만큼 물러난 선(그림 선의 중심선). 그림의 안쪽 경계가 충돌면과 일치한다.
    /// </summary>
    private static void ArtLine(BoxCollider2D box, bool thicknessAlongX, Vector2 interior, float half, out Vector2 point, out Vector2 dir)
    {
        Vector2 c = Center(box);
        Vector2 n = thicknessAlongX ? box.transform.right : box.transform.up;
        if (Vector2.Dot(interior - c, n) < 0f) n = -n;
        float halfThickness = (thicknessAlongX ? box.size.x : box.size.y) * 0.5f;
        point = c + n * (halfThickness - half);
        dir = thicknessAlongX ? box.transform.up : box.transform.right;
    }

    private static Vector2 WallTop(BoxCollider2D wall, Vector2 p, Vector2 dir)
    {
        if (dir.y < 0f) dir = -dir;
        Vector2 top = Center(wall) + dir * (wall.size.y * 0.5f);
        return p + dir * Vector2.Dot(top - p, dir);
    }

    private static Vector2 Intersect(Vector2 p1, Vector2 d1, Vector2 p2, Vector2 d2)
    {
        float cross = d1.x * d2.y - d1.y * d2.x;
        if (Mathf.Abs(cross) < 1e-5f) return p1;
        Vector2 diff = p2 - p1;
        float t = (diff.x * d2.y - diff.y * d2.x) / cross;
        return p1 + d1 * t;
    }

    /// <summary>SVG 픽셀 좌표(위가 +y)로 적은 흰 곡선과 점을 기준점 옆에 그린다.</summary>
    private void Highlight(Vector2 origin, Vector2 a, Vector2 control, Vector2 b, Vector2 dot, float dotRadius)
    {
        for (int i = 0; i < curve.Length; i++)
        {
            float t = i / (curve.Length - 1f);
            Vector2 q = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * control + t * t * b;
            curve[i] = origin + q * Px;
        }
        Stroke(curve, curve.Length, HighlightWidth, highlightColor);
        Disc(origin + dot * Px, dotRadius * Px, highlightColor);
    }

    /// <summary>둥근 끝·둥근 이음의 선. 선분마다 사각형, 꼭짓점마다 원을 그려 합친다.</summary>
    private void Stroke(Vector2[] points, int count, float width, Color color)
    {
        float r = width * 0.5f;
        for (int i = 0; i < count - 1; i++) Segment(points[i], points[i + 1], r, color);
        for (int i = 0; i < count; i++) Disc(points[i], r, color);
    }

    private void Segment(Vector2 a, Vector2 b, float r, Color color)
    {
        Vector2 d = b - a;
        if (d.sqrMagnitude < 1e-10f) return;
        Vector2 n = new Vector2(-d.y, d.x).normalized;
        float inner = Mathf.Max(0f, r - feather * 0.5f);
        float outer = r + feather * 0.5f;
        Color clear = new(color.r, color.g, color.b, 0f);

        int s = verts.Count;
        // 바깥 가장자리(투명) - 안쪽 가장자리 - 안쪽 가장자리 - 바깥 가장자리(투명)
        AddVertex(a + n * outer, clear); AddVertex(b + n * outer, clear);
        AddVertex(a + n * inner, color); AddVertex(b + n * inner, color);
        AddVertex(a - n * inner, color); AddVertex(b - n * inner, color);
        AddVertex(a - n * outer, clear); AddVertex(b - n * outer, clear);
        for (int k = 0; k < 3; k++)
        {
            int i0 = s + k * 2;
            Quad(i0, i0 + 1, i0 + 3, i0 + 2);
        }
    }

    private void Disc(Vector2 c, float r, Color color)
    {
        float inner = Mathf.Max(0f, r - feather * 0.5f);
        float outer = r + feather * 0.5f;
        Color clear = new(color.r, color.g, color.b, 0f);

        int center = verts.Count;
        AddVertex(c, color);
        int ring = verts.Count;
        for (int i = 0; i < CircleSegments; i++)
        {
            float a = i * Mathf.PI * 2f / CircleSegments;
            Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
            AddVertex(c + dir * inner, color);
            AddVertex(c + dir * outer, clear);
        }
        for (int i = 0; i < CircleSegments; i++)
        {
            int cur = ring + i * 2;
            int next = ring + (i + 1) % CircleSegments * 2;
            tris.Add(center); tris.Add(next); tris.Add(cur);
            Quad(cur, next, next + 1, cur + 1);
        }
    }

    private void AddVertex(Vector2 p, Color c)
    {
        verts.Add(p);
        // 정점 색은 감마 보정 없이 쓰이므로 선형 색 공간에서는 직접 바꿔 넣어야 팔레트 색이 그대로 나온다
        colors.Add(QualitySettings.activeColorSpace == ColorSpace.Linear ? c.linear : c);
    }

    private void Quad(int a, int b, int c, int d)
    {
        tris.Add(a); tris.Add(b); tris.Add(c);
        tris.Add(a); tris.Add(c); tris.Add(d);
    }
}
