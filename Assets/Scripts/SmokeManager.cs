using System;
using System.Collections.Generic;
using UnityEngine;

public class SmokeManager : MonoBehaviour
{
    public static SmokeManager Instance { get; private set; }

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
    [Tooltip("At/above this value, SmokeMaxed becomes true and planting/rain are blocked.")]
    [SerializeField] private float maxedThreshold = 0.85f;

    // --- FANNING ---
    [Header("Fanning")]
    [Tooltip("How much smoke value one fan gesture removes.")]
    [SerializeField] private float fanPushBackAmount = 0.1f;
    [Tooltip("Cooldown in seconds between accepted fan pushes.")]
    [SerializeField] private float fanCooldown = 0.5f;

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
    [SerializeField] private float minAlpha = 0.05f;
    [SerializeField] private float maxAlpha = 0.95f;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = false;

    // --- RUNTIME ---
    public float Smoke { get; private set; }
    /// <summary>True when smoke has reached the final stage; blocks plant and rain.</summary>
    public bool SmokeMaxed { get; private set; }

    private float lastFanTime = -999f;

    /// <summary>
    /// Fired when a fan gesture is accepted (after cooldown check).
    /// Argument is the smoke value after the push.
    /// </summary>
    public event Action<float> OnFanAccepted;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        ApplyVisuals();
        UpdateMaxedState();

        if (smokeLeft == null || smokeRight == null || smokeCenter == null)
            Debug.LogWarning("SmokeManager: missing smokeLeft / smokeRight / smokeCenter reference.");
    }

    private void Update()
    {
        int burning = 0;
        int healthy = 0;
        CountTrees(out burning, out healthy);

        float delta = passiveRatePerSecond * Time.deltaTime;
        delta += fireRatePerBurningTree * burning * Time.deltaTime;
        delta -= decayPerTreePerSecond * healthy * Time.deltaTime;

        if (!Mathf.Approximately(delta, 0f))
        {
            float before = Smoke;
            Smoke = Mathf.Clamp(Smoke + delta, minSmoke, maxSmoke);
            if (!Mathf.Approximately(before, Smoke))
                ApplyVisuals();
        }

        UpdateMaxedState();

        if (debugLogs && Time.frameCount % 60 == 0)
            Debug.Log($"[SmokeManager] Smoke={Smoke:F3}, maxed={SmokeMaxed}, burning={burning}, healthy={healthy}");
    }

    /// <summary>
    /// Push smoke back. Your teammate's gesture recognizer calls this when a fan/wave is detected.
    /// Respects an internal cooldown so rapid gesture spam can't clear the screen instantly.
    /// Returns true if the push was accepted, false if it was on cooldown.
    /// </summary>
    public bool FanPushBack()
    {
        return FanPushBack(fanPushBackAmount);
    }

    /// <summary>
    /// Push smoke back by a custom amount (overrides the configured default for this call only).
    /// Useful if a hard fan gesture should clear more than a light one.
    /// </summary>
    public bool FanPushBack(float amount)
    {
        if (Time.time - lastFanTime < fanCooldown)
            return false;

        lastFanTime = Time.time;

        float before = Smoke;
        Smoke = Mathf.Clamp(Smoke - amount, minSmoke, maxSmoke);
        ApplyVisuals();
        UpdateMaxedState();

        if (debugLogs)
            Debug.Log($"[SmokeManager] FanPushBack: {before:F3} -> {Smoke:F3}");

        OnFanAccepted?.Invoke(Smoke);
        return true;
    }

    private void UpdateMaxedState()
    {
        bool wasMaxed = SmokeMaxed;
        SmokeMaxed = Smoke >= maxedThreshold;

        if (wasMaxed != SmokeMaxed && debugLogs)
            Debug.Log($"[SmokeManager] SmokeMaxed -> {SmokeMaxed}");
    }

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
        float t = Mathf.InverseLerp(minSmoke, maxSmoke, Smoke);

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