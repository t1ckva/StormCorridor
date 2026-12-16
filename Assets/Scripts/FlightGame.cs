using UnityEngine;
using UnityEngine.XR;

public sealed class FlightGame : MonoBehaviour
{
    private enum ScreenState { Menu, Preparing, Flight, Pause, Result, Capture, Lost }

    private Transform ship;
    private GameObject[] gates;
    private FlightEffects effects;
    private Cockpit cockpit;
    private CanyonHazards hazards;
    private CockpitMenu cockpitMenu;
    private Camera view;
    private GameObject darkness;
    private Material darknessMaterial;
    private int cockpitViewMask;
    private float caughtAt;
    private float opacity;
    private FlightVr vr;
    [SerializeField] private FlightHardware hardware = new FlightHardware();

    private bool previousTrigger;
    private bool previousB;
    private bool previousStickClick;
    private int panelSeatRevision = -1;
    private bool menuStickMoved;
    private bool previewVrMenu;
    private bool panelWasVisible;
    private ScreenState panelState;
    private int selection;
    [SerializeField, Min(8f)] private float cruiseSpeed = 20f;
    [SerializeField, Min(2f)] private float steerSpeed = 14f;

    private ScreenState state;
    private FlightRun run;
    private float showResultUntil;
    private float capsuleReadyAt;
    private string capsuleStatus;
    [SerializeField] private VestOutput vest;
    private int lastThrottle;
    private bool strongGust;
    private string VestStatus => vest != null ? vest.Status : "выключен";
    private int displayedGate = -1;
    private Quaternion viewRotation;
    private GUIStyle titleStyle;
    private GUIStyle textStyle;
    private GUIStyle buttonStyle;

    private void Start()
    {
        CanyonScene.Create(out ship, out gates);
        effects = new FlightEffects(ship);
        cockpit = new Cockpit(ship);
        hazards = new CanyonHazards();
        cockpitMenu = new CockpitMenu(ship);
        view = ship.GetComponentInChildren<Camera>();
        cockpitViewMask = view.cullingMask;
        darkness = GameObject.CreatePrimitive(PrimitiveType.Quad);
        darkness.name = "Затемнение в грозе";
        darkness.transform.SetParent(view.transform, false);
        darkness.transform.localPosition = new Vector3(0f, 0f, 0.22f);
        darkness.transform.localScale = new Vector3(4f, 4f, 1f);
        darkness.GetComponent<Collider>().enabled = false;
        darknessMaterial = new Material(Resources.Load<Shader>("CanyonDarkness"));
        darkness.GetComponent<Renderer>().sharedMaterial = darknessMaterial;
        vr = gameObject.AddComponent<FlightVr>();
        vr.SetCamera(view);
        ResetRun();
    }

    private void Update()
    {
        if (state == ScreenState.Menu)
        {
            if (Input.GetKeyDown(KeyCode.F5))
                vr.Connect();
            else
                vr.CheckConnection();
            if (Input.GetKeyDown(KeyCode.F6))
                previewVrMenu = !previewVrMenu;
        }

        InputDevice right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        right.TryGetFeatureValue(CommonUsages.triggerButton, out bool trigger);
        if (!trigger && right.TryGetFeatureValue(CommonUsages.trigger, out float triggerValue))
            trigger = triggerValue >= (previousTrigger ? 0.35f : 0.65f);
        right.TryGetFeatureValue(CommonUsages.secondaryButton, out bool buttonB);
        right.TryGetFeatureValue(CommonUsages.primary2DAxisClick, out bool stickClick);
        if (Input.GetKeyDown(KeyCode.F7) || stickClick && !previousStickClick)
            vr.Recenter();
        previousStickClick = stickClick;
        bool back = Input.GetKeyDown(KeyCode.Escape) || buttonB && !previousB;
        bool confirm = Input.GetKeyDown(KeyCode.Return) || trigger && !previousTrigger;
        previousTrigger = trigger;
        previousB = buttonB;

        switch (state)
        {
            case ScreenState.Menu:
                MoveMenuSelection();
                if (confirm)
                {
                    if (selection == 0)
                        BeginFlight();
                    else
                        ExitGame();
                }
                break;
            case ScreenState.Preparing:
                if (back)
                    ReturnToMenu();
                else
                    PrepareCapsule();
                break;
            case ScreenState.Flight:
                if (back)
                    SetPaused(true);
                else
                    Fly();
                break;
            case ScreenState.Pause:
                hardware.KeepNeutral();
                MoveMenuSelection();
                if (back)
                    SetPaused(false);
                else if (confirm)
                {
                    if (selection == 0)
                        SetPaused(false);
                    else
                        ReturnToMenu();
                }
                break;
            case ScreenState.Capture:
                UpdateCapture();
                break;
            case ScreenState.Lost:
                MoveMenuSelection();
                if (back || confirm && selection == 1)
                    ReturnToMenu();
                else if (confirm)
                    BeginFlight();
                break;
            case ScreenState.Result:
                if (confirm || back || UnityEngine.Time.unscaledTime >= showResultUntil)
                    ReturnToMenu();
                break;
        }

        DrawCockpitMenu();
    }

