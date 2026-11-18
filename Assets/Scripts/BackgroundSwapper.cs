using System.Collections.Generic;
using UnityEngine;

public class BackgroundSwapper : MonoBehaviour
{
    [Header("Timeline Source")]
    [SerializeField] private TimelineController timeline;

    [Header("Backgrounds")]
    [Tooltip("5 sprites, worst future (index 0) to our present (index 4).")]
    [SerializeField] private List<Sprite> backgrounds = new List<Sprite>(5);

    [Header("Rendering")]
    [Tooltip("The SpriteRenderer that will display the background. Assign one in the scene.")]
    [SerializeField] private SpriteRenderer backgroundRenderer;

    [Header("Debug")]
    [SerializeField] private bool debugLogs = true;

    private int currentIndex = -1;

    private void Start()
    {
        if (timeline == null)
        {
            Debug.LogWarning("BackgroundSwapper: no TimelineController assigned.");
            return;
        }
        if (backgroundRenderer == null)
        {
            Debug.LogWarning("BackgroundSwapper: no SpriteRenderer assigned.");
            return;
        }
        if (backgrounds.Count != 5)
        {
            Debug.LogWarning($"BackgroundSwapper: expected 5 backgrounds, got {backgrounds.Count}. " +
                             "Indices beyond the list length will be ignored.");
        }

        timeline.OnValueChanged += HandleTimelineChanged;

        // Initialize to whatever the timeline currently says.
        HandleTimelineChanged(timeline.Value);
    }

    private void OnDestroy()
    {
        if (timeline != null) timeline.OnValueChanged -= HandleTimelineChanged;
    }

    private void HandleTimelineChanged(float value)
    {
        int index = IndexForValue(value);
        if (index == currentIndex) return;

        currentIndex = index;
        if (index < 0 || index >= backgrounds.Count) return;

        Sprite next = backgrounds[index];
        if (next != null) backgroundRenderer.sprite = next;

        if (debugLogs)
            Debug.Log($"[BackgroundSwapper] timeline={value:F2} -> stage {index} ({next?.name ?? "null"})");
    }

    /// <summary>
    /// Maps value [0,1] to band index 0..4.
    /// value 1.0 = stage 0 (worst future), value 0.0 = stage 4 (present 2026).
    /// Each band is 0.2 wide. Boundary values round upward so 0.0 lands on the last stage.
    /// </summary>
    private int IndexForValue(float value)
    {
        // Mathf.FloorToInt(0.9999 * 5) = 4; Mathf.FloorToInt(1.0 * 5) = 5 -> clamp
        int i = Mathf.FloorToInt((1f - Mathf.Clamp01(value)) * 5);
        return Mathf.Clamp(i, 0, 4);
    }
}