using TMPro;
using UnityEngine;

/// <summary>GameManager.ScoreChanged를 구독해 점수 텍스트를 갱신한다.</summary>
public class ScoreView : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private TextMeshProUGUI scoreText;

    private void OnEnable() => manager.ScoreChanged += Refresh;
    private void OnDisable() => manager.ScoreChanged -= Refresh;

    private void Start() => Refresh(manager.Score);

    private void Refresh(int score)
    {
        scoreText.text = $"점수  {score:#,0}";
    }
}
