using UnityEngine;

/// <summary>
/// 높은 단계가 머지로 만들어질 때 카메라를 짧게 흔들고, 흔들기 아이템을 쓰는 동안에도 약하게 흔든다. 카메라 오브젝트에 붙인다.
/// 시작 위치를 기억해 두고 그 위에 오프셋만 더하므로 흔들림이 끝나면 정확히 돌아온다.
/// 화면 밖 게임오버 판정은 GameManager가 시작할 때 고정한 영역을 쓰므로 흔들림의 영향을 받지 않는다.
/// </summary>
public class CameraShake : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [Tooltip("이 단계 이상이 만들어질 때 흔든다 (5 = 미러볼)")]
    [SerializeField, Min(0)] private int minTier = 5;
    [Tooltip("기준 단계에서의 진폭(월드 단위)")]
    [SerializeField, Min(0f)] private float minAmplitude = 0.1f;
    [Tooltip("최고 단계에서의 진폭(월드 단위)")]
    [SerializeField, Min(0f)] private float maxAmplitude = 0.25f;
    [SerializeField, Min(0.01f)] private float duration = 0.25f;

    [Header("흔들기 아이템")]
    [Tooltip("비워 두면 씬에서 찾는다")]
    [SerializeField] private ContainerShaker shaker;
    [Tooltip("흔들기 아이템을 쓰는 동안의 진폭(월드 단위)")]
    [SerializeField, Min(0f)] private float itemAmplitude = 0.08f;
    [Tooltip("흔들기가 끝나기 전 이 시간 동안 진폭을 줄여 부드럽게 멈춘다")]
    [SerializeField, Min(0.01f)] private float itemFadeOut = 0.3f;

    private Vector3 basePosition;
    private float amplitude;
    private float elapsed;

    private void Awake()
    {
        basePosition = transform.localPosition;
        elapsed = duration;
        if (shaker == null) shaker = FindFirstObjectByType<ContainerShaker>();
    }

    private void OnEnable()
    {
        if (game != null) game.Merged += OnMerged;
    }

    private void OnDisable()
    {
        if (game != null) game.Merged -= OnMerged;
        transform.localPosition = basePosition;
    }

    private void OnMerged(int tier, Vector2 position)
    {
        if (tier < minTier) return;
        int top = game.Config.MaxTier;
        float t = top > minTier ? (tier - minTier) / (float)(top - minTier) : 1f;
        float next = Mathf.Lerp(minAmplitude, maxAmplitude, t);
        // 흔드는 도중이면 지금 남은 세기와 비교해 더 센 쪽으로 이어 간다
        if (next >= Strength()) Begin(next);
    }

    private float Strength() => elapsed >= duration ? 0f : amplitude * (1f - elapsed / duration);

    private void Begin(float amp)
    {
        amplitude = amp;
        elapsed = 0f;
    }

    private float ItemStrength()
    {
        if (shaker == null || !shaker.Active) return 0f;
        return itemAmplitude * Mathf.Clamp01(shaker.Remaining / itemFadeOut);
    }

    private void LateUpdate()
    {
        // 일시정지(timeScale 0) 중에는 위치를 그대로 두고 진행도 멈춘다
        if (Time.deltaTime <= 0f) return;
        if (elapsed < duration) elapsed += Time.deltaTime;

        float strength = Mathf.Max(Strength(), ItemStrength());
        transform.localPosition = strength > 0f
            ? basePosition + (Vector3)(Random.insideUnitCircle * strength)
            : basePosition;
    }
}
