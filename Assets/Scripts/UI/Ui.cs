using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
// Shared immediate-mode drawing kit: palette, styles and the 390-unit portrait layout.
sealed class Ui
{
    public static readonly Color Dark = new Color(.024f, .053f, .05f, .97f);
    public static readonly Color Mint = new Color(.59f, .91f, .78f);
    public static readonly Color Honey = new Color(1, .75f, .26f);
    public static readonly Color Night = new Color(.035f, .09f, .074f, .94f);
    static readonly Color Idle = new Color(.13f, .23f, .2f, .96f);
    GUIStyle caption, copy, button;
    Texture2D fade;

    // Maps the safe area to a 390-wide virtual canvas and returns its height.
    public float Begin()
    {
        if (copy == null)
        {
            copy = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, padding = new RectOffset() };
            caption = new GUIStyle(copy);
            button = new GUIStyle(GUIStyle.none);
        }
        var safe = Screen.safeArea;
        float scale = Min(safe.width / 390, safe.height / 620);
        GUI.matrix =
            Matrix4x4.TRS(new Vector3(safe.x + (safe.width - 390 * scale) / 2, Screen.height - safe.yMax, 0),
                          Quaternion.identity, Vector3.one * scale);
        return safe.height / scale;
    }
    public void Panel(float x, float y, float w, float h, Color c)
    {
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, c, 0, Min(13, h * .2f));
        GUI.color = Color.white;
    }
    public void Text(string s, float x, float y, float w, float h, int size, Color c,
                     TextAnchor align = TextAnchor.MiddleCenter)
    {
        var st = size >= 24 ? caption : copy;
        st.fontSize = size;
        st.alignment = align;
        st.normal.textColor = c;
        GUI.Label(new Rect(x, y, w, h), s, st);
    }
    public bool Btn(string s, float x, float y, float w, float h, bool hot = false)
    {
        Panel(x, y, w, h, hot ? Honey : Idle);
        Text(s, x, y, w, h, 15, hot ? Dark : Color.white);
        return GUI.Button(new Rect(x, y, w, h), GUIContent.none, button);
    }
    // Dark gradient behind the title on the home screen.
    public void Backdrop()
    {
        if (!fade)
        {
            fade = new Texture2D(1, 64, TextureFormat.RGBA32, false);
            for (int i = 0; i < 64; i++) fade.SetPixel(0, i, new Color(.012f, .045f, .039f, Pow(i / 63f, 1.6f) * .95f));
            fade.wrapMode = TextureWrapMode.Clamp; fade.Apply();
        }
        GUI.DrawTexture(new Rect(-400, -80, 1190, 287), fade);
    }
    public void Dispose()
    {
        if (fade) Object.Destroy(fade);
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
