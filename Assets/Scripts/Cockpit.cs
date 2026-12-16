using UnityEngine;
using static CanyonScene;

public sealed class Cockpit
{
    private readonly Transform throttle;
    private readonly Transform stick;
    private readonly TextMesh speed;
    private readonly TextMesh gates;
    private readonly TextMesh alert;
    private readonly Transform speedBar;
    private readonly Transform gateBar;
    private int shownSpeed = -1;
    private int shownScore = -1;

    public Cockpit(Transform ship)
    {
        Transform interior = Part("Кабина", ship, Vector3.zero);
        Material hull = Surface("Cabin hull", 0x262e43);
        Material panel = Surface("Cabin panel", 0x3c465e);
        Material rubber = Surface("Grip", 0x161b29);
        Material screen = Surface("Screen glass", 0x081521, true);
        Material blue = Surface("Blue instrument", 0x78e0f6, true);
        Material violet = Surface("Violet instrument", 0xaa86fa, true);

        Box("Каркас консоли", interior, new Vector3(0f, -0.91f, 1.65f),
            new Vector3(3.2f, 0.41f, 0.85f), hull);
        Box("Кромка консоли", interior, new Vector3(0f, -0.731f, 1.24f),
            new Vector3(2.94f, 0.045f, 0.04f), panel);
        Box("Верхняя рама", interior, new Vector3(0f, 0.97f, 1.68f),
            new Vector3(3.25f, 0.17f, 0.35f), hull);

        for (int side = -1; side <= 1; side += 2)
        {
            Transform frame = Part("Рама фонаря", interior, new Vector3(side * 1.48f, 0.03f, 1.6f));
            frame.localRotation = Quaternion.Euler(0f, 0f, side * 13f);
            Box("Стойка", frame, Vector3.zero, new Vector3(0.19f, 2.0f, 0.32f), hull);
            Box("Вставка", frame, new Vector3(-side * 0.052f, 0.09f, -0.171f),
                new Vector3(0.045f, 1.28f, 0.024f), panel);
            Box("Подсветка стойки", frame, new Vector3(-side * 0.052f, -0.42f, -0.185f),
                new Vector3(0.024f, 0.28f, 0.017f), violet);
        }

        speed = Instrument(interior, -0.34f, "СКОРОСТЬ · М/С", hull, panel, screen, blue, out speedBar);
        gates = Instrument(interior, 0.34f, "ВОРОТА", hull, panel, screen, violet, out gateBar);
        Transform statusPanel = Part("Датчик грозового фронта", interior, new Vector3(0f, 0.67f, 1.71f));
        Box("Экран датчика", statusPanel, Vector3.zero, new Vector3(1.15f, 0.125f, 0.025f), screen);
        alert = Label(statusPanel, "", 0f, 0.050f, new Color32(255, 195, 115, 255));
        alert.gameObject.SetActive(false);

        throttle = Lever(interior, -0.96f, "Тяга", hull, panel, rubber, blue);
        stick = Lever(interior, 0.96f, "Курс", hull, panel, rubber, violet);
    }

    public void Update(FlightRun run, float cruiseSpeed, Vector2 steering, float thrust, float seconds)
    {
        // Рычаги немного сглаживаю, чтобы не прыгали.
        float blend = 1f - Mathf.Exp(-20f * seconds);
        throttle.localRotation = Quaternion.Slerp(throttle.localRotation,
            Quaternion.Euler(thrust * 32f, 0f, 0f), blend);
        stick.localRotation = Quaternion.Slerp(stick.localRotation,
            Quaternion.Euler(steering.y * 26f, 0f, -steering.x * 26f), blend);
        UpdateInstruments(run, cruiseSpeed);
    }

    public void Reset(FlightRun run, float cruiseSpeed)
    {
        throttle.localRotation = Quaternion.identity;
        stick.localRotation = Quaternion.identity;
        UpdateInstruments(run, cruiseSpeed);
    }

