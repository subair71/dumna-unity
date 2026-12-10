using System;
using System.Collections.Generic;

namespace Dumna
{
// The course centreline as plain math, so Checks can test it without Unity.
// Every 400 m the path turns right at 40 m and left at 310 m (two tangent quarter circles).
// The 310 m turn is a fork, Temple Run style: taking the other way reflects the rest of the course
// about the incoming heading, so the ground, bends, hazards and camera all follow the chosen branch.
public static class Route
{
    const float R = 80 / (float)Math.PI;
    public const float ForkLocal = 310, BranchLength = 75;
    struct Flip { public float at, px, pf, ux, uf; }
    static readonly List<Flip> flips = new List<Flip>();
    // Bumped on every change so the forest knows to rebuild the sections past the fork.
    public static int Version { get; private set; }
    public static float LastFlip { get; private set; } = float.MinValue;
    public static int Flips => flips.Count;
    public static void Reset()
    {
        if (flips.Count == 0) return;
        flips.Clear(); Version++; LastFlip = float.MinValue;
    }
    static float Mod(float z, float m) => z - (float)Math.Floor(z / m) * m;
    public static bool IsFork(float at) => Math.Abs(Mod(at, 400) - ForkLocal) < .01f;
    public static float ForkAfter(float z) => (float)Math.Floor((z - ForkLocal) / 400 + 1) * 400 + ForkLocal;
    // +1 while the course is as built, -1 after an odd number of reflections before z.
    public static int Sign(float z)
    {
        int s = 1;
        for (int i = 0; i < flips.Count; i++) if (flips[i].at < z) s = -s;
        return s;
    }
    public static bool Flipped(float at)
    {
        for (int i = 0; i < flips.Count; i++) if (Math.Abs(flips[i].at - at) < .01f) return true;
        return false;
    }
    static Flip Axis(float at)
    {
        Center(at, out float x, out _, out float f);
        Center(at - 1, out float bx, out _, out float bf);
        float ux = x - bx, uf = f - bf, n = (float)Math.Sqrt(ux * ux + uf * uf);
        return new Flip { at = at, px = x, pf = f, ux = ux / n, uf = uf / n };
    }
    // Take the other branch at the fork starting at 'at'.
    public static void Choose(float at)
    {
        if (!IsFork(at) || Flipped(at)) return;
        for (int i = 0; i < flips.Count; i++) if (flips[i].at > at) throw new InvalidOperationException("forks are chosen in order");
        flips.Add(Axis(at));
        Version++; LastFlip = at;
    }
    static void Reflect(in Flip a, ref float x, ref float f)
    {
        float dx = x - a.px, df = f - a.pf, d = dx * a.ux + df * a.uf;
        x = a.px + 2 * d * a.ux - dx;
        f = a.pf + 2 * d * a.uf - df;
    }
    public static void Base(float z, out float x, out float f)
    {
        float block = (float)Math.Floor(z / 400), d = z - block * 400;
        x = block * (230 + 2 * R); f = block * (90 + 2 * R);
        if (d < 40) f += d;
        else if (d < 80) { float a = (d - 40) / R; x += R * (1 - (float)Math.Cos(a)); f += 40 + R * (float)Math.Sin(a); }
        else if (d < 310) { x += R + d - 80; f += 40 + R; }
        else if (d < 350) { float a = (d - 310) / R; x += R + 230 + R * (float)Math.Sin(a); f += 40 + R + R * (1 - (float)Math.Cos(a)); }
        else { x += 230 + 2 * R; f += 40 + 2 * R + d - 350; }
    }
    public static float Height(float z)
    {
        float h = 1.25f * (float)Math.Sin(z * .043f) + .38f * (float)Math.Sin(.078f * z);
        float loc = Mod(z, 800);
        float t = Math.Max(0, Math.Min(1, (Math.Abs(loc - 120) - 20) / 17f));
        h *= t * t * (3 - 2 * t);
        if (loc >= 160 && loc < 180) h += 1.65f * (float)Math.Pow(Math.Sin((loc - 160) * Math.PI / 20), 2);
        return h;
    }
    public static void Center(float z, out float x, out float h, out float f)
    {
        Base(z, out x, out f);
        for (int i = 0; i < flips.Count; i++)
        {
            var a = flips[i];
            if (a.at < z) Reflect(a, ref x, ref f);
        }
        h = Height(z);
    }
    // The branch not taken (or not yet taken) at the fork 'fork', for z past it.
    public static void Alternate(float z, float fork, out float x, out float h, out float f)
    {
        Center(z, out x, out h, out f);
        var a = Axis(fork);
        Reflect(a, ref x, ref f);
    }
}
}
