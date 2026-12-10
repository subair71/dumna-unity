using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
// One drawing operation on the 390-unit portrait canvas. Screens record these once per frame;
// Surface turns them into pooled UI Toolkit elements and only touches styles that changed.
enum OpKind : byte { Box, Image, Shadow, Text, Field }
struct Op
{
    public OpKind kind;
    public Rect r;
    public Color color;
    // Box: corner radius and, when border > 0, an outline of that width instead of a fill.
    // Shadow: radius is the blur size around r.
    public float radius, border, angle, size;
    public Vector2 pivot;
    public Texture tex;
    public bool mirror, display, password, wrap;
    public string text, key;
    public TextAnchor align;
    // Text: drop shadow and outline. shade.a == 0 means none.
    public Color shade, edge;
    public float lift, edgeWidth;
    public int max;
}

// Shared drawing kit: palette, fonts, icons, buttons and the 390-unit portrait layout.
// Views call it like an immediate-mode API; it records Ops and reads the pointer once per frame.
sealed class Ui
{
    public static readonly Color Dark = new Color(.024f, .053f, .05f, .97f);
    public static readonly Color Mint = new Color(.62f, .93f, .81f);
    public static readonly Color Honey = new Color(1, .75f, .26f);
    public static readonly Color Ember = new Color(.86f, .47f, .09f);
    public static readonly Color Night = new Color(.035f, .09f, .074f, .94f);
    public static readonly Color Danger = new Color(1, .42f, .3f);
    public static readonly Color Jade = new Color(.3f, .86f, .55f);
    public static readonly Color Ruby = new Color(.95f, .3f, .32f);
    public static readonly Color Violet = new Color(.72f, .5f, 1);
    public static readonly Color Ink = new Color(0, 0, 0, .55f);
    // One accent per jungle, in Trail.Areas order.
    public static readonly Color[] Jungle = {
        new Color(.22f, .64f, .72f), new Color(.55f, .76f, .26f), new Color(.2f, .62f, .52f), new Color(.64f, .44f, .92f)
    };
    static readonly Color Idle = new Color(.08f, .17f, .14f, .8f);
    const int MinText = 13;

    // Advance widths per em for ASCII 32..126, so labels can be centred beside icons without a layout pass.
    static readonly float[] DisplayAdvance = {
        .188f,.287f,.46f,.833f,.531f,.798f,.667f,.301f,.43f,.422f,.557f,.602f,.305f,.525f,.229f,.573f,.639f,.406f,.525f,.528f,.598f,.524f,.575f,.5f,.57f,.565f,.277f,.277f,.484f,.58f,.45f,.584f,.867f,.655f,.594f,.561f,.616f,.493f,.472f,.621f,.644f,.429f,.462f,.62f,.435f,.907f,.648f,.696f,.57f,.706f,.59f,.531f,.502f,.628f,.661f,.953f,.683f,.615f,.563f,.385f,.587f,.385f,.687f,.636f,.35f,.517f,.52f,.424f,.565f,.486f,.375f,.516f,.501f,.273f,.271f,.531f,.272f,.788f,.551f,.513f,.555f,.511f,.396f,.45f,.368f,.544f,.521f,.752f,.557f,.537f,.454f,.362f,.628f,.362f,.459f };

    public readonly List<Op> ops = new List<Op>(256);
    Texture2D fade, sheen, rise, glow;
    // True while the frosted backdrop is drawn; glass is lighter over blur and darker over the live scene.
    public bool frosted;
    readonly Texture2D[] icons = new Texture2D[IconArt.Count];
    AudioSource clicks;
    AudioClip tick, pop;
    float scale = 1, left, top, height = 620, slide;
    // Local opacity for a group of ops, e.g. a fading milestone. Screen transitions fade the whole canvas instead.
    public float alpha = 1;
    public bool sound = true, steady;
    public float Scale => scale;
    public float Left => left;
    public float Top => top;
    public float Height => height;

