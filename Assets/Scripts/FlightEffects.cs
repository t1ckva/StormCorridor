using UnityEngine;

public sealed class FlightEffects
{
    // Точки вспышек вдоль трассы.
    private static readonly float[] LightningPoints = { 1765f, 1920f, 2085f, 2225f };

    private float capturedWind;
    private readonly AudioSource music;
    private readonly AudioSource engine;
    private readonly AudioSource wind;
    private readonly AudioSource cues;
    private readonly AudioSource thunder;
    private readonly AudioClip gateSound;
    private readonly AudioClip impactSound;
    private readonly AudioClip finishSound;

    private readonly Camera camera;
    private readonly Material sky;
    private readonly Color clearFog;
    private readonly float clearDensity;
    private readonly Color stormFog = new Color32(56, 38, 77, 255);
    private readonly Color lightningColor = new Color32(194, 162, 255, 255);
    private readonly Light lightning;
    private readonly LineRenderer bolt;
    private readonly Material boltMaterial;

    private int nextLightning;
    public int LightningCount => nextLightning;
    private float flashTime;
    private float thunderDelay = -1f;

    public FlightEffects(Transform ship)
    {
        camera = ship.GetComponentInChildren<Camera>();
        sky = RenderSettings.skybox;
        clearFog = RenderSettings.fogColor;
        clearDensity = RenderSettings.fogDensity;

        music = CreateSource(ship, "Музыка", "Cabin");
        engine = CreateSource(ship, "Двигатель", "Engine");
        wind = CreateSource(ship, "Ветер", "Wind");
        cues = CreateSource(ship, "Сигналы");
        thunder = CreateSource(ship, "Гром");
        thunder.clip = LoadSound("Thunder");
        thunder.volume = 0.45f;
        gateSound = LoadSound("Gate");
        impactSound = LoadSound("Impact");
        finishSound = LoadSound("Finish");

        lightning = new GameObject("Свет молнии").AddComponent<Light>();
        lightning.type = LightType.Directional;
        lightning.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
        lightning.color = lightningColor;
        lightning.enabled = false;

        bolt = new GameObject("Разряд молнии").AddComponent<LineRenderer>();
        bolt.positionCount = 10;
        bolt.useWorldSpace = true;
        bolt.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        boltMaterial = new Material(Shader.Find("Unlit/Color")) { color = lightningColor };
        bolt.sharedMaterial = boltMaterial;
        bolt.enabled = false;

        music.volume = 0.14f;
        music.Play();
    }

    public void StartFlight()
    {
        engine.volume = 0.25f;
        engine.pitch = 1f;
        engine.Play();
        wind.volume = 0.04f;
        wind.pitch = 1f;
        wind.Play();
        cues.PlayOneShot(gateSound, 0.42f);
    }

    public void SetPaused(bool paused)
    {
        if (paused)
        {
            engine.Pause();
            wind.Pause();
            cues.Pause();
            thunder.Pause();
            music.volume = 0.12f;
        }
        else
        {
            engine.UnPause();
            wind.UnPause();
            cues.UnPause();
            thunder.UnPause();
        }
    }

    public void ResetFlight()
    {
        engine.Stop();
        wind.Stop();
        cues.Stop();
        thunder.Stop();
        music.volume = 0.14f;
        nextLightning = 0;
        flashTime = 0f;
        thunderDelay = -1f;
        SetSky(0f, 0f);
    }

    public void FinishFlight()
    {
        ResetFlight();
        cues.PlayOneShot(finishSound, 0.56f);
    }

