using System;
using System.Collections.Generic;
using UnityEngine;

public class TreeManager : MonoBehaviour
{
    public static TreeManager Instance { get; private set; }

    // --- Config ---
    private Tree treePrefab;
    private Transform treeParent; // where trees will live in scene
    private int maxTrees = 20;

    // --- States ---
    private float seedToSaplingTime = 10f;
    private float saplingToTreeTime = 20f;

    // --- Fire Event ---
    private float catchFireChancePerSecond = 0.01f;
    private float burnDownTime = 8f;

    // --- RUNTIME ---
    private readonly List<Tree> trees = new List<Tree>();
    
}
