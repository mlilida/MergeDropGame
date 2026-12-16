using UnityEngine;
using UnityEngine.UI;

/// <summary>가격과 사용 가능 상태를 표시하고 결제 직전에 조건을 다시 확인한다.</summary>
public class ItemShop : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private GoldManager gold;
    [SerializeField] private ItemConfig prices;
    [SerializeField] private ContainerShaker shaker;
    [SerializeField] private Button shakeButton;

    private bool Available => game.State == GameState.Playing && !shaker.Active;
    private bool CanShake => Available && gold.Gold >= prices.shakePrice && shaker.CanShake(game);

    private void OnEnable()
    {
        shakeButton.GetComponentInChildren<Text>().text = $"흔들기   {prices.shakePrice} G";
        shakeButton.onClick.AddListener(BuyShake);
    }

    private void OnDisable()
    {
        shakeButton.onClick.RemoveListener(BuyShake);
    }

    private void LateUpdate()
    {
        shakeButton.interactable = CanShake;
    }

    private void BuyShake()
    {
        if (CanShake && gold.TrySpend(prices.shakePrice)) shaker.Begin();
    }
}
