using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 슬라임을 주변 모양에 맞춰 자유롭게 퍼지는 말랑한 몸체로 만든다(콜라이더와 외형이 같은 모양).
/// 둘레 꼭짓점마다 중심에서의 반지름을 따로 정한다.
/// - 이웃 슬라임 쪽: 두 슬라임이 같은 경계선(기준 반지름으로 나눈 선)을 넘지 않게 들어간다. 양쪽이 같은 선을 쓰므로 서로 파고들어 밀쳐 내지 않는다.
/// - 컨테이너 쪽: 벽·바닥까지의 거리를 넘지 않는다.
/// - 부딪힘·눌림: 접점 쪽 꼭짓점을 안으로 눌러 그쪽이 평평해진다(빠르게 퍼지고 천천히 돌아온다).
/// - 면적 유지: 들어간 만큼 막히지 않은 쪽 꼭짓점이 부풀어 원래 면적을 지킨다.
/// 판정(드롭 범위·게임오버)은 Piece.Radius의 원을 쓰므로 변형의 영향을 받지 않는다.
/// </summary>
[RequireComponent(typeof(Piece))]
public class SlimeDeform : MonoBehaviour
{
    [Tooltip("부딪힘·눌림으로 접점 쪽이 들어가는 최대 비율(기준 반지름 대비)")]
    [SerializeField, Range(0f, 0.6f)] private float maxSquash = 0.4f;
    [Tooltip("부딪힐 때 법선 방향 상대 속도 1m/s당 들어가는 비율")]
    [SerializeField, Min(0f)] private float impactSquashPerSpeed = 0.08f;
    [Tooltip("이 속도(m/s) 미만의 부딪힘은 무시한다. 쌓인 더미의 미세한 접촉으로 떨리지 않게")]
    [SerializeField, Min(0f)] private float minImpactSpeed = 0.3f;
    [Tooltip("받는 접촉 힘이 자기 무게 1배일 때 접점 쪽이 들어가는 비율(눌림). 바닥에 혼자 놓였을 때 이만큼 평평해진다")]
    [SerializeField, Min(0f)] private float squashPerWeight = 0.1f;
    [Tooltip("눌림으로 들어가는 비율의 상한")]
    [SerializeField, Range(0f, 0.6f)] private float maxPressureSquash = 0.25f;
    [Tooltip("눌려 들어갈 때의 시간 상수(초). 작을수록 철퍽 빠르게 퍼진다")]
    [SerializeField, Min(0.001f)] private float spreadTime = 0.06f;
    [Tooltip("눌린 곳이 원래대로 돌아올 때의 시간 상수(초). 클수록 끈적하게 천천히 모인다")]
    [SerializeField, Min(0.001f)] private float recoverTime = 0.8f;
    [Tooltip("접점에서 얼마나 넓게 평평해지는지. 클수록 접점 바로 앞만 들어간다")]
    [SerializeField, Min(1f)] private float contactSharpness = 4f;
    [Tooltip("막히지 않은 쪽이 부풀 때의 시간 상수(초). 들어갈 때는 즉시 들어간다")]
    [SerializeField, Min(0.001f)] private float growTime = 0.15f;
    [Tooltip("꼭짓점 반지름의 최소·최대(기준 반지름 대비)")]
    [SerializeField] private Vector2 radiusRange = new(0.35f, 1.8f);
    [Tooltip("이웃 꼭짓점과 평균내는 정도. 모양이 뾰족해지지 않게 한다")]
    [SerializeField, Range(0f, 1f)] private float smoothing = 0.5f;
    [Tooltip("받쳐져 있을 때 자기 무게로 늘어지는 정도. 위쪽이 낮아지고 아래·옆으로 퍼져 바닥·벽·이웃 경계를 채운다")]
    [SerializeField, Range(0f, 0.9f)] private float sag = 0.4f;
    [Tooltip("닿기 시작/떨어진 뒤 늘어짐이 켜지고 꺼지는 시간 상수(초)")]
    [SerializeField, Min(0.001f)] private float sagTime = 0.25f;

    private float support;          // 0 = 공중(둥글게), 1 = 받쳐져 있음(늘어짐)
    private bool touchedThisStep;
    private float[] weights;

    private Piece piece;
    private Transform body;
    private PolygonCollider2D shapeCollider;
    private int n;
    private float baseRadius;
    private float targetArea;

