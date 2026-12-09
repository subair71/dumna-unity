using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
// The chaser: a wildfire behind the tiger. Gameplay lives in Trail (stumble, chase distance); this adds
// an orange light on the trail behind the tiger and a crackling loop that both grow as the fire closes in.
// RunView draws the flames and embers along the bottom of the screen with the same Heat value.
sealed class Wildfire
{
    readonly Light glow;
    readonly AudioSource crackle;
    readonly AudioClip clip;
    float shown;
    public Wildfire()
    {
        glow = new GameObject("Wildfire light").AddComponent<Light>();
        glow.type = LightType.Point;
        glow.color = new Color(1, .42f, .1f);
        glow.range = 16;
        glow.intensity = 0;
        glow.shadows = LightShadows.None;
        clip = Crackle();
        crackle = new GameObject("Wildfire audio").AddComponent<AudioSource>();
        crackle.clip = clip;
        crackle.loop = true;
        crackle.spatialBlend = 0;
        crackle.volume = 0;
        crackle.playOnAwake = false;
        crackle.Play();
    }
    // 0 when the fire is far behind, 1 when it is right on the tiger's tail.
    public static float Heat(Trail t) => Clamp01((10 - t.chase) / (10 - Trail.Near));
    public void Draw(Trail t, Vector3 behind, bool running, bool sound, float time)
    {
        float want = running ? Heat(t) : 0;
        shown = Lerp(shown, want, 1 - Exp(-8 * Time.unscaledDeltaTime));
        glow.transform.position = behind;
        glow.intensity = shown * (3.2f + .8f * Sin(time * 17) * Sin(time * 5.3f));
        glow.enabled = shown > .01f;
        crackle.volume = sound ? shown * .6f : 0;
    }
    // Two seconds of low roar with random pops, looped.
    static AudioClip Crackle()
    {
        const int rate = 22050, n = rate * 2;
        var data = new float[n];
        var rng = new System.Random(19);
        float low = 0, deep = 0, pop = 0;
        for (int i = 0; i < n; i++)
        {
            float r = (float)rng.NextDouble() * 2 - 1;
            low += .08f * (r - low);
            deep += .012f * (low - deep);
            if (rng.NextDouble() < .0009) pop = .6f + .4f * (float)rng.NextDouble();
            pop *= .992f;
            // Fade the ends so the loop has no click.
            float edge = Min(1, Min(i, n - i) / 800f);
            data[i] = Clamp((deep * 5 + low * .5f + pop * r) * .5f * edge, -.95f, .95f);
        }
        var c = AudioClip.Create("Wildfire", n, 1, rate, false);
        c.SetData(data, 0);
        return c;
    }
    public void Dispose()
    {
        if (glow) Object.Destroy(glow.gameObject);
        if (crackle) Object.Destroy(crackle.gameObject);
        if (clip) Object.Destroy(clip);
    }
}
}
