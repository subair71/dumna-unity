using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
// Shared immediate-mode drawing kit: palette, fonts, icons, buttons and the 390-unit portrait layout.
sealed class Ui
{
    public static readonly Color Dark = new Color(.024f, .053f, .05f, .97f);
    public static readonly Color Mint = new Color(.62f, .93f, .81f);
    public static readonly Color Honey = new Color(1, .75f, .26f);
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

    GUIStyle display, copy, button;
    Texture2D fade, sheen, rise;
    // True while the frosted backdrop is drawn; glass is lighter over blur and darker over the live scene.
    public bool frosted;
    readonly Texture2D[] icons = new Texture2D[IconArt.Count];
    AudioSource clicks;
    AudioClip tick;
    float scale = 1, left, top;
    // Screen transition: 0..1 opacity and a downward offset that settles to zero.
    public float alpha = 1;
    public bool sound = true;
    public float Scale => scale;

    // Maps the safe area to a 390-wide virtual canvas and returns its height.
    public float Begin(float slide = 0)
    {
        if (copy == null)
        {
            copy = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, padding = new RectOffset() };
            display = new GUIStyle(copy) { fontStyle = FontStyle.Normal };
            var font = Resources.Load<Font>("UI/LilitaOne");
            if (font) display.font = font; else display.fontStyle = FontStyle.Bold;
            button = new GUIStyle(GUIStyle.none);
        }
        var safe = Screen.safeArea;
        scale = Min(safe.width / 390, safe.height / 620);
        left = safe.x + (safe.width - 390 * scale) / 2;
        top = Screen.height - safe.yMax;
        GUI.matrix = Matrix4x4.TRS(new Vector3(left, top + slide * scale, 0), Quaternion.identity, Vector3.one * scale);
        return safe.height / scale;
    }
    // Converts a Camera.WorldToScreenPoint result into canvas units.
    public Vector2 FromScreen(Vector3 p) => new Vector2((p.x - left) / scale, (Screen.height - p.y - top) / scale);

    Color Fade(Color c) { c.a *= alpha; return c; }
    public void Panel(float x, float y, float w, float h, Color c, float radius = -1)
    {
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Fade(c), 0,
                        radius < 0 ? Min(13, h * .2f) : radius);
    }
    public void Outline(float x, float y, float w, float h, Color c, float radius, float width = 1.4f)
    {
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, Fade(c), width, radius);
    }
    // Glass card: soft shadow, translucent fill, a sheen across the top and a bright hairline edge.
    public void Glass(float x, float y, float w, float h, float radius = 22)
    {
        Panel(x, y + 6, w, h, new Color(0, 0, 0, frosted ? .18f : .3f), radius);
        Panel(x, y, w, h, frosted ? new Color(.85f, 1, .95f, .13f) : new Color(.02f, .07f, .06f, .58f), radius);
        Sheen(x, y, w, Min(h * .45f, 120), radius, frosted ? .16f : .09f);
        Outline(x, y, w, h, new Color(1, 1, 1, frosted ? .32f : .2f), radius);
    }
    // Recessed glass row inside a card.
    public void Inset(float x, float y, float w, float h, float radius = 14)
    {
        Panel(x, y, w, h, new Color(0, 0, 0, frosted ? .16f : .32f), radius);
        Outline(x, y, w, h, new Color(1, 1, 1, .1f), radius, 1);
    }
    void Sheen(float x, float y, float w, float h, float radius, float strength)
    {
        if (!sheen)
        {
            sheen = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            // Rows start at the bottom: brightest at the top edge, gone by the bottom of the band.
            for (int i = 0; i < 32; i++) sheen.SetPixel(0, i, new Color(1, 1, 1, Pow(i / 31f, 2.2f)));
            sheen.Apply();
        }
        GUI.DrawTexture(new Rect(x, y, w, h), sheen, ScaleMode.StretchToFill, true, 0, Fade(new Color(1, 1, 1, strength)), 0, radius);
    }
    public void Text(string s, float x, float y, float w, float h, int size, Color c,
                     TextAnchor align = TextAnchor.MiddleCenter, bool big = false)
    {
        var st = big || size >= 18 ? display : copy;
        st.fontSize = Max(MinText, size);
        st.alignment = align;
        st.normal.textColor = Fade(c);
        GUI.Label(new Rect(x, y, w, h), s, st);
    }
    // Text with a soft drop shadow, readable over the 3D scene without a backing panel.
    public void Shadowed(string s, float x, float y, float w, float h, int size, Color c,
                         TextAnchor align = TextAnchor.MiddleCenter)
    {
        float d = Max(1.2f, size * .07f);
        Text(s, x + d, y + d * 1.3f, w, h, size, Ink, align, true);
        Text(s, x, y, w, h, size, c, align, true);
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
    public void Icon(IconArt.Id id, float x, float y, float size, Color c)
    {
        GUI.color = Fade(c);
        GUI.DrawTexture(new Rect(x, y, size, size), Icon(id));
        GUI.color = Color.white;
    }
    // Horizontally mirrored icon, e.g. a left-turn arrow from the right-turn one.
    public void Mirrored(IconArt.Id id, float x, float y, float size, Color c)
    {
        GUI.color = Fade(c);
        GUI.DrawTextureWithTexCoords(new Rect(x, y, size, size), Icon(id), new Rect(1, 0, -1, 1));
        GUI.color = Color.white;
    }
    public void Coin(float x, float y, float size)
    {
        Icon(IconArt.Id.Coin, x, y, size, Honey);
        Icon(IconArt.Id.CoinMark, x, y, size, new Color(.62f, .38f, .05f));
    }
    // Coin icon followed by an amount.
    public void Coins(int amount, float x, float y, float h, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft)
    {
        Coin(x, y + (h - size * 1.25f) / 2, size * 1.25f);
        Text(amount.ToString(), x + size * 1.45f, y, 200, h, size, c, align, true);
    }
    // Button face: solid honey for the main action, glass for everything else.
    void Face(float x, float y, float w, float h, float radius, bool hot, bool held)
    {
        Panel(x, y + 3, w, h, new Color(0, 0, 0, hot ? .35f : .22f), radius);
        if (hot)
        {
            Panel(x, y, w, h, held ? Color.Lerp(Honey, Color.black, .18f) : Honey, radius);
            Sheen(x, y, w, h * .5f, radius, .35f);
            return;
        }
        Panel(x, y, w, h, frosted ? new Color(1, 1, 1, held ? .2f : .1f) : held ? Dark : Idle, radius);
        Outline(x, y, w, h, new Color(1, 1, 1, frosted ? .26f : .14f), radius, 1.2f);
    }
    bool Held(Rect r) => Input.GetMouseButton(0) && r.Contains(Event.current.mousePosition);
    bool Hit(Rect r)
    {
        bool hit = GUI.Button(r, GUIContent.none, button);
        if (hit) Click();
        return hit;
    }
    public bool Btn(string s, float x, float y, float w, float h, bool hot = false)
    {
        var r = new Rect(x, y, w, h);
        bool held = Held(r);
        float inset = held ? 2 : 0;
        Face(x + inset, y + inset, w - 2 * inset, h - 2 * inset, Min(13, h * .28f), hot, held);
        Text(s, x, y + inset, w, h, h >= 52 ? 19 : 15, hot ? Dark : Color.white, TextAnchor.MiddleCenter, true);
        return Hit(r);
    }
    // Two-line selector keeps the setting name visible as its value cycles.
    public bool Choice(string setting, string value, float x, float y, float w)
    {
        var r = new Rect(x, y, w, 50);
        bool held = Held(r);
        float shift = held ? 2 : 0;
        Face(x, y + shift, w, 50 - shift, 12, false, held);
        Text(setting, x + 13, y + 4 + shift, w - 42, 18, 13, Mint, TextAnchor.MiddleLeft);
        Text(value, x + 13, y + 20 + shift, w - 42, 25, 18, Color.white, TextAnchor.MiddleLeft, true);
        Icon(IconArt.Id.Next, x + w - 29, y + 17 + shift, 17, Mint);
        return Hit(r);
    }
    // Large call-to-action with an icon before the label.
    public bool Action(IconArt.Id id, string s, float x, float y, float w, float h, bool hot = true)
    {
        var r = new Rect(x, y, w, h);
        bool held = Held(r);
        float inset = held ? 3 : 0;
        Color ink = hot ? Dark : Color.white;
        Face(x + inset, y + inset, w - 2 * inset, h - 2 * inset, h * .3f, hot, held);
        float icon = h * .42f;
        int size = (int)(h * .36f);
        display.fontSize = size;
        float width = display.CalcSize(new GUIContent(s)).x, start = x + (w - icon - 10 - width) / 2;
        if (id == IconArt.Id.Coin)
        {
            Icon(IconArt.Id.Coin, start, y + (h - icon) / 2 + inset, icon, hot ? Dark : Honey);
            Icon(IconArt.Id.CoinMark, start, y + (h - icon) / 2 + inset, icon, hot ? Honey : new Color(.62f, .38f, .05f));
        }
        else Icon(id, start, y + (h - icon) / 2 + inset, icon, ink);
        Text(s, start + icon + 10, y + inset, width + 20, h, size, ink, TextAnchor.MiddleLeft, true);
        return Hit(r);
    }
    // Round icon button, optionally with a label underneath and a notification dot.
    public bool IconBtn(IconArt.Id id, float x, float y, float size, Color tint, string label = null, bool dot = false, bool plate = true)
    {
        var r = new Rect(x, y, size, size + (label != null ? 18 : 0));
        bool held = Held(r);
        float s = held ? size * .92f : size, o = (size - s) / 2;
        if (plate)
        {
            Panel(x + o, y + o, s, s, frosted ? new Color(1, 1, 1, held ? .2f : .1f) : held ? Dark : new Color(.02f, .07f, .06f, .62f), s / 2);
            Outline(x + o, y + o, s, s, new Color(1, 1, 1, .22f), s / 2, 1.2f);
        }
        float icon = s * .56f;
        Icon(id, x + (size - icon) / 2, y + (size - icon) / 2, icon, tint);
        if (dot) { Panel(x + size * .74f, y + size * .04f, 12, 12, Ruby, 6); }
        if (label != null) Text(label, x - 20, y + size + 1, size + 40, 18, 13, Color.white);
        return Hit(r);
    }
    // Thin progress bar.
    public void Bar(float x, float y, float w, float h, float fill, Color c)
    {
        Panel(x, y, w, h, new Color(.15f, .26f, .23f, .9f), h / 2);
        if (fill > 0) Panel(x, y, w * Clamp01(fill), h, c, h / 2);
    }
    // Vertical glow, strongest at the bottom edge: heat haze and fire light.
    public void Rise(float x, float y, float w, float h, Color c)
    {
        if (!rise)
        {
            rise = new Texture2D(1, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < 32; i++) rise.SetPixel(0, i, new Color(1, 1, 1, Pow(1 - i / 31f, 1.8f)));
            rise.Apply();
        }
        GUI.color = Fade(c);
        GUI.DrawTexture(new Rect(x, y, w, h), rise);
        GUI.color = Color.white;
    }
    // Dark gradient behind the top of a screen.
    public void Backdrop(float height = 287)
    {
        if (!fade)
        {
            fade = new Texture2D(1, 64, TextureFormat.RGBA32, false);
            for (int i = 0; i < 64; i++) fade.SetPixel(0, i, new Color(.012f, .045f, .039f, Pow(i / 63f, 1.6f) * .95f));
            fade.wrapMode = TextureWrapMode.Clamp; fade.Apply();
        }
        GUI.color = Fade(Color.white);
        GUI.DrawTexture(new Rect(-400, -80, 1190, height), fade);
        GUI.color = Color.white;
    }
    // Short procedural tick for button presses; ignores the gameplay audio pause.
    public void InitAudio()
    {
        var data = new float[660];
        var rng = new System.Random(5);
        float low = 0;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)data.Length;
            low += .35f * ((float)rng.NextDouble() * 2 - 1 - low);
            data[i] = (.55f * Sin(i * .19f) + .45f * low) * Pow(1 - t, 3) * .6f;
        }
        tick = AudioClip.Create("UI tick", data.Length, 1, 22050, false);
        tick.SetData(data, 0);
        clicks = new GameObject("UI audio").AddComponent<AudioSource>();
        clicks.spatialBlend = 0; clicks.ignoreListenerPause = true; clicks.playOnAwake = false;
    }
    void Click()
    {
        if (sound && clicks) clicks.PlayOneShot(tick, .5f);
    }
    public void Dispose()
    {
        if (fade) Object.Destroy(fade);
        if (sheen) Object.Destroy(sheen);
        if (rise) Object.Destroy(rise);
        foreach (var t in icons) if (t) Object.Destroy(t);
        if (tick) Object.Destroy(tick);
    }
}
// OnGUI runs at least twice per frame; text is rebuilt only when its number changes.
sealed class Label
{
    int key = int.MinValue;
    public string text = "";
    public bool Stale(int value) { if (value == key) return false; key = value; return true; }
}
}
