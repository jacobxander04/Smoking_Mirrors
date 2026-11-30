using System.Collections.Generic;
using UnityEngine;

public class RainController : MonoBehaviour
{
    public static RainController Instance { get; private set; }

    [Header("Pillar Shape")]
    [SerializeField] private float radius = 2f;
    [SerializeField] private float height = 20f;

    [Header("Visual")]
    [SerializeField] private Color pillarColor = new Color(0.3f, 0.6f, 1f, 0.35f);
    [SerializeField] private float visualLifetime = 0.6f;
    [SerializeField] private int visualSortingOrder = 100;

    [Header("Rain Protection")]
    [SerializeField] private float rainProtectionDuration = 5f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private float rainProtectionTimeRemaining;

    public bool IsRainActive => rainProtectionTimeRemaining > 0f;

    private void Update()
    {
        rainProtectionTimeRemaining = Mathf.Max(
            0f,
            rainProtectionTimeRemaining - Time.deltaTime);
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Multiple RainController instances found. Using the first one.");
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 center = transform.position;
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.6f);
        DrawCircle(center, radius, 32);
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.3f);
        Gizmos.DrawLine(center + Vector3.up * (height * 0.5f),
                        center + Vector3.down * (height * 0.5f));
        DrawCircle(center + Vector3.up * (height * 0.5f), radius, 32);
        DrawCircle(center + Vector3.down * (height * 0.5f), radius, 32);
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
        SpawnPillarVisual(worldPosition);
        if (AudioManager.Instance != null) AudioManager.Instance.PlayRain();

        // The pillar as a Bounds box, exactly matching the visual.
        Bounds pillarBounds = new Bounds(
            center: worldPosition,
            size: new Vector3(radius * 2f, height, float.MaxValue)); // Z is infinite (2D)

        int extinguished = 0;

        var trees = TreeManager.Instance.Trees;
        for (int i = 0; i < trees.Count; i++)
        {
            TreeEntity tree = trees[i];
            if (tree == null || !tree.isOnFire) continue;

            Bounds treeBounds = GetActiveTreeBounds(tree);

            if (!pillarBounds.Intersects(treeBounds))
            {
                if (debugLogs)
                    Debug.Log($"[Rain] Skipping tree {tree.GetHashCode()}: bounds {treeBounds} don't intersect pillar {pillarBounds}");
                continue;
            }

            tree.Extinguish();
            extinguished++;

            if (debugLogs)
                Debug.Log($"[Rain] Extinguished tree {tree.GetHashCode()} (bounds {treeBounds})");
        }

        if (debugLogs)
            Debug.Log($"[Rain] Rain pillar at {worldPosition} extinguished {extinguished} tree(s).");

        return extinguished;
    }

    /// <summary>
    /// Returns the bounding box of whichever sprite is currently active on the tree.
    /// Falls back to a small box around the transform position if no active sprite is found.
    /// </summary>
    private static Bounds GetActiveTreeBounds(TreeEntity tree)
    {
        SpriteRenderer[] renderers = tree.GetComponentsInChildren<SpriteRenderer>();

        // Prefer the enabled renderer with a sprite assigned — that's the visible one.
        for (int i = 0; i < renderers.Length; i++)
        {
            SpriteRenderer r = renderers[i];
            if (r != null && r.enabled && r.sprite != null)
                return r.bounds;
        }

        // Fallback: a tiny box at the transform position.
        return new Bounds(tree.transform.position, new Vector3(0.5f, 0.5f, 0f));
    }

    public void MakeRain()
    {
        MakeRain(transform.position);
    }

    private void SpawnPillarVisual(Vector3 worldPosition)
    {
        GameObject go = new GameObject("RainPillarVisual");
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetRuntimeSquareSprite();
        sr.color = pillarColor;
        sr.sortingOrder = visualSortingOrder;

        go.transform.position = worldPosition;
        go.transform.localScale = new Vector3(radius * 2f, height, 1f);

        if (visualLifetime > 0f)
        {
            FadeAndDestroy fader = go.AddComponent<FadeAndDestroy>();
            fader.Init(visualLifetime);
        }
    }

    private static Sprite cachedSquare;

    private static Sprite GetRuntimeSquareSprite()
    {
        if (cachedSquare != null) return cachedSquare;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        tex.hideFlags = HideFlags.HideAndDontSave;

        cachedSquare = Sprite.Create(
            tex,
            new Rect(0f, 0f, 1f, 1f),
            new Vector2(0.5f, 0.5f),
            1f);
        cachedSquare.hideFlags = HideFlags.HideAndDontSave;

        return cachedSquare;
    }

    private static void DrawCircle(Vector3 center, float r, int segments)
    {
        Vector3 prev = center + new Vector3(r, 0f, 0f);
        for (int i = 1; i <= segments; i++)
        {
            float t = (float)i / segments * Mathf.PI * 2f;
            Vector3 next = center + new Vector3(Mathf.Cos(t) * r, 0f, Mathf.Sin(t) * r);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}

public class FadeAndDestroy : MonoBehaviour
{
    private float duration;
    private float age;
    private SpriteRenderer sr;
    private Color startColor;

    public void Init(float lifetime)
    {
        duration = lifetime;
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) startColor = sr.color;
    }

    private void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / duration);

        if (sr != null)
        {
            Color c = startColor;
            c.a = Mathf.Lerp(startColor.a, 0f, t);
            sr.color = c;
        }

        if (age >= duration) Destroy(gameObject);
    }
}