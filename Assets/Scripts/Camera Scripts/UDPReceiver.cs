using UnityEngine;
using System;
using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

public class UDPReceiver : MonoBehaviour
{
    public const int PoseLandmarkCount = 33;

    private UdpClient udpClient;
    private Thread receiveThread;
    private volatile bool isReceiving;
    private readonly object dataLock = new object();
    private string latestData = string.Empty;
    private Vector2[] latestLandmarks = new Vector2[0];
    private bool latestPacketIsValid;
    private string latestPacketError = string.Empty;
    private DateTime latestPacketReceivedUtc;
    private long receivedPacketCount;
    private long loggedPacketCount;
    public bool printToConsole = true; // Set to true to print received messages to the console

    public int port = 5052; // Set your desired port here

    public string LatestData
    {
        get
        {
            lock (dataLock)
            {
                return latestData;
            }
        }
    }

    public bool TryGetLatestLandmarks(out Vector2[] landmarks)
    {
        lock (dataLock)
        {
            landmarks = (Vector2[])latestLandmarks.Clone();
            return latestPacketIsValid;
        }
    }

    public bool TryGetLatestLandmarks(out Vector2[] landmarks, out float packetAgeSeconds)
    {
        lock (dataLock)
        {
            landmarks = (Vector2[])latestLandmarks.Clone();
            packetAgeSeconds = latestPacketIsValid
                ? (float)(DateTime.UtcNow - latestPacketReceivedUtc).TotalSeconds
                : float.PositiveInfinity;
            return latestPacketIsValid;
        }
    }

    void Start()
    {
        StartReceiving();
    }

    void Update()
    {
        string message = null;
        string packetError = null;
        lock (dataLock)
        {
            if (loggedPacketCount != receivedPacketCount)
            {
                loggedPacketCount = receivedPacketCount;
                message = latestData;
                packetError = latestPacketError;
            }
        }

        if (message != null)
        {
            if (printToConsole && !string.IsNullOrEmpty(message))
            {
                Debug.Log("Received: " + message);
            }

            if (!string.IsNullOrEmpty(packetError))
            {
                Debug.LogError(packetError, this);
            }
        }
    }

    void OnApplicationQuit()
    {
        StopReceiving();
    }

    void OnDestroy()
    {
        StopReceiving();
    }

    public void StartReceiving()
    {
        if (isReceiving)
        {
            return;
        }

        UdpClient client = new UdpClient(port);
        udpClient = client;
        receiveThread = new Thread(() => ReceiveData(client));
        receiveThread.IsBackground = true;
        isReceiving = true;
        receiveThread.Start();
    }

    public void StopReceiving()
    {
        isReceiving = false;
        if (udpClient != null)
        {
            udpClient.Close();
            udpClient = null;
        }

        if (receiveThread != null && receiveThread != Thread.CurrentThread)
        {
            receiveThread.Join();
            receiveThread = null;
        }
    }

    private void ReceiveData(UdpClient client)
    {
        IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, port);
        while (isReceiving)
        {
            try
            {
                byte[] data = client.Receive(ref remoteEndPoint);
                string message = Encoding.UTF8.GetString(data);
                Vector2[] landmarks;
                string packetError;
                bool isValid = TryParseLandmarks(message, out landmarks, out packetError);

                lock (dataLock)
                {
                    latestData = message;
                    latestPacketIsValid = isValid;
                    latestPacketError = packetError;
                    if (isValid)
                    {
                        latestLandmarks = landmarks;
                        latestPacketReceivedUtc = DateTime.UtcNow;
                    }
                    receivedPacketCount++;
                }
            }
            catch (SocketException e)
            {
                if (isReceiving)
                {
                    lock (dataLock)
                    {
                        latestData = string.Empty;
                        latestPacketIsValid = false;
                        latestPacketError = "Error receiving UDP data: " + e.Message;
                        receivedPacketCount++;
                    }
                }
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch (Exception e)
            {
                if (isReceiving)
                {
                    lock (dataLock)
                    {
                        latestData = string.Empty;
                        latestPacketIsValid = false;
                        latestPacketError = "Error receiving UDP data: " + e.Message;
                        receivedPacketCount++;
                    }
                }
            }
        }
    }

    private static bool TryParseLandmarks(
        string message,
        out Vector2[] landmarks,
        out string error)
    {
        landmarks = new Vector2[0];
        error = string.Empty;

        string payload = message.Trim();
        if (payload.Length < 2 || payload[0] != '[' || payload[payload.Length - 1] != ']')
        {
            error = "Invalid pose packet: expected a bracketed coordinate list.";
            return false;
        }

        payload = payload.Substring(1, payload.Length - 2).Trim();
        if (payload.Length == 0)
        {
            return true;
        }

        string[] coordinates = payload.Split(',');
        if (coordinates.Length != PoseLandmarkCount * 2)
        {
            error = string.Format(
                CultureInfo.InvariantCulture,
                "Invalid pose packet: received {0} coordinates; expected {1} for {2} landmarks.",
                coordinates.Length,
                PoseLandmarkCount * 2,
                PoseLandmarkCount);
            return false;
        }

        Vector2[] parsedLandmarks = new Vector2[PoseLandmarkCount];
        for (int i = 0; i < PoseLandmarkCount; i++)
        {
            int x;
            int y;
            if (!int.TryParse(coordinates[i * 2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out x) ||
                !int.TryParse(coordinates[i * 2 + 1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out y))
            {
                error = "Invalid pose packet: landmark " + i + " contains a non-integer coordinate.";
                return false;
            }

            if ((x == -1) != (y == -1) || x < -1 || y < -1)
            {
                error = "Invalid pose packet: landmark " + i + " has an invalid visibility marker.";
                return false;
            }

            parsedLandmarks[i] = new Vector2(x, y);
        }

        landmarks = parsedLandmarks;
        return true;
    }
}
