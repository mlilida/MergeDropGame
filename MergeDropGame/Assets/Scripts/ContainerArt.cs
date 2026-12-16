using UnityEngine;

/// <summary>
/// 미리 구운 바구니 그림(기본·확장)을 보여 준다. 그림은 바닥(Floor)의 자식이라 흔들기 때 같이 움직인다.
/// 확장하는 동안에는 두 벽 사이 거리로 진행도를 구해 기본 그림에서 확장 그림으로 서서히 바꾼다.
/// </summary>
public class ContainerArt : MonoBehaviour
{
    [SerializeField] private Transform leftWall;
    [SerializeField] private Transform rightWall;
    [SerializeField] private SpriteRenderer defaultArt;
    [SerializeField] private SpriteRenderer expandedArt;
    [Tooltip("확장 때 벽 사이가 늘어나는 거리. ContainerExpander.extraWidth와 같게 둔다")]
    [SerializeField, Min(0.01f)] private float extraWidth = 3f;

    private float baseGap;

    private void Awake()
    {
        baseGap = Gap();
        Apply(0f);
    }

    private void LateUpdate() => Apply(Mathf.InverseLerp(baseGap, baseGap + extraWidth, Gap()));

    private float Gap() => rightWall.position.x - leftWall.position.x;

    private void Apply(float t)
    {
        SetAlpha(defaultArt, 1f - t);
        SetAlpha(expandedArt, t);
    }

    private static void SetAlpha(SpriteRenderer sr, float a)
    {
        var c = sr.color;
        c.a = a;
        sr.color = c;
        sr.enabled = a > 0.001f;
    }
}
