using DG.Tweening;
using UnityEngine;

/// <summary>
/// Mũi tên chỉ đường: chạy dọc theo waypoint giống hệt logic Move() của BaseEnemy
/// (MoveTowards + tăng Waypoint_CurrentIndex khi tới gần), tới nhà chính thì mờ dần rồi tắt.
/// </summary>
public class WaypointArrow : MonoBehaviour
{
    [SerializeField] private float speed = 3f;
    [SerializeField] private float fadeTime = 0.25f;
    [Tooltip("Bật nếu sprite mũi tên gốc hướng LÊN TRÊN thay vì sang PHẢI")]
    [SerializeField] private bool spritePointsUp = false;

    private GameObject[] waypoints;
    private int currentIndex;
    private SpriteRenderer spriteRenderer;
    private bool isFinishing;

    private void Awake()
    {
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    /// <summary>
    /// Bắt đầu chạy từ waypoint đầu tiên của đường đi (giống enemy vừa spawn)
    /// </summary>
    public void Launch(GameObject[] path)
    {
        waypoints = path;
        if (!IsValidPath(waypoints))
        {
            waypoints = null;
            gameObject.SetActive(false);
            return;
        }

        transform.position = waypoints[0].transform.position;
        currentIndex = 1; // giống enemy: Waypoint_CurrentIndex = 1
        isFinishing = false;
        FaceTowards(waypoints[1].transform.position);
        gameObject.SetActive(true);

        if (spriteRenderer != null)
        {
            spriteRenderer.DOKill();
            spriteRenderer.DOFade(1f, fadeTime).From(0f);
        }
    }

    /// <summary>
    /// Đường đi hợp lệ: có ít nhất 2 waypoint và không phần tử nào null
    /// </summary>
    private bool IsValidPath(GameObject[] path)
    {
        if (path == null || path.Length < 2)
        {
            Debug.LogWarning("[WaypointArrow] Đường đi null hoặc ít hơn 2 waypoint");
            return false;
        }
        for (int i = 0; i < path.Length; i++)
        {
            if (path[i] == null)
            {
                Debug.LogWarning($"[WaypointArrow] Waypoint thứ {i} bị null");
                return false;
            }
        }
        return true;
    }

    private void Update()
    {
        if (waypoints == null || isFinishing) return;

        // Tới waypoint cuối (nhà chính)
        if (currentIndex >= waypoints.Length)
        {
            Hide();
            return;
        }

        Vector3 target = waypoints[currentIndex].transform.position;
        if (Vector3.Distance(transform.position, target) >= 0.05f)
        {
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
            FaceTowards(target);
        }
        else
        {
            currentIndex++;
        }
    }

    /// <summary>
    /// Xoay mũi tên theo hướng di chuyển (enemy thì lật scale, mũi tên thì phải xoay)
    /// </summary>
    private void FaceTowards(Vector3 target)
    {
        Vector3 direction = target - transform.position;
        if (direction.sqrMagnitude < 0.0001f) return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        if (spritePointsUp) angle -= 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>
    /// Mờ dần rồi tắt, trả về pool
    /// </summary>
    public void Hide()
    {
        if (isFinishing || !gameObject.activeSelf) return;
        isFinishing = true;

        if (spriteRenderer != null)
        {
            spriteRenderer.DOKill();
            spriteRenderer.DOFade(0f, fadeTime).OnComplete(() => gameObject.SetActive(false));
        }
        else
        {
            gameObject.SetActive(false);
        }
    }
}