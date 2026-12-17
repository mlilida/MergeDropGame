using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 머지 순간의 연출: 새 슬라임 외형 팝, 단계 색 파티클, "+점수" 팝업.
/// 파티클은 시스템 하나에 Emit으로, 팝업은 풀에서 꺼내 쓰므로 연쇄 머지에서도 오브젝트를 새로 만들지 않는다.
/// 모두 스케일된 시간으로 진행하므로 일시정지 중에는 멈춘다.
/// </summary>
public class MergeEffects : MonoBehaviour
{
    [SerializeField] private GameManager game;

    [Header("팝")]
    [Tooltip("새 슬라임 외형의 시작 배율. 콜라이더는 그대로 두고 그려지는 몸체만 키운다")]
    [SerializeField, Min(1f)] private float popScale = 1.2f;
    [SerializeField, Min(0.01f)] private float popDuration = 0.15f;

    [Header("파티클")]
    [SerializeField] private Material particleMaterial;
    [SerializeField] private Sprite particleSprite;
    [Tooltip("0단계 파티클 개수. 단계마다 countPerTier씩 늘어난다")]
    [SerializeField, Min(1)] private int baseCount = 10;
    [SerializeField, Min(0)] private int countPerTier = 3;
    [Tooltip("파티클 크기(새 슬라임 반지름 대비)")]
    [SerializeField, Min(0.01f)] private float sizePerRadius = 0.3f;
    [Tooltip("퍼지는 속도(새 슬라임 반지름 1당 m/s)")]
    [SerializeField, Min(0f)] private float speedPerRadius = 3.5f;
    [SerializeField, Min(0.05f)] private float particleLifetime = 0.5f;
    [SerializeField] private int particleSortingOrder = 5;
    [Tooltip("단계별 파티클 색. 파티클마다 이 그라데이션에서 무작위로 고른다. 흰 배경에 묻히는 흰색 대신 회색을 쓴다")]
    [SerializeField] private Gradient[] tierColors = DefaultTierColors();

    [Header("점수 팝업")]
    [SerializeField] private TMP_FontAsset popupFont;
    [SerializeField, Min(0.1f)] private float popupFontSize = 6f;
    [SerializeField] private Color popupColor = Color.black;
    [SerializeField] private Color popupOutlineColor = Color.white;
    [SerializeField, Range(0f, 1f)] private float popupOutlineWidth = 0.25f;
    [SerializeField, Min(0.01f)] private float popupDuration = 0.6f;
    [SerializeField] private float popupRise = 0.5f;
    [SerializeField] private int popupSortingOrder = 10;

    private struct Pop { public Transform target; public Vector3 baseScale; public float elapsed; }
    private struct Popup { public TextMeshPro text; public Vector3 start; public float elapsed; }

    private readonly List<Pop> pops = new();
    private readonly List<Popup> popups = new();
    private readonly Stack<TextMeshPro> popupPool = new();
    private ParticleSystem particles;

    private void Awake()
    {
        if (game == null) game = FindFirstObjectByType<GameManager>();
        particles = CreateParticleSystem();
    }

    private void OnEnable()
    {
        if (game != null) game.Merged += OnMerged;
    }

    private void OnDisable()
    {
        if (game != null) game.Merged -= OnMerged;
    }

    private void OnMerged(int tier, Vector2 position)
    {
        var piece = game.LastMerged;
        float radius = piece != null ? piece.Radius : game.Config.Get(tier).prefab.Radius;
        if (piece != null) StartPop(piece);
        Burst(tier, position, radius);
        ShowPopup(game.Config.Get(tier).score, position);
    }

    private void StartPop(Piece piece)
    {
        var target = piece.TryGetComponent(out SlimeDeform deform) && deform.Blob != null ? deform.Blob : piece.Visual;
        Vector3 baseScale = target.localScale;
        target.localScale = baseScale * popScale;
        pops.Add(new Pop { target = target, baseScale = baseScale, elapsed = 0f });
    }

