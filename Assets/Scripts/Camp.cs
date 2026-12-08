using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame
{
    string notice="";
    int section;
    static readonly string[] pages={"EVENTS","BADGES","DEMO","SYNC"};
    void Camp(float H){
        float y=(H-552)/2;
        Panel(14,y,362,552,dark);
        Text("TRAIL CAMP",21,y+10,348,45,27,honey);
        Text("LEVEL "+book.Level+"     /     "+purse+" PAWS     /     "+book.metres+" m",20,y+57,350,24,14,mint);
        for(int i=0;i<4;i++)if(Btn(pages[i],24+86*i,y+92,82,43,i==section)){section=i;notice="";confirmRestore=false;}
        if(section==0){
            Text("DAILY VISIT    /    "+book.consecutive+" DAYS",24,y+151,342,30,16,Color.white);
            bool available=book.gift<book.day;
            if(Btn(available?"CLAIM "+book.daily+" PAWS":"COLLECTED TODAY",31,y+187,328,48,available)&&available){
                notice="Received "+book.Claim(Journal.Today)+" paws";book.Save();
            }
            Text("WEEKLY    /    "+book.weekly+" of 3000 m",24,y+250,342,30,16,Color.white);
            Panel(35,y+287,320,7,night);
            if(book.weekly>0)Panel(35,y+287,320f*book.weekly/3000,7,mint);
            Text(book.weeklyPaid?"WEEKLY REWARD COLLECTED":"Finish for 125 paws and a chest",25,y+304,340,26,14,mint);
            if(Btn("OPEN MYSTERY CHEST    /    "+book.boxes,31,y+347,328,49,book.boxes>0)){
                int win=book.OpenBox();notice=win>0?"Found "+win+" paws":"Earn chests with badges and levels";book.Save();
            }
            Text("Next level in "+(500-book.metres%500)+" m",22,y+409,346,25,14,Color.white);
        }
        if(section==1){
            for(int i=0;i<6;i++){
                bool got=(book.medals&(1<<i))!=0;
                float a=y+150+42*i;
                Text(Journal.Badges[i],37,a,222,35,16,Color.white,TextAnchor.MiddleLeft);
                Text(got?"EARNED":"LOCKED",246,a,102,35,13,got?honey:mint,TextAnchor.MiddleRight);
            }
            Text("Best 60 seconds    /    "+book.bestTrial+" m",25,y+410,340,27,16,mint);
        }
        if(section==2){
            Text("TEST STORE    /    NO REAL PAYMENTS",21,y+155,348,36,14,mint);
            if(Btn(book.adFree?"RESTORE DEMO ADS":"REMOVE AUTOMATIC ADS",31,y+208,328,49)){
                book.adFree=!book.adFree;book.Save();if(book.adFree)ads.Connect(false);
            }
            if(Btn(book.starter?"STARTER PACK CLAIMED":"TEST STARTER PACK",31,y+277,328,49,!book.starter)&&book.Starter()){
                notice="White coat unlocked and 60 paws added";book.Save();
            }
            Text("White tiger and 60 paws, once per profile.",20,y+335,350,37,14,mint);
            Text("Optional reward ads remain available.",20,y+374,350,36,14,Color.white);
        }
        if(section==3)SyncMenu(y);
        Text(notice,23,y+439,344,39,13,honey);
        if(Btn("BACK TO TRAIL",31,y+486,328,49,true))HomeMenu();
    }
    void RouteInfo(float H){
        float d=trail.distance%800;
        string task=challenge==2?CeilToInt(Max(0,60-trail.elapsed))+" SEC":challenge==1?Max(0,800-Metres)+" m LEFT":"";
        if(task!=""){Panel(114,182,162,32,night);Text(task,114,182,162,32,15,mint);}
        string note=trail.near>0?"CLOSE CALL   +3":d>74&&d<100?"BRIDGE IN CENTRE   /   SWIM AT SIDES":
            d>=100&&d<140?(trail.Swim>.2f?"RIVER SWIM":"TIMBER BRIDGE"):
            d>=160&&d<180?"ROCK RIDGE":"";
        if(note!=""){Panel(28,H-144,334,37,night);Text(note,28,H-144,334,37,14,honey);}
    }
}
}
