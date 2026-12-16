using UnityEngine;

/// <summary>벽과 바닥은 물리 스텝에서 이동하고, 윤곽선은 보간된 벽을 따라간다.</summary>
public class ContainerShaker : MonoBehaviour
{
    [SerializeField] private Rigidbody2D left;
    [SerializeField] private Rigidbody2D right;
    [SerializeField] private Rigidbody2D floor;
    [SerializeField] private BoxCollider2D lid;
    [SerializeField] private LineRenderer outline;
    [SerializeField, Min(0.02f)] private float duration = 1f;
    [SerializeField, Min(0f)] private float amplitude = 0.3f;
    [SerializeField, Min(0f)] private float frequency = 4f;

    private Vector2 leftStart, rightStart, floorStart;
    private float elapsed;
    private readonly Vector3[] corners = new Vector3[4];
    private readonly Vector3[] rendered = new Vector3[4];
    private float initialLeft, initialRight;

    public bool Active { get; private set; }

    private void Awake()
    {
        outline.GetPositions(corners);
        initialLeft = left.position.x;
        initialRight = right.position.x;
        lid.enabled = false;
    }

    public bool CanShake(GameManager game)
    {
        float rim = floor.position.y + lid.offset.y - lid.size.y * 0.5f;
        foreach (var piece in game.Pieces)
            if (!piece.IsMerging && piece.Rigidbody.position.y + piece.Radius > rim)
                return false;
        return true;
    }

    public void Begin()
    {
        leftStart = left.position;
        rightStart = right.position;
        floorStart = floor.position;
        elapsed = 0f;
        lid.enabled = true;
        Active = true;
    }

    private void FixedUpdate()
    {
        if (!Active) return;
        // 마지막 MovePosition이 실제로 적용된 다음 스텝에만 뚜껑을 연다.
        if (elapsed + 0.00001f >= duration)
        {
            lid.enabled = false;
            Active = false;
            return;
        }

        elapsed = Mathf.Min(duration, elapsed + Time.fixedDeltaTime);
        float x = elapsed + 0.00001f >= duration ? 0f : amplitude * Mathf.Sin(2f * Mathf.PI * frequency * elapsed);
        Vector2 shift = Vector2.right * x;
        left.MovePosition(leftStart + shift);
        right.MovePosition(rightStart + shift);
        floor.MovePosition(floorStart + shift);
    }

    private void LateUpdate()
    {
        float dxLeft = left.transform.position.x - initialLeft;
        float dxRight = right.transform.position.x - initialRight;
        for (int i = 0; i < corners.Length; i++)
            rendered[i] = corners[i] + Vector3.right * (i < 2 ? dxLeft : dxRight);
        outline.SetPositions(rendered);
    }
}
