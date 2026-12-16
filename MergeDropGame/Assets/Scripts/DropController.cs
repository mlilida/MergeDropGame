using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 포인터(마우스·터치) x로 드롭 위치를 옮기고 누르면 슬라임을 떨어뜨린다. 다음 슬라임을 미리 보여 준다.
/// 드롭 표시와 NEXT 미리보기는 단계 프리팹의 Visual만 복제해 보여 준다(물리·Piece 없음).
/// </summary>
public class DropController : MonoBehaviour
{
    [SerializeField] private GameManager manager;
    [SerializeField] private InputReader input;
    [SerializeField] private ContainerShaker shaker;
    [SerializeField] private Camera cam;
    [Tooltip("들고 있는 슬라임 표시 위치. 이 오브젝트의 y가 드롭 높이")]
    [SerializeField] private Transform dropPoint;
    [SerializeField] private Transform nextPreview;
    [SerializeField] private float dropCooldown = 0.5f;
    [Tooltip("드롭 표시·미리보기가 슬라임보다 앞에 그려지도록 더하는 정렬 순서")]
    [SerializeField] private int previewSortingOffset = 1;

    private int currentTier;
    private int nextTier;
    private float cooldownLeft;
    private GameObject heldVisual;
    private GameObject nextVisual;

    private bool CanDrop => manager.State == GameState.Playing && (shaker == null || !shaker.Active);

    private void Start()
    {
        // 씬 갱신 중 직렬화된 참조가 누락되면 시작할 때 한 번만 찾는다.
        if (shaker == null) shaker = FindFirstObjectByType<ContainerShaker>();

        currentTier = manager.Config.RandomDropTier();
        nextTier = manager.Config.RandomDropTier();
        cooldownLeft = 0f;
        RefreshVisuals();
        MoveTo(0f);
    }

    private void Update()
    {
        if (!CanDrop)
        {
            heldVisual.SetActive(false);
            return;
        }

        if (cooldownLeft > 0f) cooldownLeft -= Time.deltaTime;
        // 일시정지·재개 뒤에도 표시가 돌아오도록 매 프레임 쿨다운 기준으로 맞춘다
        heldVisual.SetActive(cooldownLeft <= 0f);

        Vector3 screen = input.AimScreenPosition;
        screen.z = -cam.transform.position.z;
        MoveTo(cam.ScreenToWorldPoint(screen).x);

        // 일시정지 버튼 등 UI 위를 누른 것은 드롭으로 치지 않는다
        if (input.DropPressed && !IsPointerOverUI(screen)) DropAt(dropPoint.position.x);
    }

    private readonly System.Collections.Generic.List<RaycastResult> hits = new();

    private bool IsPointerOverUI(Vector2 position)
    {
        var es = EventSystem.current;
        if (es == null) return false;
        es.RaycastAll(new PointerEventData(es) { position = position }, hits);
        return hits.Count > 0;
    }

    /// <summary>x 위치(화면 안쪽으로 제한)에서 현재 슬라임을 떨어뜨린다.</summary>
    private void DropAt(float x)
    {
        if (!CanDrop || cooldownLeft > 0f) return;

        MoveTo(x);
        manager.DropPiece(currentTier, dropPoint.position);

        currentTier = nextTier;
        nextTier = manager.Config.RandomDropTier();
        cooldownLeft = dropCooldown;
        RefreshVisuals();
        heldVisual.SetActive(false);
    }

    private void MoveTo(float x)
    {
        float r = manager.Config.Get(currentTier).prefab.Radius;
        // 화면 좌우 끝에서 반지름만큼 안쪽까지. 컨테이너 밖에 떨어뜨리면 화면 밖으로 떨어져 게임오버
        float halfW = cam.orthographicSize * cam.aspect;
        float camX = cam.transform.position.x;
        float clamped = Mathf.Clamp(x, camX - halfW + r, camX + halfW - r);
        var p = dropPoint.position;
        dropPoint.position = new Vector3(clamped, p.y, p.z);
    }

    private void RefreshVisuals()
    {
        Replace(ref heldVisual, dropPoint, currentTier);
        Replace(ref nextVisual, nextPreview, nextTier);
    }

    /// <summary>anchor 아래의 표시를 해당 단계 프리팹의 Visual 복제본으로 갈아 끼운다.</summary>
    private void Replace(ref GameObject shown, Transform anchor, int tier)
    {
        if (shown != null) Destroy(shown);

        var prefab = manager.Config.Get(tier).prefab;
        var visual = Instantiate(prefab.Visual, anchor);
        visual.localPosition = Vector3.zero;
        visual.localRotation = Quaternion.identity;
        visual.localScale = Vector3.one * prefab.VisualScale;
        foreach (var sr in visual.GetComponentsInChildren<SpriteRenderer>())
            sr.sortingOrder += previewSortingOffset;
        shown = visual.gameObject;
    }
}