    // Pointer state in canvas units, read once per frame.
    Vector2 pointer, pressedAt, releasedAt;
    bool down, released, consumed;
    // Press springs for buttons, keyed by their rectangle.
    struct Spring { public float p, v; public int frame; }
    readonly Dictionary<int, Spring> springs = new Dictionary<int, Spring>();
    // Text typed into fields since the last frame, by field key.
    public readonly Dictionary<string, string> edits = new Dictionary<string, string>();
    float angle;
    Vector2 pivot;
    int frame;

    // Maps the safe area to a 390-wide virtual canvas, reads the pointer and returns the canvas height.
    public float Begin(float offset = 0)
    {
        ops.Clear();
        frame++;
        angle = 0;
        alpha = 1;
        var safe = Screen.safeArea;
        scale = Max(.01f, Min(safe.width / 390, safe.height / 620));
        left = safe.x + (safe.width - 390 * scale) / 2;
        top = Screen.height - safe.yMax;
        height = safe.height / scale;
        slide = offset;
        var m = Input.mousePosition;
        pointer = new Vector2((m.x - left) / scale, (Screen.height - m.y - top) / scale - slide);
        if (Input.GetMouseButtonDown(0)) pressedAt = pointer;
        down = Input.GetMouseButton(0);
        released = Input.GetMouseButtonUp(0);
        if (released) releasedAt = pointer;
        consumed = false;
        return height;
    }
    public float Slide => slide;
    // Converts a Camera.WorldToScreenPoint result into canvas units.
    public Vector2 FromScreen(Vector3 p) => new Vector2((p.x - left) / scale, (Screen.height - p.y - top) / scale - slide);

    // Rotates every op recorded until Unrotate around a canvas point, in degrees clockwise.
    public void Rotate(float degrees, Vector2 around) { angle = degrees; pivot = around; }
    public void Unrotate() { angle = 0; }

