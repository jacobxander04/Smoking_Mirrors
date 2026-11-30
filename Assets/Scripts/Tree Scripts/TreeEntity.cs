using System;
using UnityEngine;

public enum TreeStage { Seed, Sapling, Tree }

public class TreeEntity : MonoBehaviour
{
    [SerializeField] private SpriteRenderer seedSprite;
    [SerializeField] private SpriteRenderer saplingSprite;
    [SerializeField] private SpriteRenderer treeSprite;
    [SerializeField] private GameObject fireEffect;
    [SerializeField] private ParticleSystem fireEffectPrefab;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    public TreeStage Stage { get; private set; } = TreeStage.Seed;
    public bool isOnFire { get; private set; }

    public event Action<TreeStage> OnStageChanged;
    public event Action<TreeEntity> OnCaughtFire;
    public event Action<TreeEntity> OnFireExtinguished;
    public event Action<TreeEntity> OnBurnedDown;

    private float stageTimer;
    private float seedToSaplingTime;
    private float saplingToTreeTime;
    private float burnTimer;
    private float burnDownTime;
    private ParticleSystem fireParticles;

    private bool initCalled = false;

    public void Init(float seedToSapling, float saplingToTree)
    {
        initCalled = true;
        seedToSaplingTime = seedToSapling;
        saplingToTreeTime = saplingToTree;
        if (fireParticles == null)
        {
            fireParticles = GetComponentInChildren<ParticleSystem>(true);
            if (fireParticles == null && fireEffectPrefab != null)
            {
                fireParticles = Instantiate(fireEffectPrefab, transform);
                fireParticles.transform.localPosition = fireEffect != null
                    ? fireEffect.transform.localPosition
                    : Vector3.zero;
            }
        }

        if (fireParticles != null)
        {
            fireParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        else
        {
            Debug.LogWarning("TreeEntity has no fire ParticleSystem or fire effect prefab assigned.", this);
        }

        UpdateVisuals();
        if (debugLogs)
            Debug.Log($"[TreeEntity {GetHashCode()}] Init: seedToSapling={seedToSaplingTime}, saplingToTree={saplingToTreeTime}, " +
                      $"seedSprite={(seedSprite != null)}, saplingSprite={(saplingSprite != null)}, treeSprite={(treeSprite != null)}");
    }

    private void Update()
    {
        if (!initCalled)
        {
            if (debugLogs)
                Debug.LogWarning($"[TreeEntity {GetHashCode()}] Update running but Init() was NEVER called! seedToSaplingTime will be 0 — instant growth.");
            initCalled = true;
        }

        if (!isOnFire && Stage != TreeStage.Tree)
        {
            stageTimer += Time.deltaTime;

            if (debugLogs && Time.frameCount % 60 == 0)
                Debug.Log($"[TreeEntity {GetHashCode()}] Growing: Stage={Stage}, stageTimer={stageTimer:F2}, " +
                          $"threshold={(Stage == TreeStage.Seed ? seedToSaplingTime : saplingToTreeTime):F2}");

            switch (Stage)
            {
                case TreeStage.Seed:
                    if (stageTimer >= seedToSaplingTime) Grow(TreeStage.Sapling);
                    break;
                case TreeStage.Sapling:
                    if (stageTimer >= saplingToTreeTime) Grow(TreeStage.Tree);
                    break;
            }
        }

        if (isOnFire && (RainController.Instance == null || !RainController.Instance.IsRainActive))
        {
            burnTimer -= Time.deltaTime;
            if (debugLogs && Time.frameCount % 60 == 0)
                Debug.Log($"[TreeEntity {GetHashCode()}] Burning: burnTimer={burnTimer:F2}");
            if (burnTimer <= 0f) BurnDown();
        }
    }

    public void CatchFire(float burnTime)
    {
        if (isOnFire) return;
        isOnFire = true;
        burnDownTime = burnTime;
        burnTimer = burnTime;
        UpdateVisuals();
        if (debugLogs)
            Debug.Log($"[TreeEntity {GetHashCode()}] CAUGHT FIRE at Stage={Stage}");
        OnCaughtFire?.Invoke(this);
    }

    public void Extinguish()
    {
        if (!isOnFire) return;
        isOnFire = false;
        UpdateVisuals();
        if (debugLogs)
            Debug.Log($"[TreeEntity {GetHashCode()}] Extinguished");
        OnFireExtinguished?.Invoke(this);
    }

    public void ApplyRain(float growthBoostSeconds)
    {
        if (isOnFire || Stage == TreeStage.Tree) return;
        stageTimer += growthBoostSeconds;
        if (debugLogs)
            Debug.Log($"[TreeEntity {GetHashCode()}] Rain: +{growthBoostSeconds}s, stageTimer now {stageTimer:F2}");
    }

    private void Grow(TreeStage newStage)
    {
        stageTimer = 0f;
        Stage = newStage;
        UpdateVisuals();
        if (debugLogs)
            Debug.Log($"[TreeEntity {GetHashCode()}] GREW to {newStage} " +
                      $"(seedSprite={(seedSprite != null)}, saplingSprite={(saplingSprite != null)}, treeSprite={(treeSprite != null)})");
        OnStageChanged?.Invoke(newStage);
    }

    private void BurnDown()
    {
        isOnFire = false;
        UpdateVisuals();
        if (debugLogs)
            Debug.Log($"[TreeEntity {GetHashCode()}] BURNED DOWN");
        OnBurnedDown?.Invoke(this);
    }

    private void UpdateVisuals()
    {
        if (seedSprite != null)    seedSprite.enabled    = Stage == TreeStage.Seed;
        if (saplingSprite != null) saplingSprite.enabled = Stage == TreeStage.Sapling;
        if (treeSprite != null)    treeSprite.enabled    = Stage == TreeStage.Tree;
        if (fireEffect != null)    fireEffect.SetActive(isOnFire);
        if (fireParticles != null)
        {
            if (isOnFire && !fireParticles.isPlaying)
                fireParticles.Play(true);
            else if (!isOnFire && fireParticles.isPlaying)
                fireParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}