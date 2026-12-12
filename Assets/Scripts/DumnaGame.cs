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
        Home, Run, Pause, Result, Settings, Den, Rescue, Guide, Camp, Replay, Spin, Social, Map
    }
    Mode mode, back, shown = (Mode)(-1);
    float shownAt;
    View[] views;
    View adView;
    DenView den;
    CampView camp;
    readonly Ui ui = new Ui();
    Surface surface;
    readonly Frost frost = new Frost();
    readonly Settings prefs = new Settings();
    readonly Performance performance = new Performance();
    readonly Journal book = new Journal();
    readonly TouchControl pad = new TouchControl();
    readonly AdBreaks ads = new AdBreaks();
    Camera eye;
    Bengal cat;
    Herds herds;
    Sunbeams beams;
    Trail trail;
    Forest forest;
    Pickups tokens;
    readonly Rides rides = new Rides();
    Monsoon clouds;
    Atmosphere ambience;
    Wildlife wildlife;
    Wildfire fire;
    float tick, lean, opening, streak, follow, resume, flash, unlocked;
    // Impact feedback: camera shake 0..1, a brief freeze on hits and a field-of-view kick on close calls.
    float shake, hitStop, kick, rush;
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
        surface = new Surface(ui);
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
        herds = new Herds();
        beams = new Sunbeams();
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
        views = new View[(int)Mode.Map + 1];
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
        views[(int)Mode.Map] = new MapView(this);
        adView = new AdView(this);
    }
    void OnDestroy()
    {
        StopSync(); StopServices(); ReleasePulse();
        if (views != null) foreach (var v in views) v.Dispose();
        cat?.Dispose();
        herds?.Dispose();
        fire?.Dispose();
        ads.Dispose();
        clouds?.Restore();
        frost.Dispose();
        surface?.Dispose();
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
        // A new run starts on the course as built; forks taken last run are forgotten.
        Route.Reset();
        trail = new Trail(Random.Range(1, 999999));
        trail.Configure(prefs.pace, book.levels, book.outfit, book.Multiplier);
        // Mode and level are set before StartAt so the first chunks already use the level's difficulty.
        trail.challenge = prefs.challenge;
        trail.level = book.levelPick;
        trail.StartAt(selected);
        unlocked = 0; written = 0; wildlife.Reset(); herds?.Reset();
        dailyBonus = 0;
        streak = 0;
        record = false;
        doubled = false;
        resume = follow = flash = shake = hitStop = kick = 0;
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
    void RetryAfterCrash()
    {
        if (mode != Mode.Rescue || !trail.dead || trail.banked) return;
        Finish(false);
        StartRun();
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
        if (trail.won && prefs.sound) ambience.Win();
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
        trail.crash == Token.Fire ? "A second stumble lets the fire catch up" :
        trail.crash == Token.Gap ? "Swipe up to leap the gap in the cliff path" :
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
        // Let an impact shake settle behind the rescue and result screens.
        else if (shake <= 0)
            return;
        RenderFrame();
    }
    // Advances the run in fixed sub-steps. Returns false while the resume countdown holds the frame.
    bool RunStep()
    {
        if (resume > 0) { resume = Max(0, resume - Time.unscaledDeltaTime); return false; }
        // Hold the frame for a few hundredths of a second on a hit so it reads as weight, not a glitch.
        if (hitStop > 0) { hitStop -= Time.unscaledDeltaTime; return true; }
        performance.Budget(prefs);
        if (written == 0 && prefs.sound) ambience.Call();
        int previousBrush = trail.brushes;
        float previousImpact = trail.impact;
        pad.Read(trail, prefs.responsive, prefs.tilt);
        // Double tap: a Head Start in the first 40 m if one is owned, otherwise the power meter's Boost.
        if (pad.TakeDoubleTap())
        {
            if (book.headStarts > 0 && trail.HeadStart()) { book.headStarts--; book.Save(); LogEvent("head_start", book.headStarts); }
            else if (trail.Boost()) LogEvent("boost", trail.boosts);
        }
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
        if (prefs.sound)
        {
            if (trail.powerCount > oldPowers) ambience.Token();
            else if (trail.paws > old) ambience.Coin(trail.paws - old);
        }
        if (trail.stumbles > oldStumbles && prefs.sound) ambience.Hit();
        if (trail.stumbles > oldStumbles || trail.impact > previousImpact + .2f) { shake = Max(shake, .8f); hitStop = prefs.steady ? 0 : .07f; }
        if (trail.dead) { shake = 1; hitStop = prefs.steady ? 0 : .12f; }
        if (trail.near > .49f) kick = 1;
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
        var pos = Forest.RunnerPoint(d, side) + Vector3.up * ((-.49f + .036f * Sin(tick * 8)) * swim + 2.4f * trail.Hang);
        var rot = Forest.Heading(d);
        var forward = rot * Vector3.forward;
        var ahead = Forest.Heading(d + 6) * Vector3.forward;
        forward.y = 0;
        ahead.y = 0;
        float tilt = Vector3.SignedAngle(forward, ahead, Vector3.up);
        float idle = 1 - SmoothStep(0, 1, opening * 5);
        float bodyLean = Clamp(lean + (1 - idle) * tilt * .036f, -1, 1);
        cat.root.SetPositionAndRotation(pos, rot * Quaternion.Euler(0, 0, -bodyLean * 5));
        cat.Fur = ultra;
        cat.Pose(trail, duck, bodyLean, idle, tick, swim);
        eye.farClipPlane = prefs.quality == 3 ? 100 : prefs.quality == 2 ? 84 : prefs.quality == 1 ? 69 : 54;
        forest.Update(d, ultra);
        tokens.Draw(trail);
        rides.Draw(trail, cat.root);
        FrameCamera(pos, rot, tilt);
        herds.Draw(trail, eye, tick, mode == Mode.Run || mode == Mode.Home, prefs.quality);
        clouds.Draw(d, tick, eye, ultra, prefs.weather);
        beams.Draw(d, eye, prefs.weather ? clouds.Wet : 0, prefs.quality, trail.zone);
        cat.Weather(Max(clouds.Wet, swim));
        fire.Draw(trail, Forest.Point(d - 1.5f - trail.chase * .5f, 0) + Vector3.up * 1.2f, mode == Mode.Run || mode == Mode.Rescue, prefs.sound, tick);
        wildlife.Draw(trail, cat, tick, mode == Mode.Run, prefs.quality >= 1);
        ambience.Draw(trail, mode == Mode.Run || mode == Mode.Rescue || (mode == Mode.Result && picked), ultra, prefs.sound, clouds.Wet,
                      trail.dead && mode != Mode.Result && mode != Mode.Replay, picked, steady, mode == Mode.Home);
        picked = false;
    }
    void FrameCamera(Vector3 tigerPosition, Quaternion heading, float bendAngle)
    {
        bool steady = prefs.steady;
        float portraitOffset = Max(0, .52f - eye.aspect) * 6;
        if (mode == Mode.Home)
        {
            float orbit = steady ? 0 : Sin(tick * .38f);
            eye.transform.position = tigerPosition + heading * new Vector3(
                -1.52f + .28f * orbit, 1.08f, 3.52f + portraitOffset);
            eye.transform.LookAt(tigerPosition + Vector3.up * .65f + heading * Vector3.forward * .14f);
            eye.fieldOfView = 54;
            return;
        }

        // Cut to the trail on Play. Ease back from the shoulder with the first obstacles already in view.
        bool replay = mode == Mode.Replay;
        float shoulder = steady || replay ? 0 : 1 - SmoothStep(0, 1, opening);
        float pace = InverseLerp(8, 24, trail.RunSpeed);
        float far = 4.65f + portraitOffset + .42f * pace - .38f * shoulder;
        float trackedSide = Lerp(follow, trail.Reach, .72f) * 1.85f;
        // Shift slightly outside each bend so hazards in the runner's lane stay visible.
        float side = Clamp(.88f * trackedSide - .055f * bendAngle + (replay ? .65f : -.48f * shoulder), -2.3f, 2.3f);
        float clearance = 0;
        float d = trail.distance;
        foreach (var marker in trail.markers)
        {
            if (!marker.IsHazard || Abs(marker.lane * 1.85f - side) > 1.6f) continue;
            float behind = d - marker.Position(d);
            if (behind > 0 && behind < far + 3)
                clearance = Max(clearance, Min(SmoothStep(0, 1, behind / 2), SmoothStep(0, 1, (far + 3 - behind) / 2)));
        }
        float bob = steady ? 0 : .012f * Sin(trail.cycles * 4 * PI) - .045f * trail.impact;
        float height = 2.05f + bob + .26f * trail.Rise + 1.9f * trail.Hang + .57f * clearance - (replay ? .23f : .11f * shoulder);
        eye.transform.position = Forest.RunnerPoint(d - far, side) + Vector3.up * height;

        // Follow the centreline through bends. Faster paces show a little more of the path ahead.
        float lookAhead = 3.8f + 1.55f * pace;
        var trailAim = Forest.RunnerPoint(d + lookAhead, follow * 1.85f * (Trail.RiverFork(d) ? 1 : .55f)) + Vector3.up * (.72f + .19f * trail.Rise);
        // Aim partway along the horizontal sightline through the tiger, keeping the route's pitch.
        // This holds the outer lane in frame during quick swipes through a bend.
        var eyePosition = eye.transform.position;
        var subjectAim = eyePosition + (tigerPosition - eyePosition) * (1 + lookAhead / far);
        subjectAim.y = trailAim.y;
        eye.transform.LookAt(Vector3.Lerp(trailAim, subjectAim, .65f));
        if (!steady) eye.transform.Rotate(0, 0, -1.35f * lean - .06f * bendAngle);
        float dt = Min(Time.unscaledDeltaTime, .05f);
        // Boost widens the view while it lasts, easing in and out.
        rush = Lerp(rush, trail.Boosting && !replay ? 1 : 0, 1 - Exp(-dt * 5));
        eye.fieldOfView = (replay ? 51 : 56) + (steady ? 0 : 4 * pace + 1.25f * trail.Rise - 1.5f * shoulder + 3.5f * kick * kick + 9 * rush);
        kick = Max(0, kick - dt * 2.2f);
        if (shake > 0 && !steady && !replay)
        {
            // Layered sines give a jolt that settles quickly without a noise texture.
            float s = shake * shake * 1.9f, t = Time.unscaledTime * 31;
            eye.transform.Rotate(s * Sin(t) * Cos(t * .63f), s * Sin(t * 1.37f + 2), s * .7f * Sin(t * .81f + 4));
        }
        shake = Max(0, shake - dt * 2.6f);
    }
    // Screens are recorded once per frame after the run loop and handed to the UI Toolkit surface.
    void LateUpdate() => DrawScreens();
    void DrawScreens()
    {
        if (trail == null || views == null || surface == null)
            return;
        if (mode != shown)
        {
            // Pause <-> run and settings round trips stay instant; other screens fade, settle and slide in.
            bool quick = (shown == Mode.Pause && mode == Mode.Run) || (shown == Mode.Run && mode == Mode.Pause);
            shown = mode;
            shownAt = Time.unscaledTime - (quick ? 1 : 0);
            Current.Enter();
        }
        float t = Clamp01((Time.unscaledTime - shownAt) / .3f);
        bool still = ads.active || prefs.steady;
        ui.sound = prefs.sound;
        ui.steady = prefs.steady;
        ui.frosted = frost.On;
        float slide = still ? 0 : (1 - SmoothStep(0, 1, t)) * 14;
        float H = ui.Begin(slide);
        if (ads.active) adView.Draw(H);
        else Current.Draw(H);
        surface.Backdrop(frost.Ready ? frost.Texture : null, frost.On);
        surface.Frame(still ? 1 : SmoothStep(0, 1, Clamp01(t / .75f)), slide, still ? 1 : Lerp(.96f, 1, Settle(t)));
        surface.Commit(ui.ops);
    }
    // Ease-out with a small overshoot, for things that pop into place.
    static float Settle(float t)
    {
        t = Clamp01(t) - 1;
        return 1 + 2.4f * t * t * t + 1.4f * t * t;
    }
}
}
