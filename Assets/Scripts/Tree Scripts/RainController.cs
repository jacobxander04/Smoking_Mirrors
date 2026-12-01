using UnityEngine;

public class RainController : MonoBehaviour
{
    public static RainController Instance { get; private set; }

    [Header("Rain Visual")]
    [SerializeField] private Sprite rainDropSprite;
    [SerializeField] private int rainDropCount = 100;
    [SerializeField] private Vector2 fallSpeedRange = new Vector2(8f, 12f);
    [SerializeField] private Vector2 dropScaleRange = new Vector2(0.03f, 0.055f);
    [SerializeField] private Color rainDropColor = new Color(1f, 1f, 1f, 0.8f);
    [SerializeField] private int visualSortingOrder = 100;

    [Header("Rain Protection")]
    [SerializeField] private float rainProtectionDuration = 5f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private float rainProtectionTimeRemaining;
    private SpriteRenderer[] rainDrops;
    private float[] rainDropSpeeds;
    private float[] rainDropHalfHeights;
    private Camera rainCamera;

    public bool IsRainActive => rainProtectionTimeRemaining > 0f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Multiple RainController instances found. Using the first one.");
            return;
        }

        Instance = this;
    }

    private void Update()
    {
        bool wasRainActive = IsRainActive;
        rainProtectionTimeRemaining = Mathf.Max(
            0f,
            rainProtectionTimeRemaining - Time.deltaTime);

        if (!IsRainActive)
        {
            SetRainVisible(false);
            if (wasRainActive && AudioManager.Instance != null)
                AudioManager.Instance.StopRain();
            return;
        }

        if (rainDrops == null || !TryGetScreenBounds(out Bounds screenBounds))
            return;

        for (int i = 0; i < rainDrops.Length; i++)
        {
            SpriteRenderer drop = rainDrops[i];
            if (drop == null) continue;

            Vector3 position = drop.transform.position;
            position.y -= rainDropSpeeds[i] * Time.deltaTime;

            if (position.y < screenBounds.min.y - rainDropHalfHeights[i])
            {
                position.x = Random.Range(screenBounds.min.x, screenBounds.max.x);
                position.y = screenBounds.max.y + rainDropHalfHeights[i];
            }

            drop.transform.position = position;
        }
    }

    private void OnDestroy()
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.StopRain();

        if (Instance == this)
            Instance = null;

        if (rainDrops == null) return;
        for (int i = 0; i < rainDrops.Length; i++)
        {
            if (rainDrops[i] != null)
                Destroy(rainDrops[i].gameObject);
        }
    }

    public int MakeRain(Vector3 worldPosition)
    {
        if (SmokeManager.Instance != null && SmokeManager.Instance.SmokeMaxed)
        {
            Debug.LogWarning("[Rain] Cannot make it rain — smoke has reached its final stage.");
            return 0;
        }

        if (TreeManager.Instance == null)
        {
            Debug.LogWarning("[Rain] TreeManager not found in scene.");
            return 0;
        }

        rainProtectionTimeRemaining = Mathf.Max(0f, rainProtectionDuration);
        StartRainVisual();
        if (IsRainActive && AudioManager.Instance != null)
            AudioManager.Instance.PlayRain();

        int extinguished = 0;
        var trees = TreeManager.Instance.Trees;
        for (int i = 0; i < trees.Count; i++)
        {
            TreeEntity tree = trees[i];
            if (tree == null || !tree.isOnFire) continue;

            tree.Extinguish();
            extinguished++;

            if (debugLogs)
                Debug.Log($"[Rain] Extinguished tree {tree.GetHashCode()}");
        }

        if (debugLogs)
            Debug.Log($"[Rain] Screen-wide rain extinguished {extinguished} tree(s).");

        return extinguished;
    }

    public void MakeRain()
    {
        MakeRain(transform.position);
    }

    private void StartRainVisual()
    {
        if (rainDropSprite == null)
        {
            Debug.LogWarning("[Rain] No raindrop sprite assigned; rain will have no visual effect.", this);
            return;
        }

        if (rainDrops == null)
            CreateRainDrops();

        if (!TryGetScreenBounds(out Bounds screenBounds))
            return;

        for (int i = 0; i < rainDrops.Length; i++)
        {
            SpriteRenderer drop = rainDrops[i];
            if (drop == null) continue;

            drop.enabled = true;
            drop.transform.position = new Vector3(
                Random.Range(screenBounds.min.x, screenBounds.max.x),
                Random.Range(screenBounds.min.y, screenBounds.max.y),
                0f);
        }
    }

    private void CreateRainDrops()
    {
        int count = Mathf.Max(1, rainDropCount);
        rainDrops = new SpriteRenderer[count];
        rainDropSpeeds = new float[count];
        rainDropHalfHeights = new float[count];

        for (int i = 0; i < count; i++)
        {
            GameObject dropObject = new GameObject("RainDrop");
            SpriteRenderer renderer = dropObject.AddComponent<SpriteRenderer>();
            renderer.sprite = rainDropSprite;
            renderer.color = rainDropColor;
            renderer.sortingOrder = visualSortingOrder;

            float scale = Random.Range(dropScaleRange.x, dropScaleRange.y);
            dropObject.transform.localScale = Vector3.one * scale;
            rainDropHalfHeights[i] = renderer.bounds.extents.y;
            rainDropSpeeds[i] = Random.Range(fallSpeedRange.x, fallSpeedRange.y);
            renderer.enabled = false;
            rainDrops[i] = renderer;
        }
    }

    private void SetRainVisible(bool visible)
    {
        if (rainDrops == null) return;
        for (int i = 0; i < rainDrops.Length; i++)
        {
            if (rainDrops[i] != null)
                rainDrops[i].enabled = visible;
        }
    }

    private bool TryGetScreenBounds(out Bounds bounds)
    {
        if (rainCamera == null)
            rainCamera = Camera.main;

        if (rainCamera == null)
        {
            Debug.LogWarning("[Rain] Main camera not found; cannot display screen-wide rain.", this);
            bounds = default;
            return false;
        }

        float depth = Vector3.Dot(
            Vector3.zero - rainCamera.transform.position,
            rainCamera.transform.forward);
        Vector3 bottomLeft = rainCamera.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
        Vector3 topRight = rainCamera.ViewportToWorldPoint(new Vector3(1f, 1f, depth));
        bounds = new Bounds(
            (bottomLeft + topRight) * 0.5f,
            new Vector3(
                Mathf.Abs(topRight.x - bottomLeft.x),
                Mathf.Abs(topRight.y - bottomLeft.y),
                0f));
        return true;
    }
}
