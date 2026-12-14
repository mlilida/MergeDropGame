using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 마우스 x로 드롭 위치를 옮기고 클릭하면 조각을 떨어뜨린다. 다음 조각을 미리 보여 준다.
/// </summary>
public class DropController : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private Camera cam;
    [Tooltip("들고 있는 조각 표시. 이 오브젝트의 y가 드롭 높이")]
    [SerializeField] private SpriteRenderer dropPoint;
    [SerializeField] private SpriteRenderer nextPreview;
    [SerializeField] private float dropCooldown = 0.5f;

    private int currentTier;
    private int nextTier;
    private float cooldownLeft;

    public int CurrentTier => currentTier;
    public int NextTier => nextTier;

    private void Start()
    {
        currentTier = manager.Config.RandomDropTier();
        nextTier = manager.Config.RandomDropTier();
        cooldownLeft = 0f;
        RefreshVisuals();
        MoveTo(0f);
    }

    private void Update()
    {
        if (manager.IsGameOver)
        {
            dropPoint.enabled = false;
            return;
        }

        if (cooldownLeft > 0f)
        {
            cooldownLeft -= Time.deltaTime;
            if (cooldownLeft <= 0f) dropPoint.enabled = true;
        }

        var mouse = Mouse.current;
        if (mouse == null) return;

        Vector3 screen = mouse.position.ReadValue();
        screen.z = -cam.transform.position.z;
        MoveTo(cam.ScreenToWorldPoint(screen).x);

        if (mouse.leftButton.wasPressedThisFrame) DropAt(dropPoint.transform.position.x);
    }

    /// <summary>x 위치(벽 안쪽으로 제한)에서 현재 조각을 떨어뜨린다.</summary>
    public void DropAt(float x)
    {
        if (manager.IsGameOver || cooldownLeft > 0f) return;

        MoveTo(x);
        manager.SpawnPiece(currentTier, dropPoint.transform.position);

        currentTier = nextTier;
        nextTier = manager.Config.RandomDropTier();
        cooldownLeft = dropCooldown;
        dropPoint.enabled = false;
        RefreshVisuals();
    }

    private void MoveTo(float x)
    {
        float r = manager.Config.Get(currentTier).radius;
        float clamped = Mathf.Clamp(x, manager.InnerLeft + r, manager.InnerRight - r);
        var p = dropPoint.transform.position;
        dropPoint.transform.position = new Vector3(clamped, p.y, p.z);
    }

    private void RefreshVisuals()
    {
        Apply(dropPoint, currentTier);
        Apply(nextPreview, nextTier);
    }

    private void Apply(SpriteRenderer sr, int tier)
    {
        var t = manager.Config.Get(tier);
        sr.sprite = manager.CircleSprite;
        sr.color = t.color;
        sr.transform.localScale = Vector3.one * (t.radius * 2f);
    }
}
