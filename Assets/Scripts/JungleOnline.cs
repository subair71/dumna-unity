using UnityEngine;
namespace Dumna
{
public sealed partial class DumnaGame
{
    int services;
    bool release=true, confirmDelete;
    const string PrivacyPage="https://dumna-privacy.subair-info7.chatgpt.site/";
    void PrivacyMenu(float y){
        Text("PLAYER PRIVACY",20,y+139,350,35,19,honey);
        Text("Running and rewards work offline. Ranking shares\nyour guest ID, best distance and referral activity.",22,y+180,346,54,13,mint);
        if(Btn("PRIVACY POLICY AND SUPPORT",31,y+242,328,44))Application.OpenURL(PrivacyPage);
        if(Btn(confirmDelete?"CONFIRM DELETE GUEST":"DELETE ONLINE PROFILE",31,y+297,328,44)){
            if(!confirmDelete){confirmDelete=true;notice="Tap again to permanently delete online data.";}
            else{
                confirmDelete=false;
#if UNITY_ANDROID && !UNITY_EDITOR
                if(HasFirebase){notice="Deleting online profile...";nativeServices.CallStatic("removeGuest");}
                else notice="Use Privacy for deletion help";
#endif
            }
        }
        Text("Deletes the guest account, score and referral record.\nLocal progress stays on this device.",20,y+349,350,50,13,Color.white);
        if(confirmDelete&&Btn("CANCEL",70,y+400,250,36)){confirmDelete=false;notice="";}
    }
    bool metrics;
    string[] leaders=new string[0];
    string myCode="",inputCode="",priceAds="",pricePack="";
    bool HasFirebase=>(services&1)!=0;
    bool PlayStore=>(services&2)!=0;
#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaClass nativeServices;
    AndroidJavaObject gameActivity;
#endif
    void StartServices(){
        metrics=PlayerPrefs.GetInt("metrics")==1;
#if UNITY_ANDROID && !UNITY_EDITOR
        try{
            nativeServices=new AndroidJavaClass("com.bilvok.dumna.JungleServices");
            using(var player=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                gameActivity=player.GetStatic<AndroidJavaObject>("currentActivity");
            release=nativeServices.CallStatic<bool>("isPlay",gameActivity);
            services=nativeServices.CallStatic<int>("start",gameActivity,metrics);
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
        if(metrics&&HasFirebase)try{nativeServices.CallStatic("event",name,amount);}catch(System.Exception){}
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
    void SocialMenu(float H){
        float y=(H-574)/2;
        Panel(13,y,364,574,dark);
        Text("JUNGLE RANKS",20,y+10,350,43,25,honey);
        Text("YOUR BEST   "+book.longest+" m",25,y+56,340,23,14,mint);
        if(leaders.Length==0){
            Text(HasFirebase?"Submit your best to join the top 10":"OFFLINE   /   PERSONAL RECORDS",20,y+96,350,30,15,Color.white);
            for(int j=0;j<3;j++)Text(Journal.Pace[j]+"     /     "+book.records[j]+" m",25,y+136+j*29,340,26,15,mint);
        }
        for(int i=0;i<10&&i<leaders.Length;i++){
            if(leaders[i]=="")break;
            Text((i+1)+"    "+leaders[i],28,y+82+i*20,334,20,14,(myCode.Length>0&&leaders[i].StartsWith(myCode,System.StringComparison.Ordinal))?honey:Color.white);
        }
        if(Btn("REFRESH",28,y+288,135,43))RefreshSocial();
        if(Btn(myCode==""?"INVITE CODE":"COPY "+myCode,171,y+288,190,43,true)){
            if(myCode=="")RefreshSocial();else{GUIUtility.systemCopyBuffer=myCode;notice="Invite code copied";}
        }
        Text("After 100 m, enter a friend's code once.",21,y+339,348,25,14,mint);
        Text("Both players receive 50 coins on refresh.",21,y+362,348,24,14,mint);
        inputCode=GUI.TextField(new Rect(28,y+398,193,42),inputCode,10).Trim().ToUpperInvariant();
        if(Btn("REDEEM",227,y+398,134,42))RefreshSocial(true);
        Text(notice,20,y+446,350,33,13,honey);
        Text("Ranking shares a player ID and best distance.",19,y+477,352,26,12,mint);
        if(Btn("BACK TO CAMP",28,y+512,333,46)){notice="";mode=Mode.Camp;}
    }
    void Buy(int index){
#if UNITY_ANDROID && !UNITY_EDITOR
        if(PlayStore)nativeServices.CallStatic("buy",gameActivity,index);
#endif
    }
    void Shop(float y){
        if(release){
            Text("JUNGLE STORE",20,y+145,350,30,18,honey);
            if(Btn("TIGER SKINS    /    "+purse+" COINS",31,y+188,328,48,true)){page=2;mode=Mode.Den;return;}
            if(Btn("UPGRADE SKILLS",31,y+246,328,47)){page=1;mode=Mode.Den;return;}
            Text("Optional Firebase Analytics uses an installation ID,\ndevice information and events to measure play.",19,y+303,352,53,13,mint);
            if(Btn(metrics?"TURN ANALYTICS OFF":"TURN ANALYTICS ON",31,y+366,328,47)){
                if(!HasFirebase){notice="Analytics unavailable";return;}
                metrics=!metrics;PlayerPrefs.SetInt("metrics",metrics?1:0);PlayerPrefs.Save();
#if UNITY_ANDROID && !UNITY_EDITOR
                nativeServices.CallStatic("consent",metrics);
#endif
            }
            return;
        }
        Text(PlayStore?"GOOGLE PLAY":"TEST STORE    /    NO REAL PAYMENTS",21,y+143,348,31,14,mint);
        if(Btn("TIGER SKINS    /    "+purse+" COINS",31,y+179,328,43,true)){page=2;mode=Mode.Den;return;}
        string first=book.adFree?(PlayStore?"ADS REMOVED":"RESTORE TEST ADS"):PlayStore?"REMOVE ADS    "+priceAds:"TEST REMOVE ADS";
        if(Btn(first,31,y+229,328,44)){
            if(!PlayStore){book.adFree=!book.adFree;book.Save();if(book.adFree)ads.Connect(false);}
            else if(!book.adFree)Buy(0);
        }
        if(Btn(book.starter?"STARTER CLAIMED":PlayStore?"STARTER PACK   "+pricePack:"TEST STARTER PACK",31,y+280,328,44)&&!book.starter){
            if(PlayStore)Buy(1);
            else if(book.Starter()){book.Save();notice="White tiger and 60 coins added";}
        }
        Text("Starter pack includes a white tiger and 60 coins.",20,y+329,350,26,13,mint);
        if(Btn("RESTORE",31,y+365,135,47)){
#if UNITY_ANDROID && !UNITY_EDITOR
            if(PlayStore)nativeServices.CallStatic("restore");else notice="Test items are stored locally";
#endif
        }
        if(Btn(metrics?"Analytics on":"Analytics off",173,y+365,186,47)){
            if(!HasFirebase){notice="Firebase configuration required";return;}
            metrics=!metrics;PlayerPrefs.SetInt("metrics",metrics?1:0);PlayerPrefs.Save();
#if UNITY_ANDROID && !UNITY_EDITOR
            nativeServices.CallStatic("consent",metrics);
#endif
        }
        Text("Opt in to share game events with Firebase.",20,y+414,350,24,12,mint);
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