    private void Burst(int tier, Vector2 position, float radius)
    {
        Gradient colors = tierColors.Length > 0 ? tierColors[Mathf.Clamp(tier, 0, tierColors.Length - 1)] : null;
        int count = baseCount + countPerTier * tier;
        var p = new ParticleSystem.EmitParams { applyShapeToPosition = false };
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            if (dir == Vector2.zero) dir = Vector2.up;
            p.position = position + dir * (radius * 0.6f);
            p.velocity = dir * (speedPerRadius * radius * Random.Range(0.6f, 1f));
            p.startSize = sizePerRadius * radius * Random.Range(0.6f, 1f);
            p.startLifetime = particleLifetime * Random.Range(0.7f, 1f);
            p.startColor = colors != null ? colors.Evaluate(Random.value) : Color.white;
            particles.Emit(p, 1);
        }
    }

    private void ShowPopup(int score, Vector2 position)
    {
        var text = popupPool.Count > 0 ? popupPool.Pop() : CreatePopup();
        text.text = $"+{score:#,0}";
        text.alpha = 1f;
        Vector3 start = new(position.x, position.y, 0f);
        text.transform.position = start;
        text.gameObject.SetActive(true);
        popups.Add(new Popup { text = text, start = start, elapsed = 0f });
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        for (int i = pops.Count - 1; i >= 0; i--)
        {
            var pop = pops[i];
            // 팝 도중 또 머지되면 슬라임이 사라지므로 목록에서만 뺀다
            if (pop.target == null) { pops.RemoveAt(i); continue; }
            pop.elapsed += dt;
            float t = Mathf.Clamp01(pop.elapsed / popDuration);
            float ease = 1f - (1f - t) * (1f - t);
            pop.target.localScale = pop.baseScale * Mathf.Lerp(popScale, 1f, ease);
            if (t >= 1f) pops.RemoveAt(i);
            else pops[i] = pop;
        }

        for (int i = popups.Count - 1; i >= 0; i--)
        {
            var popup = popups[i];
            popup.elapsed += dt;
            float t = Mathf.Clamp01(popup.elapsed / popupDuration);
            popup.text.transform.position = popup.start + Vector3.up * (popupRise * (1f - (1f - t) * (1f - t)));
            popup.text.alpha = 1f - t * t;
            if (t >= 1f)
            {
                popup.text.gameObject.SetActive(false);
                popupPool.Push(popup.text);
                popups.RemoveAt(i);
            }
            else popups[i] = popup;
        }
    }

    private TextMeshPro CreatePopup()
    {
        var go = new GameObject("ScorePopup");
        go.transform.SetParent(transform, false);
        var text = go.AddComponent<TextMeshPro>();
        if (popupFont != null) text.font = popupFont;
        text.fontSize = popupFontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.rectTransform.sizeDelta = new Vector2(6f, 2f);
        text.color = popupColor;
        text.outlineColor = popupOutlineColor;
        text.outlineWidth = popupOutlineWidth;
        text.sortingOrder = popupSortingOrder;
        return text;
    }

    private ParticleSystem CreateParticleSystem()
    {
        var go = new GameObject("MergeParticles");
        go.transform.SetParent(transform, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 2000;
        main.gravityModifier = 0.6f;

        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;

        // 처음엔 빠르게 퍼지고 금방 느려진다
        var limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 100f;
        limit.drag = 3f;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.8f), new Keyframe(1f, 0f)));

        if (particleSprite != null)
        {
            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            sheet.AddSprite(particleSprite);
        }

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        if (particleMaterial != null) renderer.sharedMaterial = particleMaterial;
        renderer.sortingOrder = particleSortingOrder;

        ps.Play();
        return ps;
    }

    private static Gradient Palette(params string[] hexes)
    {
        var g = new Gradient();
        var keys = new GradientColorKey[hexes.Length];
        for (int i = 0; i < hexes.Length; i++)
        {
            ColorUtility.TryParseHtmlString(hexes[i], out Color c);
            keys[i] = new GradientColorKey(c, (i + 1) / (float)hexes.Length);
        }
        g.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        // 무지개처럼 색이 여러 개인 단계는 섞인 중간색 대신 팔레트 색 그대로 나오게 한다
        g.mode = GradientMode.Fixed;
        return g;
    }

    // 팔레트는 docs/art-style-guide.md. 단계 외형의 대표색, 5단계 이상은 발광색을 섞는다
    private static Gradient[] DefaultTierColors() => new[]
    {
        Palette("#0E6FB7"),                                                 // 0 파랑
        Palette("#621B85"),                                                 // 1 보라
        Palette("#C9C9C9", "#FFFFFF"),                                      // 2 흰색 (회색 섞음)
        Palette("#000000"),                                                 // 3 검정
        Palette("#E70012", "#F59701", "#F6EF0F", "#23AC38", "#0E6FB7", "#621B85"), // 4 무지개
        Palette("#C9C9C9", "#F6EF0F"),                                      // 5 미러볼: 은색 + 노랑 발광
        Palette("#23AC38", "#9ED99B"),                                      // 6 공룡
        Palette("#E70012", "#F59701"),                                      // 7 마그마
        Palette("#0E6FB7", "#6EC6F0"),                                      // 8 얼음
        Palette("#F59701", "#F6EF0F"),                                      // 9 태양
        Palette("#621B85", "#000000"),                                      // 10 블랙홀
    };
}
