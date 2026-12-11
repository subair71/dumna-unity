using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // No network requests until the player supplies a host and taps a network action.
    [System.Serializable] sealed class Reply {public string board;public Journal state; public int revision;}
    string hostUrl="",pairing="",board="";
    bool busy,confirmRestore;
    int failures;
    string savedEndpoint;
    void StartSync(){
        hostUrl=PlayerPrefs.GetString("campUrl","");
        pairing=PlayerPrefs.GetString("campKey","");
        savedEndpoint=hostUrl;
        failures=PlayerPrefs.GetInt("failures");
        Application.logMessageReceived+=Fault;
    }
    void StopSync(){Application.logMessageReceived-=Fault;}
    void Fault(string message,string stack,LogType type){
        if(type!=LogType.Exception&&type!=LogType.Error)return;
        if(failures>=99999)return;
        failures++;
        PlayerPrefs.SetInt("failures",failures);
        PlayerPrefs.SetString("lastFault",type.ToString());
    }
    void Request(string action){
        confirmRestore=false;
        if(!System.Uri.TryCreate(hostUrl,System.UriKind.Absolute,out var url)||url.Scheme!="https"||url.UserInfo!=""||url.Query!=""||url.Fragment!=""){
            notice="Enter the HTTPS game server URL.";return;
        }
        if(pairing.Length!=32||!System.Text.RegularExpressions.Regex.IsMatch(pairing,"^[0-9a-f]{32}$")){
            notice="Create or enter a private sync key.";return;
        }
        if(!string.IsNullOrEmpty(savedEndpoint)&&savedEndpoint!=hostUrl&&pairing==PlayerPrefs.GetString("campKey")){
            notice="Create a new key for a different server.";return;
        }
        StartCoroutine(Exchange(action));
    }
    IEnumerator Exchange(string action){
        busy=true;notice="";
        var fingerprint=hostUrl+pairing;
        int rev=PlayerPrefs.GetString("syncOwner")==fingerprint?PlayerPrefs.GetInt("syncRev"):0;
        string payload=action=="save"?JsonUtility.ToJson(new Reply{state=book,revision=rev}):action=="errors"?"{\"count\":"+failures+"}":"{}";
        using(var req=new UnityWebRequest(hostUrl+"/"+action,"POST")){
            req.timeout=12;req.redirectLimit=0;
            req.uploadHandler=new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
            req.downloadHandler=new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type","application/json");
            req.SetRequestHeader("Authorization","Bearer "+pairing);
            yield return req.SendWebRequest();
            busy=false;
            if(req.result!=UnityWebRequest.Result.Success){
                notice=req.responseCode==409?"Newer cloud save. Load or use a new key.":req.responseCode==404?"Save not found.":"Sync unavailable. Local game preserved.";
                yield break;
            }
            try{
                var r=JsonUtility.FromJson<Reply>(req.downloadHandler.text);
                if(action=="load"){
                    if(r.state==null||!r.state.Valid())throw new System.FormatException();
                    // Restore only on the visible confirmation screen.
                    if(mode!=Mode.Camp||camp.section!=3)throw new System.OperationCanceledException();
                    r.state.Save();book.Load();cat.SetCoat(book.outfit);
                }
                if(action=="save"||action=="load"){
                    PlayerPrefs.SetInt("syncRev",r.revision);PlayerPrefs.SetString("syncOwner",fingerprint);
                    PlayerPrefs.SetString("campKey",pairing);PlayerPrefs.SetString("campUrl",hostUrl);
                    savedEndpoint=hostUrl;PlayerPrefs.Save();
                }
                board=r.board??"";
                notice=action=="save"?"Progress saved":action=="load"?"Progress restored":action=="errors"?"Error count submitted":"Longest runs";
            }catch(System.Exception){notice="Invalid response from server.";}
        }
    }
}
public sealed partial class Journal
{
    public bool Valid(){
        if(spinSlot<0||spinSlot>7||spinDay>Today+1||maps<0||maps>15||referralTotal<0||referralTotal>100000)return false;
        if(wallet<0||wallet>100000000||metres<0||metres>1000000000||longest<0||longest>metres||
           outfit<0||outfit>=Names.Length||owned<1||owned>=(1<<Names.Length)||day>Today+1||gift>Today+1||boxes<0||boxes>1000000||
           levels==null||levels.Length!=3||records==null||records.Length!=3||progress==null||progress.Length!=3)return false;
        if(missionSet<0||missionSet>10000||missionProgress==null||missionProgress.Length!=3)return false;
        // Saves from the 30-level version carry 31 entries; widen them to the current level count.
        if(levelStars!=null&&levelStars.Length>=31&&levelStars.Length<Trail.MaxLevel+1)System.Array.Resize(ref levelStars,Trail.MaxLevel+1);
        if(levelOpen<1||levelOpen>Trail.MaxLevel||levelPick<1||levelPick>levelOpen||levelStars==null||levelStars.Length!=Trail.MaxLevel+1)return false;
        if(chests<0||chests>15)return false;
        foreach(int s in levelStars)if(s<0||s>3)return false;
        if(headStarts<0||headStarts>HeadStartMax)return false;
        for(int i=0;i<3;i++)if(missionProgress[i]<0||levels[i]<0||levels[i]>3||records[i]<0||records[i]>longest||progress[i]<0||progress[i]>500)return false;
        return true;
    }
}
}
