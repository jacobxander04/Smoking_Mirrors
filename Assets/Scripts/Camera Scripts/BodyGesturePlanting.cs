using UnityEngine;

public class BodyGesturePlanting : MonoBehaviour
{
    public enum PlantingHand
    {
        Left,
        Right,
        Either
    }

    [Header("Pose Input")]
    [SerializeField] private UDPReceiver udpReceiver;
    [SerializeField] private Vector2 webcamResolution = new Vector2(1280f, 720f);
    [SerializeField] private bool mirrorHorizontal = true;
    [SerializeField, Range(0.1f, 10f)] private float packetTimeoutSeconds = 1f;

    [Header("Gesture")]
    [SerializeField] private PlantingHand plantingHand = PlantingHand.Either;
    [Tooltip("How far above a shoulder the raised wrist must be.")]
    [SerializeField] private float raisedThreshold = 0.05f;
    [Tooltip("How long the raised hand must remain in place before planting.")]
    [SerializeField] private float holdSeconds = 1f;
    [SerializeField] private float plantingCooldown = 1.5f;
    [SerializeField, Range(0.005f, 0.5f)] private float movementLimit = 0.04f;

    [Header("Placement")]
    [SerializeField] private Camera sceneCamera;
    [SerializeField, Range(0f, 1f)] private float plantingViewportY = 0.08f;
    [SerializeField] private float placementPlaneZ;

    [Header("Debug")]
    [SerializeField] private bool debugMousePlanting;

    public bool IsGestureActive { get; private set; }
    public float GestureProgress { get; private set; }

    private float holdTime;
    private float cooldownTime;
    private Vector2? holdPosition;

    private void Start()
    {
        if (udpReceiver == null)
            udpReceiver = GetComponent<UDPReceiver>();

        if (udpReceiver == null)
        {
            Debug.LogError("BodyGesturePlanting requires an UDPReceiver.", this);
            enabled = false;
            return;
        }

        if (sceneCamera == null)
            sceneCamera = Camera.main;

        if (sceneCamera == null)
        {
            Debug.LogError("BodyGesturePlanting requires a camera tagged MainCamera.", this);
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

        if (debugMousePlanting && Input.GetMouseButtonDown(0))
            TryPlantAtScreenPosition(Input.mousePosition);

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
        if (!TryGetPlantingPosition(landmarks, out viewportPoint))
        {
            ResetGesture();
            return;
        }

        IsGestureActive = true;

        if (holdPosition.HasValue &&
            Vector2.Distance(holdPosition.Value, viewportPoint) > movementLimit)
        {
            holdTime = 0f;
        }

        holdPosition = viewportPoint;
        holdTime += Time.deltaTime;
        GestureProgress = holdSeconds > 0f
            ? Mathf.Clamp01(holdTime / holdSeconds)
            : 1f;

        if (holdTime >= holdSeconds && cooldownTime <= 0f)
        {
            if (TryPlantAtViewportX(viewportPoint.x))
            {
                holdTime = 0f;
                holdPosition = null;
                cooldownTime = plantingCooldown;
                GestureProgress = 0f;
            }
        }
    }

    private bool TryGetPlantingPosition(Vector2[] landmarks, out Vector2 result)
    {
        result = default(Vector2);

        Vector2 leftShoulder = ToViewportPoint(landmarks[11]);
        Vector2 rightShoulder = ToViewportPoint(landmarks[12]);
        Vector2 leftWrist = ToViewportPoint(landmarks[15]);
        Vector2 rightWrist = ToViewportPoint(landmarks[16]);

        bool leftRaised = IsVisible(landmarks[11]) &&
            IsVisible(landmarks[15]) &&
            leftWrist.y - leftShoulder.y >= raisedThreshold;
        bool rightRaised = IsVisible(landmarks[12]) &&
            IsVisible(landmarks[16]) &&
            rightWrist.y - rightShoulder.y >= raisedThreshold;

        if (plantingHand == PlantingHand.Left && leftRaised)
        {
            result = leftWrist;
            return true;
        }

        if (plantingHand == PlantingHand.Right && rightRaised)
        {
            result = rightWrist;
            return true;
        }

        if (plantingHand == PlantingHand.Either)
        {
            if (leftRaised && !rightRaised)
            {
                result = leftWrist;
                return true;
            }

            if (rightRaised && !leftRaised)
            {
                result = rightWrist;
                return true;
            }
        }

        return false;
    }

    private bool TryPlantAtScreenPosition(Vector3 screenPosition)
    {
        Vector3 viewportPosition = sceneCamera.ScreenToViewportPoint(screenPosition);
        return TryPlantAtViewportX(viewportPosition.x);
    }

    private bool TryPlantAtViewportX(float viewportX)
    {
        Ray ray = sceneCamera.ViewportPointToRay(
            new Vector3(Mathf.Clamp01(viewportX), plantingViewportY, 0f));
        if (TreeManager.Instance == null)
        {
            Debug.LogWarning("BodyGesturePlanting: TreeManager not found.");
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
        TreeEntity tree = TreeManager.Instance.TryPlant(worldPosition);

        if (tree == null)
        {
            Debug.Log("BodyGesturePlanting: couldn't plant (limit reached or no prefab).");
            return false;
        }

        return true;
    }

    private Vector2 ToViewportPoint(Vector2 landmark)
    {
        float x = landmark.x / (webcamResolution.x - 1f);
        if (mirrorHorizontal)
            x = 1f - x;

        float y = landmark.y / (webcamResolution.y - 1f);
        return new Vector2(
            Mathf.Clamp01(x),
            Mathf.Clamp01(y));
    }

    private void ResetGesture()
    {
        IsGestureActive = false;
        GestureProgress = 0f;
        holdTime = 0f;
        holdPosition = null;
    }

    private static bool IsVisible(Vector2 landmark)
    {
        return landmark.x >= 0f && landmark.y >= 0f;
    }
}
