using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
// The player tiger drawn from filmed frames instead of the skinned model. The chase camera sits
// behind and a little above, the same viewpoint the clips were filmed from, so a camera-facing card
// reads as a real animal. The skinned Bengal still runs underneath for footprints and rides, and takes
// over wherever no clip fits: swimming, the zip line and the home screen orbit when clips are missing.
public sealed class PhotoTiger
{
    readonly PhotoClip run, leap, duck, fall, idle;
    readonly PhotoCard card, shadow;
    readonly Mesh shadowMesh;
    float fallen = -1;
    public readonly bool ready;
    public PhotoTiger()
    {
        run = PhotoClip.Get("TigerRun"); leap = PhotoClip.Get("TigerLeap"); duck = PhotoClip.Get("TigerDuck");
        fall = PhotoClip.Get("TigerFall"); idle = PhotoClip.Get("TigerIdle");
        var template = PhotoCard.Template;
        ready = template != null && run != null && run.Ready && leap != null && leap.Ready && duck != null && duck.Ready
                && fall != null && fall.Ready && idle != null && idle.Ready;
        if (!ready) return;
        shadow = new PhotoCard("Photo tiger shadow", template, -1);
        shadow.Material.SetFloat("_ZWrite", 0);
        shadow.Material.SetTexture("_BaseMap", Blob());
        shadow.Material.SetVector("_Rect", new Vector4(0, 0, 1, 1));
        shadow.Material.SetColor("_Tint", new Color(0, 0, 0, .55f));
        shadowMesh = new Mesh { name = "Blob" };
        shadowMesh.SetVertices(new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) });
        shadowMesh.SetUVs(0, new System.Collections.Generic.List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
        shadowMesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        shadow.transform.GetComponent<MeshFilter>().sharedMesh = shadowMesh;
        card = new PhotoCard("Photo tiger", template);
    }
    static Texture2D Blob()
    {
        const int n = 64;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Soft shadow" };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = (x + .5f) / n * 2 - 1, dy = (y + .5f) / n * 2 - 1;
                float a = Clamp01(1 - Sqrt(dx * dx + dy * dy));
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255 * a * a * (3 - 2 * a)));
            }
        t.SetPixels32(px); t.Apply(false, true);
        return t;
    }
    // True while the fall is still playing, so the game keeps rendering behind the rescue screen.
    public bool Animating => ready && fallen >= 0 && Time.unscaledTime - fallen < fall.Duration + .1f;
    public bool Visible
    {
        set { if (!ready) return; card.Visible = value; shadow.Visible = value; }
    }
    // Light from the sun and sky, so the filmed tiger dims at dusk and under rain with the forest.
    public static Color SceneLight()
    {
        var sun = RenderSettings.sun;
        float i = sun ? sun.intensity : 1;
        Color c = sun ? sun.color : Color.white;
        float k = Clamp01(i / 1.55f);
        var lit = Color.Lerp(new Color(.34f, .38f, .5f), Color.Lerp(Color.white, c, .35f), .25f + .75f * k);
        lit.a = 1;
        return lit;
    }
    // Returns false when the skinned model should be shown instead.
    public bool Draw(Trail trail, Vector3 ground, Quaternion heading, Camera eye, bool home, float duck01, float lean, float time, float swim)
    {
        if (!ready) return false;
        if (swim > .05f || trail.Hang > 0) { Visible = false; return false; }
        Visible = true;
        PhotoClip clip; int index; float squash = 1;
        if (trail.dead)
        {
            // Menus stop advancing the run clock, so the fall plays on real time.
            if (fallen < 0) fallen = Time.unscaledTime;
            clip = fall; index = fall.At(Time.unscaledTime - fallen);
        }
        else
        {
            fallen = -1;
            if (home) { clip = idle; index = idle.At(time); }
            else if (trail.air > 0 && trail.Cart <= 0) { clip = leap; index = leap.Progress(trail.JumpProgress); }
            else if (trail.crouch > 0) { clip = duck; index = duck.Progress(1 - trail.crouch / .78f); }
            else
            {
                clip = run;
                index = clip.Progress(Repeat(trail.cycles, 1));
                // Loading on landing and hits, from the same impact value the skinned model uses.
                squash = 1 - .05f * trail.impact;
            }
        }
        // The leap clip carries its own arc. In the mine cart the tiger keeps running and rides the cart's hop.
        var at = ground + Vector3.up * (trail.Cart > 0 ? .75f * trail.Rise : 0);
        card.Show(clip, index, 1, false, squash);
        card.Face(at, eye.transform.position, -lean * 4);
        card.SetTint(SceneLight());
        // Shadow stays on the ground, shrinking and fading while the tiger is in the air.
        float lift = clip == leap ? Sin(PI * trail.JumpProgress) : 0;
        shadow.transform.SetPositionAndRotation(ground + Vector3.up * .02f, heading);
        float len = clip == fall ? 1.6f : 1.9f, wide = clip == fall ? 1.3f : .85f;
        shadow.transform.localScale = new Vector3(wide, 1, len) * (1 - .35f * lift);
        shadow.SetTint(new Color(0, 0, 0, .5f * (1 - .6f * lift)));
        return true;
    }
    public void Dispose() { card?.Dispose(); shadow?.Dispose(); if (shadowMesh) Object.Destroy(shadowMesh); }
}
}
