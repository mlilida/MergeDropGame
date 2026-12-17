using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 높은 단계가 머지로 만들어지면 게임을 잠깐 멈추고 화면을 어둡게 한 뒤, 화면 중앙에 새 슬라임을 크게 보여 준다.
/// 같은 단계는 도감에 처음 등록될 때만 보여 주고, 슬라임 위에 "새 슬라임!" 문구를 함께 띄운다.
/// 연쇄로 여러 개가 생기면 생긴 순서대로 하나씩 보여 준다. 일정 시간이 지나거나 화면을 누르면 다음으로 넘어간다.
/// timeScale 0으로 물리·드롭을 멈추고, 연출 자체는 unscaledDeltaTime으로 진행한다.
/// </summary>
public class HighTierShowcase : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private InputReader input;
    [SerializeField] private Camera cam;
    [Tooltip("어두운 막과 문구를 그릴 스프라이트 머티리얼 (URP Sprite-Unlit-Default)")]
    [FormerlySerializedAs("dimMaterial")]
    [SerializeField] private Material spriteMaterial;
    [Tooltip("슬라임 위에 띄울 문구 이미지 (UI/Title/NewSlime.png)")]
    [SerializeField] private Sprite banner;

    [Header("조건")]
    [Tooltip("이 단계부터 별빛과 광선을 추가한다 (5 = 미러볼)")]
    [SerializeField, Min(0)] private int minTier = 5;

    [Header("시간 (초, 일시정지와 무관한 실제 시간)")]
    [Tooltip("머지 직후 아무것도 띄우지 않고 멈춰 있는 시간")]
    [SerializeField, Min(0f)] private float freezeTime = 0.12f;
    [Tooltip("화면이 어두워지는 시간")]
    [SerializeField, Min(0.01f)] private float dimFadeIn = 0.2f;
    [Tooltip("슬라임이 커지며 나타나는 시간")]
    [SerializeField, Min(0.01f)] private float appearTime = 0.35f;
    [Tooltip("슬라임이 나타난 뒤 자동으로 넘어가기까지의 시간")]
    [SerializeField, Min(0.1f)] private float showTime = 1.2f;
    [Tooltip("나타나고 이 시간이 지나야 눌러서 넘길 수 있다. 연타로 바로 넘어가지 않게")]
    [SerializeField, Min(0f)] private float skipDelay = 0.2f;
    [Tooltip("슬라임이 작아지며 사라지는 시간")]
    [SerializeField, Min(0.01f)] private float disappearTime = 0.15f;
    [Tooltip("마지막 슬라임이 사라진 뒤 화면이 밝아지는 시간")]
    [SerializeField, Min(0.01f)] private float dimFadeOut = 0.2f;

    [Header("모양")]
    [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.5f;
    [Tooltip("중앙에 보여 줄 슬라임 몸체 지름(월드 단위)")]
    [SerializeField, Min(0.1f)] private float showDiameter = 7f;
    [Tooltip("나타날 때 한 번 넘쳤다가 돌아오는 정도 (0이면 넘치지 않음)")]
    [SerializeField, Min(0f)] private float overshoot = 1.6f;
    [Tooltip("문구 이미지의 가로 길이(월드 단위)")]
    [SerializeField, Min(0.1f)] private float bannerWidth = 7.5f;
    [Tooltip("슬라임 윗면과 문구 아랫면 사이 간격(월드 단위)")]
    [SerializeField] private float bannerGap = 0.4f;
    [Tooltip("어두운 막의 정렬 순서. 슬라임은 이 위에 그린다")]
    [SerializeField] private int sortingOrder = 100;

    /// <summary>슬라임 하나를 보여 주기 시작할 때. 인자는 단계.</summary>
    public event Action<int> Shown;

    private enum Phase { Idle, Freeze, Appear, Hold, Disappear, FadeOut }

    private readonly Queue<int> queue = new();
    private Phase phase = Phase.Idle;
    private float timer;
    private float dim;
    private SpriteRenderer dimRenderer;
    private Transform shown;
    private float shownScale;
    private SpriteRenderer bannerRenderer;
    private float bannerScale;
    private DiscoveryBurst burst;

    private void Awake()
    {
        if (game == null) game = FindFirstObjectByType<GameManager>();
        if (input == null) input = FindFirstObjectByType<InputReader>();
        if (cam == null) cam = Camera.main;
        dimRenderer = CreateDim();
        bannerRenderer = CreateBanner();
    }

    private void OnEnable()
    {
        if (game != null) game.Discovered += OnDiscovered;
    }

    private void OnDisable()
    {
        if (game != null) game.Discovered -= OnDiscovered;
    }

    private void OnDiscovered(int tier)
    {
        if (game.State != GameState.Playing) return;
        queue.Enqueue(tier);
        if (phase != Phase.Idle) return;

        game.Showcasing = true;
        Time.timeScale = 0f;
        Enter(Phase.Freeze);
    }

    private void Enter(Phase next)
    {
        phase = next;
        timer = 0f;
    }

    private void Update()
    {
        if (phase == Phase.Idle) return;
        float dt = Time.unscaledDeltaTime;
        timer += dt;

        // 처음 어두워질 때와 마지막에 밝아질 때만 막의 알파가 바뀐다
        if (phase == Phase.FadeOut) dim = Mathf.MoveTowards(dim, 0f, dimAlpha * dt / dimFadeOut);
        else if (phase != Phase.Freeze) dim = Mathf.MoveTowards(dim, dimAlpha, dimAlpha * dt / dimFadeIn);
        SetDim(dim);
        burst?.Tick(dt, phase == Phase.Disappear ? 1f - Mathf.Clamp01(timer / disappearTime) : 1f);

        switch (phase)
        {
            case Phase.Freeze:
                if (timer >= freezeTime) ShowNext();
                break;

            case Phase.Appear:
                SetShownScale(EaseOutBack(Mathf.Clamp01(timer / appearTime)));
                if (CanSkip()) Enter(Phase.Disappear);
                else if (timer >= appearTime) Enter(Phase.Hold);
                break;

            case Phase.Hold:
                if (CanSkip() || timer + appearTime >= showTime) Enter(Phase.Disappear);
                break;

            case Phase.Disappear:
            {
                float t = Mathf.Clamp01(timer / disappearTime);
                SetShownScale(1f - t * t);
                if (t < 1f) break;
                burst?.Hide();
                Destroy(shown.gameObject);
                if (bannerRenderer != null) bannerRenderer.enabled = false;
                shown = null;
                if (queue.Count > 0) ShowNext();
                else Enter(Phase.FadeOut);
                break;
            }

            case Phase.FadeOut:
                if (dim <= 0f) Finish();
                break;
        }
    }

    private bool CanSkip()
    {
        // 나타난 순간부터 센다. Appear와 Hold가 시간을 이어서 쓴다
        float sinceShown = phase == Phase.Hold ? timer + appearTime : timer;
        return sinceShown >= skipDelay && input != null && input.DropPressed;
    }

    private void ShowNext()
    {
        int tier = queue.Dequeue();
        var prefab = game.Config.Get(tier).prefab;
        // 드롭 표시·NEXT처럼 프리팹의 Visual만 복제한다(물리·Piece 없음)
        shown = Instantiate(prefab.Visual, transform);
        shown.position = ScreenCenter();
        shown.rotation = Quaternion.identity;
        shownScale = showDiameter;
        foreach (var sr in shown.GetComponentsInChildren<SpriteRenderer>())
            sr.sortingOrder += sortingOrder + 2;
        if (bannerRenderer != null)
        {
            Vector3 center = ScreenCenter();
            float halfHeight = bannerRenderer.sprite.bounds.extents.y * bannerScale;
            bannerRenderer.transform.position = center + Vector3.up * (showDiameter * 0.5f + bannerGap + halfHeight);
            bannerRenderer.enabled = true;
        }
        if (tier >= minTier)
        {
            burst ??= new DiscoveryBurst(transform, spriteMaterial, sortingOrder + 1, showDiameter);
            burst.Play(ScreenCenter());
        }
        SetShownScale(0f);
        Enter(Phase.Appear);
        Shown?.Invoke(tier);
    }

    private void Finish()
    {
        queue.Clear();
        SetDim(0f);
        Enter(Phase.Idle);
        game.Showcasing = false;
        // 연출 중에는 일시정지를 막으므로 여기서 항상 원래 속도로 돌린다
        if (game.State != GameState.Paused) Time.timeScale = 1f;
    }

    private void OnDestroy()
    {
        burst?.Dispose();
        if (dimRenderer != null && dimRenderer.sprite != null)
        {
            Destroy(dimRenderer.sprite.texture);
            Destroy(dimRenderer.sprite);
        }
    }

    private void SetShownScale(float k)
    {
        k = Mathf.Max(0f, k);
        if (shown != null) shown.localScale = Vector3.one * (shownScale * k);
        if (bannerRenderer != null) bannerRenderer.transform.localScale = Vector3.one * (bannerScale * k);
    }

    private void SetDim(float alpha)
    {
        dimRenderer.enabled = alpha > 0f;
        dimRenderer.color = new Color(0f, 0f, 0f, alpha);
    }

    private Vector3 ScreenCenter()
    {
        var p = cam != null ? cam.transform.position : Vector3.zero;
        return new Vector3(p.x, p.y, 0f);
    }

    private float EaseOutBack(float t)
    {
        float c = overshoot;
        float u = t - 1f;
        return 1f + (c + 1f) * u * u * u + c * u * u;
    }

    private SpriteRenderer CreateDim()
    {
        var tex = new Texture2D(1, 1) { name = "ShowcaseDim" };
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        var go = new GameObject("ShowcaseDim");
        go.transform.SetParent(transform, false);
        // 카메라 영역(약 17 × 30)보다 넉넉하게 덮는다
        go.transform.position = ScreenCenter();
        go.transform.localScale = new Vector3(60f, 60f, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        sr.sortingOrder = sortingOrder;
        sr.enabled = false;
        return sr;
    }

    private SpriteRenderer CreateBanner()
    {
        if (banner == null) return null;
        var go = new GameObject("ShowcaseBanner");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = banner;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        // 슬라임(막 + 2)과 그 발광보다 위
        sr.sortingOrder = sortingOrder + 20;
        sr.enabled = false;
        bannerScale = bannerWidth / banner.bounds.size.x;
        return sr;
    }
}
