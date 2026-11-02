using System;
using UnityEngine;

public enum TreeStage { Seed, Sapling, Tree }

public class Tree : MonoBehaviour
{
    private SpriteRenderer seedSprite;
    private spriteRenderer saplingSprite;
    private spriteRenderer treeSprite;
    private GameObject fireEffect;

    public TreeStage Stage { get; private set; } = TreeStage.Seed;
    public bool isOnFire { get; private set; }

    private float seedToSaplingTime;
    private float saplingToTreeTime;
    private float burnTimer;
    private float burnDownTime;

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

    
}