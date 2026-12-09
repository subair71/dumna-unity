using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame : MonoBehaviour
{
    enum Mode
    {
        Home,
        Run,
        Pause,
        Result,
        Settings, Den, Rescue, Guide, Camp, Replay, Spin, Social
    }
    Mode mode, back;
    Camera eye;
    Bengal cat;
    Trail trail;
    Forest forest;
    Pickups tokens;
    Monsoon clouds;
    float tick, lean, opening;
    readonly Journal book=new Journal();
    int pace, dailyBonus, page;
    bool hints, record;
    float streak;
    int purse=>book.wallet;
    int best=>book.records[pace];
    readonly TouchControl pad = new TouchControl();
    readonly AdBreaks ads = new AdBreaks();
    Atmosphere ambience;
    bool ultra, weather, sound, responsive, steady, doubled, picked, focused=true;
    float follow, resume, flash;
    int selected;
    Texture2D fade;
    // OnGUI runs at least twice per frame; HUD text is rebuilt only when the number changes.
    sealed class Label
    {
        int key=int.MinValue;
        public string text="";
        public bool Stale(int value){if(value==key)return false;key=value;return true;}
    }
    readonly Label metresHud=new Label(), pawsHud=new Label(), powerHud=new Label(), taskHud=new Label();
    static readonly Color dark=new Color(.024f,.053f,.05f,.97f);
    static readonly Color mint=new Color(.59f,.91f,.78f);
    GUIStyle caption, copy, button;
    readonly Color honey = new Color(1, .75f, .26f), night = new Color(.035f, .09f, .074f, .94f);
    void Start()
    {
        book.Load();
        pace=Clamp(PlayerPrefs.GetInt("pace",1),0,2);
        fps=Clamp(PlayerPrefs.GetInt("fps",PlayerPrefs.GetInt("lowPower")==1?0:3),0,3);
        quality=Clamp(PlayerPrefs.GetInt("quality",SystemInfo.systemMemorySize>=5000?3:1),0,3);
        challenge=Clamp(PlayerPrefs.GetInt("challenge"),0,2);
        haptics=PlayerPrefs.GetInt("haptic",1)==1;
        StartSync();StartServices();
        hints=PlayerPrefs.GetInt("hints",1)==1;
        Quality();
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        eye = new GameObject("Chase camera").AddComponent<Camera>();
        ambience = new Atmosphere(eye);
        sound = PlayerPrefs.GetInt("effects",1)==1;
        responsive=PlayerPrefs.GetInt("fast",0)==1;
        steady=PlayerPrefs.GetInt("steady",0)==1;
        eye.tag = "MainCamera";
        eye.nearClipPlane = .075f;
        eye.farClipPlane = 100;
        eye.clearFlags = CameraClearFlags.Skybox;

        wildlife=new Wildlife();
        weather = PlayerPrefs.GetInt("rain", 1) == 1;
        cat = new Bengal();
        cat.SetCoat(book.outfit);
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
        trail.Configure(pace,book.levels);
        trail.StartAt(selected);
        trail.challenge=challenge;
        unlocked=0;written=0;wildlife.Reset();
        dailyBonus=0;
        streak=0;
        record=false;
        doubled=false;
        resume=follow=flash=0;
        tick = 0;
        lean = 0;
        opening = 0;
        pad.Clear();
    }
    void Finish(bool complete=true)
    {
        if(trail.banked)return;
        record=Metres>best;
        dailyBonus=book.Complete(trail,Metres,Journal.Today);
        book.Save();
        LogEvent("run_end",Metres);
        mode = Mode.Result;
        if(!release&&complete&&!book.adFree)ads.AfterRun();
    }
    void OnDestroy()
    {
        StopSync();StopServices();ReleasePulse();if(wheel)Destroy(wheel);
        cat?.Dispose();
        ads.Dispose();
        clouds?.Restore();
        if(fade)Destroy(fade);
    }
    void OnApplicationPause(bool paused)
    {
        if(!paused&&mode==Mode.Home&&!book.adFree&&ads.online)ads.Open();
        if (paused && mode == Mode.Run)
            mode = Mode.Pause;
        pad.Clear();
    }
    int Metres => Max(0,(int)trail.distance-selected*200);
    void OnApplicationFocus(bool value)
    {
        focused=value;
        if(!value)OnApplicationPause(true);
    }
    void Pay()
    {
        if(mode==Mode.Rescue){
            if(book.FreeLife(trail)){book.Save();LogEvent("rewarded_life",1);Resume();}
            return;
        }
        if(doubled||mode!=Mode.Result)return;
        doubled=true;LogEvent("rewarded_coins",trail.paws);
        book.wallet+=trail.paws;
        book.Save();
    }
    void Apply()
    {
        PlayerPrefs.SetInt("rain",weather?1:0);
        PlayerPrefs.SetInt("ultra",ultra?1:0);
        PlayerPrefs.SetInt("effects",sound?1:0);
        PlayerPrefs.SetInt("fast",responsive?1:0);
        PlayerPrefs.SetInt("steady",steady?1:0);
        PlayerPrefs.SetInt("hints",hints?1:0);
        PlayerPrefs.SetInt("quality",quality);
        PlayerPrefs.SetInt("fps",fps);PlayerPrefs.SetInt("haptic",haptics?1:0);
        Quality();
        PlayerPrefs.Save();
        mode=back;
        RenderFrame();
    }
    void Resume(){mode=Mode.Run;pad.Clear();resume=1.65f;}
    void Update()
    {
        PollStore();
        ads.Banner(mode==Mode.Home && !ads.active&&!book.adFree);
        AudioListener.pause=!sound || !focused || ads.active || mode==Mode.Pause || mode==Mode.Settings;
        if(!focused)return;
        if(ads.active)
        {
            if(ads.Tick())Pay();
            if(Input.GetKeyDown(KeyCode.Escape))ads.Close();
            return;
        }
        if(mode==Mode.Replay){ReplayStep();return;}
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (mode == Mode.Settings)
                Apply();
            else if (mode == Mode.Run)
                mode = Mode.Pause;
            else if (mode == Mode.Pause)
                Resume();
            else if(mode==Mode.Rescue)Finish();
            else if (mode == Mode.Result||mode==Mode.Den||mode==Mode.Guide||mode==Mode.Camp||mode==Mode.Spin||mode==Mode.Social)
            {
                ResetTrail();
                mode = Mode.Home;
            }
            return;
        }
        if (mode == Mode.Run)
        {
            if(resume>0){resume=Max(0,resume-Time.unscaledDeltaTime);return;}
            Budget();
            if(written==0&&sound)ambience.Call();
            int previousBrush=trail.brushes;
            float previousImpact=trail.impact;
            pad.Read(trail,responsive);
            int old=trail.paws, oldPowers=trail.powerCount;
            streak=Max(0,streak-Time.deltaTime);
            float dt = Min(.09f, Time.deltaTime)*(trail.near>.49f&&!steady&&challenge!=2?.57f:1);
            tick += dt;
            opening = Min(1, opening + dt * .83f);
            while (dt > .00001f && !trail.dead&&!trail.won)
            {
                float step = Min(.012f, dt);
                trail.Tick(step);
                dt -= step;
            }
            picked=old!=trail.paws || oldPowers!=trail.powerCount;
            if(trail.paws-old>=5)streak=.9f;
            flash=picked?.34f:Max(0,flash-Time.deltaTime);
            lean = Lerp(lean, Clamp(trail.velocity*.13f, -1, 1), 1 - Exp(-18 * Time.deltaTime));
            follow=Lerp(follow,trail.x,1-Exp(-Time.deltaTime*10));
            Discover();Remember();
            if(trail.dead||trail.won||trail.impact>previousImpact||previousBrush<trail.brushes)Pulse();
            if(trail.won)Finish();
            else if (trail.dead){
                if(sound)ambience.Hit();
                if(!trail.revived){mode=Mode.Rescue;pad.Clear();}
                else Finish();
            }
        }
        else if (mode == Mode.Home)
        {
            tick += Time.deltaTime;
            picked=false;
        }
        else
            return;
        RenderFrame();
    }
    void RenderFrame()
    {
        float d = trail.distance, side = trail.x * 1.85f;
        float duck = Clamp01(Min(trail.crouch, .78f - trail.crouch) * 11);
        float swim=trail.Swim;
        var pos = Forest.Point(d, side)+Vector3.up*((-.49f+.036f*Sin(tick*8))*swim);
        var rot = Forest.Heading(d);
        cat.root.SetPositionAndRotation(pos, rot * Quaternion.Euler(0, 0, -lean * 5));
        cat.Fur = ultra;
        cat.Pose(trail.cycles,trail.Rise,duck,lean,trail.impact,1-SmoothStep(0,1,opening*5),tick,trail.Speed,swim);
        eye.farClipPlane=quality==3?100:quality==2?84:quality==1?69:54;
        forest.Update(d,ultra);
        tokens.Draw(trail);
        float intro = 1 - SmoothStep(0, 1, opening);
        float far = 4.27f + Max(0, .52f - eye.aspect) * 6;
        float bob = steady?0:.013f*Sin(trail.cycles*4*PI)-.068f*trail.impact;
        float camX=Clamp(follow*1.85f,-1.85f,1.85f);
        // Stay inside the clear forest corridor on bends and lift above passed barriers.
        float clearance=0;
        foreach(var m in trail.markers){
            if(!m.IsHazard||Abs(m.lane-follow)>.85f)continue;
            float behind=d-m.Position(d);
            if(behind>0&&behind<far+3)
                clearance=Max(clearance,Min(SmoothStep(0,1,behind/2),SmoothStep(0,1,(far+3-behind)/2)));
        }
        float tilt=Vector3.SignedAngle(rot*Vector3.forward,Forest.Heading(d+6)*Vector3.forward,Vector3.up);
        float film=mode==Mode.Replay?1:0;
        Vector3 chase = Forest.Point(d - far, Clamp(camX*.79f+film*.65f,-2.3f,2.3f)) + Vector3.up * (2.01f + bob + .3f * trail.Rise+.57f*clearance-.23f*film);
        Vector3 angle = pos + rot * new Vector3(-1.47f + .22f * Sin(tick * .5f), 1.03f, 3.55f + .15f * Cos(tick * .36f));
        // Arc around the subject without crossing the mesh.
        eye.transform.position = Vector3.Lerp(chase, angle, intro) - rot*Vector3.right*(1.49f*Sin(PI*intro));
        eye.transform.LookAt(
            Vector3.Lerp(Forest.Point(d + 3.8f, camX * .61f) + Vector3.up * (.69f + .26f * trail.Rise),
                         pos + Vector3.up * .62f + rot*Vector3.forward*.14f, SmoothStep(0,1,intro*3.4f)));
        if(!steady)eye.transform.Rotate(0,0,-lean*1.85f-.08f*tilt);
        eye.fieldOfView = 56 - 2*intro-6*film + (trail.Speed - 10.5f)*.49f + (steady?0:trail.Rise*2.4f);
        clouds.Draw(d, tick, eye, ultra, weather);
        cat.Weather(Max(clouds.Wet,swim));
        wildlife.Draw(trail,cat,tick,mode==Mode.Run,quality>=1);
        ambience.Draw(trail,mode==Mode.Run||mode==Mode.Rescue||(mode==Mode.Result&&picked),ultra,sound,clouds.Wet,trail.dead&&mode!=Mode.Result&&mode!=Mode.Replay,picked,steady);
        picked=false;
    }
    void Panel(float x, float y, float w, float h, Color c)
    {
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,Min(13,h*.2f));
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
        Text(s, x, y, w, h, 15, hot ? dark : Color.white);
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
        if(ads.active)
        {
            Panel(-400,-300,1190,H+600,dark);
            if(ads.native){Text("TEST AD",0,H/2-20,390,40,16,honey);return;}
            float y=H*.5f-155;
            Text("DUMNA    /    DEMO AD",20,y,350,29,13,mint);
            Text("FIREFLY GROVE",15,y+42,360,51,36,white);
            Text("Follow the lights under the canopy.",15,y+93,360,40,15,white);
            for(int i=0;i<28;i++){
                float a=Sin(i*8.3f+ads.elapsed)*4;
                Panel(45+Repeat(i*91,294),y+140+Repeat(i*31,71)+a,4,4,i%3==0?honey:mint);
            }
            float wait=ads.bonus?5:2;
            Panel(35,y+230,320*Clamp01(ads.elapsed/wait),3,honey);
            bool ready=ads.elapsed>=wait;
            if(Btn(ready?(ads.bonus?(mode==Mode.Rescue?"CLAIM EXTRA LIFE":"CLAIM DOUBLE COINS"):"CONTINUE"):"DEMO   /   "+CeilToInt(wait-ads.elapsed)+" s",35,y+251,320,52,ready)&&ready)
            {if(ads.bonus)Pay();ads.Close();}
            if(Btn(ads.bonus?"SKIP REWARD":"CLOSE",105,y+316,180,46))ads.Close();
            return;
        }
        if(mode==Mode.Replay){
            Panel(88,24,214,40,night);Text("REPLAY     /     0.44x",88,24,214,40,16,honey);
            if(Btn("SKIP",125,H-80,140,49))playback=tick;
            return;
        }
        if(mode==Mode.Spin){SpinMenu(H);return;}
        if(mode==Mode.Social){SocialMenu(H);return;}
        if(mode==Mode.Camp){Camp(H);return;}
        if(mode==Mode.Den){DenMenu(H);return;}
        if(mode==Mode.Guide){GuideMenu(H);return;}
        if(mode==Mode.Rescue){RescueMenu(H);return;}
        if(mode==Mode.Home)
        {
            if(!fade)
            {
                fade=new Texture2D(1,64,TextureFormat.RGBA32,false);
                for(int i=0;i<64;i++)fade.SetPixel(0,i,new Color(.012f,.045f,.039f,Pow(i/63f,1.6f)*.95f));
                fade.wrapMode=TextureWrapMode.Clamp;fade.Apply();
            }
            GUI.DrawTexture(new Rect(-400,-80,1190,287),fade);
            Text("D U M N A",13,27,364,68,50,honey);
            Text("R I S E   O F   T H E   W I L D",10,91,370,26,14,white);
            if(Btn("DEN",24,124,76,42)){page=0;book.Date(Journal.Today);mode=Mode.Den;}
            if(Btn("CAMP  "+(book.gift<Journal.Today||book.boxes>0?"+":""),106,124,95,42,true)){
                notice="";section=0;book.Date(Journal.Today);book.Week(book.day);mode=Mode.Camp;
            }
            if(Btn(book.spinDay<Journal.Today?"SPIN +":"SPIN",207,124,76,42))mode=Mode.Spin;
            if(Btn("GUIDE",289,124,77,42))mode=Mode.Guide;
            float y=H-313;
            Panel(17,y,356,229,night);
            if(Btn(Trail.Modes[challenge]+"  >",30,y+86,162,41)){
                challenge=(challenge+1)%3;PlayerPrefs.SetInt("challenge",challenge);PlayerPrefs.Save();ResetTrail();
            }
            if(Btn(Journal.Pace[pace]+"  >",198,y+86,162,41)){
                pace=(pace+1)%3;PlayerPrefs.SetInt("pace",pace);PlayerPrefs.Save();ResetTrail();
            }
            Text("BEST   "+best+" m         /         "+purse+" COINS",24,y+4,342,30,13,mint);
            if(Btn("<",30,y+37,46,42)) {selected=(selected+3)%4;ResetTrail();}
            Text(Trail.Areas[selected],76,y+37,238,42,16,white);
            if(Btn(">",314,y+37,46,42)){selected=(selected+1)%4;ResetTrail();}
            bool accessible=book.Open(selected);
            if(Btn(accessible?"START RUN":"UNLOCK  /  "+Journal.Entry[selected]+" COINS",30,y+135,216,55,accessible||purse>=Journal.Entry[selected])){
                if(accessible){ResetTrail();mode=Mode.Run;ads.Banner(false);LogEvent("run_start",selected);}
                else if(book.Unlock(selected,false)){book.Save();LogEvent("map_unlock",selected);}
            }
            if(Btn("SETTINGS",253,y+135,107,55)){back=mode;mode=Mode.Settings;}
            Text(!accessible?"Reach this jungle during a run to unlock it free":challenge==0?"Swipe to steer, jump or duck":challenge==1?"Finish 800 m for 60 extra coins":"Survive 60 seconds for 20 extra coins",20,y+192,350,32,12,white);
            if(!release&&!ads.online&&!book.adFree){
                Panel(35,H-69,320,50,dark);
                Text("DEMO AD",40,H-64,84,40,12,honey);
                Text("Explore four wild jungles",123,H-64,229,40,13,white);
            }
        }
        else if(mode==Mode.Run)
        {
            Panel(15,12,296,64,night);
            if(metresHud.Stale(Metres))metresHud.text=Metres+" m";
            if(pawsHud.Stale(trail.paws))pawsHud.text=trail.paws+" COINS";
            Text(metresHud.text,26,10,150,44,25,white,TextAnchor.MiddleLeft);
            Text(Trail.Areas[trail.zone],27,47,164,20,12,mint,TextAnchor.MiddleLeft);
            Text(pawsHud.text,172,16,124,49,flash>0?21:16,honey,TextAnchor.MiddleRight);
            Panel(22,71,282*Repeat(trail.distance/200,1),3,honey);
            if(Btn("II",318,12,56,64)){mode=Mode.Pause;pad.Clear();}
            if(resume>0){Panel(123,H/2-47,144,94,night);Text(CeilToInt(resume).ToString(),123,H/2-47,144,94,48,honey);return;}
            RunTips(H);RouteInfo(H);
        }
        else if(mode==Mode.Settings)
        {
            float y=H*.5f-286;
            Panel(20,y,350,572,dark);
            Text("SETTINGS",25,y+9,340,54,29,honey);
            if(Btn("Graphics      "+graphics[quality],38,y+72,314,48))quality=(quality+1)%4;
            if(Btn("Monsoon weather      "+(weather?"ON":"OFF"),38,y+127,314,48))weather=!weather;
            if(Btn("Sound effects      "+(sound?"ON":"OFF"),38,y+182,314,48))sound=!sound;
            if(Btn("Swipe sensitivity      "+(responsive?"HIGH":"NORMAL"),38,y+237,314,48))responsive=!responsive;
            if(Btn("Steady camera      "+(steady?"ON":"OFF"),38,y+292,314,48))steady=!steady;
            if(release){
                if(Btn("PRIVACY AND SUPPORT",38,y+347,314,48))Application.OpenURL(PrivacyPage);
                Text("Manage online data under Camp / Privacy.",25,y+397,340,46,12,mint);
            }else{
            if(Btn("Google test ads      "+(ads.online?"ON":"OFF"),38,y+347,314,48))ads.Connect(!ads.online);
            Text("ON connects to Google for this session.\nOFF uses local demos. No real ad revenue.",25,y+397,340,46,12,mint);
            }
            if(Btn("Hints "+(hints?"on":"off"),38,y+447,96,46))hints=!hints;
            if(Btn(fps==3?"Auto FPS":targets[fps]+" FPS",140,y+447,103,46))fps=(fps+1)%4;
            if(Btn(haptics?"Buzz on":"Buzz off",249,y+447,103,46))haptics=!haptics;
            if(Btn("DONE",38,y+505,314,50,true))Apply();
        }
        else
        {
            float y=H*.5f-185;
            bool end=mode==Mode.Result;
            Panel(20,y,350,370,dark);
            Text(end?(trail.won?"COMPLETE":record?"NEW BEST":"TRAIL ENDED"):"PAUSED",26,y+12,338,53,29,honey);
            Text(Metres+" m     /     "+trail.paws*(doubled?2:1)+" COINS",32,y+66,326,36,20,white);
            Text(end?(trail.won?(challenge==1?"800 m   /   +60 coins":"60 seconds   /   +20 coins"):CrashTip()):Trail.Areas[trail.zone],28,y+100,334,24,14,mint);
            Text(dailyBonus>0?"GOAL BONUS  +"+dailyBonus+" COINS":Journal.Pace[pace]+"    /    BEST CHAIN  "+trail.peak,28,y+121,334,22,12,honey);
            if(Btn(end?"RUN AGAIN":"RESUME",39,y+147,312,55,true))
            {
                if(end){ResetTrail();mode=Mode.Run;LogEvent("run_start",selected);}else Resume();
            }
            if(!release&&end&&!doubled&&trail.paws>0){
                if(Btn("WATCH DEMO AD   /   DOUBLE COINS",39,y+213,312,55))ads.Begin(true);
            }else Text(doubled?"DOUBLE COINS CLAIMED":"BEST   "+best+" m",38,y+213,314,55,15,honey);
            if(end&&trail.dead&&written>=2){
                if(Btn("REPLAY",39,y+279,151,54))Replay();
            }else if(Btn("SETTINGS",39,y+279,151,54)){back=mode;mode=Mode.Settings;}
            if(Btn("HOME",200,y+279,151,54)){if(!end)Finish(false);ResetTrail();mode=Mode.Home;}
        }
    }
}
}
