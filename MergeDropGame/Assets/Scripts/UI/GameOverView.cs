using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// GameManager.StateChanged를 구독해 게임오버 결과창을 켜고 끄고, GameEnded로 최종 점수를,
/// GoldManager.Earned로 이번 판 획득 골드 합계·보유 골드를 표시한다(골드는 플레이 중 이미 지급됨).
/// "다시 하기" 버튼은 GameManager.Restart로 넘긴다.
/// root가 꺼져 있어도 구독이 유지되도록 root 바깥(항상 켜진 오브젝트)에 붙인다.
/// </summary>
public class GameOverView : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private GoldManager gold;
    [SerializeField] private GameObject root;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI earnedGoldText;
    [SerializeField] private TextMeshProUGUI totalGoldText;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button titleButton;

    private readonly ResultSlimes resultSlimes = new();

    private void OnDestroy() => resultSlimes.Release();

    private void OnEnable()
    {
        manager.StateChanged += Refresh;
        manager.GameEnded += RecordScore;
        gold.Earned += RecordGold;
        restartButton.onClick.AddListener(manager.Restart);
        titleButton.onClick.AddListener(manager.ReturnToTitle);
    }

    private void OnDisable()
    {
        manager.StateChanged -= Refresh;
        manager.GameEnded -= RecordScore;
        gold.Earned -= RecordGold;
        restartButton.onClick.RemoveListener(manager.Restart);
        titleButton.onClick.RemoveListener(manager.ReturnToTitle);
    }

    private void Start() => Refresh(manager.State);

    private int finalScore, reward, balance;

    private void RecordScore(int score) => finalScore = score;

    private void RecordGold(int earned, int total)
    {
        reward = earned;
        balance = total;
    }

    private void Refresh(GameState state)
    {
        root.SetActive(state == GameState.GameOver);
        if (state == GameState.GameOver)
            StartCoroutine(Reveal());
    }

    private IEnumerator Reveal()
    {
        var panel = (RectTransform)scoreText.transform.parent;
        StartCoroutine(resultSlimes.Fall(manager, panel));
        var backdrop = root.GetComponent<Image>();
        Color dim = backdrop.color;
        Vector2 center = panel.anchoredPosition;
        restartButton.interactable = titleButton.interactable = false;

        // 상태 변경 직후 같은 프레임에 점수와 골드 정산 이벤트가 도착한다.
        panel.localScale = Vector3.zero;
        backdrop.color = new Color(dim.r, dim.g, dim.b, 0f);
        yield return null;

        for (float t = 0f; t < 0.95f; t += Time.unscaledDeltaTime)
        {
            backdrop.color = new Color(dim.r, dim.g, dim.b, dim.a * Mathf.Clamp01(t / 0.25f));
            float pop = Pop(t / 0.42f);
            panel.anchoredPosition = center + Vector2.down * (150f * (1f - pop));
            panel.localScale = Vector3.one * pop;
            restartButton.transform.localScale = Vector3.one * Pop((t - 0.42f) / 0.25f);
            titleButton.transform.localScale = Vector3.one * Pop((t - 0.5f) / 0.25f);
            if (t >= 0.75f)
                restartButton.interactable = titleButton.interactable = true;

            float points = Mathf.SmoothStep(0f, 1f, (t - 0.22f) / 0.55f);
            float coins = Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.5f);
            Display(Mathf.RoundToInt(finalScore * points), Mathf.RoundToInt(reward * coins));
            yield return null;
        }

        backdrop.color = dim;
        panel.anchoredPosition = center;
        panel.localScale = restartButton.transform.localScale = titleButton.transform.localScale = Vector3.one;
        restartButton.interactable = titleButton.interactable = true;
        Display(finalScore, reward);
    }

    private static float Pop(float progress)
    {
        float t = Mathf.Clamp01(progress) - 1f;
        return 1f + t * t * (2.5f * t + 1.5f);
    }

    private void Display(int score, int earned)
    {
        scoreText.text = $"{score:#,0}";
        earnedGoldText.text = $"+{earned:#,0}";
        totalGoldText.text = $"{balance:#,0}";
    }
}
