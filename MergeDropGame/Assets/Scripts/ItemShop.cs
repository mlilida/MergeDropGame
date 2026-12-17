using TMPro;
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
    [SerializeField] private ContainerExpander expander;
    [SerializeField] private Button expandButton;

    public event System.Action ShakeStarted;
    public event System.Action ExpandStarted;

    private bool Available => game.State == GameState.Playing && !game.Showcasing && !shaker.Active && !expander.Active;
    private bool CanExpand => Available && !expander.Used && gold.Gold >= prices.expandPrice;
    private bool CanShake => Available && gold.Gold >= prices.shakePrice;

    private void OnEnable()
    {
        shakeButton.GetComponentInChildren<TextMeshProUGUI>().text = $"흔들기 {prices.shakePrice:#,0} G";
        shakeButton.onClick.AddListener(BuyShake);
        expandButton.GetComponentInChildren<TextMeshProUGUI>().text = $"확장 {prices.expandPrice:#,0} G";
        expandButton.onClick.AddListener(BuyExpand);
    }

    private void OnDisable()
    {
        shakeButton.onClick.RemoveListener(BuyShake);
        expandButton.onClick.RemoveListener(BuyExpand);
    }

    private void LateUpdate()
    {
        shakeButton.interactable = CanShake;
        expandButton.interactable = CanExpand;
    }

    private void BuyExpand()
    {
        if (!CanExpand || !gold.TrySpend(prices.expandPrice)) return;
        expander.Begin();
        ExpandStarted?.Invoke();
    }

    private void BuyShake()
    {
        if (!CanShake || !gold.TrySpend(prices.shakePrice)) return;
        shaker.Begin(game.Pieces);
        ShakeStarted?.Invoke();
    }
}
