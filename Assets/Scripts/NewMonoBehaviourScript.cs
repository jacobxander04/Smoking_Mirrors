using UnityEngine;

public class NewMonoBehaviourScript : MonoBehaviour
{
    [Header("Timeline Source")]
    [SerializeField] private TimelineController timeline;

    [Header("Player Representations")]
    [Tooltip("Assign the empty GameObject containing all fire LineRenderers.")]
    [SerializeField] private GameObject fireLinesObject;
    [Tooltip("Assign the empty GameObject containing all shadow LineRenderers.")]
    [SerializeField] private GameObject shadowLinesObject;
    [SerializeField] private SpriteRenderer fireHeadRenderer;
    [SerializeField] private SpriteRenderer shadowHeadRenderer;

    private LineRenderer[] fireLineRenderers;
    private LineRenderer[] shadowLineRenderers;

    public bool IsFireRepresentationActive { get; private set; }

    private void Start()
    {
        if (timeline == null)
        {
            Debug.LogError("Player representation switcher requires a TimelineController.", this);
            enabled = false;
            return;
        }

        if (fireLinesObject == null || shadowLinesObject == null)
        {
            Debug.LogError(
                "Player representation switcher requires fire and shadow LineRenderer GameObjects.",
                this);
            enabled = false;
            return;
        }

        if (fireLinesObject == shadowLinesObject)
        {
            Debug.LogError(
                "Player representation switcher requires different fire and shadow GameObjects.",
                this);
            enabled = false;
            return;
        }

        fireLineRenderers = fireLinesObject.GetComponentsInChildren<LineRenderer>(true);
        shadowLineRenderers = shadowLinesObject.GetComponentsInChildren<LineRenderer>(true);

        if (fireLineRenderers.Length == 0 || shadowLineRenderers.Length == 0)
        {
            Debug.LogError(
                "Fire and shadow GameObjects must each contain at least one child LineRenderer.",
                this);
            enabled = false;
            return;
        }

        if ((fireHeadRenderer == null) != (shadowHeadRenderer == null))
        {
            Debug.LogError(
                "Assign both head SpriteRenderers, or leave both unassigned.",
                this);
            enabled = false;
            return;
        }

        timeline.OnValueChanged += HandleTimelineChanged;
        HandleTimelineChanged(timeline.Value);
    }

    private void OnDestroy()
    {
        if (timeline != null)
            timeline.OnValueChanged -= HandleTimelineChanged;
    }

    private void HandleTimelineChanged(float value)
    {
        int backgroundIndex = Mathf.Clamp(
            Mathf.FloorToInt((1f - Mathf.Clamp01(value)) * 5f),
            0,
            4);
        SetFireRepresentation(backgroundIndex < 2);
    }

    public void SetFireRepresentation(bool useFireRepresentation)
    {
        if (fireLineRenderers == null || shadowLineRenderers == null)
        {
            Debug.LogError("Player representation LineRenderer groups are not initialized.", this);
            return;
        }

        IsFireRepresentationActive = useFireRepresentation;
        SetRenderersEnabled(fireLineRenderers, useFireRepresentation);
        SetRenderersEnabled(shadowLineRenderers, !useFireRepresentation);

        if (fireHeadRenderer != null)
            fireHeadRenderer.enabled = useFireRepresentation;
        if (shadowHeadRenderer != null)
            shadowHeadRenderer.enabled = !useFireRepresentation;
    }

    private static void SetRenderersEnabled(LineRenderer[] renderers, bool isEnabled)
    {
        foreach (LineRenderer renderer in renderers)
        {
            if (renderer != null)
                renderer.enabled = isEnabled;
        }
    }
}
