using System.Collections.Generic;
using UnityEngine;

public class RainController : MonoBehaviour
{
    // --- PILLAR SHAPE ---
    [Header("Pillar Shape")]
    [Tooltip("Radius of the rain pillar in world units.")]
    [SerializeField] private float radius = 2f;
    [Tooltip("Height of the column above the cast point (visual only; check is a 2D circle).")]
    [SerializeField] private float height = 6f;

    // --- DEBUG ---
    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private void OnDrawGizmosSelected()
    {
        // Visualize the pillar that MakeRain will affect, drawn at this transform.
        Vector3 center = transform.position;
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.6f);
        DrawCircle(center, radius, 32);
        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.3f);
        Gizmos.DrawLine(center, center + Vector3.up * height);
        DrawCircle(center + Vector3.up * height, radius, 32);
    }

    /// <summary>
    /// Extinguish every burning tree inside the pillar at the given world position.
    /// Blocks (with a warning) if smoke has reached its final stage.
    /// Returns the number of trees extinguished.
    /// </summary>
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

        int extinguished = 0;
        float r2 = radius * radius;

        var trees = TreeManager.Instance.Trees;
        for (int i = 0; i < trees.Count; i++)
        {
            TreeEntity tree = trees[i];
            if (tree == null || !tree.isOnFire) continue;

            Vector3 p = tree.transform.position;

            // Vertical check: within the pillar's column
            if (p.y < worldPosition.y || p.y > worldPosition.y + height) continue;

            // Horizontal check
            float dx = p.x - worldPosition.x;
            float dz = p.z - worldPosition.z;
            if (dx * dx + dz * dz > r2) continue;

            tree.Extinguish();
            extinguished++;

            if (debugLogs)
                Debug.Log($"[Rain] Extinguished tree {tree.GetHashCode()} at {p}");
        }

        if (debugLogs)
            Debug.Log($"[Rain] Rain pillar at {worldPosition} extinguished {extinguished} tree(s).");

        return extinguished;
    }

    /// <summary>
    /// Parameterless overload for a UI button that has no position — rains at this transform.
    /// </summary>
    public void MakeRain()
    {
        MakeRain(transform.position);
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