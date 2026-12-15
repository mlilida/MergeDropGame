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
}
