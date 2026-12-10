using System.Collections.Generic;
using UnityEngine;
namespace Dumna
{
// Flipbook clips cut from green-screen video by SourceArt/Photo/photoclips.py.
// Resources/Photo/Clips.txt lists every frame's atlas page, cell and ground offset.
public sealed class PhotoClip
{
    public struct Frame { public int page; public Vector4 rect; public Vector2 offset; }
    public string name;
    public float fps, width, height;
    public int loop;
    public Texture2D[] pages;
    public readonly List<Frame> frames = new List<Frame>();
    public int Count => frames.Count;
    public float Duration => frames.Count / fps;

    static Dictionary<string, PhotoClip> all;
    public static PhotoClip Get(string name)
    {
        if (all == null) Load();
        return all.TryGetValue(name, out var c) ? c : null;
    }
    static void Load()
    {
        all = new Dictionary<string, PhotoClip>();
        var text = Resources.Load<TextAsset>("Photo/Clips");
        if (text == null) return;
        PhotoClip clip = null;
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        float F(string s) => float.Parse(s, inv);
        foreach (var raw in text.text.Split('\n'))
        {
            var t = raw.Trim().Split(' ');
            if (t.Length < 2) continue;
            if (t[0] == "clip" && t.Length >= 7)
            {
                clip = new PhotoClip { name = t[1], fps = F(t[2]), loop = int.Parse(t[3]), width = F(t[5]), height = F(t[6]) };
                all[clip.name] = clip;
            }
            else if (t[0] == "f" && clip != null && t.Length >= 8)
                clip.frames.Add(new Frame { page = int.Parse(t[1]), rect = new Vector4(F(t[2]), F(t[3]), F(t[4]), F(t[5])), offset = new Vector2(F(t[6]), F(t[7])) });
        }
        Resources.UnloadAsset(text);
        foreach (var c in all.Values)
        {
            int n = 0;
            foreach (var f in c.frames) n = Mathf.Max(n, f.page + 1);
            c.pages = new Texture2D[n];
            for (int i = 0; i < n; i++) c.pages[i] = Resources.Load<Texture2D>("Photo/" + c.name + i);
        }
    }
    public bool Ready
    {
        get
        {
            if (frames.Count == 0) return false;
            foreach (var p in pages) if (p == null) return false;
            return true;
        }
    }
    // Frame index for a time in seconds, following the clip's loop mode.
    public int At(float time)
    {
        int n = frames.Count, i = Mathf.FloorToInt(time * fps);
        if (loop == 1) return ((i % n) + n) % n;
        if (loop == 2 && n > 1) { int m = 2 * n - 2; i = ((i % m) + m) % m; return i < n ? i : m - i; }
        return Mathf.Clamp(i, 0, n - 1);
    }
    // Frame index for progress 0..1 through the clip.
    public int Progress(float p) => Mathf.Clamp(Mathf.FloorToInt(p * frames.Count), 0, frames.Count - 1);
}

// One camera-facing quad that shows a PhotoClip frame. Anchored at the animal's ground point.
public sealed class PhotoCard
{
    public readonly Transform transform;
    readonly MeshRenderer renderer;
    readonly Material material;
    readonly Mesh mesh = new Mesh();
    readonly Vector3[] corners = new Vector3[4];
    static readonly int Rect = Shader.PropertyToID("_Rect"), Map = Shader.PropertyToID("_BaseMap"), Tint = Shader.PropertyToID("_Tint");
    Texture current;
    public static Material Template => Resources.Load<Material>("Art/Photo");
    public PhotoCard(string name, Material template, int queueOffset = 0)
    {
        var go = new GameObject(name);
        transform = go.transform;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        renderer = go.AddComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        material = new Material(template);
        material.renderQueue = template.renderQueue + queueOffset;
        renderer.sharedMaterial = material;
        mesh.MarkDynamic();
        mesh.SetVertices(new Vector3[4]);
        mesh.SetUVs(0, new List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
        mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
    }
    public bool Visible { get => renderer.enabled; set => renderer.enabled = value; }
    public Material Material => material;
    public void SetTint(Color c) => material.SetColor(Tint, c);
    // scale multiplies the clip's recorded size; mirror flips it left to right.
    public void Show(PhotoClip clip, int index, float scale = 1, bool mirror = false, float squash = 1)
    {
        var f = clip.frames[index];
        float w = clip.width * scale, h = clip.height * scale * squash;
        float x0 = f.offset.x * scale, y0 = f.offset.y * scale * squash;
        if (mirror) x0 = -x0 - w;
        corners[0] = new Vector3(x0, y0, 0);
        corners[1] = new Vector3(x0, y0 + h, 0);
        corners[2] = new Vector3(x0 + w, y0 + h, 0);
        corners[3] = new Vector3(x0 + w, y0, 0);
        mesh.SetVertices(corners);
        mesh.RecalculateBounds();
        var page = clip.pages[f.page];
        if (page != current) { material.SetTexture(Map, page); current = page; }
        var r = f.rect;
        material.SetVector(Rect, mirror ? new Vector4(r.x + r.z, r.y, -r.z, r.w) : r);
    }
    // Upright billboard: turns about the vertical axis to face the camera, with an optional roll.
    public void Face(Vector3 ground, Vector3 camera, float roll = 0)
    {
        var dir = ground - camera;
        dir.y = 0;
        if (dir.sqrMagnitude < 1e-6f) dir = Vector3.forward;
        transform.SetPositionAndRotation(ground, Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, roll));
    }
    // Light from the sun and sky, so filmed animals dim at dusk and under rain with the forest.
    public static Color SceneLight()
    {
        var sun = RenderSettings.sun;
        float i = sun ? sun.intensity : 1;
        Color c = sun ? sun.color : Color.white;
        float k = Mathf.Clamp01(i / 1.55f);
        var lit = Color.Lerp(new Color(.34f, .38f, .5f), Color.Lerp(Color.white, c, .35f), .25f + .75f * k);
        lit.a = 1;
        return lit;
    }
    public void Dispose() { Object.Destroy(material); Object.Destroy(mesh); }
}
}
