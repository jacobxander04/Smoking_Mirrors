using System.Globalization;
using UnityEngine;

public class HandTracking : MonoBehaviour
{
    public UDPReceiver udpReceiver;
    public GameObject[] handPoints;
    private string lastData = string.Empty;
    [SerializeField] private Vector2 webcamResolution = new Vector2(640f, 480f);
    private Camera trackingCamera;

    void Start()
    {
        if (udpReceiver == null)
        {
            udpReceiver = GetComponent<UDPReceiver>();
        }

        if (udpReceiver == null)
        {
            Debug.LogError("HandTracking requires a UDPReceiver reference.", this);
            enabled = false;
            return;
        }

        trackingCamera = Camera.main;
        if (trackingCamera == null)
        {
            Debug.LogError("HandTracking requires a camera tagged MainCamera.", this);
            enabled = false;
            return;
        }

        if (webcamResolution.x <= 0f || webcamResolution.y <= 0f)
        {
            Debug.LogError("Webcam resolution must be greater than zero.", this);
            enabled = false;
            return;
        }

        if (handPoints == null || handPoints.Length == 0)
        {
            Debug.LogError("HandTracking requires hand point GameObjects.", this);
            enabled = false;
        }
    }

    void Update()
    {
        string data = udpReceiver.LatestData;
        if (string.IsNullOrWhiteSpace(data) || data == lastData)
        {
            return;
        }

        lastData = data;
        string payload = data.Trim().Trim('[', ']').Trim();
        string[] coordinates = payload.Split(',');
        int requiredCoordinates = handPoints.Length * 2;
        if (coordinates.Length < requiredCoordinates)
        {
            Debug.LogError(
                $"Received {coordinates.Length} hand coordinates; expected at least {requiredCoordinates}.",
                this);
            return;
        }

        float[] parsedCoordinates = new float[requiredCoordinates];
        for (int i = 0; i < requiredCoordinates; i++)
        {
            if (!float.TryParse(
                    coordinates[i].Trim(),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out parsedCoordinates[i]))
            {
                Debug.LogError($"Invalid hand coordinate at index {i}: '{coordinates[i]}'.", this);
                return;
            }
        }

        for (int i = 0; i < handPoints.Length; i++)
        {
            if (handPoints[i] == null)
            {
                Debug.LogError($"Hand point {i} is not assigned.", this);
                return;
            }

            float viewportX = 1f - parsedCoordinates[i * 2] / webcamResolution.x;
            float viewportY = parsedCoordinates[i * 2 + 1] / webcamResolution.y;
            float cameraDepth = trackingCamera.WorldToScreenPoint(handPoints[i].transform.position).z;
            Vector3 worldPosition = trackingCamera.ViewportToWorldPoint(
                new Vector3(viewportX, viewportY, cameraDepth));
            handPoints[i].transform.position = new Vector3(
                worldPosition.x,
                worldPosition.y,
                handPoints[i].transform.position.z);
        }
    }
}