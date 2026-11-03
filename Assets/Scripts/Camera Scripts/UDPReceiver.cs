using UnityEngine;
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

public class UDPReceiver : MonoBehaviour
{
    private UdpClient udpClient;
    private Thread receiveThread;
    private volatile bool isReceiving;
    private readonly object dataLock = new object();
    private string latestData = string.Empty;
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

    void Start()
    {
        StartReceiving();
    }

    void OnApplicationQuit()
    {
        StopReceiving();
    }

    public void StartReceiving()
    {
        if (!isReceiving)
        {
            udpClient = new UdpClient(port);
            receiveThread = new Thread(new ThreadStart(ReceiveData));
            receiveThread.IsBackground = true;
            isReceiving = true;
            receiveThread.Start();
        }
    }

    public void StopReceiving()
    {
        if (isReceiving)
        {
            isReceiving = false;
            receiveThread.Abort();
            udpClient.Close();
        }
    }

    private void ReceiveData()
    {
        IPEndPoint remoteEndPoint = new IPEndPoint(IPAddress.Any, port);
        while (isReceiving)
        {
            try
            {
                byte[] data = udpClient.Receive(ref remoteEndPoint);
                string message = Encoding.UTF8.GetString(data);
                lock (dataLock)
                {
                    latestData = message;
                }

                if (printToConsole)
                {
                    Debug.Log("Received: " + message);
                }
            }
            catch (Exception e)
            {
                Debug.LogError("Error receiving data: " + e.Message);
            }
        }
    }
}