using System;
using UnityEngine;

/// <summary>
/// 단계별 슬라임 프리팹과 점수, 드롭 확률 단계를 한곳에 모아 둔 설정. 크기·외형은 프리팹이 가진다.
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

    /// <summary>드롭 확률 한 단계. 그 판에서 unlockTier 이상을 머지로 만들면 이 가중치로 바뀐다.</summary>
    [Serializable]
    public struct DropStage
    {
        [Tooltip("이 단계 이상을 머지로 처음 만들면 적용 (첫 항목은 시작 확률이라 무시)")]
        [Min(0)] public int unlockTier;
        [Tooltip("0단계부터의 드롭 가중치. 길이가 드롭 가능한 단계 수")]
        public int[] weights;
    }

    [SerializeField] private Tier[] tiers = Array.Empty<Tier>();
    [Tooltip("unlockTier 오름차순. 첫 항목이 판 시작 확률")]
    [SerializeField] private DropStage[] dropStages =
    {
        new() { unlockTier = 0, weights = new[] { 40, 30, 30 } },
        new() { unlockTier = 4, weights = new[] { 35, 30, 25, 10 } },
        new() { unlockTier = 6, weights = new[] { 30, 25, 20, 15, 10 } },
        new() { unlockTier = 8, weights = new[] { 25, 25, 20, 15, 10, 5 } },
        new() { unlockTier = 10, weights = new[] { 20, 20, 20, 15, 12, 8, 5 } },
    };

    public int TierCount => tiers.Length;
    public int MaxTier => tiers.Length - 1;
    public Tier Get(int tier) => tiers[tier];

    /// <summary>이번 판에서 머지로 만든 최고 단계(없으면 -1)에 맞는 드롭 확률 단계 번호.</summary>
    public int DropStageIndex(int highestMerged)
    {
        int stage = 0;
        for (int i = 1; i < dropStages.Length; i++)
            if (highestMerged >= dropStages[i].unlockTier) stage = i;
        return stage;
    }

    /// <summary>
    /// 이번 판에서 머지로 만든 최고 단계에 맞는 가중치로 드롭할 단계를 뽑는다. 가중치 합이 0이면 0단계.
    /// </summary>
    public int RandomDropTier(int highestMerged)
    {
        if (dropStages.Length == 0) return 0;
        var weights = dropStages[DropStageIndex(highestMerged)].weights;
        if (weights == null) return 0;

        int total = 0;
        int count = Mathf.Min(weights.Length, tiers.Length);
        for (int i = 0; i < count; i++) total += Mathf.Max(0, weights[i]);
        if (total <= 0) return 0;

        int roll = UnityEngine.Random.Range(0, total);
        for (int i = 0; i < count; i++)
        {
            roll -= Mathf.Max(0, weights[i]);
            if (roll < 0) return i;
        }
        return 0;
    }
}
