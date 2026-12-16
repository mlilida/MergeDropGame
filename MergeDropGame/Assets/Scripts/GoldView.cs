using UnityEngine;
using UnityEngine.UI;

/// <summary>GoldManager.GoldChanged를 구독해 상단 보유 골드 텍스트를 갱신한다.</summary>
public class GoldView : MonoBehaviour
{
    [SerializeField] private GoldManager gold;
    [SerializeField] private Text goldText;

    private void OnEnable() => gold.GoldChanged += Refresh;
    private void OnDisable() => gold.GoldChanged -= Refresh;

    private void Start() => Refresh(gold.Gold);

    private void Refresh(int value)
    {
        goldText.text = $"Gold: {value}";
    }
}
