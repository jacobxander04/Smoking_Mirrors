using System;
using System.Collections.Generic;
using UnityEngine;

public class TreeManager : MonoBehaviour
{
    public static TreeManager Instance { get; private set; }

    // --- Config ---
    [SerializeField] private TreeEntity treePrefab;
    [SerializeField] private Transform treeParent;
    [SerializeField] private int maxTrees = 20;

    // --- States ---
    [SerializeField] private float seedToSaplingTime = 10f;
    [SerializeField] private float saplingToTreeTime = 20f;

    // --- Fire Event ---
    [SerializeField] private float catchFireChancePerSecond = 0.01f;
    [SerializeField] private float burnDownTime = 8f;

    // --- Runtime ---
    private readonly List<TreeEntity> trees = new List<TreeEntity>();
    public IReadOnlyList<TreeEntity> Trees => trees;
    public int TreeCount => trees.Count;
    public int FireCount { get; private set; }
    public bool CanPlant => TreeCount < maxTrees;

    // --- Events ---
    public event Action<TreeEntity> OnTreePlanted;
    public event Action<TreeEntity, TreeStage> OnTreeStageChanged;
    public event Action<TreeEntity> OnTreeCaughtFire;
    public event Action<TreeEntity> OnTreeFireExtinguished;
    public event Action<TreeEntity> OnTreeBurnedDown;
    /// <summary>Fired when a plant attempt is blocked. Argument is the reason.</summary>
    public event Action<string> OnPlantBlocked;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (trees.Count == 0) return;

        float expectedFires = catchFireChancePerSecond * trees.Count * Time.deltaTime;
        int roll = (int)expectedFires + (UnityEngine.Random.value < (expectedFires % 1f) ? 1 : 0);

        for (int i = 0; i < roll; i++)
        {
            TreeEntity candidate = PickTreeWithoutFire();
            if (candidate != null) candidate.CatchFire(burnDownTime);
        }
    }

    // --- Public API ---

    public TreeEntity TryPlant(Vector3 position)
    {
        // Rule: cannot plant while any tree is burning
        if (FireCount > 0)
        {
            Block("Cannot plant — a tree is on fire. Extinguish it first.");
            return null;
        }

        // Rule: cannot plant when smoke has reached its final stage
        if (SmokeManager.Instance != null && SmokeManager.Instance.SmokeMaxed)
        {
            Block("Cannot plant — smoke has reached its final stage.");
            return null;
        }

        if (!CanPlant)
        {
            Block("Cannot plant — max trees reached.");
            return null;
        }

        if (treePrefab == null)
        {
            Block("Cannot plant — tree prefab not assigned.");
            return null;
        }

        TreeEntity tree = Instantiate(treePrefab, position, Quaternion.identity, treeParent);
        tree.Init(seedToSaplingTime, saplingToTreeTime);
        trees.Add(tree);

        tree.OnStageChanged     += stage => OnTreeStageChanged?.Invoke(tree, stage);
        tree.OnCaughtFire       += HandleCaughtFire;
        tree.OnFireExtinguished += HandleFireExtinguished;
        tree.OnBurnedDown       += HandleBurnedDown;

        OnTreePlanted?.Invoke(tree);
        return tree;
    }

    private void Block(string reason)
    {
        Debug.LogWarning($"[TreeManager] {reason}");
        OnPlantBlocked?.Invoke(reason);
    }

    // --- Handlers ---

    private void HandleCaughtFire(TreeEntity tree)
    {
        FireCount++;
        OnTreeCaughtFire?.Invoke(tree);
    }

    private void HandleFireExtinguished(TreeEntity tree)
    {
        FireCount = Mathf.Max(0, FireCount - 1);
        OnTreeFireExtinguished?.Invoke(tree);
    }

    private void HandleBurnedDown(TreeEntity tree)
    {
        if (tree.isOnFire) FireCount = Mathf.Max(0, FireCount - 1);
        trees.Remove(tree);
        OnTreeBurnedDown?.Invoke(tree);
        Destroy(tree.gameObject);
    }

    private TreeEntity PickTreeWithoutFire()
    {
        for (int attempt = 0; attempt < 5; attempt++)
        {
            if (trees.Count == 0) return null;
            TreeEntity t = trees[UnityEngine.Random.Range(0, trees.Count)];
            if (t != null && !t.isOnFire) return t;
        }
        return null;
    }
}