    private void MoveMenuSelection()
    {
        float stick = ReadStick(XRNode.RightHand).y;
        if (Mathf.Abs(stick) < 0.25f)
            menuStickMoved = false;

        if (!menuStickMoved && Mathf.Abs(stick) > 0.5f)
        {
            selection = stick > 0f ? 0 : 1;
            menuStickMoved = true;
        }

        if (Input.GetKeyDown(KeyCode.UpArrow))
            selection = 0;
        if (Input.GetKeyDown(KeyCode.DownArrow))
            selection = 1;
    }

    private void DrawCockpitMenu()
    {
        bool visible = (vr.Active || previewVrMenu) && state != ScreenState.Flight && state != ScreenState.Capture;
        if (visible && (!panelWasVisible || panelState != state || panelSeatRevision != vr.SeatRevision))
        {
            cockpitMenu.Place(view);
            panelSeatRevision = vr.SeatRevision;
        }

        panelWasVisible = visible;
        panelState = state;
        switch (state)
        {
            case ScreenState.Menu:
                cockpitMenu.Show(visible, "Грозовой коридор", "Начать заезд", "Выйти", capsuleStatus ?? $"Курок — старт · Стик — центр\nЖилет: {VestStatus}", selection);
                break;
            case ScreenState.Preparing:
                cockpitMenu.Show(visible, "Подготовка капсулы", $"Старт через {CapsuleCountdown()} с", "Команды подъёма отправлены", "Заезд начнётся автоматически · B — отмена", -1);
                break;
            case ScreenState.Pause:
                cockpitMenu.Show(visible, "Пауза", "Продолжить", "Завершить заезд", "Правый стик — выбор · Курок — подтвердить", selection);
                break;
            case ScreenState.Lost:
                cockpitMenu.Show(visible, "Гроза догнала", "Начать заново", "Главное меню", "Курок — подтвердить", selection);
                break;
            case ScreenState.Result:
                cockpitMenu.Show(visible, "Финиш", "Главное меню", "", $"{Clock()} · Ворота {run.Score}/{CanyonRoute.Gates.Length} · Уклонения {hazards.Avoided}", 0);
                break;
            default:
                cockpitMenu.Show(false, "", "", "", "", 0);
                break;
        }
    }

