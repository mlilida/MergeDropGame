using System.Collections.Generic;
using UnityEngine;

/// <summary>접촉면의 하중과 착지 충격으로 몸체를 누르고, 외형만 살짝 부풀린다.</summary>
[RequireComponent(typeof(Piece))]
public class SlimeDeform : MonoBehaviour
{
    [Header("무게")]
    [Tooltip("무게로 들어가는 최대 비율(기준 반지름 대비)")]
    [SerializeField, Range(0f, 0.5f)] private float maxPress = 0.3f;
    [Tooltip("받는 접촉 힘이 자기 무게 1배일 때 들어가는 비율. 바닥에 혼자 놓였을 때 이만큼 평평해진다")]
    [SerializeField, Min(0f)] private float pressPerWeight = 0.12f;
    [Tooltip("무게로 눌릴 때의 시간 상수(초). 쌓일수록 이 속도로 점점 눌린다")]
    [SerializeField, Min(0.001f)] private float pressTime = 0.3f;
    [Tooltip("원래대로 돌아올 때의 시간 상수(초)")]
    [SerializeField, Min(0.001f)] private float recoverTime = 0.3f;

    [Header("착지")]
    [Tooltip("부딪히는 속도 1m/s당 늘어나는 무게 배수. 10m/s로 떨어지면 무게 1 + 10 × 이 값 배로 눌린다")]
    [SerializeField, Min(0f)] private float impactWeightPerSpeed = 0.3f;
    [Tooltip("이 속도(m/s) 미만의 부딪힘은 착지로 치지 않는다. 쌓인 더미의 작은 흔들림으로 찌그러지지 않게")]
    [SerializeField, Min(0f)] private float minImpactSpeed = 1f;
    [Tooltip("착지로 들어가는 최대 비율(기준 반지름 대비)")]
    [SerializeField, Range(0f, 0.6f)] private float maxImpactPress = 0.45f;
    [Tooltip("착지로 찌그러진 모양이 무게만큼으로 돌아오는 시간 상수(초)")]
    [SerializeField, Min(0.001f)] private float impactRecoverTime = 0.2f;

    private Piece piece;
    private PolygonCollider2D shapeCollider;
    private int n;
    private float baseRadius;

    private Vector2[] dirs;     // 꼭짓점 방향(슬라임 로컬)
    private float[] press;      // 꼭짓점별 무게 눌림 비율
    private float[] impact;     // 꼭짓점별 착지 눌림 비율 (한 번 들어갔다가 줄어듦)
    private Vector2[] points;

    // 직전 물리 스텝의 충돌 콜백에서 모은 접점 (로컬 바깥 법선, 눌림 비율, 착지 여부)
    private readonly List<(Vector2 dir, float amount, bool isImpact)> contacts = new();

    [Tooltip("10단계 이상에서만 쓰는 미리보기용 발광 마스크. 색과 알파(세기)를 플레이 중 발광에도 쓴다")]
    [SerializeField] private SpriteRenderer glow;
    [Tooltip("몸체 윤곽 바깥으로 빛이 퍼지는 폭(기준 반지름 대비). 단계가 클수록 크게 둔다")]
    [SerializeField, Range(0f, 1f)] private float glowWidth = 0.16f;

    // 발광 마스크(링)에서 가장 밝은 반지름(텍스처 반폭 대비). 링의 모든 정점이 이 값을 샘플하고,
    // 밝기 변화는 아래 단면(정점 알파)으로 정한다.
    private const float glowPeakUV = 0.81f;
    // 링 단면: 몸체 윤곽에서 바깥 끝까지의 위치(폭 대비)와 그 위치의 세기. 윤곽 근처는 진하게 유지하고 바깥으로 흐려진다
    private static readonly float[] GlowStops = { 0f, 0.35f, 0.7f, 1f };
    private static readonly float[] GlowAlphas = { 1f, 0.8f, 0.35f, 0f };

    private Mesh mesh;
    private Vector3[] meshVertices;

    /// <summary>실제로 그려지는 몸체 메시(발광 포함)의 Transform. 콜라이더가 없어 연출용으로 스케일해도 된다.</summary>
    public Transform Blob { get; private set; }
    private Mesh glowMesh;
    private Vector3[] glowVertices;

