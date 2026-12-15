using System;
using UnityEngine;

/// <summary>
/// 단계별 슬라임 프리팹과 점수를 한곳에 모아 둔 설정. 크기·외형은 프리팹이 가진다.
/// </summary>
[CreateAssetMenu(fileName = "PieceConfig", menuName = "MergeDrop/Piece Config")]
public class PieceConfig : ScriptableObject
{
    [Serializable]
    public struct Tier
    {
        [Tooltip("이 단계의 슬라임 프리팹 (Piece 컴포넌트 필수)")]
        public Piece prefab;
        [Tooltip("이 단계가 머지로 만들어질 때 얻는 점수")]
        [Min(0)] public int score;
        [Tooltip("드롭 후보 가중치 (0이면 드롭 안 됨)")]
        [Min(0)] public int dropWeight;
    }

    [SerializeField] private Tier[] tiers = Array.Empty<Tier>();

    public int TierCount => tiers.Length;
    public int MaxTier => tiers.Length - 1;
    public Tier Get(int tier) => tiers[tier];

    /// <summary>
    /// dropWeight 비율로 드롭할 단계를 뽑는다. 가중치 합이 0이면 0단계.
    /// </summary>
    public int RandomDropTier()
    {
        int total = 0;
        foreach (var t in tiers) total += t.dropWeight;
        if (total <= 0) return 0;

        int roll = UnityEngine.Random.Range(0, total);
        for (int i = 0; i < tiers.Length; i++)
        {
            roll -= tiers[i].dropWeight;
            if (roll < 0) return i;
        }
        return 0;
    }
}