    private static void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void Fly()
    {
        Vector2 steer = ReadStick(XRNode.RightHand);
        float throttle = ReadStick(XRNode.LeftHand).y;
        Vector2 keyboardSteer = new Vector2(
            Axis(KeyCode.D, KeyCode.A, KeyCode.RightArrow, KeyCode.LeftArrow),
            Axis(KeyCode.W, KeyCode.S, KeyCode.UpArrow, KeyCode.DownArrow));
        if (keyboardSteer != Vector2.zero)
            steer = Vector2.ClampMagnitude(keyboardSteer, 1f);

        float keyboardThrottle = Axis(KeyCode.E, KeyCode.Q, KeyCode.PageUp, KeyCode.PageDown);
        if (keyboardThrottle != 0f)
            throttle = keyboardThrottle;

        float seconds = UnityEngine.Time.deltaTime;

        Vector3 previousPosition = run.Position;
        float previousSpeed = run.Speed;
        float previousRoute = run.RouteZ;
        int previousLightning = effects.LightningCount;
        int previousScore = run.Score;
        int previousImpacts = run.ImpactCount;
        run.Advance(steer, throttle, seconds, cruiseSpeed, steerSpeed);
        hazards.Update(run, previousPosition, cruiseSpeed, seconds);
        cockpit.Update(run, cruiseSpeed, steer, throttle, seconds);
        string alert = hazards.Status();
        if (run.Time < 1.4f)
            alert = "СТАРТ";
        else if (run.RockRecovery > 0f && hazards.FrontPressure < 0.85f)
            alert = $"ВОССТАНОВЛЕНИЕ ТЯГИ: {Mathf.CeilToInt(run.RockRecovery)} С";
        cockpit.ShowAlert(alert);
        float heading = Mathf.Clamp(run.LateralSpeed * 0.45f, -6f, 6f);
        Quaternion targetView = CourseView() * Quaternion.Euler(-steer.y * 2f, heading, -steer.x * 2.5f);
        viewRotation = Quaternion.Slerp(viewRotation, targetView, 1f - Mathf.Exp(-4f * seconds));
        ApplyShipPose();

        if (displayedGate != run.NextGate)
            ShowNextGate();

        bool impact = run.ImpactCount != previousImpacts;
        if (hazards.Caught && !run.Finished)
        {
            CatchShip();
            if (impact)
            {
                effects.PlayImpact(run.LastImpactWasRock);
                PlayVestImpact();
            }
            return;
        }

        SetDarkness(Mathf.MoveTowards(opacity, hazards.FrontPressure * 0.67f, seconds * 0.85f));

        if (run.Finished)
        {
            SetDarkness(0f);
            state = ScreenState.Result;
            showResultUntil = UnityEngine.Time.unscaledTime + 7f;
            effects.FinishFlight();
            hardware.End();
            vest?.Clear();
            vest?.Play("race_finish", 0x000F, 52, 140, 8, 0x0F00);
        }
        else
        {
            bool gatePassed = run.Score > previousScore;
            effects.UpdateFlight(run, cruiseSpeed, seconds, gatePassed, impact, hazards.FrontPressure);
            hardware.Update(run.Speed, previousSpeed, steer.x, seconds);
            UpdateVest(throttle, previousRoute, gatePassed, impact, effects.LightningCount > previousLightning);
        }
    }

    private void UpdateVest(float throttle, float oldRoute, bool gatePassed, bool impact, bool lightning)
    {
        int command = throttle > 0.45f ? 1 : throttle < -0.45f ? -1 : 0;
        if (command != lastThrottle)
        {
            if (command > 0)
                vest?.Play("boost", 0x0600, 35, 125, 2, 0x0900);
            else if (command < 0)
                vest?.Play("brake", 0x000F, 42, 130, 3, 0x0006);
        }
        lastThrottle = command;

        if (gatePassed)
            vest?.Play("gate", 0x0060, 36, 110, 4);
        if (oldRoute < CanyonRoute.StormStart && run.RouteZ >= CanyonRoute.StormStart)
            vest?.Play("storm_enter", 0x0F00, 40, 130, 4, 0xF000);

        float wind = CanyonRoute.Wind(run.RouteZ, run.Time);
        if (Mathf.Abs(wind) >= 3.3f && !strongGust)
        {
            // Толчок приходит со стороны, противоположной сносу.
            vest?.Play("gust", wind > 0f ? 0x1100 : 0x8800, 30, 120, 2);
            strongGust = true;
        }
        else if (Mathf.Abs(wind) < 1.8f)
            strongGust = false;

        if (lightning)
            vest?.Play("lightning", 0x0F0F, 68, 105, 5);
        if (impact)
            PlayVestImpact();
    }

