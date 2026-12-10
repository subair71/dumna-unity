using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
// Owns the run loop, the chase camera and the transitions between screens.
// Each screen draws itself and handles Back in Views/; services live in the other partial files.
public sealed partial class DumnaGame : MonoBehaviour
{
    enum Mode
    {
        Home, Run, Pause, Result, Settings, Den, Rescue, Guide, Camp, Replay, Spin, Social
    }
    Mode mode, back, shown = (Mode)(-1);
    float shownAt;
    View[] views;
    View adView;
    DenView den;
    CampView camp;
    readonly Ui ui = new Ui();
    readonly Frost frost = new Frost();
    readonly Settings prefs = new Settings();
    readonly Performance performance = new Performance();
    readonly Journal book = new Journal();
    readonly TouchControl pad = new TouchControl();
    readonly AdBreaks ads = new AdBreaks();
    Camera eye;
    Bengal cat;
    Trail trail;
    Forest forest;
    Pickups tokens;
    Monsoon clouds;
    Atmosphere ambience;
    Wildlife wildlife;
    Wildfire fire;
    float tick, lean, opening, streak, follow, resume, flash, unlocked;
    int dailyBonus, selected;
    bool record, doubled, picked, focused = true;
    string notice = "", newMap = "";
    int purse => book.wallet;
    int best => book.records[prefs.pace];
    int Metres => Max(0, (int)trail.distance - selected * 200);
    View Current => views[(int)mode];

    void Start()
    {
        book.Load();
        prefs.Load();
        CreateViews();
        StartSync(); StartServices();
        if (release) ads.Connect(true);
        performance.Apply(prefs);
        ui.InitAudio();
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        eye = new GameObject("Chase camera").AddComponent<Camera>();
        ambience = new Atmosphere(eye);
        eye.tag = "MainCamera";
        eye.nearClipPlane = .075f;
        eye.farClipPlane = 100;
        eye.clearFlags = CameraClearFlags.Skybox;
        wildlife = new Wildlife();
        fire = new Wildfire();
        cat = new Bengal();
        cat.SetCoat(book.outfit);
        forest = new Forest();
        tokens = new Pickups();
        clouds = new Monsoon();
        ResetTrail();
        mode = Mode.Home;
        RenderFrame();
    }
    void CreateViews()
    {
        den = new DenView(this);
        camp = new CampView(this);
        views = new View[(int)Mode.Social + 1];
        views[(int)Mode.Home] = new HomeView(this);
        views[(int)Mode.Run] = new RunView(this);
        views[(int)Mode.Pause] = views[(int)Mode.Result] = new EndView(this);
        views[(int)Mode.Settings] = new SettingsView(this);
        views[(int)Mode.Den] = den;
        views[(int)Mode.Rescue] = new RescueView(this);
        views[(int)Mode.Guide] = new GuideView(this);
        views[(int)Mode.Camp] = camp;
        views[(int)Mode.Replay] = new ReplayView(this);
        views[(int)Mode.Spin] = new SpinView(this);
        views[(int)Mode.Social] = new SocialView(this);
        adView = new AdView(this);
    }
    void OnDestroy()
    {
        StopSync(); StopServices(); ReleasePulse();
        if (views != null) foreach (var v in views) v.Dispose();
        cat?.Dispose();
        fire?.Dispose();
        ads.Dispose();
        clouds?.Restore();
        frost.Dispose();
        ui.Dispose();
    }
    void OnApplicationPause(bool paused)
    {
        if (!release && !paused && mode == Mode.Home && !book.adFree && ads.online) ads.Open();
        if (paused && mode == Mode.Run)
            mode = Mode.Pause;
        pad.Clear();
    }
    void OnApplicationFocus(bool value)
    {
        focused = value;
        if (!value) OnApplicationPause(true);
    }

