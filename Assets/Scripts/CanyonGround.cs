using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static class CanyonGround
{
    // Заводи: начало, конец, смещение от центра.
    private static readonly Vector3[] Pools =
    {
        new Vector3(12f, 148f, -6f), new Vector3(300f, 446f, 5f),
        new Vector3(657f, 768f, -3f), new Vector3(1040f, 1200f, 4f),
        new Vector3(1420f, 1520f, -4f), new Vector3(1786f, 1900f, 2f),
        new Vector3(2040f, 2160f, -4f), new Vector3(2220f, 2350f, 4f)
    };

    public static void Build(Transform parent)
    {
        Material[] banks =
        {
            CanyonScene.Surface("Сланец на дне", 0x343b55),
            CanyonScene.Surface("Мокрый грунт", 0x2b3548),
            CanyonScene.Surface("Мох", 0x334a43)
        };
        var ground = new List<Vector3>();
        var stone = new List<Vector3>();
        var grass = new List<Vector3>();
        var water = new List<Vector3>();
        var faces = new[] { new List<int>(), new List<int>(), new List<int>() };

        const int strips = 18;
        for (int z = -60; z < 2500; z += 6)
        {
            for (int i = 0; i < strips; i++)
            {
                float u = (float)i / strips;
                float v = (float)(i + 1) / strips;
                float soil = Mathf.PerlinNoise(u * 5 + 2, z * 0.031f);
                int material = soil < 0.36f ? 2 : soil < 0.55f ? 0 : 1;
                Vector3 a = GroundPoint(z, u);
                Vector3 b = GroundPoint(z + 6, u);
                Vector3 c = GroundPoint(z + 6, v);
                Vector3 d = GroundPoint(z, v);
                Triangle(ground, a, b, c, faces[material]);
                Triangle(ground, a, c, d, faces[material]);
            }
        }

        var random = new System.Random(179);
        for (int z = 5; z < 2450; z += 3)
        {
            float lane = CanyonRoute.HalfWidth(z);
            float offset = Mathf.Lerp(-lane, lane, (float)random.NextDouble()) * 0.89f;
            float y = Height(z, offset);
            if (y < 0.18f)
                continue;

            Vector3 point = CanyonRoute.PointAt(z, offset, y - 0.28f);
            if (random.Next(0, 4) == 0)
                Boulder(stone, point, 0.5f + (float)random.NextDouble() * 1.65f);
            for (int blade = 0; blade < 5; blade++)
            {
                Vector3 root = point + new Vector3((float)random.NextDouble() * 1.7f - 0.85f, 0f,
                    (float)random.NextDouble() * 1.5f - 0.75f);
                float rise = 0.8f + (float)random.NextDouble() * 1.15f;
                Vector3 axis = Quaternion.Euler(0f, random.Next(0, 180), 0f) * Vector3.right * 0.20f;
                Vector3 tip = root + Vector3.up * rise + axis;
                Triangle(grass, root - axis, root + axis, tip);
                Triangle(grass, root + axis, root - axis, tip);
            }
        }

        foreach (Vector3 pool in Pools)
        {
            for (float z = pool.x; z < pool.y; z += 4f)
            {
                float end = Mathf.Min(z + 4f, pool.y);
                Vector3 left = WaterEdge(pool, z, -1f);
                Vector3 right = WaterEdge(pool, z, 1f);
                Vector3 nextLeft = WaterEdge(pool, end, -1f);
                Vector3 nextRight = WaterEdge(pool, end, 1f);
                Triangle(water, left, nextLeft, nextRight);
                Triangle(water, left, nextRight, right);
            }
        }

        MakeMesh("Каменистое дно", parent, ground, banks, faces);
        MakeMesh("Валуны", parent, stone, new[] { CanyonScene.Surface("Камень", 0x5d657e) });
        MakeMesh("Трава", parent, grass, new[] { CanyonScene.Surface("Трава в полумраке", 0x3e594e, true) });
        var surface = new Material(Resources.Load<Shader>("CanyonWater"));
        MakeMesh("Заводи", parent, water, new[] { surface });
    }

    private static Vector3 GroundPoint(float z, float across)
    {
        float width = CanyonRoute.HalfWidth(z) + 4f;
        float offset = Mathf.Lerp(-width, width, across);
        return CanyonRoute.PointAt(z, offset, Height(z, offset));
    }

    private static float Height(float z, float offset)
    {
        float y = 0.14f + Mathf.PerlinNoise(offset * 0.15f + 50f, z * 0.09f) * 1.6f;
        foreach (Vector3 pool in Pools)
        {
            if (z <= pool.x || z >= pool.y)
                continue;

            float edge = PoolWidth(pool, z);
            float fromMiddle = Mathf.Abs(offset - PoolCenter(pool, z));
            y -= (1f - Mathf.SmoothStep(0f, 1f, (fromMiddle - edge) / 2f)) * 2.15f;
            break;
        }

        return y;
    }

    private static float PoolCenter(Vector3 pool, float z)
    {
        return pool.z + Mathf.Sin(z * 0.055f) * 2.2f;
    }

    private static float PoolWidth(Vector3 pool, float z)
    {
        float taper = Mathf.Clamp01(Mathf.Min(z - pool.x, pool.y - z) / 18f);
        return (3.4f + 1.45f * Mathf.Sin(z * 0.072f)) * taper;
    }

    private static Vector3 WaterEdge(Vector3 pool, float z, float side)
    {
        return CanyonRoute.PointAt(z, PoolCenter(pool, z) + side * (PoolWidth(pool, z) + 0.7f), 0.21f);
    }

    private static void Boulder(List<Vector3> stone, Vector3 center, float size)
    {
        Vector3 peak = center + new Vector3(0.27f, 0.92f, -0.22f) * size;
        Vector3 a = center + new Vector3(-1f, -0.46f, -0.68f) * size;
        Vector3 b = center + new Vector3(-0.74f, -0.46f, 0.82f) * size;
        Vector3 c = center + new Vector3(0.7f, -0.46f, 0.9f) * size;
        Vector3 d = center + new Vector3(0.9f, -0.46f, -0.6f) * size;
        Triangle(stone, a, b, peak);
        Triangle(stone, b, c, peak);
        Triangle(stone, c, d, peak);
        Triangle(stone, d, a, peak);
    }

    private static void Triangle(List<Vector3> vertices, Vector3 a, Vector3 b, Vector3 c, List<int> indices = null)
    {
        if (indices != null)
        {
            indices.Add(vertices.Count);
            indices.Add(vertices.Count + 1);
            indices.Add(vertices.Count + 2);
        }

        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
    }

    private static void MakeMesh(string name, Transform parent, List<Vector3> points, Material[] materials, List<int>[] faces = null)
    {
        var item = new GameObject(name);
        item.transform.SetParent(parent, false);
        var mesh = new Mesh { name = name, indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(points);
        mesh.subMeshCount = materials.Length;
        if (faces == null)
        {
            var indices = new int[points.Count];
            for (int i = 0; i < indices.Length; i++)
                indices[i] = i;
            mesh.SetTriangles(indices, 0);
        }
        else
        {
            for (int i = 0; i < faces.Length; i++)
                mesh.SetTriangles(faces[i], i);
        }

        mesh.RecalculateNormals();
        item.AddComponent<MeshFilter>().sharedMesh = mesh;
        item.AddComponent<MeshRenderer>().sharedMaterials = materials;
    }
}
