using UnityEngine;

/// <summary>
/// 컨테이너 확장 중 컨테이너 아래쪽에서 큰 공사 연기가 피어올라 컨테이너 전체를 덮는다. 끝날 때 한 번 더 크게 터뜨린다.
/// 파티클 시스템 하나에 Emit으로 내보낸다. 충돌면과 무관한 그림이라 슬라임에는 영향이 없다.
/// </summary>
public class ExpandDust : MonoBehaviour
{
    [Tooltip("비워 두면 씬에서 찾는다")]
    [SerializeField] private ContainerExpander expander;
    [SerializeField] private Material particleMaterial;
    [SerializeField] private Sprite particleSprite;

    [Header("연기")]
    [Tooltip("확장 중 초당 나오는 연기 수")]
    [SerializeField, Min(0f)] private float smokeRate = 28f;
    [Tooltip("확장이 끝날 때 한 번에 나오는 연기 수")]
    [SerializeField, Min(0)] private int smokeBurst = 22;
    [Tooltip("바닥 양쪽으로 더 넓게 퍼지는 거리(월드 단위). 벽 아래까지 덮는다")]
    [SerializeField, Min(0f)] private float sideMargin = 2f;
    [Tooltip("연기 지름 범위(월드 단위)")]
    [SerializeField] private Vector2 smokeSize = new(2.5f, 4.5f);
    [Tooltip("위로 올라가는 속도(m/s). 수명 동안 컨테이너 높이(약 7)를 넘게")]
    [SerializeField, Min(0f)] private float riseSpeed = 5.5f;
    [Tooltip("좌우로 퍼지는 속도(m/s)")]
    [SerializeField, Min(0f)] private float sideSpeed = 1.5f;
    [SerializeField, Min(0.05f)] private float smokeLifetime = 1.5f;
    [Tooltip("연기 색. 파티클마다 무작위로 고른다 (아트 가이드 팔레트의 회색·모눈색·흰색)")]
    [SerializeField] private Color[] colors =
    {
        new(0xC9 / 255f, 0xC9 / 255f, 0xC9 / 255f, 0.3f),
        new(0xD8 / 255f, 0xD8 / 255f, 0xD8 / 255f, 0.3f),
        new(1f, 1f, 1f, 0.35f),
    };
    [Tooltip("슬라임과 머지 파티클(5) 위에 그려 컨테이너를 덮는다")]
    [SerializeField] private int smokeSortingOrder = 6;

    private ParticleSystem particles;
    private float carry;
    // 기본 컨테이너의 바닥 아랫면~벽 위 끝 높이. 세로 확장 뒤에는 그만큼 더 높이 솟게 한다
    private float baseSpan;

    private void Awake()
    {
        if (expander == null) expander = FindFirstObjectByType<ContainerExpander>();
        particles = CreateParticleSystem();
    }

    private void Start()
    {
        if (expander != null && expander.Floor != null) baseSpan = Span();
    }

    private float Span() => expander.TopY - expander.Floor.bounds.min.y;

    private void OnEnable()
    {
        if (expander != null) expander.Finished += OnFinished;
    }

    private void OnDisable()
    {
        if (expander != null) expander.Finished -= OnFinished;
    }

    private void Update()
    {
        if (expander == null || !expander.Active) { carry = 0f; return; }
        carry += smokeRate * Time.deltaTime;
        int count = Mathf.FloorToInt(carry);
        carry -= count;
        for (int i = 0; i < count; i++) Emit(1f);
    }

    private void OnFinished()
    {
        for (int i = 0; i < smokeBurst; i++) Emit(1.3f);
    }

    /// <summary>바닥 아랫면을 따라 무작위 위치에서 위로 피어오르는 연기 하나.</summary>
    private void Emit(float strength)
    {
        var floor = expander.Floor;
        if (floor == null) return;
        Bounds b = floor.bounds;
        float x = Random.Range(b.min.x - sideMargin, b.max.x + sideMargin);
        // 가운데서 멀수록 바깥으로 퍼진다
        float side = b.extents.x > 0f ? Mathf.Clamp((x - b.center.x) / (b.extents.x + sideMargin), -1f, 1f) : 0f;
        float lift = baseSpan > 0f ? Mathf.Max(1f, Span() / baseSpan) : 1f;
        var p = new ParticleSystem.EmitParams
        {
            applyShapeToPosition = false,
            position = new Vector2(x, b.min.y + Random.Range(-0.3f, 0.3f)),
            velocity = new Vector2(side * sideSpeed * Random.Range(0.5f, 1.2f), riseSpeed * lift * strength * Random.Range(0.6f, 1f)),
            startSize = Random.Range(smokeSize.x, smokeSize.y) * strength,
            startLifetime = smokeLifetime * Random.Range(0.75f, 1f),
            startColor = colors.Length > 0 ? colors[Random.Range(0, colors.Length)] : Color.white,
            rotation = Random.Range(0f, 360f),
        };
        particles.Emit(p, 1);
    }

    private ParticleSystem CreateParticleSystem()
    {
        var go = new GameObject("ExpandSmokeParticles");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 1000;

        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;

        // 처음엔 빠르게 솟고 위에서 느려지며 머문다
        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 100f;
        limit.drag = 0.8f;

        // 뭉게뭉게 커지면서 흐려진다
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(0.35f, 1f), new Keyframe(1f, 1.4f)));

        var color = ps.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.6f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;

        if (particleSprite != null)
        {
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            sheet.AddSprite(particleSprite);
        }

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        if (particleMaterial != null) renderer.sharedMaterial = particleMaterial;
        renderer.sortingOrder = smokeSortingOrder;

        ps.Play();
        return ps;
    }
}
