using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI goldText;
    [SerializeField] private Button startButton;

    private void OnEnable()
    {
        goldText.text = $"보유 골드  {GoldManager.Held:#,0}";
        startButton.onClick.AddListener(StartGame);
    }

    private void OnDisable() => startButton.onClick.RemoveListener(StartGame);

    private void StartGame()
    {
        startButton.interactable = false;
        SceneManager.LoadScene(SceneNames.Game);
    }
}
