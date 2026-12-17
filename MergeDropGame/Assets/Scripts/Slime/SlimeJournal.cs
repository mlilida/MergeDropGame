using System;
using UnityEngine;

/// <summary>한 판의 드롭 확률과 별개로 게임을 종료할 때까지 유지하는 발견 기록.</summary>
public sealed class SlimeJournal
{
    public static SlimeJournal Current { get; private set; }
    public bool HelpRead { get; set; }
    public bool HintPending { get; set; }
    public bool HintShown { get; set; }
    private int mask = 0b111; // 파랑, 보라, 흰색

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => Current = new SlimeJournal();

    public event Action Changed;

    public bool Contains(int tier) => (mask & (1 << tier)) != 0;

    public bool Register(int tier)
    {
        if (Contains(tier)) return false;
        mask |= 1 << tier;
        HintPending = !HintShown;
        Changed?.Invoke();
        return true;
    }
}