    private Vector2[] dirs;      // 꼭짓점 방향(월드, 고정)
    private float[] radii;       // 현재 꼭짓점 반지름
    private float[] squash;      // 꼭짓점별 눌림 비율
    private float[] latch;       // 꼭짓점별 부딪힘 목표 (도달하면 0으로)
    private float[] caps;
    private float[] work;
    private Vector2[] points;

    // 직전 물리 스텝의 충돌 콜백에서 모은 접점 (중심→접점 방향, 눌림 비율, 부딪힘 여부)
    private readonly List<(Vector2 dir, float amount, bool impact)> contacts = new();

    private static readonly Collider2D[] overlapBuffer = new Collider2D[64];
    private static readonly RaycastHit2D[] rayBuffer = new RaycastHit2D[16];
    private readonly List<Piece> neighbors = new();

    private Mesh mesh;
    private Vector3[] meshVertices;

    private void Awake()
    {
        piece = GetComponent<Piece>();
        body = piece.Body;
        shapeCollider = piece.BodyCollider;
        n = piece.ColliderSegments;
        baseRadius = piece.Radius;

        dirs = new Vector2[n];
        radii = new float[n];
        squash = new float[n];
        latch = new float[n];
        caps = new float[n];
        work = new float[n];
        weights = new float[n];
        points = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            dirs[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            radii[i] = baseRadius;
        }
        targetArea = Area(radii);

        body.localScale = Vector3.one;
        BuildMesh();
    }

    private void OnCollisionEnter2D(Collision2D collision) => Accumulate(collision, true);
    private void OnCollisionStay2D(Collision2D collision) => Accumulate(collision, false);

    private void Accumulate(Collision2D collision, bool entering)
    {
        touchedThisStep = true;
        var rb = piece.Rigidbody;
        float weight = rb.mass * Physics2D.gravity.magnitude * Mathf.Max(rb.gravityScale, 0.0001f);
        float dt = Time.fixedDeltaTime;
        for (int i = 0; i < collision.contactCount; i++)
        {
            var c = collision.GetContact(i);
            Vector2 dir = c.point - rb.position;
            if (dir.sqrMagnitude < 1e-8f) continue;
            dir.Normalize();

            if (entering)
            {
                float speed = Mathf.Abs(Vector2.Dot(collision.relativeVelocity, c.normal));
                if (speed >= minImpactSpeed)
                {
                    contacts.Add((dir, Mathf.Min(speed * impactSquashPerSpeed, maxSquash), true));
                    continue;
                }
            }
            float force = c.normalImpulse / dt;
            if (force > 0f)
                contacts.Add((dir, Mathf.Min(force / weight * squashPerWeight, maxPressureSquash), false));
        }
    }

    private void FixedUpdate()
    {
        // FixedUpdate는 물리 시뮬레이션 전에 돌므로, 모인 접점은 직전 스텝의 충돌 결과다
        float dt = Time.fixedDeltaTime;
        UpdateSquash(dt);
        // 잠든(멈춘) 물체는 충돌 콜백이 오지 않으므로 받쳐짐 상태를 그대로 둔다
        if (!piece.Rigidbody.IsSleeping())
            support = Mathf.Lerp(support, touchedThisStep ? 1f : 0f, 1f - Mathf.Exp(-dt / sagTime));
        touchedThisStep = false;
        contacts.Clear();

        Vector2 center = piece.Rigidbody.position;
        ComputeCaps(center);
        SolveShape();

        // 들어갈 때는 즉시(이웃·벽을 파고들어 밀치지 않게), 부풀 때는 천천히
        float grow = 1f - Mathf.Exp(-dt / growTime);
        for (int i = 0; i < n; i++)
            radii[i] = work[i] < radii[i] ? work[i] : Mathf.Lerp(radii[i], work[i], grow);

        Apply();
    }

