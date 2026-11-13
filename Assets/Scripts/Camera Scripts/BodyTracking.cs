using UnityEngine;

public class BodyTracking : MonoBehaviour
{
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

    private Camera trackingCamera;
    private float trackingDepth;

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
    }

    void Update()
    {
        Vector2[] landmarks;
        if (!udpReceiver.TryGetLatestLandmarks(out landmarks) ||
            landmarks.Length != UDPReceiver.PoseLandmarkCount)
        {
            SetSkeletonVisible(false);
            return;
        }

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
        return trackingCamera.ViewportToWorldPoint(new Vector3(
            landmark.x / (webcamResolution.x - 1f),
            landmark.y / (webcamResolution.y - 1f),
            trackingDepth));
    }

    private void SetSkeletonVisible(bool visible)
    {
        for (int i = 0; i < skeletonLines.Length; i++)
        {
            skeletonLines[i].enabled = visible;
        }
    }

    private static bool IsLandmarkVisible(Vector2 landmark)
    {
        return landmark.x >= 0f && landmark.y >= 0f;
    }
}