    private void PlayVestImpact()
    {
        bool left = run.LastImpactSide < 0f;
        int side = left ? 0x3333 : 0xCCCC;
        string eventId = left ? "hit_left" : "hit_right";
        if (run.LastImpactWasRock)
            vest?.Play(eventId, side & 0x0F0F, 75, 145, 7, side & 0xF0F0);
        else
            vest?.Play(eventId, side, 55, 140, 6);
    }

    private void ApplyShipPose()
    {
        float age = run.Time - run.LastImpactAt;
        float strength = Mathf.SmoothStep(1f, 0f, age / 0.62f);
        strength *= run.LastImpactWasRock ? 1f : 0.43f;
        // В шлеме тряску делаю слабее.
        if (vr.Active)
            strength *= 0.27f;

        float kick = Mathf.Cos(age * 25f) * strength * run.LastImpactSide;
        float bounce = Mathf.Sin(age * 39f) * strength;
        Vector3 offset = viewRotation * new Vector3(kick * 0.095f, bounce * 0.06f, 0f);
        Quaternion shake = Quaternion.Euler(bounce * 0.65f, 0f, -kick * 1.65f);
        ship.SetPositionAndRotation(run.Position + offset, viewRotation * shake);
    }

    private void CatchShip()
    {
        state = ScreenState.Capture;
        caughtAt = Time.unscaledTime;
        selection = 0;
        hardware.End();
        vest?.Clear();
        vest?.Play("storm_enter", 0xF000, 58, 145, 5, 0x0F0F);
        effects.BeginCapture();
    }

    private void UpdateCapture()
    {
        float progress = Mathf.Clamp01((Time.unscaledTime - caughtAt) / 0.85f);
        SetDarkness(Mathf.Lerp(0.67f, 1f, progress));
        effects.FadeCapture(progress);
        if (progress < 1f)
            return;

        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = Color.black;
        view.cullingMask = 1 << CockpitMenu.RenderLayer;
        SetDarkness(0f);
        state = ScreenState.Lost;
        vest?.SetPaused(true);
    }

    private void SetDarkness(float value)
    {
        opacity = value;
        darkness.SetActive(value > 0.001f);
        darknessMaterial.SetFloat("_Opacity", value);
    }

    private static Vector2 ReadStick(XRNode hand)
    {
        InputDevice device = InputDevices.GetDeviceAtXRNode(hand);
        if (!device.TryGetFeatureValue(CommonUsages.primary2DAxis, out Vector2 stick))
            return Vector2.zero;

        float magnitude = stick.magnitude;
        float outsideDeadZone = Mathf.InverseLerp(0.13f, 1f, magnitude);
        return stick.normalized * outsideDeadZone;
    }

    private static float Axis(KeyCode positive, KeyCode negative, KeyCode alternativePositive, KeyCode alternativeNegative)
    {
        int plus = Input.GetKey(positive) || Input.GetKey(alternativePositive) ? 1 : 0;
        int minus = Input.GetKey(negative) || Input.GetKey(alternativeNegative) ? 1 : 0;
        return plus - minus;
    }

    private void BeginFlight()
    {
        ResetRun();
        hardware.Begin();
        if (hardware.CapsuleEnabled && !hardware.SendingToCapsule)
        {
            ReturnToMenu();
            capsuleStatus = "Ошибка UDP Futurift. Проверь адрес и порт";
            return;
        }

        if (hardware.SendingToCapsule && hardware.PreparationSeconds > 0f)
        {
            capsuleReadyAt = Time.unscaledTime + hardware.PreparationSeconds;
            state = ScreenState.Preparing;
            return;
        }

        StartFlight();
    }