    public void ShowAlert(string message)
    {
        alert.transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(message));
        alert.gameObject.SetActive(!string.IsNullOrEmpty(message));
        alert.text = message;
    }

    private void UpdateInstruments(FlightRun run, float cruiseSpeed)
    {
        int currentSpeed = Mathf.RoundToInt(run.Speed);
        if (shownSpeed != currentSpeed)
        {
            speed.text = currentSpeed.ToString("00");
            shownSpeed = currentSpeed;
        }

        if (shownScore != run.Score)
        {
            gates.text = $"{run.Score:00} / {CanyonRoute.Gates.Length:00}";
            shownScore = run.Score;
        }

        SetBar(speedBar, run.Speed / (cruiseSpeed * 1.45f));
        SetBar(gateBar, run.Score / (float)CanyonRoute.Gates.Length);
    }

    private static void SetBar(Transform bar, float amount)
    {
        float width = 0.44f * Mathf.Clamp01(amount);
        bar.gameObject.SetActive(width > 0f);
        bar.localScale = new Vector3(width, 0.012f, 0.005f);
        bar.localPosition = new Vector3(-0.22f + width / 2f, -0.108f, -0.087f);
    }

    private static TextMesh Instrument(Transform parent, float x, string title,
        Material hull, Material bezel, Material glass, Material accent, out Transform bar)
    {
        Transform mount = Part(title, parent, new Vector3(x, -0.55f, 1.53f));
        mount.localRotation = Quaternion.Euler(15f, 0f, 0f);
        Box("Корпус", mount, Vector3.zero, new Vector3(0.63f, 0.32f, 0.13f), hull);
        Box("Рамка", mount, new Vector3(0f, 0f, -0.066f), new Vector3(0.59f, 0.28f, 0.014f), bezel);
        Box("Экран", mount, new Vector3(0f, 0f, -0.074f), new Vector3(0.55f, 0.25f, 0.010f), glass);
        Box("Шкала", mount, new Vector3(0f, -0.108f, -0.082f), new Vector3(0.44f, 0.012f, 0.006f), bezel);
        bar = Box("Заполнение шкалы", mount, Vector3.zero, Vector3.one, accent).transform;
        Label(mount, title, 0.075f, 0.040f, accent.color);
        return Label(mount, "", -0.015f, 0.077f, new Color32(210, 241, 252, 255));
    }

    private static TextMesh Label(Transform parent, string value, float height, float size, Color color)
    {
        Transform label = Part("Надпись", parent, new Vector3(0f, height, -0.093f));
        var text = label.gameObject.AddComponent<TextMesh>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 64;
        text.characterSize = size * (10f / text.fontSize);
        text.color = color;
        text.text = value;
        return text;
    }

    private static Transform Lever(Transform parent, float x, string name, Material hull, Material metal, Material grip, Material accent)
    {
        Transform housing = Part(name, parent, new Vector3(x, -0.67f, 1.51f));
        Box("Корпус рычага", housing, new Vector3(0f, -0.045f, 0f), new Vector3(0.42f, 0.19f, 0.5f), hull);
        Box("Накладка", housing, new Vector3(0f, 0.048f, 0f), new Vector3(0.37f, 0.025f, 0.43f), metal);
        Box("Световая метка", housing, new Vector3(0f, 0.037f, -0.259f),
            new Vector3(0.24f, 0.024f, 0.015f), accent);
        Transform pivot = Part("Шарнир", housing, new Vector3(0f, 0.074f, 0f));
        Cylinder("Пыльник", housing, new Vector3(0f, 0.064f, 0f), new Vector3(0.19f, 0.048f, 0.19f), grip);
        Box("Шток", pivot, new Vector3(0f, 0.111f, 0f), new Vector3(0.055f, 0.23f, 0.055f), metal);
        GameObject handle = Cylinder("Рукоятка", pivot, new Vector3(0f, 0.235f, 0f),
            new Vector3(0.096f, 0.105f, 0.096f), grip);
        if (x < 0f)
            handle.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        Box("Метка рукоятки", pivot, new Vector3(0f, 0.246f, -0.047f),
            new Vector3(0.058f, 0.018f, 0.012f), accent);
        return pivot;
    }

    private static GameObject Cylinder(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = name;
        cylinder.transform.SetParent(parent, false);
        cylinder.transform.localPosition = position;
        cylinder.transform.localScale = scale;
        cylinder.GetComponent<Renderer>().sharedMaterial = material;
        cylinder.GetComponent<Collider>().enabled = false;
        return cylinder;
    }

    private static Transform Part(string name, Transform parent, Vector3 position)
    {
        Transform part = new GameObject(name).transform;
        part.SetParent(parent, false);
        part.localPosition = position;
        return part;
    }
}
