using UnityEngine;

/// <summary>카메라 종횡비가 바뀌면 종이를 비율 그대로 확대해 화면을 채운다.</summary>
[ExecuteAlways, RequireComponent(typeof(SpriteRenderer))]
public class PaperBackground : MonoBehaviour
{
    private Camera cam;
    private SpriteRenderer paper;

    private void OnEnable()
    {
        cam = GetComponentInParent<Camera>();
        paper = GetComponent<SpriteRenderer>();
        LateUpdate();
    }

    private void LateUpdate()
    {
        if (!cam || !paper || !paper.sprite) return;
        Vector2 size = paper.sprite.bounds.size;
        float height = cam.orthographicSize * 2f;
        float scale = Mathf.Max(height / size.y, height * cam.aspect / size.x);
        if (!Mathf.Approximately(transform.localScale.x, scale))
            transform.localScale = new Vector3(scale, scale, 1f);
    }
}
