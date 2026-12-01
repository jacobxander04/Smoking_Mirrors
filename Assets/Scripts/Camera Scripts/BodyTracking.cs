using UnityEngine;

public class BodyTracking : MonoBehaviour
{
    private static readonly int[] PlayerCenterLandmarks = { 11, 12, 23, 24 };
    private static readonly int[,] BoneLandmarks =
    {
        { 11, 12 },
        { 11, 13 }, { 13, 15 },
        { 12, 14 }, { 14, 16 },
        { 11, 23 }, { 12, 24 }, { 23, 24 },
        { 23, 25 }, { 25, 27 },
        { 24, 26 }, { 26, 28 },
        { 27, 29 }, { 29, 31 }, { 27, 31 },
        { 28, 30 }, { 30, 32 }, { 28, 32 }
    };

    public UDPReceiver udpReceiver;
    [Tooltip("Assign lines in order: shoulders, left arm, right arm, torso, left leg, right leg, left foot, right foot.")]
    public LineRenderer[] skeletonLines;
    [SerializeField] private Vector2 webcamResolution = new Vector2(1280f, 720f);
    [SerializeField, Range(0.1f, 1f)] private float playerScale = 0.85f;

    [Header("Fire Effects")]
    [SerializeField] private ParticleSystem fireEffectPrefab;
    [Tooltip("MediaPipe landmarks that emit fire: 0 is nose, 15 and 16 are wrists.")]
    [SerializeField] private int[] fireLandmarkIndices = { 0, 15, 16 };

    [Header("Head Placeholder")]
    [SerializeField] private Transform headPlaceholder;
    [SerializeField] private SpriteRenderer fireHeadRenderer;
    [SerializeField] private float headScaleMultiplier = 1.5f;

    private Camera trackingCamera;
    private float trackingDepth;
    private Vector3 playerCenterWorld;
    private ParticleSystem[] fireEffects;
    private bool[] fireEffectVisible;
    private bool fireEffectsEnabled = true;

    void Start()
    {
        if (udpReceiver == null)
        {
            udpReceiver = GetComponent<UDPReceiver>();
        }

        if (udpReceiver == null)
        {
            Debug.LogError("BodyTracking requires a UDPReceiver reference.", this);
            enabled = false;
            return;
        }

        trackingCamera = Camera.main;
        if (trackingCamera == null)
        {
            Debug.LogError("BodyTracking requires a camera tagged MainCamera.", this);
            enabled = false;
            return;
        }

        if (webcamResolution.x <= 1f || webcamResolution.y <= 1f)
        {
            Debug.LogError("Webcam resolution must be greater than one pixel in each dimension.", this);
            enabled = false;
            return;
        }

        if (skeletonLines == null || skeletonLines.Length != BoneLandmarks.GetLength(0))
        {
            Debug.LogError(
                "BodyTracking requires one LineRenderer for each body bone (" +
                BoneLandmarks.GetLength(0) + ").",
                this);
            enabled = false;
            return;
        }

        trackingDepth = trackingCamera.WorldToScreenPoint(transform.position).z;
        if (trackingDepth <= trackingCamera.nearClipPlane)
        {
            trackingDepth = trackingCamera.nearClipPlane + 0.1f;
        }

        for (int i = 0; i < skeletonLines.Length; i++)
        {
            if (skeletonLines[i] == null)
            {
                Debug.LogError("BodyTracking skeleton line " + i + " is not assigned.", this);
                enabled = false;
                return;
            }

            skeletonLines[i].useWorldSpace = true;
            skeletonLines[i].positionCount = 2;
            skeletonLines[i].enabled = false;
        }

        CreateFireEffects();
    }

    void Update()
    {
        Vector2[] landmarks;
        if (!udpReceiver.TryGetLatestLandmarks(out landmarks) ||
            landmarks.Length != UDPReceiver.PoseLandmarkCount)
        {
            SetSkeletonVisible(false);
            SetFireEffectsVisible(false);
            SetHeadPlaceholderVisible(false);
            return;
        }

        UpdatePlayerCenter(landmarks);
        UpdateFireEffects(landmarks);
        UpdateHeadPlaceholder(landmarks);

        for (int i = 0; i < skeletonLines.Length; i++)
        {
            int startLandmark = BoneLandmarks[i, 0];
            int endLandmark = BoneLandmarks[i, 1];
            bool visible = IsLandmarkVisible(landmarks[startLandmark]) &&
                IsLandmarkVisible(landmarks[endLandmark]);

            LineRenderer line = skeletonLines[i];
            line.enabled = visible;
            if (!visible)
            {
                continue;
            }

            line.SetPosition(0, ToWorldPosition(landmarks[startLandmark]));
            line.SetPosition(1, ToWorldPosition(landmarks[endLandmark]));
        }
    }

    private Vector3 ToWorldPosition(Vector2 landmark)
    {
        Vector3 worldPosition = ToRawWorldPosition(landmark);
        return playerCenterWorld + (worldPosition - playerCenterWorld) * playerScale;
    }

    private Vector3 ToRawWorldPosition(Vector2 landmark)
    {
        return trackingCamera.ViewportToWorldPoint(new Vector3(
            landmark.x / (webcamResolution.x - 1f),
            landmark.y / (webcamResolution.y - 1f),
            trackingDepth));
    }

