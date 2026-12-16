using UnityEngine;

/// <summary>벽을 평행 이동해 입구 9→12, 바닥 6→9. 재시작 시 씬 기본값을 사용한다.</summary>
public class ContainerExpander : MonoBehaviour
{
    [SerializeField] private Rigidbody2D left;
    [SerializeField] private Rigidbody2D right;
    [SerializeField] private BoxCollider2D floor;
    [SerializeField] private BoxCollider2D lid;
    [SerializeField] private SpriteRenderer floorArt;
    [SerializeField, Min(0f)] private float extraWidth = 3f;
    [SerializeField, Min(0.02f)] private float duration = 0.5f;

    private Vector2 leftStart, rightStart;
    private float floorWidth, elapsed;
    public bool Used { get; private set; }
    public bool Active { get; private set; }

    public void Begin()
    {
        Used = Active = true;
        leftStart = left.position;
        rightStart = right.position;
        floorWidth = floor.size.x;
        lid.size += Vector2.right * extraWidth;
    }

    private void FixedUpdate()
    {
        if (!Active) return;
        if (elapsed >= duration)
        {
            Active = false;
            return;
        }

        elapsed += Time.fixedDeltaTime;
        if (elapsed + 0.00001f >= duration) elapsed = duration;
        float width = Mathf.SmoothStep(0f, extraWidth, elapsed / duration);
        Vector2 shift = Vector2.right * (width * 0.5f);
        left.MovePosition(leftStart - shift);
        right.MovePosition(rightStart + shift);
        floor.size = new Vector2(floorWidth + width, floor.size.y);
        if (floorArt != null) floorArt.size = floor.size;
    }
}