    private void PrepareCapsule()
    {
        hardware.KeepNeutral();
        if (!hardware.SendingToCapsule)
        {
            ReturnToMenu();
            capsuleStatus = "Ошибка UDP Futurift. Проверь адрес и порт";
        }
        else if (Time.unscaledTime >= capsuleReadyAt)
        {
            StartFlight();
        }
    }

    private int CapsuleCountdown()
    {
        return Mathf.CeilToInt(Mathf.Max(0f, capsuleReadyAt - Time.unscaledTime));
    }

    private void StartFlight()
    {
        effects.StartFlight();
        cockpit.ShowAlert("СТАРТ");
        vest?.SetPaused(false);
        vest?.Play("race_start", 0x0060, 44, 120, 4, 0x0600);
        state = ScreenState.Flight;
    }

    private void SetPaused(bool paused)
    {
        effects.SetPaused(paused);
        vest?.SetPaused(paused);
        if (paused)
        {
            selection = 0;
            hardware.Pause();
        }
        state = paused ? ScreenState.Pause : ScreenState.Flight;
    }

    private void ReturnToMenu()
    {
        ResetRun();
        state = ScreenState.Menu;
    }

    private void ResetRun()
    {
        vest?.SetPaused(true);
        vest?.Clear();
        lastThrottle = 0;
        strongGust = false;
        hardware.End();
        effects.ResetFlight();
        view.clearFlags = CameraClearFlags.Skybox;
        view.cullingMask = cockpitViewMask;
        SetDarkness(0f);
        selection = 0;
        capsuleStatus = null;
        run = new FlightRun(cruiseSpeed);
        cockpit.Reset(run, cruiseSpeed);
        hazards.Reset();
        cockpit.ShowAlert(null);
        viewRotation = CourseView();
        ship.SetPositionAndRotation(run.Position, viewRotation);
        ShowNextGate();
    }

    private Quaternion CourseView()
    {
        // Камера заранее смотрит в поворот.
        return Quaternion.LookRotation(CanyonRoute.Forward(run.RouteZ + 10f));
    }

    private void ShowNextGate()
    {
        for (int i = 0; i < gates.Length; i++)
            gates[i].SetActive(i == run.NextGate);

        displayedGate = run.NextGate;
    }

