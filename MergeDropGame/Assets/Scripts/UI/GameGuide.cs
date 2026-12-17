using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

[DefaultExecutionOrder(100)]
public sealed class GameGuide : MonoBehaviour
{
    [SerializeField] private GameManager game;
    [SerializeField] private Font typeface;

    [SerializeField] private Button guideButton;
    [SerializeField] private Button journalButton;
    [SerializeField] private Image[] slots;
    [SerializeField] private Sprite unknownIcon;
    private static readonly string[] Names = {
        "파랑", "보라", "흰색", "검정", "무지개", "미러볼", "공룡", "마그마", "얼음", "태양", "블랙홀"
    };
    private static readonly Color Ink = new Color32(20, 42, 81, 255);
    private static readonly Color Blue = new Color32(48, 120, 199, 255);
    private static readonly Color Pale = new Color32(225, 241, 255, 255);
    private TMP_FontAsset font;
    private Sprite rounded;
    private RectTransform modal, help, book, hint;
    private float hintTime;
    private SlimeJournal journal;
    private bool showingHelp;

    private void Start()
    {
        font = TMP_FontAsset.CreateFontAsset(typeface);
        rounded = MakeRoundedSprite();
        var canvas = (RectTransform)transform;
        guideButton.onClick.AddListener(() => Open(true));
        journalButton.onClick.AddListener(() => Open(false));
        modal = Box(canvas, "GuideOverlay", 0, 0, 0, 0, new Color(0.01f,.04f,.13f,.78f), false);
        modal.anchorMin = Vector2.zero;
        modal.anchorMax = Vector2.one;
        modal.GetComponent<Image>().raycastTarget = true;
        modal.gameObject.SetActive(false);
        BuildHelp();
        journal = game.Journal;
        RefreshBook();
        journal.Changed += RefreshBook;
        game.StateChanged += StateChanged;
        // GameManager.Start가 시간 배율을 설정한 뒤 첫 입력 전에 안내한다.

        if (!journal.HelpRead) Open(true);
    }

    private void OnDestroy()
    {
        if (journal != null) journal.Changed -= RefreshBook;
        if (game) game.StateChanged -= StateChanged;
        if (rounded) { Destroy(rounded.texture); Destroy(rounded); }
        if (font)
        {
            foreach (var atlas in font.atlasTextures) Destroy(atlas);
            Destroy(font.material);
            Destroy(font);
        }
    }

    private void Open(bool instructions)
    {
        if (!game.BeginGuide()) return;
        if (!instructions && hint) hint.gameObject.SetActive(false);
        showingHelp = instructions;
        help.gameObject.SetActive(instructions);
        book.gameObject.SetActive(!instructions);
        modal.gameObject.SetActive(true);
        modal.SetAsLastSibling();
    }

    private void StateChanged(GameState state)
    {
        bool visible = state == GameState.Playing;
        journalButton.gameObject.SetActive(visible);
        guideButton.gameObject.SetActive(visible);
        if (state == GameState.Guide || !modal.gameObject.activeSelf) return;
        modal.gameObject.SetActive(false);
        if (showingHelp) journal.HelpRead = true;
    }

    private void Update()
    {
        if (game.State != GameState.Playing || game.Showcasing) return;
        if (journal.HintPending)
        {
            journal.HintPending = false;
            journal.HintShown = true;
            hint = Box(journalButton.transform as RectTransform, "JournalHint", 0, 138, 870, 106, Color.white);
            Label(hint, "아래 아이콘을 눌러 슬라임 도감을 열어 보세요!", 0, 0, 846, 94, 39, Ink);
            Clickable(hint, () => Open(false));
            hintTime = 4f;
        }
        if (hint && hint.gameObject.activeSelf && (hintTime -= Time.deltaTime) <= 0f)
            hint.gameObject.SetActive(false);
    }

    private void BuildHelp()
    {
        help = Box(modal, "HowToPlay", 0, 0, 912, 1160, Color.white);
        Label(help, "게임 방법", 0, 458, 760, 100, 78, Ink);
        var demo = Box(help, "MergeExample", 0, 263, 800, 224, Pale);
        Icon(demo, 0, -264, 0, 116);
        Label(demo, "+", -150, 0, 84, 88, 64, Ink);
        Icon(demo, 0, -34, 0, 116);
        Label(demo, "=", 92, 0, 84, 88, 64, Ink);
        Icon(demo, 1, 244, 0, 160);
        Tip(0, "1", "마우스를 움직여 자리를 고르고\n클릭해서 슬라임을 떨어뜨려요.");
        Tip(1, "2", "같은 슬라임끼리 닿으면 합쳐져요.\n골드로 아래 아이템을 써 보세요.");
        Tip(2, "3", "슬라임이 화면 밖으로 완전히\n벗어나면 게임이 끝나요.");
        ButtonAt(help, "CloseHelp", 0, -463, 600, 130, Blue, "확인", 56, game.CloseGuide);
    }