    // ---- Transitions ----
    void ResetTrail()
    {
        trail = new Trail(Random.Range(1, 999999));
        trail.Configure(prefs.pace, book.levels, book.outfit, book.Multiplier);
        trail.StartAt(selected);
        trail.challenge = prefs.challenge;
        unlocked = 0; written = 0; wildlife.Reset();
        dailyBonus = 0;
        streak = 0;
        record = false;
        doubled = false;
        resume = follow = flash = 0;
        tick = 0;
        lean = 0;
        opening = 0;
        pad.Clear();
    }
    void HomeMenu()
    {
        mode = Mode.Home;
        ResetTrail();
        RenderFrame();
    }
    void StartRun()
    {
        ResetTrail();
        mode = Mode.Run;
        ads.Banner(false);
        LogEvent("run_start", selected);
    }
    void Resume() { mode = Mode.Run; pad.Clear(); resume = 1.65f; }
    void OpenSettings() { back = mode; mode = Mode.Settings; }
    void OpenDen(int tab) { den.page = tab; mode = Mode.Den; }
    void OpenCamp() { notice = ""; camp.section = 0; book.Date(Journal.Today); book.Week(book.day); mode = Mode.Camp; }
    void OpenSocial() { notice = ""; mode = Mode.Social; }
    void ReturnToCamp() { notice = ""; mode = Mode.Camp; }
    void Apply()
    {
        prefs.SaveOptions();
        performance.Apply(prefs);
        mode = back;
        RenderFrame();
    }
    void Finish(bool complete = true)
    {
        if (trail.banked) return;
        record = Metres > best;
        dailyBonus = book.Complete(trail, Metres, Journal.Today);
        book.Save();
        LogEvent("run_end", Metres);
        mode = Mode.Result;
        if (complete && !book.adFree) ads.AfterRun(release);
    }
    void ApplyAdReward()
    {
        if (mode == Mode.Rescue)
        {
            if (book.FreeLife(trail)) { book.Save(); LogEvent("rewarded_life", 1); Resume(); }
            return;
        }
        DoubleCoins();
    }
    void DoubleCoins()
    {
        if (doubled || mode != Mode.Result) return;
        doubled = true; LogEvent("rewarded_coins", trail.paws);
        book.wallet += trail.paws;
        book.Save();
    }
    void Discover()
    {
        if (!book.Unlock(trail.zone, true)) return;
        book.Save(); unlocked = tick + 2.1f; newMap = Trail.Areas[trail.zone];
        LogEvent("map_discovered", trail.zone);
    }
    string CrashTip() => trail.crash == Token.Edge ? "Swipe toward the bend to turn" :
        trail.crash == Token.Fire ? "Two stumbles close together and the fire catches you" :
        trail.crash == Token.Arch ? "Swipe down to duck under branches" :
        trail.crash == Token.Log ? "Swipe up to jump over low obstacles" : "Change lanes to dodge boulders";

