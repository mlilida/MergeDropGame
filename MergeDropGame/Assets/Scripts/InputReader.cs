using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 게임 입력을 한 곳에서 읽는다. Input Actions 에셋(MergeDropInput)의 Gameplay 맵을 켜고,
/// 다른 컴포넌트는 이 컴포넌트를 참조해 폴링으로 읽는다.
/// </summary>
public class InputReader : MonoBehaviour
{
    [SerializeField] private InputActionAsset actions;

    private InputAction aim;
    private InputAction drop;
    private InputAction pause;

    /// <summary>포인터(마우스·터치)의 스크린 좌표.</summary>
    public Vector2 AimScreenPosition => aim.ReadValue<Vector2>();
    public bool DropPressed => drop.WasPressedThisFrame();
    public bool PausePressed => pause.WasPressedThisFrame();

    private void OnEnable()
    {
        aim = actions.FindAction("Gameplay/Aim", true);
        drop = actions.FindAction("Gameplay/Drop", true);
        pause = actions.FindAction("Gameplay/Pause", true);
        actions.Enable();
    }

    private void OnDisable() => actions.Disable();
}
