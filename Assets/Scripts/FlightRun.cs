using UnityEngine;

public sealed class FlightRun
{
    private const float SpeedRange = 0.45f;
    // Время восстановления после камня в секундах.
    private const float RockRecoveryDuration = 6f;
    private readonly float minimumSpeed;
    public static float MaximumSpeed(float cruiseSpeed) => cruiseSpeed * (1f + SpeedRange);

    public Vector3 Position { get; private set; }
    public float Speed { get; private set; }
    public float Time { get; private set; }
    public float LateralSpeed { get; private set; }
    public float LateralOffset { get; private set; }
    public float RouteZ => Position.z;
    public int Score { get; private set; }
    public int NextGate { get; private set; }
    public float ImpactTime { get; private set; }
    public float RockRecovery { get; private set; }
    public int ImpactCount { get; private set; }
    public float LastImpactAt { get; private set; } = -1000f;
    public float LastImpactSide { get; private set; }
    public bool LastImpactWasRock { get; private set; }
    public bool Finished => RouteZ >= CanyonRoute.Finish;

    public FlightRun(float cruiseSpeed)
    {
        Position = CanyonRoute.PointAt(0f, 0f, 17f);
        Speed = cruiseSpeed;
        minimumSpeed = cruiseSpeed * (1f - SpeedRange);
    }

    public void HitRock(float side)
    {
        RecordImpact(side, true);
        RockRecovery = RockRecoveryDuration;
        Speed = minimumSpeed;
    }

    private void RecordImpact(float side, bool rock)
    {
        ImpactTime = 0.75f;
        LastImpactAt = Time;
        LastImpactSide = side;
        LastImpactWasRock = rock;
        ImpactCount++;
    }

    public void Advance(Vector2 steer, float throttle, float seconds, float cruiseSpeed, float steerSpeed)
    {
        if (Finished)
            return;

        Time += seconds;
        ImpactTime = Mathf.Max(0f, ImpactTime - seconds);
        float targetSpeed = cruiseSpeed * (1f + throttle * SpeedRange);
        if (RockRecovery > 0f)
        {
            RockRecovery = Mathf.Max(0f, RockRecovery - seconds);
            float progress = 1f - RockRecovery / RockRecoveryDuration;
            float limit = Mathf.SmoothStep(minimumSpeed, MaximumSpeed(cruiseSpeed), progress);
            targetSpeed = Mathf.Min(targetSpeed, limit);
        }
        else if (ImpactTime > 0f)
        {
            targetSpeed *= 0.6f;
        }

        Speed = Mathf.MoveTowards(Speed, targetSpeed, 11f * seconds);
        float wind = CanyonRoute.Wind(RouteZ, Time);
        LateralSpeed = Mathf.MoveTowards(LateralSpeed, steer.x * steerSpeed + wind, 40f * seconds);

        Vector3 previous = Position;
        float forwardZ = CanyonRoute.Forward(RouteZ).z;
        float nextZ = Mathf.Min(RouteZ + Speed * forwardZ * seconds, CanyonRoute.Finish);
        float height = Mathf.Clamp(Position.y + steer.y * steerSpeed * 0.65f * seconds,
            CanyonRoute.Floor, CanyonRoute.Ceiling);

        float edge = CanyonRoute.HalfWidth(nextZ) - 1.5f;
        float nextOffset = LateralOffset + LateralSpeed * seconds;
        LateralOffset = Mathf.Clamp(nextOffset, -edge, edge);
        if (LateralOffset != nextOffset)
        {
            if (Mathf.Sign(LateralSpeed) == Mathf.Sign(nextOffset))
                LateralSpeed = 0f;

            if (ImpactTime <= 0f)
            {
                RecordImpact(Mathf.Sign(nextOffset), false);
                Speed = RockRecovery > 0f ? Mathf.Max(minimumSpeed, Speed * 0.68f) : Speed * 0.68f;
            }
        }

        Vector3 next = CanyonRoute.PointAt(nextZ, LateralOffset, height);
        // Ворота могут оказаться между кадрами, проверяю пересечение.
        while (NextGate < CanyonRoute.Gates.Length)
        {
            CanyonRoute.Gate gate = CanyonRoute.Gates[NextGate];
            float after = Vector3.Dot(next - gate.Position, gate.Direction);
            if (after < 0f)
                break;

            float before = Vector3.Dot(previous - gate.Position, gate.Direction);
            if (before <= 0f)
            {
                float fraction = Mathf.InverseLerp(before, after, 0f);
                Vector3 crossing = Vector3.Lerp(previous, next, fraction);
                if ((crossing - gate.Position).sqrMagnitude <= CanyonRoute.GateRadius * CanyonRoute.GateRadius)
                    Score++;
            }

            NextGate++;
        }

        Position = next;
    }
}