    /// <summary>접점 쪽 꼭짓점의 눌림 비율을 진행한다. 부딪힘은 목표까지 빠르게 퍼진 뒤 천천히 돌아온다.</summary>
    private void UpdateSquash(float dt)
    {
        float spread = 1f - Mathf.Exp(-dt / spreadTime);
        float recover = 1f - Mathf.Exp(-dt / recoverTime);
        for (int i = 0; i < n; i++)
        {
            float pressure = 0f;
            foreach (var c in contacts)
            {
                float facing = Vector2.Dot(dirs[i], c.dir);
                if (facing <= 0f) continue;
                float amount = c.amount * Mathf.Pow(facing, contactSharpness);
                if (c.impact) latch[i] = Mathf.Max(latch[i], amount);
                else pressure = Mathf.Max(pressure, amount);
            }

            float target = Mathf.Max(pressure, latch[i]);
            squash[i] = Mathf.Lerp(squash[i], target, target > squash[i] ? spread : recover);
            if (latch[i] > 0f && squash[i] >= latch[i] * 0.95f) latch[i] = 0f;
        }
    }

    /// <summary>꼭짓점마다 넘으면 안 되는 반지름: 눌림, 이웃 슬라임과의 경계선, 컨테이너까지의 거리.</summary>
    private void ComputeCaps(Vector2 center)
    {
        // 눌림: 눌린 꼭짓점은 기준 반지름 × (1 - 눌림)까지, 안 눌린 꼭짓점은 최대까지 부풀 수 있다
        // (눌림 0 근처에서 상한이 갑자기 바뀌지 않도록 눌림 0~0.02 구간에서 이어 준다)
        float maxR = baseRadius * radiusRange.y;
        for (int i = 0; i < n; i++)
        {
            float pressed = baseRadius * (1f - squash[i]);
            caps[i] = Mathf.Lerp(maxR, pressed, Mathf.Clamp01(squash[i] / 0.02f));
        }

        // 이웃 슬라임: 기준 반지름으로 나눈 경계선(radical line)을 양쪽이 같이 쓴다
        neighbors.Clear();
        var filter = ContactFilter2D.noFilter;
        filter.useTriggers = false;
        int count = Physics2D.OverlapCircle(center, maxR + 3.5f, filter, overlapBuffer);
        for (int k = 0; k < count; k++)
        {
            var rb = overlapBuffer[k].attachedRigidbody;
            if (rb == null || rb == piece.Rigidbody || !rb.simulated) continue;
            if (!rb.TryGetComponent(out Piece other) || other.IsMerging || neighbors.Contains(other)) continue;
            neighbors.Add(other);
        }
        foreach (var other in neighbors)
        {
            Vector2 toOther = other.Rigidbody.position - center;
            float d = toOther.magnitude;
            if (d < 1e-4f) continue;
            Vector2 nrm = toOther / d;
            float x = (d * d + baseRadius * baseRadius - other.Radius * other.Radius) / (2f * d);
            for (int i = 0; i < n; i++)
            {
                float dn = Vector2.Dot(dirs[i], nrm);
                if (dn <= 1e-3f) continue;
                caps[i] = Mathf.Min(caps[i], Mathf.Max(x, 0f) / dn);
            }
        }

        // 컨테이너(슬라임이 아닌 콜라이더)까지의 거리
        for (int i = 0; i < n; i++)
        {
            int hits = Physics2D.Raycast(center, dirs[i], filter, rayBuffer, caps[i]);
            for (int h = 0; h < hits; h++)
            {
                var col = rayBuffer[h].collider;
                var rb = col.attachedRigidbody;
                if (rb != null && rb.TryGetComponent(out Piece _)) continue;
                caps[i] = Mathf.Min(caps[i], rayBuffer[h].distance);
            }
        }

        // 아무리 눌려도 이 이하로는 줄지 않는다
        float minR = baseRadius * radiusRange.x;
        for (int i = 0; i < n; i++) caps[i] = Mathf.Max(caps[i], minR);
    }

