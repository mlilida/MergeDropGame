using UnityEngine;

[CreateAssetMenu(menuName = "MergeDrop/Item Config")]
public class ItemConfig : ScriptableObject
{
    [Min(0)] public int shakePrice = 2000;
    [Tooltip("가로 확장")]
    [Min(0)] public int expandPrice = 5000;
    [Tooltip("세로 확장")]
    [Min(0)] public int tallExpandPrice = 5000;
}
