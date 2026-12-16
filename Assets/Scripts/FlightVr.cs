using System.Collections;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Management;

public sealed class FlightVr : MonoBehaviour
{
    private Camera view;
    private XRManagerSettings manager;
    private XRDisplaySubsystem display;
    private float nextAttempt;
    private bool starting;
    private bool recenterPending = true;
    private Vector3 seatOrigin;
    private Quaternion seatYaw = Quaternion.identity;
    public int SeatRevision { get; private set; }

    public bool Active => display != null && display.running;
    public string Status => Active ? "OpenXR подключён" : connectionStatus;
    private string connectionStatus = "Запуск OpenXR…";

    public void SetCamera(Camera camera)
    {
        view = camera;
        Application.onBeforeRender += TrackHead;
        Connect();
    }

    public void Connect()
    {
        if (starting || Active || Application.isBatchMode)
            return;

        nextAttempt = Time.unscaledTime + 6f;
        StartCoroutine(StartHeadset());
    }

    public void CheckConnection()
    {
        if (Time.unscaledTime >= nextAttempt)
            Connect();
    }

    private IEnumerator StartHeadset()
    {
        manager = XRGeneralSettings.Instance?.Manager;
        if (manager == null || manager.activeLoaders.Count == 0)
        {
            connectionStatus = "Нет загрузчика OpenXR";
            yield break;
        }

        starting = true;
        connectionStatus = "Запуск OpenXR…";
        // Даю Unity закончить запуск сцены перед OpenXR.
        yield return null;
        if (manager.activeLoader == null)
            yield return manager.InitializeLoader();
        starting = false;

        if (manager.activeLoader == null)
        {
            connectionStatus = "Шлем недоступен. Подключи Quest Link";
            yield break;
        }

        manager.StartSubsystems();
        manager.activeLoader.GetLoadedSubsystem<XRInputSubsystem>()?.TrySetTrackingOriginMode(TrackingOriginModeFlags.Device);
        display = manager.activeLoader.GetLoadedSubsystem<XRDisplaySubsystem>();
        connectionStatus = "Ожидание запуска шлема OpenXR";
        Recenter();
    }

    public void Recenter()
    {
        recenterPending = true;
    }

    private void LateUpdate()
    {
        TrackHead();
    }

    private void TrackHead()
    {
        if (!Active || view == null)
            return;

        InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
        if (head.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && !tracked)
            return;
        if (head.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position) &&
            head.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
            ApplyHeadPose(position, rotation);
    }

    private void ApplyHeadPose(Vector3 position, Quaternion rotation)
    {
        if (recenterPending)
        {
            Vector3 forward = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f)
                return;

            // Запоминаю, куда игрок смотрит прямо перед собой.
            seatYaw = Quaternion.Inverse(Quaternion.LookRotation(forward, Vector3.up));
            seatOrigin = position;
            recenterPending = false;
            SeatRevision++;
        }

        view.transform.SetLocalPositionAndRotation(seatYaw * (position - seatOrigin), seatYaw * rotation);
    }

    private void OnDestroy()
    {
        Application.onBeforeRender -= TrackHead;
        if (manager != null && manager.activeLoader != null)
        {
            manager.StopSubsystems();
            manager.DeinitializeLoader();
        }
    }
}
