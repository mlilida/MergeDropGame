using UnityEngine;

/// <summary>
/// 부딪히거나 눌리면 Body(콜라이더+Visual)를 접점 법선 방향으로 찌그러뜨린다. 액체처럼 보이도록
/// 탄성 스프링 대신 "빠르게 퍼지고, 점성 있게 천천히 모이는" 비대칭 감쇠로 변형률을 움직인다(출렁임 없음).
/// 면적을 유지하도록 법선 방향 스케일 × 수직 방향 스케일 = 1.
/// - 부딪힘: 충돌 순간 법선 방향 상대 속도에 비례한 변형률까지 빠르게 퍼진 뒤 천천히 돌아온다.
/// - 눌림: 받는 접촉 힘(자기 무게·쌓인 무게)만큼 퍼진 상태를 유지한다. 바닥에 가만히 있어도 조금 퍼져 있다.
/// 판정(드롭 범위·게임오버)은 Piece.Radius의 원을 쓰므로 변형의 영향을 받지 않는다.
/// </summary>
[RequireComponent(typeof(Piece))]
public class SlimeDeform : MonoBehaviour
{
    [Tooltip("최대 변형률. 법선 방향 스케일의 최소값은 1 - 이 값")]
    [SerializeField, Range(0f, 0.6f)] private float maxSquash = 0.4f;
    [Tooltip("부딪힐 때 법선 방향 상대 속도 1m/s당 퍼지는 변형률")]
    [SerializeField, Min(0f)] private float impactSquashPerSpeed = 0.08f;
    [Tooltip("이 속도(m/s) 미만의 부딪힘은 무시한다. 쌓인 더미의 미세한 접촉으로 떨리지 않게")]
    [SerializeField, Min(0f)] private float minImpactSpeed = 0.3f;
    [Tooltip("받는 접촉 힘이 자기 무게 1배일 때 유지되는 변형률(눌림). 바닥에 혼자 놓였을 때 이만큼 퍼져 있다")]
    [SerializeField, Min(0f)] private float squashPerWeight = 0.1f;
    [Tooltip("눌림으로 유지되는 변형률의 상한. 쌓인 더미가 떨리지 않도록 maxSquash보다 작게 둔다")]
    [SerializeField, Range(0f, 0.6f)] private float maxPressureSquash = 0.25f;
    [Tooltip("퍼질 때의 시간 상수(초). 작을수록 철퍽 빠르게 퍼진다")]
    [SerializeField, Min(0.001f)] private float spreadTime = 0.06f;
    [Tooltip("원형으로 돌아올 때의 시간 상수(초). 클수록 끈적하게 천천히 모인다")]
    [SerializeField, Min(0.001f)] private float recoverTime = 0.8f;
    [Tooltip("눌림 방향이 새 접점 방향을 따라가는 비율(물리 스텝당). 부딪힘은 즉시 그 방향")]
    [SerializeField, Range(0f, 1f)] private float directionFollow = 0.3f;

    private Piece piece;
    private Transform body;

    private float squash;       // 현재 변형률 (0 = 원형, 양수 = 법선 방향으로 눌림)
    private float impactPeak;   // 부딪힘으로 퍼지는 중인 목표. 도달하면 0으로 돌려 복원을 시작한다
    // 법선은 방향(부호)이 아니라 축이 중요하므로 각도를 2배로 표현한다 (cos2θ, sin2θ)
    private Vector2 axis2 = Vector2.right;

    // 직전 물리 스텝의 충돌 콜백에서 모은 값
    private float stepForce;
    private Vector2 stepAxis2;
    private float stepImpact;
    private Vector2 stepImpactAxis2;

    private void Awake()
    {
        piece = GetComponent<Piece>();
        body = piece.Body;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        for (int i = 0; i < collision.contactCount; i++)
        {
            var contact = collision.GetContact(i);
            float speed = Mathf.Abs(Vector2.Dot(collision.relativeVelocity, contact.normal));
            if (speed > stepImpact)
            {
                stepImpact = speed;
                stepImpactAxis2 = ToAxis2(contact.normal);
            }
        }
        AccumulatePressure(collision);
    }

    private void OnCollisionStay2D(Collision2D collision) => AccumulatePressure(collision);

    private void AccumulatePressure(Collision2D collision)
    {
        float dt = Time.fixedDeltaTime;
        for (int i = 0; i < collision.contactCount; i++)
        {
            var contact = collision.GetContact(i);
            float force = contact.normalImpulse / dt;
            if (force <= 0f) continue;

            stepForce += force;
            stepAxis2 += force * ToAxis2(contact.normal);
        }
    }

    private static Vector2 ToAxis2(Vector2 n) => new(n.x * n.x - n.y * n.y, 2f * n.x * n.y);

    private void FixedUpdate()
    {
        // FixedUpdate는 물리 시뮬레이션 전에 돌므로, 모인 값은 직전 스텝의 충돌 결과다
        bool impacted = stepImpact >= minImpactSpeed;
        if (impacted)
        {
            float peak = Mathf.Min(stepImpact * impactSquashPerSpeed, maxSquash);
            if (peak > squash && peak > impactPeak)
            {
                axis2 = stepImpactAxis2.normalized;
                impactPeak = peak;
            }
        }
        else if (stepAxis2.sqrMagnitude > 1e-8f)
        {
            axis2 = Vector2.Lerp(axis2, stepAxis2.normalized, directionFollow).normalized;
        }

        // 부딪힌 스텝의 큰 충격력은 눌림으로 치지 않는다
        var rb = piece.Rigidbody;
        float weight = rb.mass * Physics2D.gravity.magnitude * Mathf.Max(rb.gravityScale, 0.0001f);
        float pressure = impacted ? 0f : Mathf.Min(stepForce / weight * squashPerWeight, maxPressureSquash);

        stepForce = 0f;
        stepAxis2 = Vector2.zero;
        stepImpact = 0f;

        // 퍼질 때는 빠르게, 모일 때는 천천히 (지수 감쇠, 목표를 넘어가지 않으므로 출렁임 없음)
        float target = Mathf.Max(pressure, impactPeak);
        float tau = target > squash ? spreadTime : recoverTime;
        squash = Mathf.Lerp(squash, target, 1f - Mathf.Exp(-Time.fixedDeltaTime / tau));

        // 부딪힘 목표에 거의 닿으면 복원을 시작한다
        if (impactPeak > 0f && squash >= impactPeak * 0.95f) impactPeak = 0f;

        Apply();
    }

    private void Apply()
    {
        // 로컬 x축을 법선 방향에 맞추고 x로 눌리고 y로 늘어난다
        float angle = Mathf.Atan2(axis2.y, axis2.x) * 0.5f * Mathf.Rad2Deg;
        body.rotation = Quaternion.Euler(0f, 0f, angle);
        float sx = 1f - squash;
        body.localScale = new Vector3(sx, 1f / sx, 1f);
    }
}
