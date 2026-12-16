using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class CanyonScene
{
    public static void Create(out Transform ship, out GameObject[] gates)
    {
        Material[] rocks = { Surface("Slate", 0x2d3c60), Surface("Indigo", 0x242f52), Surface("Violet", 0x3e325c) };
        Material gateLight = Surface("GateLight", 0x7be1ff, true);
        Material beacon = Surface("Beacon", 0x8e78f7, true);
        Material turnBeacon = Surface("TurnBeacon", 0xb18bff, true);
        Material stormLight = Surface("StormLight", 0x9a6bde, true);

        RenderSettings.skybox = new Material(Resources.Load<Shader>("CanyonClouds"));
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ColorOf(0x6877ac);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = ColorOf(0x282344);
        RenderSettings.fogDensity = 0.003f;

        var light = new GameObject("Лунный свет").AddComponent<Light>();
        light.type = LightType.Directional;
        light.color = ColorOf(0x9aaef6);
        light.intensity = 0.95f;
        light.transform.rotation = Quaternion.Euler(30f, -35f, 4f);

        GameObject canyon = new GameObject("Каньон");
        CanyonGround.Build(canyon.transform);
        BuildWall(canyon.transform, -1, rocks, beacon, turnBeacon);
        BuildWall(canyon.transform, 1, rocks, beacon, turnBeacon);

        gates = new GameObject[CanyonRoute.Gates.Length];
        var gatesRoot = new GameObject("Контрольные ворота").transform;
        for (int i = 0; i < gates.Length; i++)
            gates[i] = Ring($"Ворота {i + 1:00}", gatesRoot, CanyonRoute.Gates[i], CanyonRoute.GateRadius, gateLight);

        // Портал чуть дальше линии финиша.
        var finish = new CanyonRoute.Gate(CanyonRoute.Finish + 7f, 0f, 21f);
        GameObject ring = Ring("Выходной портал", null, finish, 30f, stormLight);
        var portal = GameObject.CreatePrimitive(PrimitiveType.Quad);
        portal.name = "Воронка портала";
        portal.transform.SetParent(ring.transform, false);
        portal.transform.localScale = new Vector3(74f, 74f, 1f);
        portal.GetComponent<Collider>().enabled = false;
        portal.GetComponent<Renderer>().sharedMaterial = new Material(Resources.Load<Shader>("CanyonPortal"));

        ship = new GameObject("Корабль").transform;
        Camera camera = new GameObject("Камера кабины").AddComponent<Camera>();
        camera.transform.SetParent(ship, false);
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.backgroundColor = RenderSettings.fogColor;
        camera.nearClipPlane = 0.04f;
        camera.farClipPlane = 620f;
        camera.fieldOfView = 64f;
        camera.tag = "MainCamera";
        camera.gameObject.AddComponent<AudioListener>();

    }

    private static void BuildWall(Transform parent, int side, Material[] rocks, Material beacon, Material turnBeacon)
    {
        // Шаг профиля скалы вдоль трассы.
        const int step = 12;
        var random = new System.Random(side < 0 ? 271 : 523);
        var vertices = new List<Vector3>();
        var triangles = new[] { new List<int>(), new List<int>(), new List<int>() };
        Vector3[] start = RockProfile(-60, side, random);
        for (int distance = -60; distance < 2496; distance += step)
        {
            Vector3[] end = RockProfile(distance + step, side, random);
            for (int band = 0; band < start.Length - 1; band++)
            {
                int color = band == 1 ? 1 : random.Next(rocks.Length);
                AddRockFace(vertices, triangles[color], side, start[band], end[band], end[band + 1]);
                AddRockFace(vertices, triangles[color], side, start[band], end[band + 1], start[band + 1]);
            }

            float middle = distance + step / 2f;
            float bend = CanyonRoute.Forward(middle + 18f).x - CanyonRoute.Forward(middle - 18f).x;
            bool insideTurn = bend * side > 0.075f;
            int markerSpacing = insideTurn ? 24 : 48;
            if (distance >= 0 && distance % markerSpacing == 0)
            {
                Vector3 marker = CanyonRoute.PointAt(middle, side * (CanyonRoute.HalfWidth(middle) - 0.7f), 8f);
                Vector3 size = insideTurn ? new Vector3(0.35f, 1.4f, 4.5f) : new Vector3(0.32f, 0.42f, 3f);
                GameObject markerObject = Box("Метка края", parent, marker, size, insideTurn ? turnBeacon : beacon);
                markerObject.transform.rotation = Quaternion.LookRotation(CanyonRoute.Forward(middle));
            }

            start = end;
        }

        var wall = new GameObject(side < 0 ? "Левая стена" : "Правая стена");
        wall.transform.SetParent(parent, false);
        var mesh = new Mesh { name = wall.name };
        mesh.SetVertices(vertices);
        mesh.subMeshCount = rocks.Length;
        for (int i = 0; i < rocks.Length; i++)
            mesh.SetTriangles(triangles[i], i);
        mesh.RecalculateNormals();
        wall.AddComponent<MeshFilter>().sharedMesh = mesh;
        wall.AddComponent<MeshRenderer>().sharedMaterials = rocks;
    }

    private static Vector3[] RockProfile(float distance, int side, System.Random random)
    {
        float edge = CanyonRoute.HalfWidth(distance);
        float crest = 38f + 6f * Mathf.Sin(distance * 0.029f + side) + random.Next(-4, 5);
        return new[]
        {
            CanyonRoute.PointAt(distance, side * (edge + 1.8f), -2f),
            CanyonRoute.PointAt(distance, side * (edge + random.Next(0, 3) * 0.5f), 6f + random.Next(-2, 3)),
            CanyonRoute.PointAt(distance, side * (edge + random.Next(0, 3) * 0.4f), 15f + random.Next(-3, 4)),
            CanyonRoute.PointAt(distance, side * (edge + random.Next(1, 5)), 24f + random.Next(-3, 4)),
            CanyonRoute.PointAt(distance, side * (edge + random.Next(4, 9)), crest),
            CanyonRoute.PointAt(distance, side * (edge + random.Next(22, 32)), crest - 4f)
        };
    }

    private static void AddRockFace(List<Vector3> vertices, List<int> triangles, int side, Vector3 a, Vector3 b, Vector3 c)
    {
        int first = vertices.Count;
        vertices.Add(a);
        vertices.Add(side > 0 ? b : c);
        vertices.Add(side > 0 ? c : b);
        triangles.Add(first);
        triangles.Add(first + 1);
        triangles.Add(first + 2);
    }

    private static GameObject Ring(string name, Transform parent, CanyonRoute.Gate placement, float radius, Material material)
    {
        var gate = new GameObject(name);
        gate.transform.SetParent(parent, false);
        gate.transform.SetPositionAndRotation(placement.Position, Quaternion.LookRotation(placement.Direction));

        var ring = gate.AddComponent<LineRenderer>();
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.widthMultiplier = radius > 10f ? 0.45f : 0.5f;
        ring.positionCount = 40;
        ring.sharedMaterial = material;
        ring.shadowCastingMode = ShadowCastingMode.Off;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = 2f * Mathf.PI * i / ring.positionCount;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius);
        }

        return gate;
    }

    internal static GameObject Box(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = scale;
        box.GetComponent<Renderer>().sharedMaterial = material;
        box.GetComponent<BoxCollider>().enabled = false;
        return box;
    }

    internal static Material Surface(string name, int rgb, bool lit = false)
    {
        Shader shader = Shader.Find(lit ? "Unlit/Color" : "Standard");
        var material = new Material(shader) { name = name, color = ColorOf(rgb) };
        if (!lit)
            material.SetFloat("_Glossiness", 0.12f);
        return material;
    }

    private static Color ColorOf(int rgb)
    {
        return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
