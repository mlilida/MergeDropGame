using System;
using UnityEngine;

/// <summary>
/// 조각 단계별 크기·색·점수를 한곳에 모아 둔 설정.
/// </summary>
[CreateAssetMenu(fileName = "PieceConfig", menuName = "MergeDrop/Piece Config")]
public class PieceConfig : ScriptableObject
{
    [Serializable]
    public struct Tier
    {
        [Min(0.05f)] public float radius;
        public Color color;
        [Tooltip("이 단계가 머지로 만들어질 때 얻는 점수")]
        [Min(0)] public int score;
    }

    [SerializeField] private Tier[] tiers = Array.Empty<Tier>();

    [Tooltip("드롭 후보가 되는 작은 단계 수 (0단계부터)")]
    [SerializeField, Min(1)] private int dropTierCount = 5;

    public int TierCount => tiers.Length;
    public int MaxTier => tiers.Length - 1;
    public Tier Get(int tier) => tiers[tier];

    public int RandomDropTier()
    {
        return UnityEngine.Random.Range(0, Mathf.Min(dropTierCount, tiers.Length));
    }

    public void SetTiers(Tier[] newTiers, int newDropTierCount)
    {
        tiers = newTiers;
        dropTierCount = newDropTierCount;
    }
}
