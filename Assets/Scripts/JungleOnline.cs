using UnityEngine;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // Native Firebase / Play Billing bridge. Menus that use it live in Views/.
    int services;
    bool release=true;
    const string PrivacyPage="https://dumna-privacy.subair-info7.chatgpt.site/";
    string[] leaders=new string[0];
    string myCode="",inputCode="",priceAds="",pricePack="";
    bool HasFirebase=>(services&1)!=0;
    bool PlayStore=>(services&2)!=0;
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaClass nativeServices;
    AndroidJavaObject gameActivity;
#endif
    void StartServices(){
#if UNITY_ANDROID && !UNITY_EDITOR
        try{
            nativeServices=new AndroidJavaClass("com.bilvok.dumna.JungleServices");
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                gameActivity=player.GetStatic<AndroidJavaObject>("currentActivity");
            release=nativeServices.CallStatic<bool>("isPlay",gameActivity);
            services=nativeServices.CallStatic<int>("start",gameActivity,prefs.metrics);
        }catch(System.Exception){services=0;}
#endif
    }
    void StopServices(){
#if UNITY_ANDROID && !UNITY_EDITOR
        try{nativeServices?.CallStatic("stop");}catch(System.Exception){}
        nativeServices?.Dispose();gameActivity?.Dispose();
#endif
    }
    void LogEvent(string name,int amount){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(prefs.metrics&&HasFirebase)try{nativeServices.CallStatic("event",name,amount);}catch(System.Exception){}
#endif
    }
    void PollStore(){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(services==0||Time.frameCount%12!=0)return;
        string line;
        try{
            for(int i=0;i<8;i++){
                line=nativeServices.CallStatic<string>("poll");
                if(string.IsNullOrEmpty(line))break;
                HandleServiceMessage(line);
            }
        }catch(System.Exception){notice="Service temporarily unavailable";}
#endif
    }
    static bool Has(string line,string prefix)=>line.StartsWith(prefix,System.StringComparison.Ordinal);
    // One malformed message from the native side is ignored instead of aborting the whole batch.
    void HandleServiceMessage(string line){
        if(line=="removed"){
            leaders=new string[0];myCode=inputCode="";book.referralTotal=0;book.Save();
            notice="No online profile remains";
        }
        else if(Has(line,"msg:"))notice=line.Substring(4);
        else if(Has(line,"price:dumna_remove_ads:"))priceAds=line.Substring(line.LastIndexOf(':')+1);
        else if(Has(line,"price:dumna_starter:"))pricePack=line.Substring(line.LastIndexOf(':')+1);
        else if(line=="owned:dumna_remove_ads"){book.adFree=true;book.Save();ads.Connect(false);notice="Automatic ads removed";}
        else if(line=="owned:dumna_starter"){if(book.Starter()){book.Save();notice="Starter pack unlocked";}}
        else if(Has(line,"top:"))leaders=line.Substring(4).Split('|');
        else if(Has(line,"code:")){
            var fields=line.Split(':');
            if(fields.Length<3)return;
            myCode=fields[1];
            if(int.TryParse(fields[2],System.Globalization.NumberStyles.None,System.Globalization.CultureInfo.InvariantCulture,out int count)){
                int gift=book.CreditInvites(count);
                if(gift>0){book.Save();LogEvent("invite_reward",gift);notice="You earned "+gift+" coins";}
                else notice="Ranking refreshed";
            }
        }
    }
    void RefreshSocial(bool redeem=false){
        if(!HasFirebase){notice="Online ranking requires Firebase setup";return;}
        if(redeem&&(book.longest<100||!System.Text.RegularExpressions.Regex.IsMatch(inputCode,"^[A-Z0-9]{10}$"))){
            notice="Run 100 m and enter a 10-character code";return;
        }
        notice="Connecting...";
#if UNITY_ANDROID && !UNITY_EDITOR
        nativeServices.CallStatic("rank",book.longest,redeem?inputCode:"");
#endif
    }
    void Buy(int index){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(PlayStore)nativeServices.CallStatic("buy",gameActivity,index);
#endif
    }
    void RestorePurchases(){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(PlayStore)nativeServices.CallStatic("restore");else notice="Test items are stored locally";
#endif
    }
    void ToggleMetrics(string unavailable){
        if(!HasFirebase){notice=unavailable;return;}
        prefs.metrics=!prefs.metrics;prefs.SaveMetrics();
#if UNITY_ANDROID && !UNITY_EDITOR
        nativeServices.CallStatic("consent",prefs.metrics);
#endif
    }
    void DeleteOnlineProfile(){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(HasFirebase){notice="Deleting online profile...";nativeServices.CallStatic("removeGuest");}
        else notice="Use Privacy for deletion help";
#endif
    }
}
public sealed partial class Journal
{
    public int CreditInvites(int count){
        if(count<=referralTotal||count>100000)return 0;
        int add=50*(count-referralTotal);referralTotal=count;wallet+=add;return add;
    }
}
}
