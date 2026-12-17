using System.Collections.Generic;
using UnityEngine;

/// <summary>벽과 바닥은 물리 스텝에서 이동하고, 자식 스프라이트는 보간된 벽을 따라간다.</summary>
public class ContainerShaker : MonoBehaviour
{
    [SerializeField] private Rigidbody2D left;
    [SerializeField] private Rigidbody2D right;
    [SerializeField] private Rigidbody2D floor;
    [SerializeField] private BoxCollider2D lid;
    [SerializeField, Min(0.02f)] private float duration = 5f;
    [SerializeField, Min(0f)] private float amplitude = 0.3f;
    [SerializeField, Min(0f)] private float frequency = 4f;
    [Tooltip("입구 위로 삐져나온 슬라임이 있을 때 뚜껑을 그 슬라임 윗면보다 이만큼 위에 둔다")]
    [SerializeField, Min(0f)] private float lidClearance = 0.05f;

    private Vector2 leftStart, rightStart, floorStart;
    private Vector2 lidDefaultOffset;
    private float elapsed;

    public bool Active { get; private set; }
    /// <summary>남은 흔들기 시간(초). 흔들지 않을 때는 0.</summary>
    public float Remaining => Active ? Mathf.Max(0f, duration - elapsed) : 0f;

    private void Awake()
    {
        lid.enabled = false;
    }

    /// <summary>
    /// 흔들기를 시작한다. 입구 위로 삐져나온 슬라임이 있으면 뚜껑과 겹쳐 세게 튕겨 나가지 않게
    /// 뚜껑을 가장 높은 슬라임 윗면 위로 올린다.
    /// </summary>
    public void Begin(IReadOnlyList<Piece> pieces)
    {
        leftStart = left.position;
        rightStart = right.position;
        floorStart = floor.position;
        // 세로 확장이 뚜껑 기본 위치를 입구 높이로 옮기므로 매번 다시 읽는다
        lidDefaultOffset = lid.offset;
        elapsed = 0f;
        PlaceLid(pieces);
        lid.enabled = true;
        Active = true;
    }

    private void PlaceLid(IReadOnlyList<Piece> pieces)
    {
        float halfHeight = lid.size.y * 0.5f;
        float bottomLocal = lidDefaultOffset.y - halfHeight;
        float top = float.NegativeInfinity;
        foreach (var piece in pieces)
            if (!piece.IsMerging)
                top = Mathf.Max(top, piece.Rigidbody.position.y + piece.Radius);

        if (!float.IsNegativeInfinity(top))
        {
            float needed = floor.transform.InverseTransformPoint(new Vector3(0f, top + lidClearance, 0f)).y;
            bottomLocal = Mathf.Max(bottomLocal, needed);
        }
        lid.offset = new Vector2(lidDefaultOffset.x, bottomLocal + halfHeight);
    }

    private void FixedUpdate()
    {
        if (!Active) return;
        // 마지막 MovePosition이 실제로 적용된 다음 스텝에만 뚜껑을 연다.
        if (elapsed + 0.00001f >= duration)
        {
            lid.enabled = false;
            lid.offset = lidDefaultOffset;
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
}
