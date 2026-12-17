using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class TitleView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI goldText;
    [SerializeField] private Button startButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private GameObject quitDialog;
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button confirmButton;

    private void OnEnable()
    {
        goldText.text = $"보유 골드 {GoldManager.Held:#,0}";
        startButton.onClick.AddListener(StartGame);
        quitButton.onClick.AddListener(ShowQuitDialog);
        cancelButton.onClick.AddListener(CancelQuit);
        confirmButton.onClick.AddListener(QuitGame);
    }

    private void OnDisable()
    {
        startButton.onClick.RemoveListener(StartGame);
        quitButton.onClick.RemoveListener(ShowQuitDialog);
        cancelButton.onClick.RemoveListener(CancelQuit);
        confirmButton.onClick.RemoveListener(QuitGame);
    }

    private void Update()
    {
        if (quitDialog.activeSelf && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            CancelQuit();
    }

    private void ShowQuitDialog()
    {
        quitDialog.SetActive(true);
        cancelButton.Select();
    }

    private void CancelQuit()
    {
        quitDialog.SetActive(false);
        quitButton.Select();
    }

    private void QuitGame()
    {
        if (!quitDialog.activeSelf) return;
        if (AudioManager.Instance) AudioManager.Instance.SaveVolumes();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void StartGame()
    {
        if (quitDialog.activeSelf) return;
        startButton.interactable = false;
        SceneManager.LoadScene(SceneNames.Game);
    }
}
