using UnityEngine;
namespace Dumna
{
sealed class AdBreaks
{
    public bool active, bonus, online, native;
    public float elapsed;
    bool banner;
    int runs;
    float last=-100;
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaClass bridge;
    AndroidJavaObject host;
    void Invoke(string method,params object[] args)
    {
        try {bridge.CallStatic(method,args);}
        catch(System.Exception){online=false;native=false;}
    }
#endif
    public void Connect(bool enable)
    {
        if(enable==online)return;
#if UNITY_ANDROID && !UNITY_EDITOR
        try{
            if(bridge==null){
                bridge=new AndroidJavaClass("com.bilvok.dumna.DumnaAds");
                using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    host=player.GetStatic<AndroidJavaObject>("currentActivity");
            }
            online=enable;
            banner=false;
            Invoke(enable?"start":"stop",host);
        }catch(System.Exception){online=false;}
#endif
    }
    public void Banner(bool visible)
    {
        if(!online||visible==banner)return;
        banner=visible;
#if UNITY_ANDROID && !UNITY_EDITOR
        Invoke("banner",host,visible);
#endif
    }
    public void Open(){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!online||active||Time.realtimeSinceStartup-last<120)return;
        try{
            if(!bridge.CallStatic<bool>("readyOpen"))return;
            last=Time.realtimeSinceStartup;active=native=true;bonus=false;elapsed=0;
            Invoke("open",host);
        }catch(System.Exception){native=false;active=false;}
#endif
    }
    public void AfterRun()
    {
        if(++runs%3==0 && Time.realtimeSinceStartup-last>90)Begin(false);
    }
    public void Begin(bool reward)
    {
        if(active)return;
        elapsed=0;bonus=reward;active=true;native=false;
        last=Time.realtimeSinceStartup;
#if UNITY_ANDROID && !UNITY_EDITOR
        if(online){
            try{
                native=bridge.CallStatic<bool>("available",bonus);
                if(native)Invoke("show",host,bonus);
            }catch(System.Exception){native=false;}
        }
#endif
    }
    public bool Tick()
    {
        if(!active)return false;
        elapsed+=Mathf.Min(.1f,Time.unscaledDeltaTime);
#if UNITY_ANDROID && !UNITY_EDITOR
        if(native){
            try{
                int status=bridge.CallStatic<int>("poll");
                if(status==0 && elapsed<90)return false;
                native=false;
                if(status>0){active=false;return bonus&&status==2;}
                elapsed=0;
            }catch(System.Exception){native=false;elapsed=0;}
        }
#endif
        return false;
    }
    public void Close(){if(!native)active=false;}
    public void Dispose(){
        Connect(false);
#if UNITY_ANDROID && !UNITY_EDITOR
        host?.Dispose();bridge?.Dispose();
#endif
    }
}
}
