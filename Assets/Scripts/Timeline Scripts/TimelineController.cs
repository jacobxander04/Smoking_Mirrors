using System;
using UnityEngine;
using UnityEngine.UI;

public class TimelineController : MonoBehaviour
{
    // --- CONFIG ---
    // Timeline
    [SerializeField] private float startValue = 1f;
    [SerializeField] private float endValue   = 0f;

    // Tree Weight
    [SerializeField] private float seedWeight        = 0.02f;
    [SerializeField] private float saplingWeight     = 0.05f;
    [SerializeField] private float treeWeight        = 0.1f;
    [SerializeField] private float burnedDownPenalty = 0.1f;

    // UI
    [SerializeField] private Slider timelineSlider;
    [SerializeField] private Image  timelineFill;

    // Runtime
    public float Value { get; private set; }
    public event Action<float> OnValueChanged;

    private void Awake()
    {
        Value = startValue;
        ApplyToUI();
    }

    private void Start()
    {
        if (TreeManager.Instance != null)
        {
            TreeManager.Instance.OnTreePlanted      += HandlePlanted;
            TreeManager.Instance.OnTreeStageChanged += HandleStageChanged;
            TreeManager.Instance.OnTreeBurnedDown   += HandleBurnedDown;
        }
        else
        {
            Debug.LogWarning("TimelineController: TreeManager not found in scene!");
        }
    }

    private void OnDestroy()
    {
        if (TreeManager.Instance == null) return;
        TreeManager.Instance.OnTreePlanted      -= HandlePlanted;
        TreeManager.Instance.OnTreeStageChanged -= HandleStageChanged;
        TreeManager.Instance.OnTreeBurnedDown   -= HandleBurnedDown;
    }

    // --- HANDLERS ---
    private void HandlePlanted(TreeEntity tree) => Nudge(-seedWeight);

    private void HandleStageChanged(TreeEntity tree, TreeStage stage)
    {
        switch (stage)
        {
            case TreeStage.Sapling: Nudge(-saplingWeight); break;
            case TreeStage.Tree:    Nudge(-treeWeight);    break;
        }
    }

    private void HandleBurnedDown(TreeEntity tree) => Nudge(+burnedDownPenalty);

    // --- CORE ---
    private void Nudge(float delta)
    {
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