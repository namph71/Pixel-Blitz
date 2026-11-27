using DG.Tweening;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class Ready_Skip : MonoBehaviour
{
    // Skip UI
    private bool _WantToSkip = false;
    public bool WantToSkip
    {
        get { return _WantToSkip; }
        set { _WantToSkip = value; }
    }
    public CanvasGroup SkipUI;
    // GetReady UI
    private bool _isReady = false;
    public bool isReady
    {
        get { return _isReady; }
        set { _isReady = value; }
    }
    public CanvasGroup ReadyUI;
    public GameObject WaypointArrows; // Mũi tên nhấp nháy cũ của map, giờ chỉ dùng để tắt đi
    private Sequence skipSequence;
    public UnityEvent OnReadyActivated;
    public static Ready_Skip instance;

    [Header("Moving Waypoint Arrows")]
    [SerializeField] private WaypointArrow arrowPrefab;          // Prefab mũi tên (SpriteRenderer + WaypointArrow)
    [SerializeField] private float spawnInterval = 1f;           // Bao lâu thả 1 mũi tên mới trên mỗi đường
    private readonly List<WaypointArrow> arrowPool = new List<WaypointArrow>();
    private Transform arrowContainer;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        WaypointArrows = ModeManager.instance.currentMap.WaypointArrows;
        if (WaypointArrows != null) WaypointArrows.SetActive(false);

        // Mũi tên là object world, không được nằm trong Canvas
        arrowContainer = new GameObject("WaypointArrowPool").transform;
    }

    public IEnumerator GetReady()
    {
        ReadyUI.gameObject.SetActive(true);
        ReadyUI.DOFade(1f, 0.5f).From(0f);

        // GameManager.Start gọi coroutine này rất sớm, lúc đó WaypointManager có thể chưa chạy Start
        // nên waypoint còn null. Chờ 1 frame để mọi Start() chạy xong.
        yield return null;

        while (!isReady)
        {
            SpawnArrows();

            // Chờ spawnInterval nhưng thoát ngay khi bấm Ready
            float timer = 0f;
            while (timer < spawnInterval && !isReady)
            {
                timer += Time.deltaTime;
                yield return null;
            }
        }
    }

    /// <summary>
    /// Thả 1 mũi tên ở đầu mỗi đường đi của map hiện tại (tự lấy từ MapInformation)
    /// </summary>
    private void SpawnArrows()
    {
        if (arrowPrefab == null || WaypointManager.instance == null) return;
        if (ModeManager.instance == null || ModeManager.instance.currentMap == null) return;

        WaypointInformation[] paths = ModeManager.instance.currentMap.List_of_Waypoints;
        if (paths == null) return;

        for (int i = 0; i < paths.Length; i++)
        {
            GameObject[] path = WaypointManager.instance.GetWaypointsWithIndex(i);
            GetArrow().Launch(path);
        }
    }

    /// <summary>
    /// Lấy mũi tên đang tắt trong pool, không có thì tạo mới
    /// </summary>
    private WaypointArrow GetArrow()
    {
        foreach (WaypointArrow arrow in arrowPool)
        {
            if (!arrow.gameObject.activeSelf) return arrow;
        }

        WaypointArrow newArrow = Instantiate(arrowPrefab, arrowContainer);
        newArrow.gameObject.SetActive(false);
        arrowPool.Add(newArrow);
        return newArrow;
    }

    private void HideAllArrows()
    {
        foreach (WaypointArrow arrow in arrowPool)
        {
            arrow.Hide();
        }
    }

    public IEnumerator Skip()
    {
        yield return new WaitForSeconds(14f);
        if (GameSetting.instance != null)
        {
            if (GameSetting.instance._autoSkip)
            {
                DoSkip();
            }
            else
            {
                skipSequence?.Kill();
                skipSequence = DOTween.Sequence();
                skipSequence.AppendCallback(() =>
                {
                    SkipUI.gameObject.SetActive(true);
                    SkipUI.DOFade(1f, 0.5f).From(0f);
                });
                skipSequence.AppendInterval(43f);
                skipSequence.AppendCallback(() =>
                {
                    SkipUI.DOFade(0f, 0.5f);
                });
                skipSequence.AppendInterval(0.5f);
                skipSequence.AppendCallback(() =>
                {
                    SkipUI.gameObject.SetActive(false);
                });
            }
        }
    }

    public void CancelSkipUI()
    {
        skipSequence?.Kill();
        skipSequence = null;

        if (SkipUI != null)
        {
            SkipUI.DOKill();
            SkipUI.gameObject.SetActive(false);
        }
    }

    public void DoSkip()
    {
        WantToSkip = true;
        SkipUI.gameObject.SetActive(false);
        if (SoundManager.Instance != null) SoundManager.Instance.UISource.PlayOneShot(SoundManager.Instance.Skip_Sound);
    }

    public void DontSkip()
    {
        WantToSkip = false;
        SkipUI.gameObject.SetActive(false);
        if (SoundManager.Instance != null) SoundManager.Instance.UISource.PlayOneShot(SoundManager.Instance.Skip_Sound);
    }

    public void Ready()
    {
        isReady = true; // vòng lặp trong GetReady() tự thoát
        ReadyUI.gameObject.SetActive(false);
        if (WaypointArrows != null) WaypointArrows.SetActive(false);
        HideAllArrows();
        if (SoundManager.Instance != null) SoundManager.Instance.UISource.PlayOneShot(SoundManager.Instance.Skip_Sound);
        // Thay vì gọi đích danh TutorialManager, ta chỉ "phát tín hiệu"
        OnReadyActivated?.Invoke();
    }
}