    public void UpdateFlight(FlightRun run, float cruiseSpeed, float seconds, bool gatePassed, bool impact, float frontPressure = 0f)
    {
        float speed = Mathf.InverseLerp(cruiseSpeed * 0.55f, cruiseSpeed * 1.45f, run.Speed);
        float storm = CanyonRoute.StormStrength(run.RouteZ);
        float blend = 1f - Mathf.Exp(-5f * seconds);
        engine.pitch = Mathf.Lerp(engine.pitch, Mathf.Lerp(0.73f, 1.35f, speed), blend);
        engine.volume = Mathf.Lerp(engine.volume, Mathf.Lerp(0.16f, 0.37f, speed), blend);
        float gust = Mathf.Abs(CanyonRoute.Wind(run.RouteZ, run.Time)) / 5f;
        wind.volume = Mathf.Lerp(wind.volume, 0.03f + speed * 0.055f + storm * 0.20f + gust * 0.07f + frontPressure * 0.36f, blend);
        music.volume = Mathf.Lerp(music.volume, 0.13f - storm * 0.07f, blend);

        wind.pitch = Mathf.Lerp(wind.pitch, 1f + frontPressure * 0.44f, blend);

        if (gatePassed)
            cues.PlayOneShot(gateSound, 0.57f);
        if (impact)
            PlayImpact(run.LastImpactWasRock);

        UpdateLightning(run.RouteZ, seconds, storm);
    }

    public void PlayImpact(bool rock)
    {
        cues.PlayOneShot(impactSound, rock ? 0.72f : 0.48f);
    }

    public void BeginCapture()
    {
        capturedWind = wind.volume;
        engine.Stop();
        cues.Stop();
        thunder.Play();
    }

    public void FadeCapture(float progress)
    {
        wind.volume = Mathf.Lerp(capturedWind, 0f, progress);
        music.volume = Mathf.Lerp(0.13f, 0f, progress);
        if (progress >= 1f)
        {
            wind.Stop();
            thunder.Stop();
        }
    }

    private void UpdateLightning(float distance, float seconds, float storm)
    {
        flashTime = Mathf.Max(0f, flashTime - seconds);
        if (thunderDelay >= 0f)
        {
            thunderDelay -= seconds;
            if (thunderDelay <= 0f)
            {
                thunder.Play();
                thunderDelay = -1f;
            }
        }

        if (nextLightning < LightningPoints.Length && distance >= LightningPoints[nextLightning])
        {
            MakeBolt(LightningPoints[nextLightning] + 108f);
            nextLightning++;
            flashTime = 0.5f;
            // Гром чуть позже вспышки.
            thunderDelay = 0.65f;
        }

        float energy = Mathf.SmoothStep(0f, 1f, flashTime / 0.5f);
        SetSky(storm, energy);
    }

    private void MakeBolt(float distance)
    {
        float side = nextLightning % 2 == 0 ? 1f : -1f;
        var random = new System.Random(87 + nextLightning);
        for (int i = 0; i < bolt.positionCount; i++)
        {
            float t = i / (float)(bolt.positionCount - 1);
            bolt.SetPosition(i, CanyonRoute.PointAt(distance + random.Next(-4, 5),
                side * Mathf.Lerp(4f, 15f, t) + random.Next(-5, 6), Mathf.Lerp(105f, 38f, t)));
        }
    }

    private void SetSky(float storm, float flash)
    {
        Color fog = Color.Lerp(clearFog, stormFog, storm);
        fog = Color.Lerp(fog, lightningColor, flash * 0.17f);
        RenderSettings.fogColor = fog;
        RenderSettings.fogDensity = clearDensity + storm * 0.00155f;
        camera.backgroundColor = fog;
        sky.SetColor("_Horizon", fog);
        sky.SetFloat("_Storm", storm);
        sky.SetFloat("_Flash", flash);

        lightning.enabled = flash > 0f;
        lightning.intensity = flash * 0.55f;
        bolt.enabled = flash > 0f;
        bolt.widthMultiplier = Mathf.Lerp(0.11f, 0.75f, flash);
        boltMaterial.color = Color.Lerp(fog, lightningColor, flash);
    }

    private static AudioSource CreateSource(Transform parent, string name, string loop = null)
    {
        var source = new GameObject(name).AddComponent<AudioSource>();
        source.transform.SetParent(parent, false);
        source.playOnAwake = false;
        if (loop != null)
        {
            source.loop = true;
            source.clip = LoadSound(loop);
        }

        return source;
    }

    private static AudioClip LoadSound(string name)
    {
        return Resources.Load<AudioClip>("Sound/" + name);
    }
}