    /// <summary>상한 안에서 원래 면적을 지키도록 막히지 않은 꼭짓점을 부풀린다.</summary>
    private void SolveShape()
    {
        // 늘어짐: 받쳐져 있으면 위쪽은 낮아지고 아래·옆쪽이 퍼지려 한다 (꼭짓점별 선호 반지름 비율)
        float s = sag * support;
        for (int i = 0; i < n; i++) weights[i] = Mathf.Max(0.2f, 1f - s * dirs[i].y);

        // 선호 비율 × k 를 상한으로 자른 모양의 면적이 원래 면적이 되는 k를 찾는다
        float lo = 0.2f, hi = 4f;
        for (int iter = 0; iter < 14; iter++)
        {
            float k = (lo + hi) * 0.5f;
            for (int i = 0; i < n; i++) work[i] = Mathf.Min(baseRadius * weights[i] * k, caps[i]);
            if (Area(work) < targetArea) lo = k; else hi = k;
        }
        for (int i = 0; i < n; i++) work[i] = Mathf.Min(baseRadius * weights[i] * hi, caps[i]);

        // 모양이 뾰족해지지 않게 이웃과 평균 (상한은 넘지 않음)
        if (smoothing > 0f)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < n; i++)
                {
                    float avg = (work[(i + n - 1) % n] + work[i] + work[(i + 1) % n]) / 3f;
                    points[i].x = Mathf.Min(Mathf.Lerp(work[i], avg, smoothing), caps[i]);
                }
                for (int i = 0; i < n; i++) work[i] = points[i].x;
            }
        }
    }

    private float Area(float[] r)
    {
        float s = 0f;
        for (int i = 0; i < n; i++) s += r[i] * r[(i + 1) % n];
        return 0.5f * Mathf.Sin(Mathf.PI * 2f / n) * s;
    }

    /// <summary>콜라이더와 메시에 같은 모양을 넣는다. Body는 회전 없이 월드 축에 맞춘다.</summary>
    private void Apply()
    {
        body.rotation = Quaternion.identity;
        for (int i = 0; i < n; i++) points[i] = dirs[i] * radii[i];
        shapeCollider.SetPath(0, points);

        for (int i = 0; i < n; i++) meshVertices[i + 1] = points[i];
        mesh.vertices = meshVertices;
        mesh.RecalculateBounds();
    }

    /// <summary>Visual의 스프라이트를 같은 모양의 메시로 바꿔 그린다. 스프라이트는 중심에서 방사형으로 늘어난다.</summary>
    private void BuildMesh()
    {
        var sr = piece.Visual.GetComponentInChildren<SpriteRenderer>();
        var go = new GameObject("Blob");
        go.transform.SetParent(body, false);
        var mf = go.AddComponent<MeshFilter>();
        var mr = go.AddComponent<MeshRenderer>();

        mesh = new Mesh { name = "SlimeBlob" };
        mesh.MarkDynamic();
        meshVertices = new Vector3[n + 1];
        var uvs = new Vector2[n + 1];
        var colors = new Color[n + 1];
        var tris = new int[n * 3];

        Vector2 uvCenter = new(0.5f, 0.5f);
        Vector2 uvHalf = new(0.5f, 0.5f);
        if (sr != null && sr.sprite != null)
        {
            var tex = sr.sprite.texture;
            var rect = sr.sprite.textureRect;
            uvCenter = new Vector2(rect.center.x / tex.width, rect.center.y / tex.height);
            uvHalf = new Vector2(rect.width * 0.5f / tex.width, rect.height * 0.5f / tex.height);
        }
        // SpriteRenderer는 색을 색 공간(Linear)에 맞게 변환해 넘기지만 메시 정점 색은 그대로 쓰이므로 직접 변환한다
        Color color = sr != null ? sr.color : Color.white;
        if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;

        uvs[0] = uvCenter;
        colors[0] = color;
        for (int i = 0; i < n; i++)
        {
            meshVertices[i + 1] = dirs[i] * baseRadius;
            uvs[i + 1] = uvCenter + Vector2.Scale(dirs[i], uvHalf) * 0.98f;
            colors[i + 1] = color;
            tris[i * 3] = 0;
            tris[i * 3 + 1] = (i + 1) % n + 1;
            tris[i * 3 + 2] = i + 1;
        }
        mesh.vertices = meshVertices;
        mesh.uv = uvs;
        mesh.colors = colors;
        mesh.triangles = tris;
        mesh.RecalculateBounds();
        mf.sharedMesh = mesh;

        if (sr != null)
        {
            mr.sharedMaterial = sr.sharedMaterial;
            mr.sortingLayerID = sr.sortingLayerID;
            mr.sortingOrder = sr.sortingOrder;
            if (sr.sprite != null)
            {
                var block = new MaterialPropertyBlock();
                block.SetTexture("_MainTex", sr.sprite.texture);
                mr.SetPropertyBlock(block);
            }
            sr.enabled = false;
        }
    }

    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }
}