    private void OnGUI()
    {
        if (run == null || vr.Active || previewVrMenu || state == ScreenState.Capture)
            return;

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold };
            titleStyle.normal.textColor = new Color(0.82f, 0.90f, 1f);
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = 17 };
            textStyle.normal.textColor = new Color(0.77f, 0.84f, 0.98f);
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 17 };
        }

        Matrix4x4 originalMatrix = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 540f);
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        if (state == ScreenState.Flight)
            DrawFlightHud(width, height);
        else
            DrawMenu(width, height);

        GUI.matrix = originalMatrix;
    }

    private void DrawFlightHud(float width, float height)
    {
        Panel(new Rect(22f, 22f, 168f, 57f));
        GUI.Label(new Rect(38f, 27f, 140f, 25f), Clock(), textStyle);
        if (run.ImpactTime > 0f)
            GUI.Label(new Rect(38f, 51f, 145f, 24f), run.LastImpactWasRock ? "Удар камня" : "Касание скалы", textStyle);

        GUI.Label(new Rect(width - 135f, height - 46f, 115f, 28f), "Esc  Пауза", textStyle);
    }

    private void DrawMenu(float width, float height)
    {
        float x = (width - 490f) * 0.5f;
        float y = (height - 270f) * 0.5f;
        Panel(new Rect(x, y, 490f, 270f));
        switch (state)
        {
            case ScreenState.Menu:
                GUI.Label(new Rect(x + 24f, y + 20f, 450f, 56f), "Грозовой коридор", titleStyle);
                GUI.Label(new Rect(x + 24f, y + 81f, 450f, 30f), "Пройди через ворота и вылети из каньона.", textStyle);
                GUI.Label(new Rect(x + 24f, y + 119f, 450f, 27f), "WASD / стрелки — направление", textStyle);
                GUI.Label(new Rect(x + 24f, y + 145f, 450f, 27f), "E / Q — быстрее / медленнее    Esc — пауза", textStyle);
                if (GUI.Button(new Rect(x + 24f, y + 199f, 265f, 44f), "Начать заезд  •  Enter", buttonStyle))
                    BeginFlight();
                if (GUI.Button(new Rect(x + 304f, y + 199f, 160f, 44f), "Выйти", buttonStyle))
                    ExitGame();
                GUI.Label(new Rect(x + 24f, y + 172f, 445f, 24f), capsuleStatus ?? vr.Status, textStyle);
                GUI.Label(new Rect(x + 24f, y + 242f, 445f, 24f), $"Жилет: {VestStatus}", textStyle);
                break;
            case ScreenState.Preparing:
                GUI.Label(new Rect(x + 24f, y + 20f, 450f, 56f), "Подготовка капсулы", titleStyle);
                GUI.Label(new Rect(x + 24f, y + 84f, 440f, 30f), $"Старт через {CapsuleCountdown()} с", textStyle);
                GUI.Label(new Rect(x + 24f, y + 112f, 440f, 30f), "Команды отправлены. Заезд начнётся автоматически.", textStyle);
                if (GUI.Button(new Rect(x + 24f, y + 154f, 280f, 47f), "Отмена  •  Esc", buttonStyle))
                    ReturnToMenu();
                break;
            case ScreenState.Pause:
                GUI.Label(new Rect(x + 24f, y + 20f, 450f, 56f), "Пауза", titleStyle);
                if (GUI.Button(new Rect(x + 24f, y + 95f, 280f, 47f), "Продолжить  •  Esc / Enter", buttonStyle))
                    SetPaused(false);
                if (GUI.Button(new Rect(x + 24f, y + 154f, 280f, 47f), "Завершить заезд", buttonStyle))
                    ReturnToMenu();
                GUI.Label(new Rect(x + 24f, y + 219f, 445f, 24f), $"Жилет: {VestStatus}", textStyle);
                break;
            case ScreenState.Lost:
                GUI.Label(new Rect(x + 24f, y + 20f, 450f, 56f), "Гроза догнала", titleStyle);
                GUI.Label(new Rect(x + 24f, y + 82f, 450f, 30f), "Держи разгон, чтобы оторваться от фронта.", textStyle);
                if (GUI.Button(new Rect(x + 24f, y + 130f, 270f, 44f), "Начать заново  •  Enter", buttonStyle))
                    BeginFlight();
                if (GUI.Button(new Rect(x + 24f, y + 185f, 270f, 44f), "Главное меню", buttonStyle))
                    ReturnToMenu();
                break;
            case ScreenState.Result:
                GUI.Label(new Rect(x + 24f, y + 20f, 450f, 56f), "Финиш", titleStyle);
                GUI.Label(new Rect(x + 24f, y + 85f, 450f, 30f), $"Ворота  {run.Score} / {CanyonRoute.Gates.Length}", textStyle);
                GUI.Label(new Rect(x + 24f, y + 119f, 450f, 30f), $"Время  {Clock()}", textStyle);
                GUI.Label(new Rect(x + 24f, y + 146f, 450f, 26f), $"Камней обойдено  {hazards.Avoided}", textStyle);
                if (GUI.Button(new Rect(x + 24f, y + 182f, 270f, 47f), "Главное меню  •  Enter", buttonStyle))
                    ReturnToMenu();
                break;
        }
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && state == ScreenState.Preparing)
            ReturnToMenu();
        else if (!focused && state == ScreenState.Flight)
            SetPaused(true);
    }

    private void OnDisable()
    {
        hardware.End();
    }

    private static void Panel(Rect rect)
    {
        Color previous = GUI.color;
        GUI.color = new Color(0.015f, 0.025f, 0.075f, 0.93f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private string Clock()
    {
        int seconds = Mathf.FloorToInt(run.Time);
        return $"{seconds / 60:00}:{seconds % 60:00}";
    }
}
