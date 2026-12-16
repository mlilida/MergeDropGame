using UnityEngine;

/// <summary>
/// 미리 구운 바구니 그림(기본·확장)을 보여 준다. 그림은 바닥(Floor)의 자식이라 흔들기 때 같이 움직인다.
/// 확장 중에는 양쪽 벽과 곡선을 보존하고 바닥 중앙만 늘린다.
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
        // 스프라이트 양쪽의 고정 영역에 벽이 포함되어 기울기와 두께가 유지된다.
        var sprite = defaultArt.sprite;
        var size = sprite.rect.size / sprite.pixelsPerUnit;
        size.x += extraWidth * t;
        defaultArt.size = size;
        defaultArt.enabled = t < 0.9999f;
        expandedArt.enabled = !defaultArt.enabled;
    }
}