    // ---- Frame loop ----
    // Menu panels sit over a blurred scene; home, the run and replays keep the live view. Off on LOW graphics.
    bool Frosted => prefs.quality > 0 && mode != Mode.Home && mode != Mode.Run && mode != Mode.Replay;
    void Update()
    {
        frost.Set(eye, Frosted);
        frost.Blur();
        PollStore();
        ads.Banner(mode == Mode.Home && !ads.active && !book.adFree);
        AudioListener.pause = !prefs.sound || !focused || ads.active || mode == Mode.Pause || mode == Mode.Settings;
        if (!focused) return;
        if (ads.active)
        {
            if (ads.Tick()) ApplyAdReward();
            if (Input.GetKeyDown(KeyCode.Escape)) ads.Close();
            return;
        }
        if (mode == Mode.Replay) { ReplayStep(); return; }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Current.Escape();
            return;
        }
        if (mode == Mode.Run)
        {
            if (!RunStep()) return;
        }
        else if (mode == Mode.Home)
        {
            tick += Time.deltaTime;
            picked = false;
        }
        else
            return;
        RenderFrame();
    }
    // Advances the run in fixed sub-steps. Returns false while the resume countdown holds the frame.
    bool RunStep()
    {
        if (resume > 0) { resume = Max(0, resume - Time.unscaledDeltaTime); return false; }
        performance.Budget(prefs);
        if (written == 0 && prefs.sound) ambience.Call();
        int previousBrush = trail.brushes;
        float previousImpact = trail.impact;
        pad.Read(trail, prefs.responsive, prefs.tilt);
        int old = trail.paws, oldPowers = trail.powerCount, oldStumbles = trail.stumbles;
        streak = Max(0, streak - Time.deltaTime);
        // Near misses briefly slow time unless the steady camera or the timed mode is on.
        float dt = Min(.09f, Time.deltaTime) * (trail.near > .49f && !prefs.steady && prefs.challenge != 2 ? .57f : 1);
        tick += dt;
        opening = Min(1, opening + dt * .83f);
        while (dt > .00001f && !trail.dead && !trail.won)
        {
            float step = Min(.012f, dt);
            trail.Tick(step);
            dt -= step;
        }
        picked = old != trail.paws || oldPowers != trail.powerCount;
        if (trail.paws - old >= 5) streak = .9f;
        flash = picked ? .34f : Max(0, flash - Time.deltaTime);
        lean = Lerp(lean, Clamp(trail.velocity * .13f, -1, 1), 1 - Exp(-18 * Time.deltaTime));
        follow = Lerp(follow, trail.x, 1 - Exp(-Time.deltaTime * 10));
        if (trail.stumbles > oldStumbles && prefs.sound) ambience.Hit();
        Discover(); Remember();
        if (trail.dead || trail.won || trail.impact > previousImpact || previousBrush < trail.brushes) Pulse();
        if (trail.won) Finish();
        else if (trail.dead)
        {
            if (prefs.sound) ambience.Hit();
            if (!trail.revived) { mode = Mode.Rescue; pad.Clear(); }
            else Finish();
        }
        return true;
    }
    void RenderFrame()
    {
        bool ultra = prefs.Ultra, steady = prefs.steady;
        float d = trail.distance, side = trail.Reach * 1.85f;
        float duck = Clamp01(Min(trail.crouch, .78f - trail.crouch) * 11);
        float swim = trail.Swim;
        var pos = Forest.Point(d, side) + Vector3.up * ((-.49f + .036f * Sin(tick * 8)) * swim);
        var rot = Forest.Heading(d);
        cat.root.SetPositionAndRotation(pos, rot * Quaternion.Euler(0, 0, -lean * 5));
        cat.Fur = ultra;
        cat.Pose(trail.cycles, trail.Rise, duck, lean, trail.impact, 1 - SmoothStep(0, 1, opening * 5), tick, trail.Speed, swim);
        eye.farClipPlane = prefs.quality == 3 ? 100 : prefs.quality == 2 ? 84 : prefs.quality == 1 ? 69 : 54;
        forest.Update(d, ultra);
        tokens.Draw(trail);
        float intro = 1 - SmoothStep(0, 1, opening);
        float far = 4.27f + Max(0, .52f - eye.aspect) * 6;
        float bob = steady ? 0 : .013f * Sin(trail.cycles * 4 * PI) - .068f * trail.impact;
        float camX = Clamp(follow * 1.85f, -1.85f, 1.85f);
        // Stay inside the clear forest corridor on bends and lift above passed barriers.
        float clearance = 0;
        foreach (var m in trail.markers)
        {
            if (!m.IsHazard || Abs(m.lane - follow) > .85f) continue;
            float behind = d - m.Position(d);
            if (behind > 0 && behind < far + 3)
                clearance = Max(clearance, Min(SmoothStep(0, 1, behind / 2), SmoothStep(0, 1, (far + 3 - behind) / 2)));
        }
        float tilt = Vector3.SignedAngle(rot * Vector3.forward, Forest.Heading(d + 6) * Vector3.forward, Vector3.up);
        float film = mode == Mode.Replay ? 1 : 0;
        Vector3 chase = Forest.Point(d - far, Clamp(camX * .79f + film * .65f, -2.3f, 2.3f)) + Vector3.up * (2.01f + bob + .3f * trail.Rise + .57f * clearance - .23f * film);
        Vector3 angle = pos + rot * new Vector3(-1.47f + .22f * Sin(tick * .5f), 1.03f, 3.55f + .15f * Cos(tick * .36f));
        // Arc around the subject without crossing the mesh.
        eye.transform.position = Vector3.Lerp(chase, angle, intro) - rot * Vector3.right * (1.49f * Sin(PI * intro));
        eye.transform.LookAt(
            Vector3.Lerp(Forest.Point(d + 3.8f, camX * .61f) + Vector3.up * (.69f + .26f * trail.Rise),
                         pos + Vector3.up * .62f + rot * Vector3.forward * .14f, SmoothStep(0, 1, intro * 3.4f)));
        if (!steady) eye.transform.Rotate(0, 0, -lean * 1.85f - .08f * tilt);
        eye.fieldOfView = 56 - 2 * intro - 6 * film + (trail.Speed - 10.5f) * .49f + (steady ? 0 : trail.Rise * 2.4f);
        clouds.Draw(d, tick, eye, ultra, prefs.weather);
        cat.Weather(Max(clouds.Wet, swim));
        fire.Draw(trail, Forest.Point(d - 1.5f - trail.chase * .5f, 0) + Vector3.up * 1.2f, mode == Mode.Run || mode == Mode.Rescue, prefs.sound, tick);
        wildlife.Draw(trail, cat, tick, mode == Mode.Run, prefs.quality >= 1);
        ambience.Draw(trail, mode == Mode.Run || mode == Mode.Rescue || (mode == Mode.Result && picked), ultra, prefs.sound, clouds.Wet,
                      trail.dead && mode != Mode.Result && mode != Mode.Replay, picked, steady);
        picked = false;
    }
    void OnGUI()
    {
        if (trail == null || views == null)
            return;
        if (mode != shown)
        {
            // Pause <-> run and settings round trips stay instant; other screens fade and slide in.
            bool quick = (shown == Mode.Pause && mode == Mode.Run) || (shown == Mode.Run && mode == Mode.Pause);
            shown = mode;
            shownAt = Time.unscaledTime - (quick ? 1 : 0);
            Current.Enter();
        }
        float t = SmoothStep(0, 1, Clamp01((Time.unscaledTime - shownAt) / .22f));
        ui.alpha = ads.active ? 1 : t;
        ui.sound = prefs.sound;
        ui.frosted = frost.On;
        if (frost.On)
        {
            GUI.matrix = Matrix4x4.identity;
            var full = new Rect(0, 0, Screen.width, Screen.height);
            if (frost.Ready) GUI.DrawTexture(full, frost.Texture);
            else GUI.DrawTexture(full, Texture2D.whiteTexture, ScaleMode.StretchToFill, false, 0, Ui.Dark, 0, 0);
            // Darken slightly so white text keeps its contrast on bright skies.
            GUI.DrawTexture(full, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(0, .03f, .02f, .28f), 0, 0);
        }
        float H = ui.Begin(ads.active ? 0 : (1 - t) * 14);
        if (ads.active) { adView.Draw(H); return; }
        Current.Draw(H);
    }
}
}
