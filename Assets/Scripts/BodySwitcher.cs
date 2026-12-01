using System.Collections.Generic;
using UnityEngine;

public class BodySwitcher : MonoBehaviour
{
    [Header("Timeline Source")]
    [SerializeField] private TimelineController timeline;

    [Header("Fire Effects")]
    [SerializeField] private BodyTracking bodyTracking;

    [Header("Player Representations")]
    [Tooltip("Assign the empty GameObject containing all fire LineRenderers.")]
    [SerializeField] private GameObject fireLinesObject;
    [Tooltip("Assign the empty GameObject containing all shadow LineRenderers.")]
    [SerializeField] private GameObject shadowLinesObject;
    [SerializeField] private SpriteRenderer fireHeadRenderer;
    [SerializeField] private SpriteRenderer shadowHeadRenderer;

    private LineRenderer[] fireLineRenderers;
    private LineRenderer[] shadowLineRenderers;
    private readonly Dictionary<string, LineRenderer> shadowLineRenderersByName =
        new Dictionary<string, LineRenderer>();

    public bool IsFireRepresentationActive { get; private set; }

    private void Start()
    {
        if (timeline == null)
        {
            Debug.LogError("Player representation switcher requires a TimelineController.", this);
            enabled = false;
            return;
        }

        if (bodyTracking == null)
            bodyTracking = FindAnyObjectByType<BodyTracking>();

        if (bodyTracking == null)
            Debug.LogWarning("Player representation switcher could not find BodyTracking to control fire effects.", this);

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

        if (fireLineRenderers.Length != shadowLineRenderers.Length)
        {
            Debug.LogError(
                "Fire and shadow skeletons must contain the same number of LineRenderers.",
                this);
            enabled = false;
            return;
        }

        foreach (LineRenderer renderer in shadowLineRenderers)
        {
            if (shadowLineRenderersByName.ContainsKey(renderer.gameObject.name))
            {
                Debug.LogError(
                    "Shadow skeleton contains duplicate LineRenderer name '" +
                    renderer.gameObject.name + "'.",
                    this);
                enabled = false;
                return;
            }

            shadowLineRenderersByName.Add(renderer.gameObject.name, renderer);
        }

        foreach (LineRenderer renderer in fireLineRenderers)
        {
            if (!shadowLineRenderersByName.ContainsKey(renderer.gameObject.name))
            {
                Debug.LogError(
                    "Shadow skeleton is missing the '" + renderer.gameObject.name +
                    "' LineRenderer used by the fire skeleton.",
                    this);
                enabled = false;
                return;
            }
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

    private void LateUpdate()
    {
        if (fireLineRenderers == null)
            return;

        foreach (LineRenderer fireLine in fireLineRenderers)
        {
            if (fireLine == null)
                continue;

            LineRenderer shadowLine = shadowLineRenderersByName[fireLine.gameObject.name];
            if (shadowLine == null)
                continue;

            shadowLine.positionCount = fireLine.positionCount;
            shadowLine.useWorldSpace = fireLine.useWorldSpace;
            shadowLine.enabled = fireLine.enabled;

            for (int i = 0; i < fireLine.positionCount; i++)
                shadowLine.SetPosition(i, fireLine.GetPosition(i));
        }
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
        fireLinesObject.SetActive(useFireRepresentation);
        shadowLinesObject.SetActive(!useFireRepresentation);
        SetRenderersEnabled(fireLineRenderers, useFireRepresentation);
        SetRenderersEnabled(shadowLineRenderers, !useFireRepresentation);

        if (fireHeadRenderer != null)
            fireHeadRenderer.enabled = useFireRepresentation;
        if (shadowHeadRenderer != null)
            shadowHeadRenderer.enabled = !useFireRepresentation;

        if (bodyTracking != null)
            bodyTracking.SetFireEffectsEnabled(useFireRepresentation);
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
