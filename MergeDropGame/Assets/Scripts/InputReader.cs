using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 게임 입력을 한 곳에서 소유한다. <see cref="MergeDropInput"/> 인스턴스를 만들고 켜고 끄며,
/// 다른 컴포넌트는 이 컴포넌트를 참조해 폴링으로 읽는다.
/// </summary>
public class InputReader : MonoBehaviour
{
    private MergeDropInput input;

    /// <summary>포인터(마우스·터치)의 스크린 좌표.</summary>
    public Vector2 AimScreenPosition => input.Gameplay.Aim.ReadValue<Vector2>();
    public bool DropPressed => input.Gameplay.Drop.WasPressedThisFrame();
    public bool PausePressed => input.Gameplay.Pause.WasPressedThisFrame();

    /// <summary>
    /// 임시: R 키 재시작. "다시하기" 버튼(#16)이 들어오면 제거한다.
    /// </summary>
    public bool RestartPressed => Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;

    private void OnEnable()
    {
        input = new MergeDropInput();
        input.Enable();
    }

    private void OnDisable()
    {
        input.Disable();
        input.Dispose();
        input = null;
    }
}
