using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed class DumnaGame : MonoBehaviour
{
    enum Mode
    {
        Home,
        Run,
        Pause,
        Result,
        Settings
    }
    Mode mode, back;
    Camera eye;
    Bengal cat;
    Trail trail;
    Forest forest;
    Pickups tokens;
    Monsoon clouds;
    float tick, lean, opening;
    int purse, best;
    Vector2 touch;
    bool held, ultra, weather;
    GUIStyle caption, copy, button;
    readonly Color honey = new Color(1, .75f, .26f), night = new Color(.035f, .09f, .074f, .94f);
    void Start()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        eye = new GameObject("Chase camera").AddComponent<Camera>();
        eye.tag = "MainCamera";
        eye.nearClipPlane = .075f;
        eye.farClipPlane = 100;
        eye.clearFlags = CameraClearFlags.Skybox;
        purse = PlayerPrefs.GetInt("wallet");
        best = PlayerPrefs.GetInt("record");
        ultra = PlayerPrefs.GetInt("ultra", 1) == 1;
        weather = PlayerPrefs.GetInt("rain", 1) == 1;
        cat = new Bengal();
        forest = new Forest();
        tokens = new Pickups();
        clouds = new Monsoon();
        ResetTrail();
        mode = Mode.Home;
        RenderFrame();
    }
    void ResetTrail()
    {
        trail = new Trail(Random.Range(1, 999999));
        tick = 0;
        lean = 0;
        opening = 0;
        held = false;
    }
    void Finish()
    {
        purse += trail.paws;
        best = Max(best, (int)trail.distance);
        PlayerPrefs.SetInt("wallet", purse);
        PlayerPrefs.SetInt("record", best);
        PlayerPrefs.Save();
        mode = Mode.Result;
    }
    void OnDestroy()
    {
        clouds?.Restore();
    }
    void OnApplicationPause(bool paused)
    {
        if (paused && mode == Mode.Run)
            mode = Mode.Pause;
        held = false;
    }
    void InputStep()
    {
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            trail.Steer(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            trail.Steer(1);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Space))
            trail.Jump();
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            trail.Slide();
        // Legacy input mirrors the primary touch as a mouse drag on Android.
        if (Input.GetMouseButtonDown(0))
        {
            touch = Input.mousePosition;
            held = touch.y < Screen.safeArea.yMax - Screen.height * .113f;
        }
        if (held)
        {
            Vector2 delta = (Vector2)Input.mousePosition - touch;
            if (delta.magnitude > Min(Screen.width, Screen.height) * .065f)
            {
                held = false;
                if (Abs(delta.x) > Abs(delta.y))
                    trail.Steer(delta.x > 0 ? 1 : -1);
                else if (delta.y > 0)
                    trail.Jump();
                else
                    trail.Slide();
            }
        }
        if (Input.GetMouseButtonUp(0))
            held = false;
    }
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (mode == Mode.Settings)
                mode = back;
            else if (mode == Mode.Run)
                mode = Mode.Pause;
            else if (mode == Mode.Pause)
                mode = Mode.Run;
            else if (mode == Mode.Result)
            {
                ResetTrail();
                mode = Mode.Home;
            }
            return;
        }
        if (mode == Mode.Run)
        {
            InputStep();
            float dt = Min(.09f, Time.deltaTime);
            tick += dt;
            opening = Min(1, opening + dt * .83f);
            while (dt > .00001f && !trail.dead)
            {
                float step = Min(.012f, dt);
                trail.Tick(step);
                dt -= step;
            }
            lean = Lerp(lean, Clamp(trail.target - trail.x, -1, 1), 1 - Exp(-11 * Time.deltaTime));
            if (trail.dead)
                Finish();
        }
        else if (mode == Mode.Home)
        {
            tick += Time.deltaTime;
        }
        else
            return;
        RenderFrame();
    }
    void RenderFrame()
    {
        float d = trail.distance, side = trail.x * 1.85f;
        float duck = Clamp01(Min(trail.crouch, .78f - trail.crouch) * 11);
        var pos = Forest.Point(d, side);
        var rot = Forest.Heading(d);
        cat.root.SetPositionAndRotation(pos, rot * Quaternion.Euler(0, 0, -lean * 7));
        cat.Fur = ultra;
        cat.Pose(d, trail.Rise, duck, lean);
        forest.Update(d);
        tokens.Draw(trail);
        float intro = 1 - SmoothStep(0, 1, opening);
        float far = 5.1f + Max(0, .52f - eye.aspect) * 6;
        float bob = .022f * Sin(d * 2.35f);
        Vector3 chase = Forest.Point(d - far, side * .69f) + Vector3.up * (2.66f + bob + .3f * trail.Rise);
        Vector3 angle = pos + rot * new Vector3(-2.53f + .13f * Sin(tick * .5f), 1.2f, -3.52f);
        eye.transform.position = Vector3.Lerp(chase, angle, intro);
        eye.transform.LookAt(
            Vector3.Lerp(Forest.Point(d + 3.6f, side * .67f) + Vector3.up * (.69f + .26f * trail.Rise),
                         pos + Vector3.up * .77f, intro));
        eye.fieldOfView = 58 + 3 * intro + (trail.Speed - 10.5f) * .42f;
        clouds.Draw(d, tick, eye, ultra, weather);
    }
    void Panel(float x, float y, float w, float h, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
    void Text(string s, float x, float y, float w, float h, int size, Color c,
              TextAnchor align = TextAnchor.MiddleCenter)
    {
        var st = size >= 24 ? caption : copy;
        st.fontSize = size;
        st.alignment = align;
        st.normal.textColor = c;
        GUI.Label(new Rect(x, y, w, h), s, st);
    }
    bool Btn(string s, float x, float y, float w, float h, bool hot = false)
    {
        Panel(x, y, w, h, hot ? honey : new Color(.13f, .23f, .2f, .96f));
        Text(s, x, y, w, h, 15, hot ? night : Color.white);
        return GUI.Button(new Rect(x, y, w, h), GUIContent.none, button);
    }
    void OnGUI()
    {
        if (trail == null)
            return;
        if (copy == null)
        {
            copy = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, padding = new RectOffset() };
            caption = new GUIStyle(copy);
            button = new GUIStyle(GUIStyle.none);
        }
        var safe = Screen.safeArea;
        float scale = Min(safe.width / 390, safe.height / 620);
        float H = safe.height / scale;
        GUI.matrix =
            Matrix4x4.TRS(new Vector3(safe.x + (safe.width - 390 * scale) / 2, Screen.height - safe.yMax, 0),
                          Quaternion.identity, Vector3.one * scale);
        var white = Color.white;
        if (mode == Mode.Home)
        {
            Panel(18, 23, 354, 111, night);
            Text("D U M N A", 20, 32, 350, 60, 43, honey);
            Text("RISE OF THE WILD    /    SHOLA FOREST", 20, 93, 350, 24, 13, white);
            Panel(18, H - 192, 354, 176, night);
            Text("BEST   " + best + " m       •       PAWS   " + purse, 26, H - 183, 338, 31, 14, white);
            if (Btn("RUN", 32, H - 141, 229, 56, true))
            {
                ResetTrail();
                mode = Mode.Run;
            }
            if (Btn("SETTINGS", 268, H - 141, 90, 56))
            {
                back = mode;
                mode = Mode.Settings;
            }
            Text("Swipe sideways to steer, up to leap, down to duck", 20, H - 77, 350, 43, 13, white);
        }
        else if (mode == Mode.Run)
        {
            Panel(15, 12, 296, 55, night);
            Text((int)trail.distance + " m", 26, 13, 140, 51, 25, white, TextAnchor.MiddleLeft);
            Text(trail.paws + " PAWS", 174, 13, 122, 51, 16, honey, TextAnchor.MiddleRight);
            if (Btn("II", 318, 12, 56, 55))
            {
                mode = Mode.Pause;
                held = false;
            }
            string power = (trail.shield > 0 ? "SHIELD " + CeilToInt(trail.shield) + "s    " : "") +
                           (trail.bonus > 0 ? "2x PAWS " + CeilToInt(trail.bonus) + "s" : "");
            if (power != "")
            {
                Panel(82, 75, 226, 33, night);
                Text(power, 82, 75, 226, 33, 14, honey);
            }
            foreach (var m in trail.markers)
            {
                if (m.used || (int)m.type < 3 || Abs(m.lane - trail.x) > .52f ||
                    m.at - trail.distance > trail.Speed * 1.35f)
                    continue;
                Panel(113, H - 83, 164, 39, night);
                Text(m.type == Token.Log    ? "↑  JUMP"
                     : m.type == Token.Arch ? "↓  DUCK"
                                            : "DODGE",
                     113, H - 83, 164, 39, 16, honey);
                break;
            }
        }
        else
        {
            float y = H * .5f - 152;
            Panel(24, y, 342, 304, night);
            Text(mode == Mode.Settings ? "SETTINGS"
                 : mode == Mode.Pause  ? "PAUSED"
                                       : "TRAIL ENDED",
                 30, y + 15, 330, 54, 30, honey);
            if (mode == Mode.Settings)
            {
                if (Btn("Ultra graphics     " + (ultra ? "ON" : "OFF"), 42, y + 78, 306, 56))
                    ultra = !ultra;
                if (Btn("Monsoon weather     " + (weather ? "ON" : "OFF"), 42, y + 145, 306, 56))
                    weather = !weather;
                if (Btn("DONE", 42, y + 223, 306, 55, true))
                {
                    PlayerPrefs.SetInt("rain", weather ? 1 : 0);
                    PlayerPrefs.SetInt("ultra", ultra ? 1 : 0);
                    PlayerPrefs.Save();
                    mode = back;
                    RenderFrame();
                }
            }
            else
            {
                Text((int)trail.distance + " m     •     " + trail.paws + " PAWS", 35, y + 73, 320, 42, 18, white);
                if (Btn(mode == Mode.Pause ? "RESUME" : "RUN AGAIN", 42, y + 133, 306, 57, true))
                {
                    if (mode == Mode.Result)
                        ResetTrail();
                    mode = Mode.Run;
                    held = false;
                }
                if (Btn("SETTINGS", 42, y + 205, 148, 57))
                {
                    back = mode;
                    mode = Mode.Settings;
                }
                if (Btn("HOME", 200, y + 205, 148, 57))
                {
                    if (mode == Mode.Pause)
                        Finish();
                    ResetTrail();
                    mode = Mode.Home;
                }
            }
        }
    }
}
}
