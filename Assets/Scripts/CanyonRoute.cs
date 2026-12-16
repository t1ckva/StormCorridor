using UnityEngine;

public static class CanyonRoute
{
    public const float StormStart = 1720f;
    public const float Finish = 2400f;
    public const float Floor = 7f;
    public const float Ceiling = 33f;
    public const float GateRadius = 6f;

    // Точки изгибов: X — вбок, Y — вдоль трассы.
    private static readonly Vector2[] Bends =
    {
        new Vector2(0f, 0f), new Vector2(51f, 155f), new Vector2(-46f, 365f),
        new Vector2(49f, 575f), new Vector2(-50f, 790f), new Vector2(49f, 1000f),
        new Vector2(-47f, 1205f), new Vector2(48f, 1410f), new Vector2(-45f, 1615f),
        new Vector2(50f, 1830f), new Vector2(-30f, 2050f), new Vector2(30f, 2240f),
        new Vector2(0f, Finish)
    };

    public static readonly Gate[] Gates =
    {
        new Gate(105f, -3f, 17f), new Gate(260f, -7f, 19f), new Gate(430f, 6f, 13f),
        new Gate(610f, -7f, 18f), new Gate(780f, 7f, 21f), new Gate(930f, -6f, 15f),
        new Gate(1100f, 5f, 17f), new Gate(1260f, -6f, 20f), new Gate(1440f, 5f, 13f),
        new Gate(1640f, -8f, 18f), new Gate(1840f, 8f, 22f), new Gate(2050f, -7f, 14f),
        new Gate(2240f, 6f, 19f)
    };

    public static float Center(float distance)
    {
        for (int i = 1; i < Bends.Length; i++)
        {
            Vector2 start = Bends[i - 1];
            Vector2 end = Bends[i];
            if (distance <= end.y)
                return Mathf.SmoothStep(start.x, end.x, Mathf.InverseLerp(start.y, end.y, distance));
        }

        return Bends[Bends.Length - 1].x;
    }

    public static Vector3 Forward(float distance)
    {
        float change = Center(distance + 0.5f) - Center(distance - 0.5f);
        return new Vector3(change, 0f, 1f).normalized;
    }

    public static float HalfWidth(float distance)
    {
        float narrow = Mathf.SmoothStep(0f, 1f, (distance - 450f) / 250f);
        float open = Mathf.SmoothStep(0f, 1f, (distance - 1450f) / 250f);
        return 24f - 9f * narrow + 5f * open;
    }

    // На повороте поправляю смещение по ширине.
    public static Vector3 PointAt(float distance, float offset, float height)
    {
        return new Vector3(Center(distance) + offset / Forward(distance).z, height, distance);
    }

    public static float StormStrength(float distance)
    {
        float entrance = Mathf.SmoothStep(0f, 1f, (distance - StormStart) / 90f);
        float exit = Mathf.SmoothStep(0f, 1f, (Finish - distance) / 100f);
        return entrance * exit;
    }

    public static float Wind(float distance, float time)
    {
        return 5f * StormStrength(distance) * Mathf.Sin(time * 1.7f);
    }

    public readonly struct Gate
    {
        public readonly Vector3 Position;
        public readonly Vector3 Direction;

        public Gate(float distance, float offset, float height)
        {
            Direction = Forward(distance);
            var right = new Vector3(Direction.z, 0f, -Direction.x);
            Position = new Vector3(Center(distance), height, distance) + right * offset;
        }
    }
}