    private void Tip(int row, string number, string message)
    {
        float y = 55 - row * 154;
        var badge = Box(help, "Step", -342, y, 76, 76, Blue);
        Label(badge, number, 0, 0, 70, 70, 48, Color.white);
        Label(help, message, 62, y, 680, 144, 43, Ink).alignment = TextAlignmentOptions.MidlineLeft;
    }

    private void RefreshBook()
    {
        foreach (var slot in slots) slot.gameObject.SetActive(false);
        if (book) Destroy(book.gameObject);
        int count = 0;
        int total = game.Config.TierCount;
        for (int i = 0; i < total; i++) if (journal.Contains(i)) count++;
        int visibleCount = Mathf.Min(total, count + 1);
        // 미발견 표시는 한 칸만 차지한다. 가운데 피벗과 양끝 여백은 유지한다.
        var row = slots[0].transform.parent.GetComponent<HorizontalLayoutGroup>();
        float width = slots[0].rectTransform.rect.width * visibleCount + row.spacing * (visibleCount - 1);
        ((RectTransform)journalButton.transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width + 46f);
        int rows = (visibleCount + 2) / 3;
        float height = 368 + rows * 258;
        book = Box(modal, "SlimeBook", 0, 0, 920, height, Blue);
        Box(book, "Paper", 0, 0, 892, height-28, Color.white);
        Label(book, "슬라임 도감", 0, height/2-103, 580, 106, 68, Ink);
        ButtonAt(book, "CloseBook", 0, -height/2+104, 540, 118, Blue, "닫기", 52, game.CloseGuide);
        int index = 0;
        for (int tier = 0; tier <= total; tier++)
        {
            bool locked = tier == total;
            if (locked && count == total) break;
            if (!locked && !journal.Contains(tier)) continue;
            slots[index].sprite = locked ? unknownIcon : SlimeSprite(tier);
            slots[index].gameObject.SetActive(true);
            var card = Box(book, "Card", (index % 3 - 1)*268, height/2-300-index/3*258,
                244, 236, locked ? Ink : Pale);
            if (locked)
            {
                Label(card, "?", 0, 0, 190, 190, 110, Color.white);
            }
            else
            {
                Icon(card, tier, 0, 26, 146);
                Label(card, Names[tier], 0, -74, 230, 66, 40, Ink);
            }
            index++;
        }
    }

    private void Icon(RectTransform parent, int tier, float x, float y, float size)
    {
        var icon = Box(parent, "Slime", x, y, size, size, Color.white, false).GetComponent<Image>();
        icon.sprite = SlimeSprite(tier);
    }

    private Sprite SlimeSprite(int tier) => game.Config.Get(tier).prefab.Visual.GetComponentInChildren<SpriteRenderer>().sprite;

    private RectTransform Box(RectTransform parent, string name, float x, float y, float w, float h, Color color, bool round = true)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        var rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(w,h);
        rect.anchoredPosition = new Vector2(x,y);
        image.color = color;
        image.raycastTarget = false;
        if (round) { image.sprite = rounded; image.type = Image.Type.Sliced; }
        return rect;
    }

    private TextMeshProUGUI Label(RectTransform parent, string value, float x, float y, float w, float h, float size, Color color)
    {
        var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.rectTransform.SetParent(parent, false);
        label.rectTransform.sizeDelta = new Vector2(w,h);
        label.rectTransform.anchoredPosition = new Vector2(x,y);
        label.font = font;
        label.fontSize = size;
        label.text = value;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        return label;
    }

    private Button ButtonAt(RectTransform parent, string name, float x, float y, float w, float h, Color color, string caption, float size, UnityAction action)
    {
        var rect = Box(parent, name, x, y, w, h, color);
        Label(rect, caption, 0, 0, w, h, size, Color.white);
        return Clickable(rect, action);
    }

    private static Button Clickable(RectTransform rect, UnityAction action)
    {
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.targetGraphic.raycastTarget = true;
        rect.gameObject.AddComponent<ButtonSound>();
        button.onClick.AddListener(action);
        return button;
    }

    private static Sprite MakeRoundedSprite()
    {
        const int r = 34;
        var texture = new Texture2D(2*r, 2*r, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y=0; y<2*r; y++)
        for (int x=0; x<2*r; x++)
        {
            float a = Mathf.Clamp01(r - new Vector2(x-r+.5f, y-r+.5f).magnitude);
            texture.SetPixel(x,y,new Color(1,1,1,a));
        }
        texture.Apply();
        return Sprite.Create(texture, new Rect(0,0,2*r,2*r), Vector2.one*.5f, 100, 0,
            SpriteMeshType.FullRect, Vector4.one*(r-1));
    }
}
