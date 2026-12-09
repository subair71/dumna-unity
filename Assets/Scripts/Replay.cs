using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame
{
    struct Sample
    {
        public float time,d,x,air,crouch,impact,cycles,lean,follow;
    }
    readonly Sample[] tape=new Sample[100];
    int written, cursor;
    float playback;
    Trail review;
    void Remember(){
        if(written>0&&!trail.dead&&tick-tape[(written-1)%100].time<.015f)return;
        tape[written++%100]=new Sample{time=tick,d=trail.distance,x=trail.x,air=trail.air,
            crouch=trail.crouch,impact=trail.impact,cycles=trail.cycles,lean=lean,follow=follow};
    }
    void Replay(){
        cursor=Max(0,written-100);
        while(cursor<written-2&&tape[cursor%100].time<tick-1.23f)cursor++;
        playback=tape[cursor%100].time;
        review=new Trail(1);review.Configure(pace,book.levels);review.StartAt(selected);
        review.markers.Clear();
        foreach(var m in trail.markers)if(m.IsHazard)review.markers.Add(m);
        mode=Mode.Replay;
    }
    void ReplayStep(){
        playback+=Time.unscaledDeltaTime*.44f;
        if(playback>=tick||Input.GetKeyDown(KeyCode.Escape)){
            mode=Mode.Result;review=null;RenderFrame();return;
        }
        while(cursor<written-2&&tape[(cursor+1)%100].time<playback)cursor++;
        var a=tape[cursor%100];var b=tape[(cursor+1)%100];
        float w=InverseLerp(a.time,b.time,playback);
        review.distance=Lerp(a.d,b.d,w);review.x=Lerp(a.x,b.x,w);
        review.cycles=Lerp(a.cycles,b.cycles,w);review.impact=Lerp(a.impact,b.impact,w);
        review.air=Abs(a.air-b.air)>.5f?b.air:Lerp(a.air,b.air,w);
        review.crouch=Lerp(a.crouch,b.crouch,w);
        var actual=trail;float savedLean=lean,savedFollow=follow,savedTick=tick;
        trail=review;lean=Lerp(a.lean,b.lean,w);follow=Lerp(a.follow,b.follow,w);tick=playback;
        RenderFrame();
        trail=actual;lean=savedLean;follow=savedFollow;tick=savedTick;
    }
    int challenge,quality,fps,actualFPS;
    bool haptics;
    float sampleSeconds;
    int framesSeen;
    Wildlife wildlife;
    static readonly string[] graphics={"LOW","MEDIUM","HIGH","ULTRA"};
    static readonly int[] targets={30,60,90,0};
    static readonly float[] renderScales={.68f,.81f,.91f,1f}, shadowDistances={0f,0f,25f,43f};
    void Quality(){
        ultra=quality>=2;
        actualFPS=targets[fps];
        if(actualFPS==0)actualFPS=Screen.currentResolution.refreshRateRatio.value>=89?90:60;
        Application.targetFrameRate=actualFPS;
        sampleSeconds=0;framesSeen=0;
        var pipeline=UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        if(pipeline!=null){
            pipeline.renderScale=renderScales[quality];
            pipeline.shadowDistance=shadowDistances[quality];
            pipeline.msaaSampleCount=quality==3?2:1;
        }
    }
    void Budget(){
        if(fps!=3)return;
        sampleSeconds+=Time.unscaledDeltaTime;framesSeen++;
        if(sampleSeconds<4)return;
        if(framesSeen/sampleSeconds<actualFPS*.76f&&actualFPS>30){
            actualFPS=actualFPS==90?60:30;Application.targetFrameRate=actualFPS;
        }
        sampleSeconds=0;framesSeen=0;
    }
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaClass hapticBridge;
    AndroidJavaObject hapticHost;
#endif
    // JNI handles are looked up once: the old version created three Java references on every hit.
    void Pulse(){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!haptics)return;
        try{
            if(hapticBridge==null){
                using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    hapticHost=player.GetStatic<AndroidJavaObject>("currentActivity");
                hapticBridge=new AndroidJavaClass("com.bilvok.dumna.DumnaAds");
            }
            hapticBridge.CallStatic("pulse",hapticHost);
        }catch(System.Exception){haptics=false;}
#endif
    }
    void ReleasePulse(){
#if UNITY_ANDROID && !UNITY_EDITOR
        hapticBridge?.Dispose();hapticHost?.Dispose();hapticBridge=null;hapticHost=null;
#endif
    }
}
}
