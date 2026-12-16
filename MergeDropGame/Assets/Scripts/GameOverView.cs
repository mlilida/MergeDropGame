using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// GameManager.StateChanged를 구독해 게임오버 결과창을 켜고 끄고, GameEnded로 최종 점수를,
/// GoldManager.Earned로 이번 판 획득 골드·보유 골드를 표시한다.
/// "다시하기" 버튼은 GameManager.Restart로 넘긴다.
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

    private void OnEnable()
    {
        manager.StateChanged += Refresh;
        manager.GameEnded += ShowScore;
        gold.Earned += ShowGold;
        restartButton.onClick.AddListener(manager.Restart);
        titleButton.onClick.AddListener(manager.ReturnToTitle);
    }

    private void OnDisable()
    {
        manager.StateChanged -= Refresh;
        manager.GameEnded -= ShowScore;
        gold.Earned -= ShowGold;
        restartButton.onClick.RemoveListener(manager.Restart);
        titleButton.onClick.RemoveListener(manager.ReturnToTitle);
    }

    private void Start() => Refresh(manager.State);

    private void Refresh(GameState state)
    {
        root.SetActive(state == GameState.GameOver);
    }

    private void ShowScore(int score)
    {
        scoreText.text = $"점수: {score}";
    }

    private void ShowGold(int earned, int total)
    {
        earnedGoldText.text = $"획득 골드: +{earned}";
        totalGoldText.text = $"보유 골드: {total}";
    }
}
