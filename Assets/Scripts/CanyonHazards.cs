using System.Collections.Generic;
using UnityEngine;

public sealed class CanyonHazards
{
    // Где падают камни: расстояние и смещение от центра.
    private static readonly Vector2[] Falls =
    {
        new Vector2(335f, -3f), new Vector2(615f, 4f), new Vector2(990f, -2f),
        new Vector2(1380f, 5f), new Vector2(1850f, -5f), new Vector2(2175f, 6f)
    };

    private readonly Transform rock;
    private readonly GameObject marker;
    private int index;
    private float triggeredAt = -1f;
    private bool hit;
    private float frontGap;

    public bool Caught => frontGap <= 0f;
    public float FrontPressure => 1f - Mathf.InverseLerp(0f, 48f, frontGap);
    public int Avoided { get; private set; }
    public bool RockWarning => triggeredAt >= 0f && marker.activeSelf;

    public CanyonHazards()
    {
        var boulder = new GameObject("Падающая глыба");
        rock = boulder.transform;
        boulder.AddComponent<MeshFilter>().sharedMesh = BoulderMesh();
        boulder.AddComponent<MeshRenderer>().sharedMaterials = new[]
        {
            CanyonScene.Surface("Сланец глыбы", 0x645875),
            CanyonScene.Surface("Скол породы", 0x89758f),
            CanyonScene.Surface("Тёмная грань", 0x463c54)
        };

        marker = new GameObject("Предупреждение о камнепаде");
        var line = marker.AddComponent<LineRenderer>();
        line.sharedMaterial = CanyonScene.Surface("Камнепад", 0xffae63, true);
        line.useWorldSpace = false;
        line.loop = true;
        line.widthMultiplier = 0.32f;
        line.positionCount = 40;
        for (int i = 0; i < line.positionCount; i++)
        {
            float angle = 2f * Mathf.PI * i / line.positionCount;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * 5.3f);
        }

        Reset();
    }

    public void Reset()
    {
        index = 0;
        triggeredAt = -1f;
        frontGap = 70f;
        Avoided = 0;
        marker.SetActive(false);
        rock.gameObject.SetActive(false);
    }

    public string Status()
    {
        if (RockWarning)
            return "КАМНЕПАД · УЙДИ С МЕТКИ";
        return $"ГРОЗОВОЙ ФРОНТ: {frontGap:0} М";
    }

    public void Update(FlightRun run, Vector3 previous, float cruiseSpeed, float seconds)
    {
        float pursuit = cruiseSpeed * (run.RouteZ >= CanyonRoute.StormStart ? 1.09f : 0.97f);
        frontGap = Mathf.Clamp(frontGap + (run.Speed - pursuit) * seconds, 0f, 85f);

        if (index >= Falls.Length)
            return;

        Vector2 site = Falls[index];
        if (run.RouteZ < site.x - 78f)
            return;

        if (triggeredAt < 0f)
        {
            triggeredAt = run.Time;
            hit = false;
            marker.SetActive(true);
            rock.gameObject.SetActive(true);
        }

        float age = run.Time - triggeredAt;
        float fall = Mathf.InverseLerp(site.x - 55f, site.x + 14f, run.RouteZ);
        float side = index % 2 == 0 ? -1f : 1f;
        float startZ = site.x - 7f;
        Vector3 ledge = CanyonRoute.PointAt(startZ, side * (CanyonRoute.HalfWidth(startZ) + 2.4f), 29f);
        Vector3 landing = CanyonRoute.PointAt(site.x, site.y, 3.2f);
        Vector3 position = Vector3.Lerp(ledge, landing, Mathf.SmoothStep(0f, 1f, fall));
        position.y = Mathf.Lerp(ledge.y, landing.y, Mathf.Pow(fall, 2.6f));
        rock.position = position;
        rock.rotation = Quaternion.Euler(18f + fall * 230f, 29f + fall * 125f, side * fall * 140f);
        marker.transform.SetPositionAndRotation(CanyonRoute.PointAt(site.x - 0.4f, site.y, 17f),
            Quaternion.LookRotation(CanyonRoute.Forward(site.x)));
        marker.transform.localScale = Vector3.one * (1f + Mathf.Sin(age * 8f) * 0.12f);

        Vector3 movement = run.Position - previous;
        float fraction = Mathf.Clamp01(Vector3.Dot(rock.position - previous, movement) / Mathf.Max(movement.sqrMagnitude, 0.0001f));
        Vector3 closest = previous + movement * fraction;
        // Проверка попадания по отрезку движения за кадр.
        if (!hit && (closest - rock.position).sqrMagnitude <= 28f)
        {
            hit = true;
            run.HitRock(side);
        }

        if (run.RouteZ > site.x + 8f)
        {
            if (!hit)
                Avoided++;
            index++;
            triggeredAt = -1f;
            marker.SetActive(false);
            rock.gameObject.SetActive(false);
        }
    }
    private static Mesh BoulderMesh()
    {
        const int corners = 7;
        var random = new System.Random(481);
        var rings = new Vector3[3, corners];
        for (int band = 0; band < 3; band++)
        {
            float height = -2.7f + band * 2.6f;
            float radius = band == 1 ? 4.7f : 2.8f;
            for (int corner = 0; corner < corners; corner++)
            {
                float angle = (corner + band * 0.23f) * 2f * Mathf.PI / corners;
                float reach = radius * Mathf.Lerp(0.78f, 1.17f, (float)random.NextDouble());
                rings[band, corner] = new Vector3(Mathf.Cos(angle) * reach + band * 0.3f,
                    height + (float)random.NextDouble() * 1.6f - 0.8f, Mathf.Sin(angle) * reach);
            }
        }

        var vertices = new List<Vector3>();
        var triangles = new[] { new List<int>(), new List<int>(), new List<int>() };
        for (int i = 0; i < corners; i++)
        {
            int next = (i + 1) % corners;
            Face(rings[0, i], rings[0, next], new Vector3(-0.3f, -3.4f, 0.4f));
            Face(rings[2, next], rings[2, i], new Vector3(0.8f, 3.5f, -0.5f));
            for (int band = 0; band < 2; band++)
            {
                Face(rings[band, i], rings[band + 1, i], rings[band, next]);
                Face(rings[band, next], rings[band + 1, i], rings[band + 1, next]);
            }
        }

        var mesh = new Mesh { name = "Грани глыбы", subMeshCount = 3 };
        mesh.SetVertices(vertices);
        for (int i = 0; i < triangles.Length; i++)
            mesh.SetTriangles(triangles[i], i);
        mesh.RecalculateNormals();
        return mesh;

        void Face(Vector3 a, Vector3 b, Vector3 c)
        {
            List<int> indices = triangles[random.Next(triangles.Length)];
            indices.Add(vertices.Count);
            indices.Add(vertices.Count + 1);
            indices.Add(vertices.Count + 2);
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
        }
    }
}
