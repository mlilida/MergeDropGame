using System;
using UnityEngine;

/// <summary>
/// 보유 골드를 관리한다. 판이 끝날 때(GameManager.GameEnded) 점수의 일정 비율을 지급하고,
/// 받을 때·쓸 때마다 PlayerPrefs에 바로 저장한다.
/// </summary>
public class GoldManager : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [Tooltip("판 점수 → 골드 비율. 지급량은 floor(score × rate)")]
    [SerializeField, Range(0f, 1f)] private float rate = 0.1f;

    /// <summary>저장된 보유 골드. GameManager가 없는 씬(타이틀)에서도 읽을 수 있다.</summary>
    public static int Saved => PlayerPrefs.GetInt(SaveKeys.Gold, 0);

    public int Gold { get; private set; }

    /// <summary>보유 골드가 바뀔 때. 인자는 현재 보유 골드.</summary>
    public event Action<int> GoldChanged;
    /// <summary>판이 끝나 골드를 받았을 때 한 번. 인자는 이번 판 획득 골드, 받은 뒤 보유 골드.</summary>
    public event Action<int, int> Earned;

    private void Awake() => Gold = Saved;

    private void OnEnable() => manager.GameEnded += OnGameEnded;
    private void OnDisable() => manager.GameEnded -= OnGameEnded;

    private void OnGameEnded(int score)
    {
        int earned = Mathf.FloorToInt(score * rate);
        SetGold(Gold + earned);
        Earned?.Invoke(earned, Gold);
    }

    /// <summary>골드가 충분하면 빼고 true. 아이템 구매에서 쓴다.</summary>
    public bool TrySpend(int amount)
    {
        if (amount < 0 || Gold < amount) return false;
        SetGold(Gold - amount);
        return true;
    }

    private void SetGold(int gold)
    {
        Gold = gold;
        PlayerPrefs.SetInt(SaveKeys.Gold, gold);
        PlayerPrefs.Save();
        GoldChanged?.Invoke(gold);
    }
}
