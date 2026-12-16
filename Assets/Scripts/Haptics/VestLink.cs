using System;
using Bhaptics.SDK2;
using UnityEngine;

public sealed class VestLink
{
    private static readonly int[] MotorIndex =
    {
        0, 1, 2, 3, 12, 13, 14, 15,
        16, 17, 18, 19, 28, 29, 30, 31
    };

    private readonly int[] motors = new int[32];
    private float nextCheck;
    private float nextReconnect = 3f;
    private bool warned;
    private int patternRequest = -1;
    private bool reportedEvent;
    private bool reportedMotorFallback;

    public bool Ready { get; private set; }
    public string Status { get; private set; } = "подключение…";

    public void Poll(float now, bool canReconnect)
    {
        if (now < nextCheck)
            return;
        nextCheck = now + 1f;

        try
        {
            Ready = bhaptics_library.wsIsConnected();
            if (!Ready && canReconnect && now >= nextReconnect && bhaptics_library.isPlayerRunning())
            {
                nextReconnect = now + 5f;
                var settings = BhapticsSettings.Instance;
                if (!string.IsNullOrEmpty(settings.AppId) && !string.IsNullOrEmpty(settings.ApiKey))
                {
                    BhapticsLibrary.Destroy();
                    BhapticsLibrary.Initialize(settings.AppId, settings.ApiKey, settings.DefaultDeploy);
                    BhapticsLibrary.IsBhapticsAvailableForce(false);
                    Ready = bhaptics_library.wsIsConnected();
                }
            }

            if (Ready)
            {
                Status = bhaptics_library.isbHapticsConnected((int)PositionType.Vest)
                    ? "подключён" : "Player на связи";
                warned = false;
            }
            else
                Status = "ожидание bHaptics Player";
        }
        catch (Exception exception)
        {
            Ready = false;
            Status = "SDK недоступен";
            ReportError(exception);
        }
    }

    public bool TryPlayEvent(string eventId, int strength)
    {
        if (!Ready || string.IsNullOrEmpty(eventId))
            return false;

        try
        {
            StopPattern();
            int request = BhapticsLibrary.Play(eventId, intensity: strength / 100f);
            if (request < 0)
                return false;

            patternRequest = request;
            if (!reportedEvent)
            {
                reportedEvent = true;
                Debug.Log($"bHaptics: событие {eventId} принято SDK ({request})");
            }
            return true;
        }
        catch (Exception exception)
        {
            ReportError(exception);
            return false;
        }
    }

    public void StopPattern()
    {
        int request = patternRequest;
        patternRequest = -1;
        if (request < 0 || !Ready)
            return;

        try
        {
            BhapticsLibrary.StopInt(request);
        }
        catch (Exception exception)
        {
            ReportError(exception);
        }
    }

    public bool TryPlayMotors(int zones, int strength, int duration)
    {
        if (!Ready || strength <= 0 || zones == 0)
            return false;

        for (int bit = 0; bit < MotorIndex.Length; bit++)
            motors[MotorIndex[bit]] = (zones & (1 << bit)) != 0 ? strength : 0;

        try
        {
            int request = BhapticsLibrary.PlayMotors((int)PositionType.Vest, motors, duration);
            if (!reportedMotorFallback)
            {
                reportedMotorFallback = true;
                if (request >= 0)
                    Debug.Log($"bHaptics: импульс моторов принят SDK ({request})");
                else
                    Debug.LogWarning("bHaptics: Player отклонил событие и прямой импульс.");
            }
            return request >= 0;
        }
        catch (Exception exception)
        {
            ReportError(exception);
            return false;
        }
    }

    private void ReportError(Exception exception)
    {
        if (warned)
            return;
        warned = true;
        Debug.LogWarning("bHaptics: " + exception.GetType().Name);
    }
}
