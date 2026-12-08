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
        Settings, Den, Rescue, Guide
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
    bool lowPower, hints, record;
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
    static readonly Color dark=new Color(.024f,.053f,.05f,.97f);
    static readonly Color mint=new Color(.59f,.91f,.78f);
    GUIStyle caption, copy, button;
    readonly Color honey = new Color(1, .75f, .26f), night = new Color(.035f, .09f, .074f, .94f);
    void Start()
    {
        book.Load();
        pace=Clamp(PlayerPrefs.GetInt("pace",1),0,2);
        lowPower=PlayerPrefs.GetInt("lowPower")==1;
        hints=PlayerPrefs.GetInt("hints",1)==1;
        Application.targetFrameRate=lowPower?30:60;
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

        ultra = PlayerPrefs.GetInt("ultra", SystemInfo.systemMemorySize>=4000?1:0) == 1;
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
        mode = Mode.Result;
        if(complete)ads.AfterRun();
    }
    void OnDestroy()
    {
        cat?.Dispose();
        ads.Dispose();
        clouds?.Restore();
        if(fade)Destroy(fade);
    }
    void OnApplicationPause(bool paused)
    {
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
        if(doubled||mode!=Mode.Result)return;
        doubled=true;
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
        PlayerPrefs.SetInt("lowPower",lowPower?1:0);
        Application.targetFrameRate=lowPower?30:60;
        PlayerPrefs.Save();
        mode=back;
        RenderFrame();
    }
    void Resume(){mode=Mode.Run;pad.Clear();resume=1.65f;}
    void Update()
    {
        ads.Banner(mode==Mode.Home && !ads.active);
        AudioListener.pause=!sound || !focused || ads.active || mode==Mode.Pause || mode==Mode.Settings;
        if(!focused)return;
        if(ads.active)
        {
            if(ads.Tick())Pay();
            if(Input.GetKeyDown(KeyCode.Escape))ads.Close();
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (mode == Mode.Settings)
                Apply();
            else if (mode == Mode.Run)
                mode = Mode.Pause;
            else if (mode == Mode.Pause)
                Resume();
            else if(mode==Mode.Rescue)Finish();
            else if (mode == Mode.Result||mode==Mode.Den||mode==Mode.Guide)
            {
                ResetTrail();
                mode = Mode.Home;
            }
            return;
        }
        if (mode == Mode.Run)
        {
            if(resume>0){resume=Max(0,resume-Time.unscaledDeltaTime);return;}
            pad.Read(trail,responsive);
            int old=trail.paws, oldPowers=trail.powerCount;
            streak=Max(0,streak-Time.deltaTime);
            float dt = Min(.09f, Time.deltaTime);
            tick += dt;
            opening = Min(1, opening + dt * .83f);
            while (dt > .00001f && !trail.dead)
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
            if (trail.dead){
                if(!trail.revived&&purse>=25){mode=Mode.Rescue;pad.Clear();}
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
        var pos = Forest.Point(d, side);
        var rot = Forest.Heading(d);
        cat.root.SetPositionAndRotation(pos, rot * Quaternion.Euler(0, 0, -lean * 5));
        cat.Fur = ultra;
        cat.Pose(trail.cycles,trail.Rise,duck,lean,trail.impact,1-SmoothStep(0,1,opening*5),tick,trail.Speed);
        eye.farClipPlane=ultra?100:69;
        forest.Update(d,ultra);
        tokens.Draw(trail);
        float intro = 1 - SmoothStep(0, 1, opening);
        float far = 4.27f + Max(0, .52f - eye.aspect) * 6;
        float bob = steady?0:.013f*Sin(trail.cycles*4*PI)-.068f*trail.impact;
        float camX=follow*1.85f;
        Vector3 chase = Forest.Point(d - far, camX * .79f) + Vector3.up * (2.01f + bob + .3f * trail.Rise);
        Vector3 angle = pos + rot * new Vector3(-1.47f + .22f * Sin(tick * .5f), 1.03f, 3.55f + .15f * Cos(tick * .36f));
        // Arc around the subject without crossing the mesh.
        eye.transform.position = Vector3.Lerp(chase, angle, intro) - rot*Vector3.right*(2.09f*Sin(PI*intro));
        eye.transform.LookAt(
            Vector3.Lerp(Forest.Point(d + 3.8f, camX * .61f) + Vector3.up * (.69f + .26f * trail.Rise),
                         pos + Vector3.up * .62f + rot*Vector3.forward*.14f, SmoothStep(0,1,intro*3.4f)));
        if(!steady)eye.transform.Rotate(0,0,-lean*1.85f);
        eye.fieldOfView = 56 - 2*intro + (trail.Speed - 10.5f)*.49f + (steady?0:trail.Rise*2.4f);
        clouds.Draw(d, tick, eye, ultra, weather);
        ambience.Draw(trail,mode==Mode.Run||mode==Mode.Result,ultra,sound,clouds.Wet,trail.dead,picked);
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
            Text("CITY LIGHTS",15,y+42,360,51,36,white);
            Text("Chase the sunset through the city.",15,y+93,360,40,15,white);
            for(int i=0;i<27;i++)
            {
                float height=28+Abs(Sin(i*1.37f))*54;
                Panel(35+i*12,y+227-height,11,height,new Color(.11f,.33f,.29f));
                for(int j=0;j<height/10-1;j++)if((i+j)%3==1)Panel(38+i*12,y+217-j*10,4,3,honey);
            }
            float wait=ads.bonus?5:2;
            Panel(35,y+230,320*Clamp01(ads.elapsed/wait),3,honey);
            bool ready=ads.elapsed>=wait;
            if(Btn(ready?(ads.bonus?"CLAIM DOUBLE PAWS":"CONTINUE"):"DEMO   /   "+CeilToInt(wait-ads.elapsed)+" s",35,y+251,320,52,ready)&&ready)
            {if(ads.bonus)Pay();ads.Close();}
            if(Btn(ads.bonus?"SKIP REWARD":"CLOSE",105,y+316,180,46))ads.Close();
            return;
        }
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
            if(Btn("DEN  /  GOALS",30,124,161,42)){page=0;book.Date(Journal.Today);mode=Mode.Den;}
            if(Btn("HOW TO PLAY",199,124,161,42))mode=Mode.Guide;
            float y=H-313;
            Panel(17,y,356,229,night);
            if(Btn("PACE     /     "+Journal.Pace[pace]+"     >",30,y+86,330,41)){
                pace=(pace+1)%3;PlayerPrefs.SetInt("pace",pace);PlayerPrefs.Save();ResetTrail();
            }
            Text("BEST   "+best+" m         /         "+purse+" PAWS",24,y+4,342,30,13,mint);
            if(Btn("<",30,y+37,46,42)) {selected=(selected+3)%4;ResetTrail();}
            Text(Trail.Areas[selected],76,y+37,238,42,16,white);
            if(Btn(">",314,y+37,46,42)){selected=(selected+1)%4;ResetTrail();}
            if(Btn("START RUN",30,y+135,216,55,true)){ResetTrail();mode=Mode.Run;ads.Banner(false);}
            if(Btn("SETTINGS",253,y+135,107,55)){back=mode;mode=Mode.Settings;}
            Text("Swipe left or right to steer, up to jump, down to duck",20,y+192,350,32,12,white);
            if(!ads.online){
                Panel(35,H-69,320,50,dark);
                Text("DEMO AD",40,H-64,84,40,12,honey);
                Text("Discover all four trails in Dumna",123,H-64,229,40,13,white);
            }
        }
        else if(mode==Mode.Run)
        {
            Panel(15,12,296,64,night);
            Text(Metres+" m",26,10,150,44,25,white,TextAnchor.MiddleLeft);
            Text(Trail.Areas[trail.zone],27,47,164,20,12,mint,TextAnchor.MiddleLeft);
            Text(trail.paws+" PAWS",172,16,124,49,flash>0?21:16,honey,TextAnchor.MiddleRight);
            Panel(22,71,282*Repeat(trail.distance/200,1),3,honey);
            if(Btn("II",318,12,56,64)){mode=Mode.Pause;pad.Clear();}
            if(resume>0){Panel(123,H/2-47,144,94,night);Text(CeilToInt(resume).ToString(),123,H/2-47,144,94,48,honey);return;}
            RunTips(H);
        }
        else if(mode==Mode.Settings)
        {
            float y=H*.5f-286;
            Panel(20,y,350,572,dark);
            Text("SETTINGS",25,y+9,340,54,29,honey);
            if(Btn("Ultra graphics      "+(ultra?"ON":"OFF"),38,y+72,314,48))ultra=!ultra;
            if(Btn("Monsoon weather      "+(weather?"ON":"OFF"),38,y+127,314,48))weather=!weather;
            if(Btn("Sound effects      "+(sound?"ON":"OFF"),38,y+182,314,48))sound=!sound;
            if(Btn("Swipe sensitivity      "+(responsive?"HIGH":"NORMAL"),38,y+237,314,48))responsive=!responsive;
            if(Btn("Steady camera      "+(steady?"ON":"OFF"),38,y+292,314,48))steady=!steady;
            if(Btn("Google test ads      "+(ads.online?"ON":"OFF"),38,y+347,314,48))ads.Connect(!ads.online);
            Text("ON connects to Google for this session.\nOFF uses local demos. No real ad revenue.",25,y+397,340,46,12,mint);
            if(Btn("Hints   "+(hints?"ON":"OFF"),38,y+447,151,46))hints=!hints;
            if(Btn(lowPower?"30 FPS":"60 FPS",201,y+447,151,46))lowPower=!lowPower;
            if(Btn("DONE",38,y+505,314,50,true))Apply();
        }
        else
        {
            float y=H*.5f-185;
            bool end=mode==Mode.Result;
            Panel(20,y,350,370,dark);
            Text(end?(record?"NEW BEST":"TRAIL ENDED"):"PAUSED",26,y+12,338,53,29,honey);
            Text(Metres+" m     /     "+trail.paws*(doubled?2:1)+" PAWS",32,y+66,326,36,20,white);
            Text(end?CrashTip():Trail.Areas[trail.zone],28,y+100,334,24,14,mint);
            Text(dailyBonus>0?"DAILY BONUS  +"+dailyBonus+" PAWS":Journal.Pace[pace]+"    /    BEST CHAIN  "+trail.peak,28,y+121,334,22,12,honey);
            if(Btn(end?"RUN AGAIN":"RESUME",39,y+147,312,55,true))
            {
                if(end){ResetTrail();mode=Mode.Run;}else Resume();
            }
            if(end&&!doubled&&trail.paws>0){
                if(Btn("WATCH DEMO AD   /   DOUBLE PAWS",39,y+213,312,55))ads.Begin(true);
            }else Text(doubled?"DOUBLE PAWS CLAIMED":"BEST   "+best+" m",38,y+213,314,55,15,honey);
            if(Btn("SETTINGS",39,y+279,151,54)){back=mode;mode=Mode.Settings;}
            if(Btn("HOME",200,y+279,151,54)){if(!end)Finish(false);ResetTrail();mode=Mode.Home;}
        }
    }
}
}
