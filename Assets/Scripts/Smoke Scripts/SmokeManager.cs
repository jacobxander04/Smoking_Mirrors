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
    [Tooltip("Smoke value lost per second, per fully grown tree. Seeds and saplings do not count.")]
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
        UpdateMaxedState();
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
            Smoke = Mathf.Clamp(Smoke + delta, minSmoke, maxSmoke);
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
    /// </summary>
    public bool FanPushBack(float amount)
    {
        if (Time.time - lastFanTime < fanCooldown)
            return false;

        lastFanTime = Time.time;

        Smoke = Mathf.Clamp(Smoke - amount, minSmoke, maxSmoke);
        UpdateMaxedState();

        if (debugLogs)
            Debug.Log($"[SmokeManager] FanPushBack -> Smoke={Smoke:F3}");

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

            // Burning still counts at any stage — a seedling on fire should
            // still contribute fire pressure, otherwise smoke ignores early fires.
            if (t.isOnFire)
            {
                burning++;
                continue;
            }

            // Recovery only from fully grown trees.
            if (t.Stage == TreeStage.Tree)
                healthy++;
        }
    }
}