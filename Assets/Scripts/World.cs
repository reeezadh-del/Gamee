using System;
using System.Collections.Generic;
using UnityEngine;

// Street details, day and night, and moving traffic.
public partial class Game
{
    const float DaySeconds = 480f;   // one full day and night

    class Traffic { public Transform t; public Vector3[] route; public int next; public float speed, waited; }

    readonly List<Traffic> traffic = new List<Traffic>();
    readonly Dictionary<Color, Material> glows = new Dictionary<Color, Material>();
    Sfx sfx;
    float nextStep;

    static float Line(int i) { return -Half + Cell * i; }

    void BuildStreets()
    {
        var root = new GameObject("Streets").transform;
        var paint = new Color(0.85f, 0.83f, 0.70f);
        for (int i = 1; i < Blocks; i++)
            for (float d = -Half + 4; d < Half; d += 8)
            {
                Part(PrimitiveType.Cube, root, new Vector3(Line(i), 0.01f, d), new Vector3(0.18f, 0.02f, 3), paint, false);
                Part(PrimitiveType.Cube, root, new Vector3(d, 0.01f, Line(i)), new Vector3(3, 0.02f, 0.18f), paint, false);
            }
        var lamp = Glow(new Color(1f, 0.90f, 0.55f));
        for (int x = 1; x < Blocks; x++)
            for (int z = 1; z < Blocks; z++)
            {
                var p = new Vector3(Line(x) + 5.2f, 0, Line(z) + 5.2f);
                Part(PrimitiveType.Cylinder, root, p + Vector3.up * 2.5f, new Vector3(0.18f, 2.5f, 0.18f), new Color(0.25f, 0.27f, 0.30f), true);
                Part(PrimitiveType.Sphere, root, p + Vector3.up * 5.1f, Vector3.one * 0.6f, Color.white, false)
                    .GetComponent<Renderer>().sharedMaterial = lamp;
            }
    }

    // clockwise loops, kept in the right-hand lane
    void SpawnTraffic()
    {
        int[,] loops = { { 1, 1, 3, 3 }, { 3, 3, 5, 5 }, { 1, 4, 2, 5 }, { 4, 1, 5, 2 }, { 2, 2, 4, 4 }, { 1, 1, 5, 5 } };
        Color[] paint = { new Color(0.95f, 0.75f, 0.1f), new Color(0.92f, 0.92f, 0.93f), new Color(0.6f, 0.6f, 0.65f) };   // taxi, white, silver
        for (int i = 0; i < loops.GetLength(0); i++)
        {
            float x0 = Line(loops[i, 0]) + 2.5f, z0 = Line(loops[i, 1]) + 2.5f;
            float x1 = Line(loops[i, 2]) - 2.5f, z1 = Line(loops[i, 3]) - 2.5f;
            var route = new[] { new Vector3(x0, 0.05f, z0), new Vector3(x0, 0.05f, z1), new Vector3(x1, 0.05f, z1), new Vector3(x1, 0.05f, z0) };
            var t = BuildCar(paint[i % paint.Length], (i + 1) % 3);
            int from = i % 4;
            t.position = Vector3.Lerp(route[from], route[(from + 1) % 4], 0.5f);
            traffic.Add(new Traffic { t = t, route = route, next = (from + 1) % 4 });
        }
    }

    static bool Ahead(Transform car, Vector3 other)
    {
        // in this car's own lane only, so cars parked mid-street are passed
        var d = Quaternion.Inverse(car.rotation) * (other - car.position);
        return d.z > 0f && d.z < 7f && Mathf.Abs(d.x) < 1.8f;
    }

    void MoveTraffic(float dt)
    {
        foreach (var c in traffic)
        {
            var to = c.route[c.next] - c.t.position;
            if (to.magnitude < 0.3f) { c.next = (c.next + 1) % c.route.Length; continue; }

            // always stop for people and player cars; for other traffic only for a while, to avoid gridlock
            bool blocked = Ahead(c.t, driving != null ? driving.t.position : player.position);
            foreach (var other in cars) blocked |= Ahead(c.t, other.t.position);
            bool queue = false;
            foreach (var other in traffic) queue |= other != c && Ahead(c.t, other.t.position);
            c.waited = queue ? c.waited + dt : 0f;
            blocked |= queue && c.waited < 4f;

            c.speed = Mathf.MoveTowards(c.speed, blocked ? 0f : 8f, (blocked ? 25f : 5f) * dt);
            c.t.rotation = Quaternion.Slerp(c.t.rotation, Quaternion.LookRotation(to), 6f * dt);
            c.t.position = Vector3.MoveTowards(c.t.position, c.route[c.next], c.speed * dt);
        }
    }

    // based on the clock, so phones in the same game see the same time of day
    void UpdateSky()
    {
        float t = (float)(DateTime.UtcNow.TimeOfDay.TotalSeconds % DaySeconds) / DaySeconds;
        float day = Mathf.Clamp01(0.5f + 1.2f * Mathf.Sin(t * 2f * Mathf.PI));
        var sky = Color.Lerp(new Color(0.05f, 0.07f, 0.16f), new Color(0.55f, 0.74f, 0.92f), day);
        cam.backgroundColor = sky;
        Shader.SetGlobalFloat("_JDay", day);
        Shader.SetGlobalColor("_JSky", sky);
    }
}
