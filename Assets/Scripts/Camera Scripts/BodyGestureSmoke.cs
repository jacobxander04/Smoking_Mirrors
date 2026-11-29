using UnityEngine;

public class BodyGestureSmoke : MonoBehaviour
{
    [Header("Pose Input")]
    [SerializeField] private UDPReceiver udpReceiver;
    [SerializeField] private Vector2 webcamResolution = new Vector2(1280f, 720f);
    [SerializeField] private bool mirrorHorizontal = true;

    [Header("Gesture")]
    [Tooltip("Both wrists must be this far above their shoulders in viewport coordinates.")]
    [SerializeField] private float handsRaisedThreshold = 0.05f;
    [Tooltip("Minimum horizontal reversal distance in normalized screen width.")]
    [Min(0.001f)] [SerializeField] private float minimumStrokeDistance = 0.02f;
    [Min(0f)]
    [SerializeField] private float smokeRemovalPerWave = 0.1f;
    [Min(0f)]
    [SerializeField] private float waveCooldown = 1f;

    [Header("Smoke")]
    [SerializeField] private SmokeManager smokeManager;

    public bool IsGestureActive { get; private set; }
    public float GestureProgress { get; private set; }

    private bool leftInitialized;
    private bool rightInitialized;
    private float leftPreviousX;
    private float rightPreviousX;
    private float leftExtremeX;
    private float rightExtremeX;
    private int leftDirection;
    private int rightDirection;
    private int leftHalfWaves;
    private int rightHalfWaves;
    private float cooldownTime;

    private void Start()
    {
        if (udpReceiver == null)
            udpReceiver = GetComponent<UDPReceiver>();

        if (udpReceiver == null)
        {
            Debug.LogError("BodyGestureSmoke requires a UDPReceiver.", this);
            enabled = false;
            return;
        }

        if (smokeManager == null)
        {
            Debug.LogError("BodyGestureSmoke requires a SmokeManager in the scene.", this);
            enabled = false;
            return;
        }

        if (webcamResolution.x <= 1f || webcamResolution.y <= 1f)
        {
            Debug.LogError("Webcam resolution must be greater than one pixel in each dimension.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        cooldownTime = Mathf.Max(0f, cooldownTime - Time.deltaTime);

        Vector2[] landmarks;
        if (!udpReceiver.TryGetLatestLandmarks(out landmarks) ||
            landmarks.Length != UDPReceiver.PoseLandmarkCount ||
            !AreBothHandsRaised(landmarks))
        {
            ResetGesture();
            return;
        }

        IsGestureActive = true;
        if (cooldownTime > 0f)
        {
            GestureProgress = 0f;
            ResetWaveTracking();
            return;
        }

        TrackWrist(landmarks[15], ref leftInitialized, ref leftPreviousX,
            ref leftExtremeX, ref leftDirection, ref leftHalfWaves);
        TrackWrist(landmarks[16], ref rightInitialized, ref rightPreviousX,
            ref rightExtremeX, ref rightDirection, ref rightHalfWaves);

        GestureProgress = Mathf.Clamp01(Mathf.Min(leftHalfWaves, rightHalfWaves) / 2f);
        if (leftHalfWaves >= 2 && rightHalfWaves >= 2 && cooldownTime <= 0f)
        {
            if (!smokeManager.RemoveSmoke(smokeRemovalPerWave))
                Debug.Log("Wave recognized, but smoke is already at its minimum.", this);

            leftHalfWaves = 0;
            rightHalfWaves = 0;
            cooldownTime = waveCooldown;
            GestureProgress = 0f;
            ResetWaveTracking();
        }
    }

    private bool AreBothHandsRaised(Vector2[] landmarks)
    {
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

        return leftWrist.y - leftShoulder.y >= handsRaisedThreshold &&
            rightWrist.y - rightShoulder.y >= handsRaisedThreshold;
    }

    private void TrackWrist(
        Vector2 landmark,
        ref bool initialized,
        ref float previousX,
        ref float extremeX,
        ref int direction,
        ref int halfWaves)
    {
        float x = ToViewportPoint(landmark).x;
        if (!initialized)
        {
            initialized = true;
            previousX = x;
            extremeX = x;
            return;
        }

        float delta = x - previousX;
        previousX = x;
        if (Mathf.Abs(delta) < 0.001f)
            return;

        int nextDirection = delta > 0f ? 1 : -1;
        if (direction == 0)
        {
            direction = nextDirection;
            extremeX = x;
            return;
        }

        if (nextDirection == direction)
        {
            extremeX = x;
            return;
        }

        if (Mathf.Abs(x - extremeX) < minimumStrokeDistance)
            return;

        direction = nextDirection;
        extremeX = x;
        halfWaves = Mathf.Min(2, halfWaves + 1);
    }

    private Vector2 ToViewportPoint(Vector2 landmark)
    {
        float x = landmark.x / (webcamResolution.x - 1f);
        if (mirrorHorizontal)
            x = 1f - x;

        float y = 1f - landmark.y / (webcamResolution.y - 1f);
        return new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(y));
    }

    private void ResetGesture()
    {
        IsGestureActive = false;
        GestureProgress = 0f;
        ResetWaveTracking();
    }

    private void ResetWaveTracking()
    {
        leftInitialized = false;
        rightInitialized = false;
        leftDirection = 0;
        rightDirection = 0;
        leftHalfWaves = 0;
        rightHalfWaves = 0;
    }

    private static bool IsVisible(Vector2 landmark)
    {
        return landmark.x >= 0f && landmark.y >= 0f;
    }
}
