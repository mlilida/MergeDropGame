using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>두 씬 사이에서만 살아 있는 덮개. 전체 Rect로 전환 중 포인터 입력도 막는다.</summary>
public sealed class SceneTransition : Graphic
{
    private const float CoverTime = .52f;
    private const float RevealTime = .40f;
    private static SceneTransition current;
    public static bool Active => current != null;
    private float progress;
    private Material transitionMaterial;
    private static readonly int FaceUVScale = Shader.PropertyToID("_FaceUVScale");
    private const float FaceTime = .30f;

    public static void Load(string destination, PieceConfig config)
    {
        if (Active) return;
        var root = new GameObject("SceneTransition", typeof(Canvas), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        var layer = new GameObject("Slime", typeof(RectTransform), typeof(CanvasRenderer), typeof(SceneTransition));
        current = layer.GetComponent<SceneTransition>();
        // 게임의 기본 파랑 슬라임과 동일한 셰이더와 색을 사용한다.
        var source = config.Get(0).prefab.Visual.GetComponentInChildren<SpriteRenderer>();
        current.transitionMaterial = new Material(source.sharedMaterial);
        current.material = current.transitionMaterial;
        var rect = current.rectTransform;
        rect.SetParent(root.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        current.StartCoroutine(current.SwitchScene(destination));
    }

    private IEnumerator SwitchScene(string destination)
    {
        yield return Animate(0, 1, CoverTime);
        // 네 모서리가 모두 가려진 동안에만 씬을 교체한다.
        var load = SceneManager.LoadSceneAsync(destination);
        float hold = 0;
        while (!load.isDone || hold < FaceTime)
        {
            yield return null;
            hold += Mathf.Min(Time.unscaledDeltaTime, .05f);
        }
        yield return Animate(1, 2, RevealTime);
        Destroy(transform.parent.gameObject);
    }

    private IEnumerator Animate(float from, float to, float duration)
    {
        float t = 0;
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Mathf.Min(Time.unscaledDeltaTime, .05f) / duration);
            progress = Mathf.Lerp(from, to, t);
            SetVerticesDirty();
            yield return null;
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (progress <= 0 || progress >= 2) return;

        Rect rect = rectTransform.rect;

        float enter = Mathf.Clamp01(progress / .78f);
        float zoom = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.63f, 1f, progress));
        float exit = Mathf.Clamp01(progress - 1f);
        float y = 1.08f * (1 - Mathf.SmoothStep(0, 1, enter)) - 1.55f * exit * exit;
        Vector2 center = rect.center + Vector2.up * (rect.height * y);

        // 몸통이 네 모서리까지 덮여도 얼굴은 화면 폭의 절반 정도로 유지한다.
        float rx = rect.width * Mathf.Lerp(.50f, 1.05f, zoom);
        float ry = rect.height * Mathf.Lerp(.48f, .99f, zoom);
        float face = Mathf.Min(rect.width, rect.height) * Mathf.Lerp(.34f, .51f, zoom);
        transitionMaterial.SetVector(FaceUVScale, new Vector4(rx / face, ry / face, 0, 0));
        Row(mesh, center, rx, -ry, 0f);
        Row(mesh, center, rx, ry, 1f);
    }

    protected override void OnDestroy()
    {
        if (transitionMaterial) Destroy(transitionMaterial);
        base.OnDestroy();
    }
    private static void Row(VertexHelper mesh, Vector2 center, float halfWidth, float y, float v)
    {
        int n = mesh.currentVertCount;
        mesh.AddVert(center + new Vector2(-halfWidth, y), Color.white, new Vector2(0, v));
        mesh.AddVert(center + new Vector2(halfWidth, y), Color.white, new Vector2(1, v));
        if (n == 0) return;
        mesh.AddTriangle(n-2, n, n+1);
        mesh.AddTriangle(n-2, n+1, n-1);
    }
}
