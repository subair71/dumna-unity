using System;
namespace Dumna
{
// Procedural UI icons as anti-aliased alpha masks, built from signed distance shapes.
// No Unity types here, so the shapes can be previewed and tested outside the editor.
// Coordinates are 0..1 with y pointing down; Ui flips rows when it uploads a texture.
public static class IconArt
{
    public const int Size = 96;
    public enum Id { Coin, CoinMark, Paw, Shield, Magnet, Double, Pause, Gear, Lock, Trophy, Gift, Play, Wheel, Book, Arrow, Home, Replay, Star, Heart, Chest, Back, Next, Ring, Flame, Turn }
    public static readonly int Count = Enum.GetValues(typeof(Id)).Length;

    // Alpha (0..255) per pixel, row 0 at the top.
    public static byte[] Alpha(Id id)
    {
        var a = new byte[Size * Size];
        float px = 1f / Size;
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float d = Field(id, (x + .5f) * px, (y + .5f) * px);
                float v = Math.Max(0, Math.Min(1, .5f - d / (px * 1.15f)));
                a[y * Size + x] = (byte)(v * 255 + .5f);
            }
        return a;
    }

    static float Field(Id id, float x, float y)
    {
        switch (id)
        {
        case Id.Coin: return Circle(x, y, .5f, .5f, .44f);
        case Id.CoinMark:
            return Min(Ringd(x, y, .5f, .5f, .335f, .03f), Paw(x, y, .5f, .53f, .42f));
        case Id.Paw: return Paw(x, y, .5f, .52f, 1f);
        case Id.Shield:
        {
            float outer = Polygon(x, y, new[] { .5f, .05f, .88f, .19f, .84f, .55f, .5f, .95f, .16f, .55f, .12f, .19f }) - .015f;
            float shine = Polygon(x, y, new[] { .5f, .19f, .5f, .79f, .27f, .52f, .25f, .28f });
            return Max(outer, -shine);
        }
        case Id.Magnet:
        {
            float arc = Max(Ringd(x, y, .5f, .5f, .25f, .11f), .5f - y);
            float legs = Min(Box(x, y, .25f, .32f, .11f, .21f, .02f), Box(x, y, .75f, .32f, .11f, .21f, .02f));
            return Min(arc, legs);
        }
        case Id.Double:
        {
            float front = Circle(x, y, .62f, .6f, .3f);
            float back = Max(Circle(x, y, .38f, .4f, .3f), -Circle(x, y, .62f, .6f, .36f));
            return Min(front, back);
        }
        case Id.Pause: return Min(Box(x, y, .33f, .5f, .1f, .34f, .04f), Box(x, y, .67f, .5f, .1f, .34f, .04f));
        case Id.Play: return Polygon(x, y, new[] { .3f, .16f, .86f, .5f, .3f, .84f }) - .04f;
        case Id.Gear:
        {
            float body = Circle(x, y, .5f, .5f, .29f);
            float teeth = 1;
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                float rx = (x - .5f) * c + (y - .5f) * s, ry = -(x - .5f) * s + (y - .5f) * c;
                teeth = Min(teeth, Box(rx, ry, .36f, 0, .09f, .075f, .02f));
            }
            return Max(Min(body, teeth), -Circle(x, y, .5f, .5f, .12f));
        }
        case Id.Lock:
        {
            float body = Box(x, y, .5f, .66f, .31f, .25f, .06f);
            float shackle = Max(Ringd(x, y, .5f, .4f, .18f, .055f), y - .42f);
            float legs = Min(Box(x, y, .32f, .44f, .055f, .05f, 0), Box(x, y, .68f, .44f, .055f, .05f, 0));
            float hole = Min(Circle(x, y, .5f, .62f, .055f), Box(x, y, .5f, .71f, .025f, .07f, .01f));
            return Max(Min(Min(body, shackle), legs), -hole);
        }
        case Id.Trophy:
        {
            float bowl = Max(Circle(x, y, .5f, .2f, .3f), .14f - y);
            float rim = Box(x, y, .5f, .14f, .3f, .04f, .02f);
            float handles = Min(Ringd(x, y, .2f, .3f, .1f, .035f), Ringd(x, y, .8f, .3f, .1f, .035f));
            float stem = Box(x, y, .5f, .62f, .055f, .14f, 0);
            float foot = Box(x, y, .5f, .84f, .24f, .07f, .03f);
            return Min(Min(Min(bowl, rim), Min(handles, stem)), foot);
        }
        case Id.Gift:
        {
            float body = Box(x, y, .5f, .66f, .34f, .26f, .04f);
            float lid = Box(x, y, .5f, .36f, .41f, .08f, .03f);
            float bow = Min(Circle(x, y, .37f, .19f, .1f), Circle(x, y, .63f, .19f, .1f));
            float gap = Min(Box(x, y, .5f, .6f, .03f, .5f, 0), Box(x, y, .5f, .47f, .5f, .025f, 0));
            return Max(Min(Min(body, lid), bow), -gap);
        }
        case Id.Wheel:
        {
            float rim = Ringd(x, y, .5f, .5f, .4f, .055f);
            float spokes = 1;
            for (int i = 0; i < 4; i++)
            {
                double a = i * Math.PI / 4;
                float c = (float)Math.Cos(a) * .38f, s = (float)Math.Sin(a) * .38f;
                spokes = Min(spokes, Segment(x, y, .5f - c, .5f - s, .5f + c, .5f + s, .03f));
            }
            return Min(Min(rim, spokes), Circle(x, y, .5f, .5f, .09f));
        }
        case Id.Book:
            return Min(Polygon(x, y, new[] { .07f, .2f, .46f, .28f, .46f, .86f, .07f, .78f }),
                       Polygon(x, y, new[] { .54f, .28f, .93f, .2f, .93f, .78f, .54f, .86f })) - .02f;
        case Id.Arrow:
            return Min(Polygon(x, y, new[] { .5f, .08f, .88f, .5f, .12f, .5f }) - .02f, Box(x, y, .5f, .66f, .13f, .26f, .03f));
        case Id.Home:
        {
            float roof = Polygon(x, y, new[] { .5f, .08f, .94f, .5f, .06f, .5f }) - .02f;
            float body = Box(x, y, .5f, .68f, .3f, .24f, .03f);
            return Max(Min(roof, body), -Box(x, y, .5f, .8f, .085f, .14f, .02f));
        }
        case Id.Replay:
        {
            float ang = (float)Math.Atan2(y - .5f, x - .5f);
            float ring = Max(Ringd(x, y, .5f, .5f, .3f, .065f), (ang > -1.75f && ang < -.45f) ? 1f : -1f);
            float head = Polygon(x, y, new[] { .64f, .08f, .9f, .26f, .6f, .36f }) - .015f;
            return Min(ring, head);
        }
        case Id.Star:
        {
            var p = new float[20];
            for (int i = 0; i < 10; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / 5;
                float r = i % 2 == 0 ? .46f : .2f;
                p[2 * i] = .5f + r * (float)Math.Cos(a); p[2 * i + 1] = .53f + r * (float)Math.Sin(a);
            }
            return Polygon(x, y, p) - .015f;
        }
        case Id.Heart:
            return Min(Min(Circle(x, y, .32f, .36f, .21f), Circle(x, y, .68f, .36f, .21f)),
                       Polygon(x, y, new[] { .13f, .45f, .87f, .45f, .5f, .88f }) - .02f);
        case Id.Chest:
        {
            float lid = Max(Box(x, y, .5f, .36f, .42f, .16f, .12f), y - .44f);
            float body = Box(x, y, .5f, .66f, .42f, .22f, .04f);
            float seam = Box(x, y, .5f, .47f, .5f, .022f, 0);
            float clasp = Box(x, y, .5f, .5f, .07f, .09f, .02f);
            return Min(Max(Min(lid, body), -seam), clasp);
        }
        case Id.Back:
            return Min(Segment(x, y, .66f, .16f, .32f, .5f, .085f), Segment(x, y, .32f, .5f, .66f, .84f, .085f));
        case Id.Next:
            return Min(Segment(x, y, .34f, .16f, .68f, .5f, .085f), Segment(x, y, .68f, .5f, .34f, .84f, .085f));
        case Id.Ring: return Ringd(x, y, .5f, .5f, .42f, .06f);
        case Id.Flame:
        {
            // Teardrop: round base, pointed tip leaning slightly.
            float body = Circle(x, y, .5f, .66f, .3f);
            float tip = Polygon(x, y, new[] { .21f, .62f, .56f, .03f, .79f, .62f });
            return Min(body, tip) - .01f;
        }
        case Id.Turn:
        {
            // Bent arrow: up, round the corner, then right.
            float stem = Segment(x, y, .3f, .9f, .3f, .42f, .085f);
            float elbow = Max(Ringd(x, y, .54f, .42f, .24f, .085f), (x > .54f || y > .42f) ? 1f : -1f);
            float bar = Segment(x, y, .54f, .18f, .64f, .18f, .085f);
            float head = Polygon(x, y, new[] { .6f, .0f, .95f, .18f, .6f, .36f }) - .01f;
            return Min(Min(stem, elbow), Min(bar, head));
        }
        }
        return 1;
    }

    static float Paw(float x, float y, float cx, float cy, float s)
    {
        float lx = (x - cx) / s + .5f, ly = (y - cy) / s + .5f;
        float pad = Min(Circle(lx, ly, .5f, .66f, .19f), Box(lx, ly, .5f, .72f, .21f, .11f, .1f));
        float toes = Min(Min(Circle(lx, ly, .22f, .41f, .09f), Circle(lx, ly, .39f, .25f, .095f)),
                         Min(Circle(lx, ly, .61f, .25f, .095f), Circle(lx, ly, .78f, .41f, .09f)));
        return Min(pad, toes) * s;
    }
    static float Min(float a, float b) => a < b ? a : b;
    static float Max(float a, float b) => a > b ? a : b;
    static float Circle(float x, float y, float cx, float cy, float r) => (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
    static float Ringd(float x, float y, float cx, float cy, float r, float w) => Math.Abs(Circle(x, y, cx, cy, r)) - w;
    static float Box(float x, float y, float cx, float cy, float hx, float hy, float round)
    {
        float qx = Math.Abs(x - cx) - hx + round, qy = Math.Abs(y - cy) - hy + round;
        float ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
        return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - round;
    }
    static float Segment(float x, float y, float ax, float ay, float bx, float by, float r)
    {
        float px = x - ax, py = y - ay, dx = bx - ax, dy = by - ay;
        float h = Math.Max(0, Math.Min(1, (px * dx + py * dy) / (dx * dx + dy * dy)));
        float ex = px - dx * h, ey = py - dy * h;
        return (float)Math.Sqrt(ex * ex + ey * ey) - r;
    }
    // Signed distance to a simple polygon given as x0,y0,x1,y1,...
    static float Polygon(float x, float y, float[] v)
    {
        int n = v.Length / 2;
        float d = float.MaxValue, s = 1;
        for (int i = 0, j = n - 1; i < n; j = i, i++)
        {
            float vix = v[2 * i], viy = v[2 * i + 1], vjx = v[2 * j], vjy = v[2 * j + 1];
            float ex = vjx - vix, ey = vjy - viy, wx = x - vix, wy = y - viy;
            float h = Math.Max(0, Math.Min(1, (wx * ex + wy * ey) / (ex * ex + ey * ey)));
            float bx = wx - ex * h, by = wy - ey * h;
            d = Math.Min(d, bx * bx + by * by);
            bool c1 = y >= viy, c2 = y < vjy, c3 = ex * wy > ey * wx;
            if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
        }
        return s * (float)Math.Sqrt(d);
    }
}
}
