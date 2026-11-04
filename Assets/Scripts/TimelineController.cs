using System;
using UnityEngine;
using UnityEngine.UI;

public class TimelineController : MonoBehaviour
{
    // --- CONFIG ---
    // Timeline
    private float startValue = 1f;
    private float endValue = 0f;

    // Tree Weight
    private float seedWeight = 0.02f;
    private float saplingWeight = 0.05f;
    private float treeWeight = 0.1f; 

    private float burnedDownPenalty = 0.1f;

    // UI
    private Slider timelineSlider;
    private Image timelineFill;

    // Runtime
    public float Value { get; private set; }
    public event Action<float> OnValueChanged;

    private void Awake() {
        Value = startValue;
        ApplyToUI();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    private void Start()
    {
        // if TreeManager does not exist
        if (TreeManager.Instance != null) {
            TreeManager.Instance.OnTreePlanted          += HandlePlanted;
            TreeManager.Instance.OnTreeStageChanged     += HandleStageChanged;
            TreeManager.Instance.OnTreeBurnedDown       += HandleBurnedDown;
        } else {
            Debug.LogWarning("Timeline Controller.cs: TreeManger not found in scene!");
        }
    }

    private void OnDestroy() {
        if (TreeManager.Instance == null) return;
        TreeManager.Instance.OnTreePlanted      -= HandlePlanted;
        TreeManager.Instance.OnTreeStageChanged -= HandleStageChanged;
        TreeManager.Instance.OnTreeBurnedDown   -= HandleBurnedDown;
    }

    // --- HANDLERS ---
    private void HandlePlanted(Tree tree)   => Nudge(-seedWeight);
    private void HandleStageChanged(Tree tree, TreeStage stage)
    {
        switch (stage)
        {
            case TreeStage.Sapling: Nudge(-saplingWeight); break;
            case TreeStage.Tree:    Nudge(-treeWeight);    break;
        }
    }
    private void HandleBurnedDown(Tree tree) => Nudge(+burnedDownPenalty);

    // --- CORE ---
    private void Nudge (float delta){
        float next = Mathf.Clamp(Value + delta, endValue, startValue);
        if (Mathf.Approximately(next, Value)) return;
        Value = next;
        ApplyToUI();
        OnValueChanged?.Invoke(Value);
    }

    private void ApplyToUI()
    {
        if (timelineSlider != null) timelineSlider.value = Value;
    }
}