    private void UpdatePlayerCenter(Vector2[] landmarks)
    {
        Vector3 center = Vector3.zero;
        int visibleLandmarkCount = 0;

        foreach (int landmarkIndex in PlayerCenterLandmarks)
        {
            if (!IsLandmarkVisible(landmarks[landmarkIndex]))
                continue;

            center += ToRawWorldPosition(landmarks[landmarkIndex]);
            visibleLandmarkCount++;
        }

        if (visibleLandmarkCount > 0)
        {
            playerCenterWorld = center / visibleLandmarkCount;
            return;
        }

        playerCenterWorld = ToRawWorldPosition(new Vector2(
            (webcamResolution.x - 1f) * 0.5f,
            (webcamResolution.y - 1f) * 0.5f));
    }

    private void UpdateHeadPlaceholder(Vector2[] landmarks)
    {
        if (headPlaceholder == null && fireHeadRenderer == null)
            return;

        Vector2 leftEar = landmarks[7];
        Vector2 rightEar = landmarks[8];
        if (!IsLandmarkVisible(leftEar) || !IsLandmarkVisible(rightEar))
        {
            SetHeadPlaceholderVisible(false);
            return;
        }

        Vector3 leftEarWorld = ToWorldPosition(leftEar);
        Vector3 rightEarWorld = ToWorldPosition(rightEar);
        Vector3 centerWorld = (leftEarWorld + rightEarWorld) * 0.5f;
        float headWidth = Vector3.Distance(leftEarWorld, rightEarWorld);
        float headScale = headWidth * headScaleMultiplier;

        SetHeadPlaceholderTransform(headPlaceholder, centerWorld, headScale);
        if (fireHeadRenderer != null)
            SetHeadPlaceholderTransform(fireHeadRenderer.transform, centerWorld, headScale);
        SetHeadPlaceholderVisible(true);
    }

    private static void SetHeadPlaceholderTransform(Transform placeholder, Vector3 position, float scale)
    {
        if (placeholder == null)
            return;

        placeholder.position = position;
        placeholder.localScale = Vector3.one * scale;
    }

    private void SetHeadPlaceholderVisible(bool visible)
    {
        SetHeadPlaceholderVisible(headPlaceholder, visible);
        if (fireHeadRenderer != null)
            SetHeadPlaceholderVisible(fireHeadRenderer.transform, visible);
    }

    private static void SetHeadPlaceholderVisible(Transform placeholder, bool visible)
    {
        if (placeholder != null && placeholder.gameObject.activeSelf != visible)
            placeholder.gameObject.SetActive(visible);
    }

    private void SetSkeletonVisible(bool visible)
    {
        for (int i = 0; i < skeletonLines.Length; i++)
        {
            skeletonLines[i].enabled = visible;
        }
    }

    private void CreateFireEffects()
    {
        if (fireEffectPrefab == null)
            return;

        if (fireLandmarkIndices == null)
        {
            Debug.LogError("BodyTracking fire landmark indices cannot be null.", this);
            return;
        }

        fireEffects = new ParticleSystem[fireLandmarkIndices.Length];
        fireEffectVisible = new bool[fireLandmarkIndices.Length];

        for (int i = 0; i < fireLandmarkIndices.Length; i++)
        {
            int landmarkIndex = fireLandmarkIndices[i];
            if (landmarkIndex < 0 || landmarkIndex >= UDPReceiver.PoseLandmarkCount)
            {
                Debug.LogError(
                    "BodyTracking fire landmark index " + landmarkIndex + " is outside the valid range.",
                    this);
                continue;
            }

            ParticleSystem effect = Instantiate(fireEffectPrefab, transform);
            effect.name = fireEffectPrefab.name + " (" + landmarkIndex + ")";
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            fireEffects[i] = effect;
        }
    }

    private void UpdateFireEffects(Vector2[] landmarks)
    {
        if (fireEffects == null)
            return;

        if (!fireEffectsEnabled)
        {
            SetFireEffectsVisible(false);
            return;
        }

        for (int i = 0; i < fireEffects.Length; i++)
        {
            ParticleSystem effect = fireEffects[i];
            if (effect == null)
                continue;

            int landmarkIndex = fireLandmarkIndices[i];
            bool visible = IsLandmarkVisible(landmarks[landmarkIndex]);
            if (!visible)
            {
                if (fireEffectVisible[i])
                    effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                fireEffectVisible[i] = false;
                continue;
            }

            effect.transform.position = ToWorldPosition(landmarks[landmarkIndex]);
            if (!fireEffectVisible[i])
                effect.Play(true);
            fireEffectVisible[i] = true;
        }
    }

    public void SetFireEffectsEnabled(bool enabled)
    {
        if (fireEffectsEnabled == enabled)
            return;

        fireEffectsEnabled = enabled;
        if (!enabled)
            SetFireEffectsVisible(false);
    }

    private void SetFireEffectsVisible(bool visible)
    {
        if (fireEffects == null)
            return;

        for (int i = 0; i < fireEffects.Length; i++)
        {
            ParticleSystem effect = fireEffects[i];
            if (effect == null || fireEffectVisible[i] == visible)
                continue;

            if (visible)
                effect.Play(true);
            else
                effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            fireEffectVisible[i] = visible;
        }
    }

    private static bool IsLandmarkVisible(Vector2 landmark)
    {
        return landmark.x >= 0f && landmark.y >= 0f;
    }
}
