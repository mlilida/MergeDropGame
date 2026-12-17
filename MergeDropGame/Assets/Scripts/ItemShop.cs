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
    [Tooltip("가로 확장")]
    [SerializeField] private Button expandButton;
    [Tooltip("세로 확장")]
    [SerializeField] private Button tallExpandButton;

    public event System.Action ShakeStarted;
    /// <summary>가로·세로 확장 모두.</summary>
    public event System.Action ExpandStarted;

    private bool Available => game.State == GameState.Playing && !game.Showcasing && !shaker.Active && !expander.Active;
    private bool CanShake => Available && gold.Gold >= prices.shakePrice;

    private bool CanExpand(ExpandKind kind) => Available && !expander.Used(kind) && gold.Gold >= Price(kind);
    private int Price(ExpandKind kind) => kind == ExpandKind.Wide ? prices.expandPrice : prices.tallExpandPrice;

    private void OnEnable()
    {
        SetLabel(shakeButton, $"{prices.shakePrice:#,0}");
        SetLabel(expandButton, $"{prices.expandPrice:#,0}");
        SetLabel(tallExpandButton, $"{prices.tallExpandPrice:#,0}");
        game.StateChanged += OnStateChanged;
        shakeButton.onClick.AddListener(BuyShake);
        expandButton.onClick.AddListener(BuyWide);
        tallExpandButton.onClick.AddListener(BuyTall);
    }

    private void OnDisable()
    {
        game.StateChanged -= OnStateChanged;
        shakeButton.onClick.RemoveListener(BuyShake);
        expandButton.onClick.RemoveListener(BuyWide);
        tallExpandButton.onClick.RemoveListener(BuyTall);
    }

    private static void SetLabel(Button button, string text) =>
        button.GetComponentInChildren<TextMeshProUGUI>().text = text;

    private void OnStateChanged(GameState state)
    {
        if (state != GameState.GameOver) return;
        shakeButton.gameObject.SetActive(false);
        expandButton.gameObject.SetActive(false);
        tallExpandButton.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        shakeButton.interactable = CanShake;
        expandButton.interactable = CanExpand(ExpandKind.Wide);
        tallExpandButton.interactable = CanExpand(ExpandKind.Tall);
    }

    private void BuyWide() => BuyExpand(ExpandKind.Wide);
    private void BuyTall() => BuyExpand(ExpandKind.Tall);

    private void BuyExpand(ExpandKind kind)
    {
        if (!CanExpand(kind) || !gold.TrySpend(Price(kind))) return;
        expander.Begin(kind);
        ExpandStarted?.Invoke();
    }

    private void BuyShake()
    {
        if (!CanShake || !gold.TrySpend(prices.shakePrice)) return;
        shaker.Begin(game.Pieces);
        ShakeStarted?.Invoke();
    }
}
