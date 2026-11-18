using System;
using System.Collections.Generic;
using UnityEngine;

public class WaterPillar : MonoBehaviour
{
    // --- SHAPE ---
    [Header("Pillar Shape")]
    [Tooltip("Radius of the pillar in world units.")]
    [SerializeField] private float radius = 2f;
    [Tooltip("How tall the pillar is in world units (visual only; overlap is a 2D circle at the base).")]
    [SerializeField] private float height = 6f;
    [Tooltip("Which layers count as trees. Leave as Everything if unsure.")]
    [SerializeField] private LayerMask treeLayers = ~0;

    // --- LIFETIME ---
    [Header("Lifetime")]
    [Tooltip("How long the pillar lasts before auto-destroying. Set 0 for infinite (call Destroy manually).")]
    [SerializeField] private float lifetime = 0.5f;
    [Tooltip("If true, the pillar re-extinguishes trees every frame while it exists (catches trees that catch fire mid-pillar). If false, it only fires once on spawn.")]
    [SerializeField] private bool continuous = false;

    // --- VISUAL ---
    [Header("Visual (optional)")]
    [Tooltip("Optional child transform scaled to match the pillar shape. Leave null to skip.")]
    [SerializeField] private Transform visual;
    [Tooltip("Optional particle/effect GameObject played on spawn.")]
    [SerializeField] private GameObject spawnEffect;

    // --- DEBUG ---
    [Header("Debug Playtest")]
    [Tooltip("Click left mouse button in the Game view to spawn a WaterPillar at the cursor. Use for playtesting before gestures are wired.")]
    [SerializeField] private bool debugClickToCast = true;
    [Tooltip("The prefab that debug clicks instantiate. If null, debug click does nothing.")]
    [SerializeField] private WaterPillar debugPrefab;
    [SerializeField] private bool debugLogs = true;

    // --- EVENTS ---
    /// <summary>Fired once per tree extinguished, with the tree that was saved.</summary>
    public event Action<TreeEntity> OnTreeExtinguished;

    // --- RUNTIME ---
    private float age;
    private readonly List<TreeEntity> alreadyHit = new List<TreeEntity>();

    private void Awake()
    {
        ApplyVisualShape();

        if (spawnEffect != null)
            Instantiate(spawnEffect, transform.position, Quaternion.identity);
    }

    private void Start()
    {
        // Immediate extinguish pass on spawn
        ExtinguishInRadius();
    }

    private void Update()
    {
        if (continuous)
            ExtinguishInRadius();

        // Debug: click to cast
        if (debugClickToCast && Input.GetMouseButtonDown(0) && debugPrefab != null)
        {
            Vector3 world = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            world.z = 0f;
            var spawned = Instantiate(debugPrefab, world, Quaternion.identity);
            if (debugLogs)
                Debug.Log($"[WaterPillar] Debug cast at {world}");
        }

        // Lifetime
        if (lifetime > 0f)
        {
            age += Time.deltaTime;
            if (age >= lifetime)
                Destroy(gameObject);
        }
    }

    /// <summary>
    /// Extinguishes all burning trees whose position is within the pillar's circle (2D XZ distance)
    /// and whose Y is within the pillar's height span.
    /// </summary>
    public void ExtinguishInRadius()
    {
        if (TreeManager.Instance == null) return;

        Vector3 center = transform.position;
        float r2 = radius * radius;

        var trees = TreeManager.Instance.Trees;
        for (int i = 0; i < trees.Count; i++)
        {
            TreeEntity tree = trees[i];
            if (tree == null || !tree.isOnFire) continue;
            if (alreadyHit.Contains(tree)) continue;

            Vector3 p = tree.transform.position;

            // Vertical check: within the pillar's height column
            if (p.y < center.y || p.y > center.y + height) continue;

            // Horizontal check: within the circle
            float dx = p.x - center.x;
            float dz = p.z - center.z;
            if (dx * dx + dz * dz > r2) continue;

            tree.Extinguish();
            alreadyHit.Add(tree);

            if (debugLogs)
                Debug.Log($"[WaterPillar] Extinguished tree {tree.GetHashCode()} at {p}");

            OnTreeExtinguished?.Invoke(tree);
        }
    }

    private void ApplyVisualShape()
    {
        if (visual == null) return;

        // Assume the visual is a unit quad / sprite (1 unit wide). Scale X/Z by diameter, Y by height.
        visual.localScale = new Vector3(radius * 2f, height, radius * 2f);

        // Center the visual so it rises from the base
        visual.localPosition = new Vector3(0f, height * 0.5f, 0f);
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 center = transform.position;

        // Base circle
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.6f);
        DrawCircle(center, radius, 32);

        // Height lines
        Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.3f);
        Gizmos.DrawLine(center, center + Vector3.up * height);
        DrawCircle(center + Vector3.up * height, radius, 32);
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
#endif
}