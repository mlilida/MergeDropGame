using UnityEngine;

public enum ExpandKind
{
    /// <summary>벽을 평행 이동해 입구 9→12, 바닥 6→9.</summary>
    Wide,
    /// <summary>바닥은 두고 벽을 기울기 그대로 위로 늘려 높이 6.5→9.5.</summary>
    Tall,
}

/// <summary>
/// 컨테이너를 가로(Wide)나 세로(Tall)로 넓힌다. 종류마다 한 판에 한 번, 둘 다 쓰면 넓고 높은 컨테이너가 된다.
/// 재시작 시 씬 기본값을 사용한다.
/// </summary>
public class ContainerExpander : MonoBehaviour
{
    [SerializeField] private Rigidbody2D left;
    [SerializeField] private Rigidbody2D right;
    [SerializeField] private BoxCollider2D floor;
    [SerializeField] private BoxCollider2D lid;
    [SerializeField] private SpriteRenderer floorArt;
    [Tooltip("가로 확장 때 벽 사이가 늘어나는 거리")]
    [SerializeField, Min(0f)] private float extraWidth = 3f;
    [Tooltip("세로 확장 때 벽 위 끝이 올라가는 높이. 벽은 기울기를 유지한 채 늘어난다")]
    [SerializeField, Min(0f)] private float extraHeight = 3f;
    [SerializeField, Min(0.02f)] private float duration = 1.2f;

    private BoxCollider2D leftBox, rightBox;
    private Vector2 leftStart, rightStart;
    private float floorWidth, elapsed;
    private float extraLength, leftLength, rightLength, leftOffset, rightOffset;

    public bool UsedWide { get; private set; }
    public bool UsedTall { get; private set; }
    public bool Active { get; private set; }
    public ExpandKind Kind { get; private set; }
    public Rigidbody2D LeftWall => left;
    public Rigidbody2D RightWall => right;
    public BoxCollider2D Floor => floor;
    /// <summary>벽 위 끝 높이(월드).</summary>
    public float TopY => Mathf.Max(leftBox.bounds.max.y, rightBox.bounds.max.y);
    /// <summary>확장이 끝났을 때 한 번.</summary>
    public event System.Action Finished;

    public bool Used(ExpandKind kind) => kind == ExpandKind.Wide ? UsedWide : UsedTall;

    private void Awake()
    {
        leftBox = left.GetComponent<BoxCollider2D>();
        rightBox = right.GetComponent<BoxCollider2D>();
    }

    public void Begin(ExpandKind kind)
    {
        Kind = kind;
        Active = true;
        elapsed = 0f;
        if (kind == ExpandKind.Wide)
        {
            UsedWide = true;
            leftStart = left.position;
            rightStart = right.position;
            floorWidth = floor.size.x;
            lid.size += Vector2.right * extraWidth;
        }
        else
        {
            UsedTall = true;
            // 벽 길이 방향으로 늘려 위 끝이 extraHeight만큼 올라가게 한다
            Vector2 up = WallUp(left);
            extraLength = extraHeight / Mathf.Max(0.01f, up.y);
            leftLength = leftBox.size.y;
            rightLength = rightBox.size.y;
            leftOffset = leftBox.offset.y;
            rightOffset = rightBox.offset.y;
            // 뚜껑(바닥 기준 로컬)을 새 입구 높이로 올리고 넓어진 입구만큼 늘린다
            lid.offset += Vector2.up * extraHeight;
            lid.size += Vector2.right * (2f * extraLength * Mathf.Abs(up.x));
        }
    }

    /// <summary>벽 콜라이더의 길이 방향 중 위쪽.</summary>
    private static Vector2 WallUp(Rigidbody2D wall)
    {
        Vector2 up = wall.transform.up;
        return up.y < 0f ? -up : up;
    }

    private void FixedUpdate()
    {
        if (!Active) return;
        if (elapsed >= duration)
        {
            Active = false;
            Finished?.Invoke();
            return;
        }

        elapsed += Time.fixedDeltaTime;
        if (elapsed + 0.00001f >= duration) elapsed = duration;
        float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);

        if (Kind == ExpandKind.Wide)
        {
            float width = extraWidth * t;
            Vector2 shift = Vector2.right * (width * 0.5f);
            left.MovePosition(leftStart - shift);
            right.MovePosition(rightStart + shift);
            floor.size = new Vector2(floorWidth + width, floor.size.y);
            if (floorArt != null) floorArt.size = floor.size;
        }
        else
        {
            // 아래 끝은 그대로 두고 위로만 자라도록 길이의 절반만큼 중심을 올린다
            float grow = extraLength * t;
            Grow(leftBox, leftLength, leftOffset, grow);
            Grow(rightBox, rightLength, rightOffset, grow);
        }
    }

    private static void Grow(BoxCollider2D box, float length, float offset, float grow)
    {
        float sign = box.transform.up.y < 0f ? -1f : 1f;
        box.size = new Vector2(box.size.x, length + grow);
        box.offset = new Vector2(box.offset.x, offset + sign * grow * 0.5f);
    }
}
