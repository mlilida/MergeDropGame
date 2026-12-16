using UnityEngine;

[CreateAssetMenu(menuName = "MergeDrop/Item Config")]
public class ItemConfig : ScriptableObject
{
    [Min(0)] public int shakePrice = 50;
}