    private void Awake()
    {
        piece = GetComponent<Piece>();
        shapeCollider = piece.BodyCollider;
        n = piece.ColliderSegments;
        baseRadius = piece.Radius;

        dirs = new Vector2[n];
        press = new float[n];
        impact = new float[n];
        points = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2f / n;
            dirs[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            points[i] = dirs[i] * baseRadius;
        }

        // 질량은 기준 원 면적 × 밀도로 고정한다. Use Auto Mass는 콜라이더 모양이 바뀔 때마다 질량을 다시 계산해 흔들린다
        var rb = GetComponent<Rigidbody2D>();
        rb.useAutoMass = false;
        rb.mass = shapeCollider.density * 0.5f * n * baseRadius * baseRadius * Mathf.Sin(Mathf.PI * 2f / n);

        piece.Body.localScale = Vector3.one;
        piece.Body.localRotation = Quaternion.identity;
        BuildMesh();
    }

    // 닿는 순간(Enter)은 부딪힌 속도로 착지 찌그러짐을, 계속 닿아 있는 동안(Stay)은 받는 힘으로 무게 찌그러짐을 정한다
    private void OnCollisionEnter2D(Collision2D collision) => Accumulate(collision, true);
    private void OnCollisionStay2D(Collision2D collision) => Accumulate(collision, false);

    private void Accumulate(Collision2D collision, bool entering)
    {
        var rb = piece.Rigidbody;
        // 여러 접점에서 받는 충격량을 합쳐 한 물체당 하나의 접촉면을 구한다.
        Vector2 normal = Vector2.zero;
        float impulse = 0f;
        for (int i = 0; i < collision.contactCount; i++)
        {
            var c = collision.GetContact(i);
            normal -= c.normal * c.normalImpulse;
            impulse += c.normalImpulse;
        }
        if (impulse <= 0f) return;

        normal.Normalize();
        Vector2 dir = Quaternion.Euler(0f, 0f, -rb.rotation) * normal;
        float speed = Mathf.Abs(Vector2.Dot(collision.relativeVelocity, normal));
        if (entering && speed >= minImpactSpeed)
        {
            float amount = (1f + speed * impactWeightPerSpeed) * pressPerWeight;
            contacts.Add((dir, Saturate(amount, maxImpactPress), true));
            return;
        }

        float weight = rb.mass * Physics2D.gravity.magnitude * Mathf.Abs(rb.gravityScale);
        float load = impulse / Mathf.Max(0.000001f, weight * Time.fixedDeltaTime);
        contacts.Add((dir, Saturate(load * pressPerWeight, maxPress), false));
    }

    private static float Saturate(float amount, float limit) =>
        limit > 0f ? limit * (1f - Mathf.Exp(-amount / limit)) : 0f;

    private void FixedUpdate()
    {
        bool sleeping = piece.Rigidbody.IsSleeping();
        if (sleeping && !HasImpact())
        {
            contacts.Clear();
            return;
        }

        float dt = Time.fixedDeltaTime;
        float toward = 1f - Mathf.Exp(-dt / pressTime);
        float back = 1f - Mathf.Exp(-dt / recoverTime);
        float decay = Mathf.Exp(-dt / impactRecoverTime);
        float lost = 0f;
        bool changed = false;
        for (int i = 0; i < n; i++)
        {
            float target = 0f;
            impact[i] *= decay;
            foreach (var c in contacts)
            {
                float facing = Vector2.Dot(dirs[i], c.dir);
                // 접촉 평면을 넘어간 부분만 깎아 둥근 윤곽을 남긴다.
                if (facing <= 1f - c.amount) continue;
                float depth = 1f - (1f - c.amount) / facing;
                if (c.isImpact) impact[i] = Mathf.Max(impact[i], depth);
                else target = Mathf.Max(target, depth);
            }

            // 바닥에 닿아 있는 동안에도 하중이 줄면 복원한다.
            if (!sleeping)
                press[i] = Mathf.Lerp(press[i], target, target > press[i] ? toward : back);
            float dent = Mathf.Max(press[i], impact[i]);
            lost += dent * (2f - dent);
            Vector2 point = dirs[i] * (baseRadius * (1f - dent));
            if ((points[i] - point).sqrMagnitude > baseRadius * baseRadius * 0.000001f)
                changed = true;
            meshVertices[i + 1] = point;
        }
        contacts.Clear();
        if (!changed) return;
        for (int i = 0; i < n; i++) points[i] = meshVertices[i + 1];
        shapeCollider.SetPath(0, points);

        // 외형만 팽창시켜 이웃을 다시 밀어내는 현상을 막는다.
        float bulge = Mathf.Min(0.08f, 0.55f * lost / n);
        for (int i = 0; i < n; i++)
        {
            float free = Mathf.Clamp01(1f - Mathf.Max(press[i], impact[i]) * 12f);
            meshVertices[i + 1] *= 1f + bulge * free;
        }
        mesh.vertices = meshVertices;
        mesh.RecalculateBounds();
        UpdateGlow();
    }

