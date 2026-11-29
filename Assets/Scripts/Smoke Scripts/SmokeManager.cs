using System.Collections.Generic;
using UnityEngine;

public class SmokeManager : MonoBehaviour
{
    // --- ACCRUAL ---
    [Header("Accrual")]
    [Tooltip("Smoke value added per second with no fires.")]
    [SerializeField] private float passiveRatePerSecond = 0.01f;
    [Tooltip("Smoke value added per second, per burning tree.")]
    [SerializeField] private float fireRatePerBurningTree = 0.05f;
    [Tooltip("Smoke value lost per second, per non-burning tree. Set 0 for no recovery.")]
    [SerializeField] private float decayPerTreePerSecond = 0.005f;

    [Header("Limits")]
    [SerializeField] private float minSmoke = 0f;
    [SerializeField] private float maxSmoke = 1f;

    // --- VISUALS ---
    [Header("Smoke Visuals")]
    [Tooltip("Left smoke SpriteRenderer, anchored to the left edge of the smoke band.")]
    [SerializeField] private SpriteRenderer smokeLeft;
    [Tooltip("Right smoke SpriteRenderer, anchored to the right edge of the smoke band.")]
    [SerializeField] private SpriteRenderer smokeRight;

    [Header("Layout")]
    [Tooltip("The smokeCenter object in the middle of the top of the screen.")]
    [SerializeField] private Transform smokeCenter;
    [Tooltip("How far out the smoke edges start (full width at smoke=0). In world units from center.")]
    [SerializeField] private float startHalfWidth = 8f;
    [Tooltip("How far in the smoke edges close when smoke is at max. 0 = fully closed.")]
    [SerializeField] private float endHalfWidth = 1f;

    [Header("Opacity")]
    [Tooltip("Alpha at smoke=0.")]
    [SerializeField] private float minAlpha = 0.05f;
    [Tooltip("Alpha at smoke=max.")]
    [SerializeField] private float maxAlpha = 0.95f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = false;

    // --- RUNTIME ---
    public float Smoke { get; private set; }
    public float NormalizedSmoke => Mathf.InverseLerp(minSmoke, maxSmoke, Smoke);

    public bool RemoveSmoke(float amount)
    {
        if (float.IsNaN(amount) || float.IsInfinity(amount) || amount < 0f)
        {
            Debug.LogError("SmokeManager.RemoveSmoke requires a finite, non-negative amount.", this);
            return false;
        }

        float reducedSmoke = Mathf.Max(minSmoke, Smoke - amount);
        if (Mathf.Approximately(reducedSmoke, Smoke))
            return false;

        float previousSmoke = Smoke;
        Smoke = reducedSmoke;
        ApplyVisuals();
        Debug.Log($"Smoke removed: {previousSmoke - Smoke:F3}. Current smoke: {Smoke:F3}", this);
        return true;
    }

    private void Update()
    {
        int burning = 0;
        int healthy = 0;
        CountTrees(out burning, out healthy);

        float delta = passiveRatePerSecond * Time.deltaTime;
        delta += fireRatePerBurningTree * burning * Time.deltaTime;
        delta -= decayPerTreePerSecond * healthy * Time.deltaTime;

        if (Mathf.Approximately(delta, 0f)) return;

        float before = Smoke;
        Smoke = Mathf.Clamp(Smoke + delta, minSmoke, maxSmoke);

        if (!Mathf.Approximately(before, Smoke))
            ApplyVisuals();

        if (debugLogs && Time.frameCount % 60 == 0)
            Debug.Log($"[SmokeManager] Smoke={Smoke:F3}, burning={burning}, healthy={healthy}");
    }

    private void Start()
    {
        ApplyVisuals();

        if (smokeLeft == null || smokeRight == null || smokeCenter == null)
            Debug.LogWarning("SmokeManager: missing smokeLeft / smokeRight / smokeCenter reference.");
    }

    /// <summary>
    /// Counts burning and non-burning trees from the TreeManager.
    /// Trees that are null (destroyed this frame) are ignored.
    /// </summary>
    private void CountTrees(out int burning, out int healthy)
    {
        burning = 0;
        healthy = 0;

        if (TreeManager.Instance == null) return;

        var trees = TreeManager.Instance.Trees;
        for (int i = 0; i < trees.Count; i++)
        {
            var t = trees[i];
            if (t == null) continue;
            if (t.isOnFire) burning++;
            else healthy++;
        }
    }

    private void ApplyVisuals()
    {
        float t = Mathf.InverseLerp(minSmoke, maxSmoke, Smoke); // 0..1

        // Close in from the outer edges toward the center
        float halfWidth = Mathf.Lerp(startHalfWidth, endHalfWidth, t);
        float alpha     = Mathf.Lerp(minAlpha, maxAlpha, t);

        if (smokeCenter == null) return;

        Vector3 center = smokeCenter.position;

        if (smokeLeft != null)
        {
            smokeLeft.transform.position = center + Vector3.left * halfWidth;
            SetAlpha(smokeLeft, alpha);
        }
        if (smokeRight != null)
        {
            smokeRight.transform.position = center + Vector3.right * halfWidth;
            SetAlpha(smokeRight, alpha);
        }
    }

    private static void SetAlpha(SpriteRenderer sr, float alpha)
    {
        Color c = sr.color;
        c.a = alpha;
        sr.color = c;
    }
}