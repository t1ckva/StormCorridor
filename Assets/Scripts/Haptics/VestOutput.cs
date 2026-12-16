using UnityEngine;

public sealed class VestOutput : MonoBehaviour
{
    [SerializeField, Range(0, 100)] private int level = 60;
    private readonly VestLink link = new VestLink();
    private int priority;
    private int zone;
    private int power;
    private int duration;
    private int echo;
    private float busyUntil;
    private float echoAt;
    private bool paused = true;
    private string pendingEvent;

    public string Status => level > 0 ? link.Status : "выключен";

    private void Update()
    {
        if (level > 0)
            link.Poll(Time.unscaledTime, paused);
    }

    public void SetPaused(bool value)
    {
        if (paused == value)
            return;

        Clear();
        paused = value;
        if (paused)
            link.StopPattern();
    }

    public void Clear()
    {
        zone = 0;
        echo = 0;
        busyUntil = 0f;
        pendingEvent = null;
    }

    public void Play(string eventId, int mask, int strength, int milliseconds, int rank, int second = 0)
    {
        if (!isActiveAndEnabled || paused || Time.timeScale <= 0f || !link.Ready)
            return;

        int scaled = Mathf.RoundToInt(Mathf.Clamp(strength, 0, 80) * level / 100f);
        if (scaled == 0 || mask <= 0 || mask > 0xFFFF)
            return;

        if (Time.unscaledTime < busyUntil && rank <= priority)
            return;

        pendingEvent = eventId;
        zone = mask;
        power = scaled;
        duration = Mathf.Clamp(milliseconds, 100, 150);
        priority = rank;
        echo = second & 0xFFFF;
        // Второй импульс запускаю после короткой паузы.
        echoAt = Time.unscaledTime + duration * 0.001f + 0.06f;
        busyUntil = echoAt + (echo == 0 ? 0f : 0.15f);
    }

    private void LateUpdate()
    {
        if (!link.Ready || paused || Time.timeScale <= 0f || Time.unscaledTime >= busyUntil)
        {
            Clear();
            return;
        }

        if (zone != 0)
        {
            if (link.TryPlayEvent(pendingEvent, power))
                echo = 0;
            else if (!link.TryPlayMotors(zone, power, duration))
                Clear();
            zone = 0;
        }
        else if (echo != 0 && Time.unscaledTime >= echoAt)
        {
            link.TryPlayMotors(echo, Mathf.RoundToInt(power * 0.72f), 100);
            echo = 0;
        }
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused)
        {
            Clear();
            link.StopPattern();
        }
    }

    private void OnDisable()
    {
        Clear();
        link.StopPattern();
    }
}