    private bool HasImpact()
    {
        foreach (float v in impact) if (v > 0.002f) return true;
        return false;
    }

    private MeshRenderer faceRenderer;
    private MaterialPropertyBlock faceProperties;
    private static readonly int GazeId = Shader.PropertyToID("_Gaze");

    private void LateUpdate()
    {
        if (faceRenderer == null) return;
        var target = piece.GazeTarget;
        Vector2 gaze = Vector2.zero;
        if (target != null && target != piece)
        {
            Vector3 local = faceRenderer.transform.InverseTransformPoint(target.transform.position);
            gaze = ((Vector2)local).normalized;
        }
        faceProperties.SetVector(GazeId, new Vector4(gaze.x, gaze.y, 0, 0));
        faceRenderer.SetPropertyBlock(faceProperties);
    }

    private void BuildMesh()
    {
        var sr = piece.Visual.GetComponentInChildren<SpriteRenderer>();
        var go = new GameObject("Blob");
        go.transform.SetParent(piece.Body, false);
        Blob = go.transform;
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
                faceRenderer = mr;
                faceProperties = block;
                mr.SetPropertyBlock(block);
            }
            sr.enabled = false;
            if (glow != null) BuildGlow(mr);
        }
    }

    // 몸체 윤곽에 붙은 링 메시. 안쪽 꼭짓점은 몸체 윤곽, 바깥 꼭짓점은 glowWidth만큼 바깥이라
    // 폭을 키워도 빛이 몸체에서 떨어지지 않고, 눌린 윤곽도 따라간다. 미리보기는 기존 SpriteRenderer를 사용한다.
    private void BuildGlow(MeshRenderer body)
    {
        glow.enabled = false;
        var halo = new GameObject("BlobGlow");
        halo.transform.SetParent(body.transform, false);

        int rings = GlowStops.Length;
        glowMesh = new Mesh { name = "SlimeGlow" };
        glowMesh.MarkDynamic();
        glowVertices = new Vector3[n * rings];
        var colors = new Color[n * rings];
        var uvs = new Vector2[n * rings];
        var tris = new int[n * (rings - 1) * 6];
        Color color = glow.color;
        if (QualitySettings.activeColorSpace == ColorSpace.Linear) color = color.linear;
        float alpha = color.a;
        var center = new Vector2(0.5f, 0.5f);
        int t = 0;
        for (int k = 0; k < rings; k++)
        {
            color.a = alpha * GlowAlphas[k];
            for (int i = 0; i < n; i++)
            {
                uvs[k * n + i] = center + dirs[i] * (0.5f * glowPeakUV);
                colors[k * n + i] = color;
                if (k == rings - 1) continue;
                int a = k * n + i, b = k * n + (i + 1) % n;
                tris[t++] = a; tris[t++] = b + n; tris[t++] = a + n;
                tris[t++] = a; tris[t++] = b; tris[t++] = b + n;
            }
        }
        // 색 배열은 정점 수가 정해진 뒤에 넣는다
        UpdateGlow();
        glowMesh.colors = colors;
        glowMesh.uv = uvs;
        glowMesh.triangles = tris;

        halo.AddComponent<MeshFilter>().sharedMesh = glowMesh;
        var renderer = halo.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = glow.sharedMaterial;
        renderer.sortingLayerID = body.sortingLayerID;
        renderer.sortingOrder = body.sortingOrder - 1;
        var block = new MaterialPropertyBlock();
        block.SetTexture("_MainTex", glow.sprite.texture);
        renderer.SetPropertyBlock(block);
    }

    private void UpdateGlow()
    {
        if (glowMesh == null) return;
        float width = baseRadius * glowWidth;
        for (int k = 0; k < GlowStops.Length; k++)
        {
            float d = width * GlowStops[k];
            for (int i = 0; i < n; i++)
                glowVertices[k * n + i] = meshVertices[i + 1] + (Vector3)(dirs[i] * d);
        }
        glowMesh.vertices = glowVertices;
        glowMesh.RecalculateBounds();
    }

    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
        if (glowMesh != null) Destroy(glowMesh);
    }
}
