using UnityEngine;

/// <summary>
/// GameManager.StateChanged를 구독해 게임오버 UI를 켜고 끈다.
/// root가 꺼져 있어도 구독이 유지되도록 root 바깥(항상 켜진 오브젝트)에 붙인다.
/// </summary>
public class GameOverView : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private GameObject root;

    private void OnEnable() => manager.StateChanged += Refresh;
    private void OnDisable() => manager.StateChanged -= Refresh;

    private void Start() => Refresh(manager.State);

    private void Refresh(GameState state)
    {
        root.SetActive(state == GameState.GameOver);
    }
}
