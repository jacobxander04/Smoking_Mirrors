using UnityEngine;

public class BodyGestureFanning : MonoBehaviour
{
    [Header("Pose Input")]
    [SerializeField] private UDPReceiver udpReceiver;
    [SerializeField] private Vector2 webcamResolution = new Vector2(1280f, 720f);
    [SerializeField] private bool mirrorHorizontal = true;
    [SerializeField, Range(0.1f, 10f)] private float packetTimeoutSeconds = 1f;

    [Header("Gesture")]
    [Tooltip("Each wrist must be this far above its shoulder.")]
    [SerializeField, Range(0f, 0.5f)] private float raisedThreshold = 0.05f;
    [Tooltip("Minimum horizontal wrist travel, as a fraction of webcam width, to count a reversal.")]
    [SerializeField, Range(0.01f, 0.5f)] private float minWaveDistance = 0.04f;
    [Tooltip("Direction changes either wrist must complete to count as a wave.")]
    [SerializeField, Range(1, 4)] private int requiredDirectionChanges = 1;
    [Tooltip("A wave sequence resets after this much time without a clear movement.")]
    [SerializeField, Range(0.1f, 5f)] private float waveSequenceTimeout = 3f;

    public bool IsGestureActive { get; private set; }
    public float GestureProgress { get; private set; }

    private SmokeManager smokeManager;
    private WaveTracker leftWave;
    private WaveTracker rightWave;

    private struct WaveTracker
    {
        public bool initialized;
        public float extremeX;
        public int direction;
        public int directionChanges;
        public float lastMovementTime;
    }

    private void Start()
    {
        if (udpReceiver == null)
            udpReceiver = GetComponent<UDPReceiver>();

        if (udpReceiver == null)
        {
            Debug.LogError("BodyGestureFanning requires a UDPReceiver.", this);
            enabled = false;
            return;
        }

        smokeManager = SmokeManager.Instance;
        if (smokeManager == null)
        {
            Debug.LogError("BodyGestureFanning requires a SmokeManager in the scene.", this);
            enabled = false;
            return;
        }

        if (webcamResolution.x <= 1f || webcamResolution.y <= 1f ||
            minWaveDistance <= 0f || requiredDirectionChanges <= 0 ||
            waveSequenceTimeout <= 0f)
        {
            Debug.LogError("BodyGestureFanning has invalid webcam or gesture settings.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        Vector2[] landmarks;
        float packetAgeSeconds;
        if (!udpReceiver.TryGetLatestLandmarks(out landmarks, out packetAgeSeconds) ||
            packetAgeSeconds > packetTimeoutSeconds ||
            landmarks.Length != UDPReceiver.PoseLandmarkCount ||
            !AreBothHandsRaised(landmarks))
        {
            ResetGesture();
            return;
        }

        IsGestureActive = true;
        Vector2 leftWrist = ToViewportPoint(landmarks[15]);
        Vector2 rightWrist = ToViewportPoint(landmarks[16]);
        float currentTime = Time.time;

        bool leftWaved = UpdateWave(ref leftWave, leftWrist.x, currentTime);
        bool rightWaved = UpdateWave(ref rightWave, rightWrist.x, currentTime);
        GestureProgress = Mathf.Clamp01(
            Mathf.Max(leftWave.directionChanges, rightWave.directionChanges) /
            (float)requiredDirectionChanges);

        if (leftWaved || rightWaved)
        {
            smokeManager.FanPushBack();
            ResetGesture();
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

        return leftWrist.y - leftShoulder.y >= raisedThreshold &&
            rightWrist.y - rightShoulder.y >= raisedThreshold;
    }

    private bool UpdateWave(ref WaveTracker tracker, float wristX, float currentTime)
    {
        if (!tracker.initialized ||
            currentTime - tracker.lastMovementTime > waveSequenceTimeout)
        {
            tracker = new WaveTracker
            {
                initialized = true,
                extremeX = wristX,
                lastMovementTime = currentTime
            };
            return false;
        }

        if (tracker.direction == 0)
        {
            float initialMovement = wristX - tracker.extremeX;
            if (Mathf.Abs(initialMovement) >= minWaveDistance)
            {
                tracker.direction = initialMovement > 0f ? 1 : -1;
                tracker.extremeX = wristX;
                tracker.lastMovementTime = currentTime;
            }

            return false;
        }

        if (tracker.direction > 0)
        {
            if (wristX > tracker.extremeX)
            {
                tracker.extremeX = wristX;
                tracker.lastMovementTime = currentTime;
            }
            else if (tracker.extremeX - wristX >= minWaveDistance)
            {
                tracker.direction = -1;
                tracker.extremeX = wristX;
                tracker.directionChanges++;
                tracker.lastMovementTime = currentTime;
            }
        }
        else if (wristX < tracker.extremeX)
        {
            tracker.extremeX = wristX;
            tracker.lastMovementTime = currentTime;
        }
        else if (wristX - tracker.extremeX >= minWaveDistance)
        {
            tracker.direction = 1;
            tracker.extremeX = wristX;
            tracker.directionChanges++;
            tracker.lastMovementTime = currentTime;
        }

        return tracker.directionChanges >= requiredDirectionChanges;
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
        leftWave = default(WaveTracker);
        rightWave = default(WaveTracker);
    }

    private static bool IsVisible(Vector2 landmark)
    {
        return landmark.x >= 0f && landmark.y >= 0f;
    }
}
