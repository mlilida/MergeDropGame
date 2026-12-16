using System;
using UnityEngine;

/// <summary>
/// 보유 골드를 관리한다. 판이 끝날 때(GameManager.GameEnded) 점수의 일정 비율을 지급한다.
/// 저장하지 않는다. 보유 골드는 정적 값이라 씬이 바뀌어도(타이틀 ↔ 게임) 유지되고, 게임을 끄면 0으로 돌아간다.
/// </summary>
public class GoldManager : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [Tooltip("판 점수 → 골드 비율. 지급량은 floor(score × rate)")]
    [SerializeField, Range(0f, 1f)] private float rate = 0.1f;

    private static int held;

    /// <summary>보유 골드. GameManager가 없는 씬(타이틀)에서도 읽을 수 있다.</summary>
    public static int Held => held;

    public int Gold => held;

    /// <summary>보유 골드가 바뀔 때. 인자는 현재 보유 골드.</summary>
    public event Action<int> GoldChanged;
    /// <summary>판이 끝나 골드를 받았을 때 한 번. 인자는 이번 판 획득 골드, 받은 뒤 보유 골드.</summary>
    public event Action<int, int> Earned;

    // 도메인 리로드를 끈 에디터에서도 플레이할 때마다 0부터 시작한다
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetHeld() => held = 0;

    private void OnEnable() => manager.GameEnded += OnGameEnded;
    private void OnDisable() => manager.GameEnded -= OnGameEnded;

    private void OnGameEnded(int score)
    {
        int earned = Mathf.FloorToInt(score * rate);
        SetGold(held + earned);
        Earned?.Invoke(earned, held);
    }

    /// <summary>골드가 충분하면 빼고 true. 아이템 구매에서 쓴다.</summary>
    public bool TrySpend(int amount)
    {
        if (amount < 0 || held < amount) return false;
        SetGold(held - amount);
        return true;
    }

    private void SetGold(int gold)
    {
        held = gold;
        GoldChanged?.Invoke(gold);
    }
}
