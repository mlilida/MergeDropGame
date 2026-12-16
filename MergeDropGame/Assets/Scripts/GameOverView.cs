using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// GameManager.StateChanged를 구독해 게임오버 결과창을 켜고 끄고, GameEnded로 최종 점수를 표시한다.
/// "다시하기" 버튼은 GameManager.Restart로 넘긴다.
/// root가 꺼져 있어도 구독이 유지되도록 root 바깥(항상 켜진 오브젝트)에 붙인다.
/// </summary>
public class GameOverView : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private GameObject root;
    [SerializeField] private Text scoreText;
    [SerializeField] private Button restartButton;

    private void OnEnable()
    {
        manager.StateChanged += Refresh;
        manager.GameEnded += ShowScore;
        restartButton.onClick.AddListener(manager.Restart);
    }

    private void OnDisable()
    {
        manager.StateChanged -= Refresh;
        manager.GameEnded -= ShowScore;
        restartButton.onClick.RemoveListener(manager.Restart);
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
}
