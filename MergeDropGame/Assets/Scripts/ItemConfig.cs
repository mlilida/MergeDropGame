using UnityEngine;

[CreateAssetMenu(menuName = "MergeDrop/Item Config")]
public class ItemConfig : ScriptableObject
{
    [Min(0)] public int shakePrice = 50;
    [Tooltip("가로 확장")]
    [Min(0)] public int expandPrice = 150;
    [Tooltip("세로 확장")]
    [Min(0)] public int tallExpandPrice = 150;
}
