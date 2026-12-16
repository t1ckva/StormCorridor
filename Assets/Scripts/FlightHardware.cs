using System;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

[Serializable]
public sealed class FlightHardware
{
    // Адрес и знаки осей проверяю в лаборатории.
    [SerializeField] private bool useCapsule;
    [SerializeField] private string capsuleAddress = "127.0.0.1";
    [SerializeField] private int capsulePort = 6065;
    [SerializeField, Min(0f)] private float preparationSeconds = 8f;
    [SerializeField, Range(0f, 10f)] private float pitchLimit = 5f;
    [SerializeField, Range(0f, 10f)] private float rollLimit = 6f;
    [SerializeField] private bool invertPitch;
    [SerializeField] private bool invertRoll;

    private UdpClient capsule;
    private readonly byte[] packet = new byte[33];
    private float nextPacket;
    private Vector2 angles;

    public bool CapsuleEnabled => useCapsule;
    public bool SendingToCapsule => capsule != null;
    public float PreparationSeconds => Mathf.Max(0f, preparationSeconds);

    public void Begin()
    {
        if (useCapsule && capsule == null)
        {
            try
            {
                IPAddress address = IPAddress.Parse(capsuleAddress);
                capsule = new UdpClient(new IPEndPoint(IPAddress.Any, 0));
                capsule.Client.Blocking = false;
                capsule.Connect(address, capsulePort);
                Send(Vector2.zero);
            }
            catch (Exception exception)
            {
                CapsuleFailed(exception);
            }
        }

        nextPacket = Time.unscaledTime + 0.1f;
    }

    public void KeepNeutral()
    {
        if (capsule != null && Time.unscaledTime >= nextPacket)
        {
            nextPacket = Time.unscaledTime + 0.1f;
            Send(Vector2.zero);
        }
    }

    public void Update(float speed, float oldSpeed, float steer, float seconds)
    {
        if (capsule == null)
            return;

        float acceleration = (speed - oldSpeed) / Mathf.Max(seconds, 0.001f);
        var target = new Vector2(
            Mathf.Clamp(acceleration / 11f, -1f, 1f) * Mathf.Clamp(pitchLimit, 0f, 10f) * (invertPitch ? -1f : 1f),
            steer * Mathf.Clamp(rollLimit, 0f, 10f) * (invertRoll ? -1f : 1f));
        angles = Vector2.MoveTowards(angles, target, 8f * seconds);
        if (Time.unscaledTime >= nextPacket)
        {
            nextPacket = Time.unscaledTime + 0.1f;
            Send(angles);
        }
    }

    public void Pause()
    {
        angles = Vector2.zero;
        Send(angles);
    }

    public void End()
    {
        Pause();
        capsule?.Dispose();
        capsule = null;
    }

    private void Send(Vector2 command)
    {
        if (capsule == null)
            return;

        try
        {
            FuturiftPacket.Write(packet, command.x, command.y);
            capsule.Send(packet, packet.Length);
        }
        catch (Exception exception)
        {
            CapsuleFailed(exception);
        }
    }

    private void CapsuleFailed(Exception exception)
    {
        capsule?.Dispose();
        capsule = null;
        Debug.LogWarning("Futurift отключена до следующего заезда: " + exception.Message);
    }
}