    Color Fade(Color c) { c.a *= alpha; return c; }
    void Add(Op op)
    {
        op.angle = angle;
        op.pivot = pivot;
        ops.Add(op);
    }
    public void Panel(float x, float y, float w, float h, Color c, float radius = -1)
    {
        if (c.a <= 0 || w <= 0 || h <= 0) return;
        Add(new Op { kind = OpKind.Box, r = new Rect(x, y, w, h), color = Fade(c), radius = radius < 0 ? Min(13, h * .2f) : radius });
    }
    public void Outline(float x, float y, float w, float h, Color c, float radius, float width = 1.4f)
    {
        Add(new Op { kind = OpKind.Box, r = new Rect(x, y, w, h), color = Fade(c), radius = radius, border = width });
    }
    // Soft blurred shadow under a rounded rectangle.
    public void Shadow(float x, float y, float w, float h, float radius, float blur, Color c)
    {
        Add(new Op { kind = OpKind.Shadow, r = new Rect(x, y, w, h), color = Fade(c), radius = blur, border = radius });
    }
    public void Image(Texture t, float x, float y, float w, float h, Color tint, float radius = 0, bool mirror = false)
    {
        if (!t) return;
        Add(new Op { kind = OpKind.Image, r = new Rect(x, y, w, h), tex = t, color = Fade(tint), radius = radius, mirror = mirror });
    }
    // Covers the whole screen, outside the safe area too.
    public void FullScreen(Texture t, Color tint)
    {
        var r = new Rect(-left / scale - 2, -top / scale - slide - 2, Screen.width / scale + 4, Screen.height / scale + 4);
        if (t) Add(new Op { kind = OpKind.Image, r = r, tex = t, color = tint });
        else Add(new Op { kind = OpKind.Box, r = r, color = tint });
    }
    // Glass card: soft shadow, translucent fill, a sheen across the top and a bright hairline edge.
    public void Glass(float x, float y, float w, float h, float radius = 22)
    {
        Shadow(x, y + 8, w, h, radius, Min(20, h * .3f), new Color(0, 0, 0, frosted ? .22f : .3f));
        Panel(x, y, w, h, frosted ? new Color(.85f, 1, .95f, .13f) : new Color(.02f, .07f, .06f, .6f), radius);
        Sheen(x, y, w, Min(h * .45f, 120), radius, frosted ? .16f : .09f);
        Outline(x, y, w, h, new Color(1, 1, 1, frosted ? .32f : .2f), radius);
        // A brighter hairline only along the top edge catches the light.
        Panel(x + radius, y, w - 2 * radius, 1.2f, new Color(1, 1, 1, frosted ? .35f : .22f), 0);
    }
    // Recessed glass row inside a card.
    public void Inset(float x, float y, float w, float h, float radius = 14)
    {
        Panel(x, y, w, h, new Color(0, 0, 0, frosted ? .16f : .32f), radius);
        Panel(x + 1, y + 1, w - 2, 3, new Color(0, 0, 0, .16f), radius);
        Outline(x, y, w, h, new Color(1, 1, 1, .1f), radius, 1);
    }
    Texture2D Ramp(ref Texture2D t, System.Func<float, float> a)
    {
        if (t) return t;
        t = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        // Rows start at the bottom: i / 31 is the height from the bottom edge.
        for (int i = 0; i < 32; i++) t.SetPixel(0, i, new Color(1, 1, 1, a(i / 31f)));
        t.Apply();
        return t;
    }
    void Sheen(float x, float y, float w, float h, float radius, float strength)
    {
        Image(Ramp(ref sheen, v => Pow(v, 2.2f)), x, y, w, h, new Color(1, 1, 1, strength), radius);
    }
    public void Text(string s, float x, float y, float w, float h, float size, Color c,
                     TextAnchor align = TextAnchor.MiddleCenter, bool big = false)
    {
        if (string.IsNullOrEmpty(s) || c.a * alpha <= 0) return;
        Add(new Op { kind = OpKind.Text, r = new Rect(x, y, w, h), text = s, size = Max(MinText, size), color = Fade(c),
                     align = align, display = big || size >= 18, wrap = true });
    }
    // Display text with a soft drop shadow and a thin dark outline, readable over the 3D scene without a panel.
    public void Shadowed(string s, float x, float y, float w, float h, float size, Color c,
                         TextAnchor align = TextAnchor.MiddleCenter)
    {
        if (string.IsNullOrEmpty(s) || c.a * alpha <= 0) return;
        Add(new Op { kind = OpKind.Text, r = new Rect(x, y, w, h), text = s, size = Max(MinText, size), color = Fade(c),
                     align = align, display = true, shade = Fade(new Color(0, 0, 0, .6f)), lift = Max(1.5f, size * .07f),
                     edge = Fade(new Color(.05f, .03f, 0, .55f)), edgeWidth = Clamp(size * .035f, 1, 2.5f) });
    }
    // Width of a display label in canvas units.
    public static float Measure(string s, float size)
    {
        float w = 0;
        foreach (char ch in s) w += ch >= 32 && ch < 127 ? DisplayAdvance[ch - 32] : .6f;
        return w * size;
    }
    public Texture2D Icon(IconArt.Id id)
    {
        var t = icons[(int)id];
        if (t) return t;
        int n = IconArt.Size;
        var a = IconArt.Alpha(id);
        var px = new Color32[n * n];
        // Texture rows start at the bottom.
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                px[(n - 1 - y) * n + x] = new Color32(255, 255, 255, a[y * n + x]);
        t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        t.SetPixels32(px); t.Apply(true, true);
        icons[(int)id] = t;
        return t;
    }
    // Gems: a turned square with a bright facet, drawn from panels so no new icon art is needed.
    public static readonly Color GemColor = new Color(.25f, .92f, 1f);
    public void Gem(float cx, float cy, float size)
    {
        Rotate(45, new Vector2(cx, cy));
        Panel(cx - size * .36f, cy - size * .36f, size * .72f, size * .72f, GemColor, size * .08f);
        Panel(cx - size * .3f, cy - size * .3f, size * .3f, size * .3f, new Color(1, 1, 1, .55f), size * .05f);
        Unrotate();
    }
    public void Icon(IconArt.Id id, float x, float y, float size, Color c) => Image(Icon(id), x, y, size, size, c);
    // Horizontally mirrored icon, e.g. a left-turn arrow from the right-turn one.
    public void Mirrored(IconArt.Id id, float x, float y, float size, Color c) => Image(Icon(id), x, y, size, size, c, 0, true);
    public void Coin(float x, float y, float size)
    {
        Icon(IconArt.Id.Coin, x, y, size, Honey);
        Icon(IconArt.Id.CoinMark, x, y, size, new Color(.62f, .38f, .05f));
    }
    // Coin icon followed by an amount.
    public void Coins(int amount, float x, float y, float h, float size, Color c, TextAnchor align = TextAnchor.MiddleLeft)
    {
        Coin(x, y + (h - size * 1.25f) / 2, size * 1.25f);
        Text(amount.ToString(), x + size * 1.45f, y, 200, h, size, c, align, true);
    }
    // Radial glow for bursts and highlights.
    public void Glow(float cx, float cy, float radius, Color c)
    {
        if (!glow)
        {
            const int n = 64;
            glow = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float dx = (i + .5f) / n * 2 - 1, dy = (j + .5f) / n * 2 - 1, d = Clamp01(Sqrt(dx * dx + dy * dy));
                    px[j * n + i] = new Color32(255, 255, 255, (byte)(255 * Pow(1 - d, 2.4f)));
                }
            glow.SetPixels32(px); glow.Apply();
        }
        Image(glow, cx - radius, cy - radius, radius * 2, radius * 2, c);
    }

    // ---- Buttons ----
    // Press depth 0..1 for the button at r: settles quickly when held and springs back with a little overshoot.
    float Press(Rect r, bool held)
    {
        int key = ((int)(r.x * 4) * 73856093) ^ ((int)(r.y * 4) * 19349663) ^ ((int)(r.width * 4) * 83492791) ^ (int)(r.height * 4);
        springs.TryGetValue(key, out var s);
        if (s.frame != frame - 1 && s.frame != frame) s = default;
        float dt = Min(Time.unscaledDeltaTime, .05f);
        if (steady) s.p = held ? 1 : 0;
        else if (held) { s.p = Lerp(s.p, 1, 1 - Exp(-45 * dt)); s.v = 0; }
        else
        {
            s.v += (-s.p * 520 - s.v * 20) * dt;
            s.p += s.v * dt;
            if (Abs(s.p) < .002f && Abs(s.v) < .02f) s.p = s.v = 0;
        }
        s.frame = frame;
        springs[key] = s;
        return s.p;
    }
    // Shrinks a rectangle toward its centre.
    static Rect Squeeze(Rect r, float k) =>
        new Rect(r.center.x - r.width * k / 2, r.center.y - r.height * k / 2, r.width * k, r.height * k);
    // Candy button: a darker lip underneath, a face that sinks onto it when pressed and a sheen on top.
    void Face(Rect r, float radius, bool hot, float p)
    {
        const float depth = 4;
        float sink = depth * Clamp01(p);
        Shadow(r.x, r.y + 5, r.width, r.height - 2, radius, 9, new Color(0, 0, 0, hot ? .38f : .22f));
        if (hot)
        {
            Panel(r.x, r.y + depth, r.width, r.height - depth, Ember, radius);
            Panel(r.x, r.y + sink, r.width, r.height - depth, Color.Lerp(Honey, new Color(1, .86f, .45f), .18f * (1 - p)), radius);
            Image(Ramp(ref rise, v => Pow(1 - v, 1.8f)), r.x, r.y + sink + (r.height - depth) * .45f, r.width, (r.height - depth) * .55f,
                  new Color(.8f, .4f, 0, .28f), radius);
            Sheen(r.x + 2, r.y + sink + 1, r.width - 4, (r.height - depth) * .48f, radius - 2, .42f);
            return;
        }
        Panel(r.x, r.y + depth, r.width, r.height - depth, frosted ? new Color(0, 0, 0, .22f) : new Color(.01f, .03f, .025f, .85f), radius);
        Panel(r.x, r.y + sink, r.width, r.height - depth, frosted ? new Color(1, 1, 1, .1f + .08f * p) : Color.Lerp(Idle, Dark, p), radius);
        Sheen(r.x + 1, r.y + sink + 1, r.width - 2, (r.height - depth) * .5f, radius - 1, frosted ? .12f : .07f);
        Outline(r.x, r.y + sink, r.width, r.height - depth, new Color(1, 1, 1, frosted ? .26f : .15f), radius, 1.2f);
    }
    bool Held(Rect r) => down && r.Contains(pointer) && r.Contains(pressedAt);
    bool Hit(Rect r)
    {
        if (!released || consumed || !r.Contains(releasedAt) || !r.Contains(pressedAt)) return false;
        consumed = true;
        Click();
        return true;
    }
    public bool Btn(string s, float x, float y, float w, float h, bool hot = false)
    {
        var r = new Rect(x, y, w, h);
        float p = Press(r, Held(r));
        var face = Squeeze(r, 1 - .035f * p);
        Face(face, Min(14, h * .3f), hot, p);
        float size = h >= 52 ? 19 : 15;
        Text(s, face.x, face.y + 4 * Clamp01(p), face.width, face.height - 4, size, hot ? Dark : Color.white, TextAnchor.MiddleCenter, true);
        return Hit(r);
    }
    // Two-line selector keeps the setting name visible as its value cycles.
    public bool Choice(string setting, string value, float x, float y, float w)
    {
        var r = new Rect(x, y, w, 52);
        float p = Press(r, Held(r));
        var f = Squeeze(r, 1 - .03f * p);
        float sink = 4 * Clamp01(p);
        Face(f, 13, false, p);
        Text(setting, f.x + 14, f.y + 4 + sink, f.width - 42, 18, 13, Mint, TextAnchor.MiddleLeft);
        Text(value, f.x + 14, f.y + 19 + sink, f.width - 42, 25, 18, Color.white, TextAnchor.MiddleLeft, true);
        Icon(IconArt.Id.Next, f.xMax - 30, f.y + 15 + sink, 17, Mint);
        return Hit(r);
    }
    // Large call-to-action with an icon before the label.
    public bool Action(IconArt.Id id, string s, float x, float y, float w, float h, bool hot = true)
    {
        var r = new Rect(x, y, w, h);
        float p = Press(r, Held(r));
        var f = Squeeze(r, 1 - .03f * p);
        float sink = 4 * Clamp01(p), face = f.height - 4;
        Color ink = hot ? Dark : Color.white;
        Face(f, h * .3f, hot, p);
        float icon = face * .44f, size = face * .4f;
        float width = Measure(s, size), start = f.x + (f.width - icon - 10 - width) / 2, iy = f.y + sink + (face - icon) / 2;
        if (id == IconArt.Id.Coin)
        {
            Icon(IconArt.Id.Coin, start, iy, icon, hot ? Dark : Honey);
            Icon(IconArt.Id.CoinMark, start, iy, icon, hot ? Honey : new Color(.62f, .38f, .05f));
        }
        else Icon(id, start, iy, icon, ink);
        Text(s, start + icon + 10, f.y + sink, width + 24, face, size, ink, TextAnchor.MiddleLeft, true);
        return Hit(r);
    }
    // Round icon button, optionally with a label underneath and a notification dot.
    public bool IconBtn(IconArt.Id id, float x, float y, float size, Color tint, string label = null, bool dot = false, bool plate = true)
    {
        var r = new Rect(x, y, size, size + (label != null ? 18 : 0));
        float p = Press(r, Held(r));
        float s = size * (1 - .1f * p), o = (size - s) / 2;
        if (plate)
        {
            Shadow(x + o, y + o + 4, s, s, s / 2, 8, new Color(0, 0, 0, .3f));
            Panel(x + o, y + o, s, s, frosted ? new Color(1, 1, 1, .1f + .1f * p) : Color.Lerp(new Color(.02f, .07f, .06f, .66f), Dark, p), s / 2);
            Sheen(x + o + 1, y + o + 1, s - 2, s * .5f, s / 2, .1f);
            Outline(x + o, y + o, s, s, new Color(1, 1, 1, .22f), s / 2, 1.2f);
        }
        float icon = s * .56f;
        Icon(id, x + (size - icon) / 2, y + (size - icon) / 2, icon, tint);
        if (dot)
        {
            float beat = steady ? 0 : .5f + .5f * Sin(Time.unscaledTime * 5);
            Glow(x + size * .8f, y + size * .1f + 6, 12 + 4 * beat, new Color(Ruby.r, Ruby.g, Ruby.b, .45f));
            Panel(x + size * .74f, y + size * .04f, 12, 12, Ruby, 6);
            Outline(x + size * .74f, y + size * .04f, 12, 12, new Color(1, 1, 1, .7f), 6, 1.2f);
        }
        if (label != null) Text(label, x - 20, y + size + 1, size + 40, 18, 13, Color.white);
        return Hit(r);
    }
    // Text input; returns the current value. The key identifies the field across frames.
    public string Field(string key, string value, float x, float y, float w, float h, int max, bool password = false)
    {
        if (edits.TryGetValue(key, out var typed)) { value = typed; edits.Remove(key); }
        Inset(x, y, w, h, 10);
        Add(new Op { kind = OpKind.Field, r = new Rect(x + 6, y, w - 12, h), key = key, text = value ?? "", max = max, password = password,
                     size = 15, color = Fade(Color.white) });
        return value ?? "";
    }
    // Rounded progress bar with a lighter top half.
    public void Bar(float x, float y, float w, float h, float fill, Color c)
    {
        Panel(x, y, w, h, new Color(.07f, .14f, .12f, .9f), h / 2);
        if (fill <= 0) return;
        float f = Max(h, w * Clamp01(fill));
        Panel(x, y, f, h, c, h / 2);
        if (h >= 5) Panel(x + 1, y + 1, f - 2, h * .4f, new Color(1, 1, 1, .28f), h / 2);
    }
    // Vertical glow, strongest at the bottom edge: heat haze and fire light.
    public void Rise(float x, float y, float w, float h, Color c) => Image(Ramp(ref rise, v => Pow(1 - v, 1.8f)), x, y, w, h, c);
    // Dark gradient behind the top of a screen.
    public void Backdrop(float height = 287)
    {
        Image(Ramp(ref fade, v => Pow(v, 1.6f) * .95f), -400, -80, 1190, height, new Color(.012f, .045f, .039f));
    }
    // Short procedural tick for button presses and a softer pop for rewards; both ignore the gameplay audio pause.
    public void InitAudio()
    {
        tick = Synth("UI tick", 660, (i, t, low) => (.55f * Sin(i * .19f) + .45f * low) * Pow(1 - t, 3) * .6f);
        pop = Synth("UI pop", 2400, (i, t, low) => Sin(i * (.09f + .07f * t)) * Pow(1 - t, 2.4f) * Min(1, t * 40) * .5f);
        clicks = new GameObject("UI audio").AddComponent<AudioSource>();
        clicks.spatialBlend = 0; clicks.ignoreListenerPause = true; clicks.playOnAwake = false;
    }
    static AudioClip Synth(string name, int n, System.Func<int, float, float, float> wave)
    {
        var data = new float[n];
        var rng = new System.Random(5);
        float low = 0;
        for (int i = 0; i < n; i++)
        {
            low += .35f * ((float)rng.NextDouble() * 2 - 1 - low);
            data[i] = wave(i, i / (float)n, low);
        }
        var clip = AudioClip.Create(name, n, 1, 22050, false);
        clip.SetData(data, 0);
        return clip;
    }
    void Click()
    {
        if (sound && clicks) clicks.PlayOneShot(tick, .5f);
    }
    // Reward sound for coins landing, chests and claims.
    public void Chime(float volume = .35f)
    {
        if (sound && clicks && pop) clicks.PlayOneShot(pop, volume);
    }
    public void Dispose()
    {
        foreach (var t in new[] { fade, sheen, rise, glow }) if (t) Object.Destroy(t);
        foreach (var t in icons) if (t) Object.Destroy(t);
        if (tick) Object.Destroy(tick);
        if (pop) Object.Destroy(pop);
    }
}
// Screens draw every frame; text is rebuilt only when its number changes.
sealed class Label
{
    int key = int.MinValue;
    public string text = "";
    public bool Stale(int value) { if (value == key) return false; key = value; return true; }
}
}
