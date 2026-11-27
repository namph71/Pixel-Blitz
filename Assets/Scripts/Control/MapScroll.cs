using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;

public class MapScroll : MonoBehaviour, IPointerDownHandler, IBeginDragHandler, IEndDragHandler, IDragHandler
{
    private Camera camera;
    private Vector3 dragOrigin;
    private Tilemap tilemap;
    private Bounds mapBounds;     // Bounds của map trong world space
    private float baseOrthoSize;  // Kích thước camera gốc (giá trị thiết kế ban đầu)

    [Tooltip("Thu hẹp vùng giới hạn vào trong (world unit), dùng nếu mép tilemap có viền xấu")]
    [SerializeField] private float edgePadding = 0f;

    private void Awake()
    {
        camera = Camera.main;
        baseOrthoSize = camera.orthographicSize;
        tilemap = ModeManager.instance.currentMap.ViewBounds;
        CalculateMapBounds();
    }

    /// <summary>
    /// Tính bounds của tilemap trong world space (đã tính cả scale/position của tilemap)
    /// </summary>
    private void CalculateMapBounds()
    {
        if (tilemap == null) return;
        tilemap.CompressBounds(); // Bỏ các ô trống thừa ở rìa
        Bounds local = tilemap.localBounds;
        Vector3 min = tilemap.transform.TransformPoint(local.min);
        Vector3 max = tilemap.transform.TransformPoint(local.max);
        mapBounds = new Bounds();
        mapBounds.SetMinMax(Vector3.Min(min, max), Vector3.Max(min, max));
        mapBounds.Expand(-edgePadding * 2f);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        dragOrigin = camera.ScreenToWorldPoint(eventData.position);

        // Raycast kiểm tra xem có trúng CharacterControll không
        Ray ray = camera.ScreenPointToRay(eventData.position);
        RaycastHit2D hit = Physics2D.Raycast(ray.origin, ray.direction);
        if (hit.collider != null && hit.collider.GetComponent<CharacterControll>() != null)
        {
            return; // Nhấn vào character thì không tắt UI
        }

        if (CharacterUIControll.instance != null)
        {
            CharacterUIControll.instance.UI_Off();
        }
    }

    public void OnBeginDrag(PointerEventData eventData) { }

    public void OnEndDrag(PointerEventData eventData) { }

    public void OnDrag(PointerEventData eventData)
    {
        Vector3 mousePosition = camera.ScreenToWorldPoint(eventData.position);
        camera.transform.position += dragOrigin - mousePosition;
    }

    private void LateUpdate()
    {
        if (tilemap == null) return;

        // Kích thước tối đa để view không vượt quá map (theo cả chiều ngang và dọc)
        float maxHalfHeight = Mathf.Min(mapBounds.extents.y, mapBounds.extents.x / camera.aspect);

        // Luôn tính từ kích thước gốc -> màn hình hẹp lại thì camera trở về như cũ
        camera.orthographicSize = Mathf.Min(baseOrthoSize, maxHalfHeight);

        float halfHeight = camera.orthographicSize;
        float halfWidth = halfHeight * camera.aspect;

        // Clamp tâm camera sao cho mép camera không vượt mép map
        Vector3 pos = camera.transform.position;
        pos.x = Mathf.Clamp(pos.x, mapBounds.min.x + halfWidth, mapBounds.max.x - halfWidth);
        pos.y = Mathf.Clamp(pos.y, mapBounds.min.y + halfHeight, mapBounds.max.y - halfHeight);
        camera.transform.position = pos;
    }
}