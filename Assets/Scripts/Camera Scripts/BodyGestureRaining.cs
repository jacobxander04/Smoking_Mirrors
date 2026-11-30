using UnityEngine;

public class BodyGestureRaining : MonoBehaviour
{
    [Header("Pose Input")]
    [SerializeField] private UDPReceiver udpReceiver;
    [SerializeField] private Vector2 webcamResolution = new Vector2(1280f, 720f);
    [SerializeField] private bool mirrorHorizontal = true;
    [SerializeField, Range(0.1f, 10f)] private float packetTimeoutSeconds = 1f;

    [Header("Gesture")]
    [Tooltip("Hands must not be raised above their shoulders by more than this viewport distance.")]
    [SerializeField, Range(0f, 0.5f)] private float loweredLimit = 0.05f;
    [Tooltip("Horizontal distance between wrists considered a clap.")]
    [SerializeField, Range(0.01f, 0.5f)] private float togetherLimit = 0.08f;
    [Tooltip("Distance hands must separate after a clap.")]
    [SerializeField, Range(0.01f, 0.5f)] private float apartLimit = 0.16f;
    [Tooltip("Number of complete claps required to cast rain.")]
    [SerializeField, Range(1, 5)] private int requiredClaps = 2;
    [Tooltip("Clap sequence resets after this much time.")]
    [SerializeField, Range(0.1f, 5f)] private float clapSequenceTimeout = 2.5f;
    [SerializeField, Range(0f, 10f)] private float rainingCooldown = 1.5f;

    [Header("Placement")]
    [SerializeField] private Camera sceneCamera;
    [SerializeField, Range(0f, 1f)] private float rainingViewportY = 0.08f;
    [SerializeField] private float placementPlaneZ;

    [Header("Debug")]
    [SerializeField] private bool debugMouseRaining;

    public bool IsGestureActive { get; private set; }
    public float GestureProgress { get; private set; }

    private float cooldownTime;
    private float lastClapTime;
    private bool handsWereTogether;
    private int completedClaps;

    private void Start()
    {
        if (udpReceiver == null)
            udpReceiver = GetComponent<UDPReceiver>();

        if (udpReceiver == null)
        {
            Debug.LogError("BodyGestureRaining requires a UDPReceiver.", this);
            enabled = false;
            return;
        }

        if (sceneCamera == null)
            sceneCamera = Camera.main;

        if (sceneCamera == null)
        {
            Debug.LogError("BodyGestureRaining requires a camera tagged MainCamera.", this);
            enabled = false;
            return;
        }

        if (webcamResolution.x <= 1f || webcamResolution.y <= 1f ||
            togetherLimit <= 0f || apartLimit <= togetherLimit ||
            requiredClaps <= 0)
        {
            Debug.LogError("BodyGestureRaining has invalid webcam or gesture settings.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        cooldownTime = Mathf.Max(0f, cooldownTime - Time.deltaTime);

        if (debugMouseRaining && Input.GetMouseButtonDown(0))
            TryRainAtScreenPosition(Input.mousePosition);

        Vector2[] landmarks;
        float packetAgeSeconds;
        if (!udpReceiver.TryGetLatestLandmarks(out landmarks, out packetAgeSeconds) ||
            packetAgeSeconds > packetTimeoutSeconds ||
            landmarks.Length != UDPReceiver.PoseLandmarkCount)
        {
            ResetGesture();
            return;
        }

        Vector2 viewportPoint;
        if (!TryGetRainingPosition(landmarks, out viewportPoint))
        {
            ResetClapSequence();
            return;
        }

        IsGestureActive = true;
        float wristDistance = Mathf.Abs(
            ToViewportPoint(landmarks[15]).x -
            ToViewportPoint(landmarks[16]).x);

        if (Time.time - lastClapTime > clapSequenceTimeout)
            ResetClapSequence();

        if (wristDistance <= togetherLimit)
        {
            handsWereTogether = true;
            lastClapTime = Time.time;
        }
        else if (handsWereTogether && wristDistance >= apartLimit)
        {
            handsWereTogether = false;
            completedClaps++;
            lastClapTime = Time.time;
        }

        GestureProgress = Mathf.Clamp01(completedClaps / (float)requiredClaps);

        if (completedClaps >= requiredClaps && cooldownTime <= 0f)
        {
            if (TryRainAtViewportX(viewportPoint.x))
            {
                cooldownTime = rainingCooldown;
                GestureProgress = 0f;
                completedClaps = 0;
                handsWereTogether = false;
            }
        }
    }

    private bool TryGetRainingPosition(Vector2[] landmarks, out Vector2 result)
    {
        result = default(Vector2);

        if (!IsVisible(landmarks[11]) ||
            !IsVisible(landmarks[12]) ||
            !IsVisible(landmarks[15]) ||
            !IsVisible(landmarks[16]))
        {
            return false;
        }

        Vector2 leftShoulder = ToViewportPoint(landmarks[11]);
        Vector2 rightShoulder = ToViewportPoint(landmarks[12]);
        Vector2 leftWrist = ToViewportPoint(landmarks[15]);
        Vector2 rightWrist = ToViewportPoint(landmarks[16]);

        bool leftNotRaised = leftWrist.y - leftShoulder.y <= loweredLimit;
        bool rightNotRaised = rightWrist.y - rightShoulder.y <= loweredLimit;
        if (!leftNotRaised || !rightNotRaised)
            return false;

        if (Mathf.Abs(leftWrist.y - rightWrist.y) > apartLimit)
            return false;

        result = (leftWrist + rightWrist) * 0.5f;
        return true;
    }

    private bool TryRainAtScreenPosition(Vector3 screenPosition)
    {
        Vector3 viewportPosition = sceneCamera.ScreenToViewportPoint(screenPosition);
        return TryRainAtViewportX(viewportPosition.x);
    }

    private bool TryRainAtViewportX(float viewportX)
    {
        Ray ray = sceneCamera.ViewportPointToRay(
            new Vector3(Mathf.Clamp01(viewportX), rainingViewportY, 0f));
        if (RainController.Instance == null)
        {
            Debug.LogWarning("BodyGestureRaining: RainController not found.");
            return false;
        }

        Plane placementPlane = new Plane(
            Vector3.back,
            new Vector3(0f, 0f, placementPlaneZ));
        float distance;
        if (!placementPlane.Raycast(ray, out distance))
            return false;

        Vector3 worldPosition = ray.GetPoint(distance);
        worldPosition.z = placementPlaneZ;
        RainController.Instance.MakeRain(worldPosition);
        return true;
    }

    private Vector2 ToViewportPoint(Vector2 landmark)
    {
        float x = landmark.x / (webcamResolution.x - 1f);
        if (mirrorHorizontal)
            x = 1f - x;

        float y = 1f - landmark.y / (webcamResolution.y - 1f);
        return new Vector2(
            Mathf.Clamp01(x),
            Mathf.Clamp01(y));
    }

    private void ResetGesture()
    {
        IsGestureActive = false;
        GestureProgress = 0f;
        ResetClapSequence();
    }

    private void ResetClapSequence()
    {
        completedClaps = 0;
        handsWereTogether = false;
        lastClapTime = Time.time;
    }

    private static bool IsVisible(Vector2 landmark)
    {
        return landmark.x >= 0f && landmark.y >= 0f;
    }
}
