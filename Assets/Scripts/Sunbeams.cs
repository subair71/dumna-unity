using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
// Shafts of sunlight slanting through gaps in the canopy along the trail ahead. They follow the sun's
// direction, dim with rain and dusk, and are left out on LOW graphics.
public sealed class Sunbeams
{
    const float Block = 18, Ahead = 75;
    readonly Mesh mesh = new Mesh();
    readonly MeshRenderer renderer;
    readonly List<Vector3> v = new List<Vector3>();
    readonly List<Vector2> uv = new List<Vector2>();
    readonly List<Color> tint = new List<Color>();
    readonly List<int> tris = new List<int>();
    public Sunbeams()
    {
        var go = new GameObject("Sun shafts");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = Resources.Load<Material>("Art/Shafts");
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        mesh.MarkDynamic();
    }
    static float Hash(int a, int b) { uint h = (uint)(a * 83492791) ^ (uint)(b * 2971215073u); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15; return (h & 0xffffff) / 16777216f; }
    public void Draw(float d, Camera eye, float wet, int quality, int zone)
    {
        var sun = RenderSettings.sun;
        bool on = renderer.sharedMaterial != null && quality >= 1 && sun != null && zone != 2;
        float strength = on ? Clamp01(sun.intensity / 1.55f) * (1 - .85f * wet) : 0;
        renderer.enabled = strength > .03f;
        if (!renderer.enabled) return;
        v.Clear(); uv.Clear(); tint.Clear(); tris.Clear();
        var light = sun.transform.forward;
        // Very low sun gives long horizontal streaks that cut through the trunks; keep the beams steep.
        if (light.y > -.45f) { light.y = -.45f; light.Normalize(); }
        var cam = eye.transform.position;
        int first = FloorToInt(d / Block), last = FloorToInt((d + Ahead) / Block);
        int per = quality >= 3 ? 3 : 2;
        for (int b = first; b <= last; b++)
            for (int k = 0; k < per; k++)
            {
                if (Hash(b, k) > .72f) continue;
                float z = b * Block + Block * Hash(b, 10 + k);
                if (z < d + 4 || z > d + Ahead) continue;
                float x = (Hash(b, 20 + k) * 2 - 1) * 9;
                var foot = Forest.ForestFloor(z, x);
                float length = 13 + 6 * Hash(b, 30 + k), width = 1.1f + 1.9f * Hash(b, 40 + k);
                var top = foot - light * length;
                var axis = (top - foot).normalized;
                var side = Vector3.Cross(axis, cam - foot).normalized * (width * .5f);
                // Beams near the camera would fill the screen, so they fade in over the first metres.
                float near = SmoothStep(0, 1, (z - d - 4) / 10);
                float a = strength * near * (.55f + .45f * Hash(b, 50 + k));
                int n = v.Count;
                v.Add(foot - side); v.Add(top - side * 1.6f); v.Add(top + side * 1.6f); v.Add(foot + side);
                uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(0, 1)); uv.Add(new Vector2(1, 1)); uv.Add(new Vector2(1, 0));
                var c = new Color(1, 1, 1, a);
                tint.Add(c); tint.Add(c); tint.Add(c); tint.Add(c);
                tris.Add(n); tris.Add(n + 1); tris.Add(n + 2); tris.Add(n); tris.Add(n + 2); tris.Add(n + 3);
            }
        mesh.Clear();
        if (v.Count == 0) return;
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetColors(tint); mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        renderer.sharedMaterial.SetColor("_Tint", Color.Lerp(new Color(.2f, .17f, .12f), new Color(.3f, .25f, .17f), 1 - wet) * (Color.Lerp(Color.white, sun.color, .5f)));
    }
}
}
