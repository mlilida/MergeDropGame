using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// GameManager.StateChanged를 구독해 일시정지 메뉴와 일시정지 버튼을 켜고 끈다.
/// 버튼 클릭은 GameManager로 넘긴다. root가 꺼져 있어도 구독이 유지되도록 항상 켜진 오브젝트에 붙인다.
/// </summary>
public class PauseView : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [Tooltip("일시정지 메뉴 패널. Paused일 때만 켠다")]
    [SerializeField] private GameObject menuRoot;
    [Tooltip("화면 상단 일시정지 버튼. 게임오버 후에는 숨긴다")]
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button titleButton;

    private void OnEnable()
    {
        manager.StateChanged += Refresh;
        pauseButton.onClick.AddListener(manager.TogglePause);
        resumeButton.onClick.AddListener(manager.Resume);
        restartButton.onClick.AddListener(manager.Restart);
        titleButton.onClick.AddListener(manager.ReturnToTitle);
    }

    private void OnDisable()
    {
        manager.StateChanged -= Refresh;
        pauseButton.onClick.RemoveListener(manager.TogglePause);
        resumeButton.onClick.RemoveListener(manager.Resume);
        restartButton.onClick.RemoveListener(manager.Restart);
        titleButton.onClick.RemoveListener(manager.ReturnToTitle);
    }

    private void Start() => Refresh(manager.State);

    private void Refresh(GameState state)
    {
        menuRoot.SetActive(state == GameState.Paused);
        pauseButton.gameObject.SetActive(state != GameState.GameOver);
    }
}
