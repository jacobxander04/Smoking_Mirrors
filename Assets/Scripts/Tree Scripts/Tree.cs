using System;
using UnityEngine;

public enum TreeStage { Seed, Sapling, Tree }

public class Tree : MonoBehaviour
{
    [SerializeField] private SpriteRenderer seedSprite;
    [SerializeField] private SpriteRenderer saplingSprite;
    [SerializeField] private SpriteRenderer treeSprite;
    [SerializeField] private GameObject fireEffect;

    public TreeStage Stage { get; private set; } = TreeStage.Seed;
    public bool isOnFire { get; private set; }

    private float stageTimer;
    private float seedToSaplingTime;
    private float saplingToTreeTime;
    private float burnTimer;
    private float burnDownTime;

    private void Awake()
    {
        UpdateVisuals();
    }

    private void Update() {
        if (!isOnFire && Stage != TreeStage.Tree){
            stageTimer += Time.deltaTime;

            switch (Stage) {
                case TreeStage.Seed:
                    if (stageTimer >= seedToSaplingTime) Grow(TreeStage.Sapling);
                    break;
                case TreeStage.Sapling:
                    if (stageTimer >= saplingToTreeTime) Grow(TreeStage.Tree);
                    break;
            }
        }
    }

    private void Grow(TreeStage newStage)
    {
        stageTimer = 0f;
        Stage = newStage;
        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        if (seedSprite != null) seedSprite.enabled = Stage == TreeStage.Seed;
        if (saplingSprite != null) saplingSprite.enabled = Stage == TreeStage.Sapling;
        if (treeSprite != null) treeSprite.enabled = Stage == TreeStage.Tree;
        if (fireEffect != null) fireEffect.SetActive(isOnFire);
    }
}