using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 슬라임이 다른 슬라임이나 컨테이너에 닿으면 그 자리에서 철퍽 달라붙게 한다.
/// 닿는 순간 접점에 말랑한 FixedJoint2D를 만들어 서로(또는 컨테이너에) 고정한다.
/// - 같은 단계끼리는 붙이지 않는다(바로 머지되므로).
/// - 조인트는 일정 힘(자기 무게의 breakWeight배)을 넘으면 끊어지고, 잠시 뒤 다시 닿으면 또 붙는다.
/// - 슬라임 한 쌍은 인스턴스 ID가 작은 쪽만 조인트를 만든다.
/// - 상대가 머지 등으로 사라지면 남은 조인트를 지운다(빈 connectedBody는 월드에 고정되므로).
/// </summary>
[RequireComponent(typeof(Piece))]
public class SlimeStick : MonoBehaviour
{
    [Tooltip("컨테이너(벽·바닥)에도 달라붙는지")]
    [SerializeField] private bool stickToContainer = true;
    [Tooltip("붙은 자리의 말랑함(Hz). 0이면 완전히 단단하게 고정, 작을수록 출렁이며 붙어 있다")]
    [SerializeField, Min(0f)] private float stickFrequency = 6f;
    [Tooltip("붙은 자리의 감쇠비. 1이면 출렁임 없이 붙는다")]
    [SerializeField, Range(0f, 1f)] private float stickDampingRatio = 1f;
    [Tooltip("이 힘(자기 무게의 배수)을 넘으면 떨어진다")]
    [SerializeField, Min(0f)] private float breakWeight = 4f;
    [Tooltip("떨어진 뒤 같은 상대에게 다시 붙기까지 기다리는 시간(초)")]
    [SerializeField, Min(0f)] private float restickDelay = 0.5f;

    private Piece piece;
    private readonly Dictionary<Rigidbody2D, FixedJoint2D> joints = new();
    private readonly Dictionary<Rigidbody2D, float> blockedUntil = new();
    private readonly List<Rigidbody2D> removeBuffer = new();

    private void Awake()
    {
        piece = GetComponent<Piece>();
    }

    private void OnCollisionEnter2D(Collision2D collision) => TryStick(collision);
    private void OnCollisionStay2D(Collision2D collision) => TryStick(collision);

    private void TryStick(Collision2D collision)
    {
        if (piece.IsMerging) return;
        var other = collision.rigidbody;
        if (other == null || other == piece.Rigidbody) return;

        if (other.TryGetComponent(out Piece otherPiece))
        {
            if (otherPiece.IsMerging || otherPiece.Tier == piece.Tier) return;
            if (GetInstanceID() > otherPiece.GetInstanceID()) return;
        }
        else if (!stickToContainer)
        {
            return;
        }

        if (joints.TryGetValue(other, out var existing) && existing != null) return;
        if (blockedUntil.TryGetValue(other, out float until) && Time.time < until) return;

        // 철퍽: 붙는 순간 상대 속도를 없앤다. 그대로 조인트를 걸면 충돌 속도를 조인트가 받아 바로 끊어진다
        var self = piece.Rigidbody;
        if (other.bodyType == RigidbodyType2D.Dynamic)
        {
            Vector2 shared = (self.linearVelocity * self.mass + other.linearVelocity * other.mass) / (self.mass + other.mass);
            self.linearVelocity = shared;
            other.linearVelocity = shared;
            float sharedSpin = (self.angularVelocity * self.mass + other.angularVelocity * other.mass) / (self.mass + other.mass);
            self.angularVelocity = sharedSpin;
            other.angularVelocity = sharedSpin;
        }
        else
        {
            self.linearVelocity = other.linearVelocity;
            self.angularVelocity = 0f;
        }

        var joint = gameObject.AddComponent<FixedJoint2D>();
        joint.connectedBody = other;
        joint.enableCollision = true;
        joint.autoConfigureConnectedAnchor = true;
        joint.anchor = transform.InverseTransformPoint(collision.GetContact(0).point);
        joint.frequency = stickFrequency;
        joint.dampingRatio = stickDampingRatio;
        float weight = piece.Rigidbody.mass * Physics2D.gravity.magnitude;
        joint.breakForce = breakWeight * weight;
        joint.breakTorque = breakWeight * weight * piece.Radius;
        joints[other] = joint;
    }

    private void OnJointBreak2D(Joint2D broken)
    {
        if (broken.connectedBody != null)
        {
            joints.Remove(broken.connectedBody);
            blockedUntil[broken.connectedBody] = Time.time + restickDelay;
        }
    }

    private void FixedUpdate()
    {
        // 상대가 사라진(머지된) 조인트는 월드에 고정되므로 물리 스텝 전에 지운다
        removeBuffer.Clear();
        foreach (var pair in joints)
            if (pair.Key == null || pair.Value == null || pair.Value.connectedBody == null) removeBuffer.Add(pair.Key);
        foreach (var key in removeBuffer)
        {
            if (joints.TryGetValue(key, out var j) && j != null)
            {
                j.enabled = false; // Destroy는 프레임 끝에 처리되므로 이번 스텝부터 바로 끈다
                Destroy(j);
            }
            joints.Remove(key);
        }
    }
}
