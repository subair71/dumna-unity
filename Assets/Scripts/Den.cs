using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame
{
    static readonly string[] tabs={"TODAY","SKILLS","SKIN STORE"};
    static readonly string[] help={
        "Swipe left or right to steer","Dodge rocks and fallen trees.",
        "Swipe up to jump","Clear logs and fallen trees.",
        "Swipe down to duck","Pass under branches or dive from a jump.",
        "Follow the gold trail","Every 10 coins in a row adds 5 coins.",
        "Look for power-ups","Green shields, red magnets and purple 2x.",
        "Spend coins in the Den","Save 25 for one continue per run."
    };
    void HomeMenu()
    {
        mode=Mode.Home;
        ResetTrail();
        RenderFrame();
    }
    void DenMenu(float H)
    {
        float y=(H-548)/2;
        Panel(16,y,358,548,dark);
        Text("THE DEN",33,y+9,324,46,28,honey);
        Text(purse+" COINS     /     "+book.runs+" RUNS",27,y+55,336,23,14,mint);
        for(int i=0;i<3;i++)
            if(Btn(tabs[i],31+i*111,y+90,105,45,page==i))page=i;
        for(int i=0;i<3;i++)
        {
            float a=y+150+91*i;
            Panel(30,a,330,82,night);
            if(page==0)
            {
                int goal=book.Goal(i), value=book.progress[i];
                bool done=(book.mask&(1<<i))!=0;
                Text(book.Mission(i),43,a+6,223,26,16,Color.white,TextAnchor.MiddleLeft);
                Text(done?"PAID":"+"+Journal.Prize[i]+" COINS",249,a+6,98,26,13,honey,TextAnchor.MiddleRight);
                Text(value+" / "+goal,43,a+33,304,20,13,mint,TextAnchor.MiddleLeft);
                Panel(43,a+60,304,6,new Color(.15f,.26f,.23f));
                if(value>0)Panel(43,a+60,304f*value/goal,6,done?mint:honey);
            }
            else if(page==1)
            {
                int level=book.levels[i], cost=book.Cost(i), duration=(i==0?8:i==1?7:10)+2*level;
                Text(Journal.Skills[i],42,a+10,167,31,17,Color.white,TextAnchor.MiddleLeft);
                Text("LEVEL "+level+" / 3     "+duration+" sec",42,a+42,167,23,13,mint,TextAnchor.MiddleLeft);
                if(Btn(level==3?"MAX":cost+" COINS",215,a+17,131,48,level<3&&purse>=cost)&&book.Upgrade(i))book.Save();
            }
            else
            {
                bool own=(book.owned&(1<<i))!=0;
                Text(Journal.Names[i],42,a+7,170,33,17,Color.white,TextAnchor.MiddleLeft);
                Panel(42,a+47,134,15,i==0?new Color(.86f,.36f,.08f):i==1?Color.white:honey);
                for(int j=0;j<7;j++)Panel(51+19*j,a+47,5,15,dark);
                string label=i==book.outfit?"WORN":own?"EQUIP":Journal.Prices[i]+" COINS";
                if(Btn(label,215,a+17,131,48,i!=book.outfit&&(own||purse>=Journal.Prices[i]))&&i!=book.outfit&&book.Equip(i)){
                    cat.SetCoat(i);book.Save();LogEvent("skin_equipped",i);HomeMenu();return;
                }
            }
        }
        Text(page==0?"Automatic rewards at run end   /   Resets 00:00 UTC":page==1?"Each upgrade adds two seconds.":"Unlocking a coat equips it immediately.",20,y+422,350,24,12,mint);
        Text("LIFETIME   "+book.metres+" m     /     BEST CHAIN   "+book.bestChain,20,y+448,350,25,13,Color.white);
        if(Btn("BACK TO TRAIL",31,y+483,327,49,true))HomeMenu();
    }
    void GuideMenu(float H)
    {
        float y=(H-544)/2;
        Panel(16,y,358,544,dark);
        Text("HOW TO PLAY",20,y+11,350,46,26,honey);
        for(int i=0;i<6;i++){
            float a=y+62+i*69;
            Text(help[2*i],36,a,320,28,17,Color.white,TextAnchor.MiddleLeft);
            Text(help[2*i+1],36,a+27,320,25,14,mint,TextAnchor.MiddleLeft);
        }
        if(Btn("GOT IT",31,y+480,328,49,true))HomeMenu();
    }
    string CrashTip()=>trail.crash==Token.Arch?"Swipe down to duck under branches":
        trail.crash==Token.Log?"Swipe up to jump over low obstacles":"Change lanes to dodge boulders";
    void RescueMenu(float H)
    {
        float y=(H-354)/2;
        Panel(16,y,358,354,dark);
        Text("CONTINUE?",20,y+13,350,45,28,honey);
        Text(CrashTip(),20,y+64,350,24,14,Color.white);
        Text("3 seconds of protection   /   Once per run",20,y+90,350,24,14,mint);
        Text("AVAILABLE   "+purse+" COINS",20,y+115,350,24,13,honey);
        if(release)Text("Spend coins to return to the trail.",26,y+152,338,52,16,mint);
        if(!release&&Btn("WATCH TEST AD   /   EXTRA LIFE",32,y+152,326,52,true)){ads.Begin(true);return;}
        if(Btn(purse>=25?"CONTINUE    /    25 COINS":"NEED 25 COINS TO CONTINUE",32,y+216,326,51)&&book.Rescue(trail)){
            book.Save();Resume();return;
        }
        if(Btn("END RUN",32,y+281,326,51))Finish();
    }
    static int Seconds(float t)=>t>0?Min(63,CeilToInt(t)):0;
    void RunTips(float H)
    {
        int safe=Seconds(trail.protection),shield=Seconds(trail.shield),bonus=Seconds(trail.bonus),magnet=Seconds(trail.magnet);
        if(powerHud.Stale(safe|shield<<6|bonus<<12|magnet<<18))
            powerHud.text=(safe>0?"SAFE "+safe+"s    ":"")+(shield>0?"SHIELD "+shield+"s    ":"")+
                (bonus>0?"2x "+bonus+"s    ":"")+(magnet>0?"MAGNET "+magnet+"s":"");
        string power=powerHud.text;
        if(power.Length>0){Panel(22,86,346,33,night);Text(power,22,86,346,33,13,honey);}
        if(unlocked>tick||streak>0||Repeat(trail.distance,200)<19){
            Panel(76,134,238,42,night);
            Text(unlocked>tick?"UNLOCKED  /  "+newMap:streak>0?"STREAK    +5 COINS":Trail.Areas[trail.zone],76,134,238,42,unlocked>tick?14:17,streak>0?honey:Color.white);
        }
        if(!hints)return;
        foreach(var m in trail.markers)
        {
            if(m.used||!m.IsHazard||Abs(m.lane-trail.x)>.52f)continue;
            float left=(m.at-trail.distance-.52f)/trail.Speed;
            if(left>1.35f||left<trail.protection)continue;
            bool now=left<=.69f||m.type==Token.Rock;
            string label=m.type==Token.Log?(now?"SWIPE UP":"GET READY TO JUMP"):
                         m.type==Token.Arch?(now?"SWIPE DOWN":"GET READY TO DUCK"):"CHANGE LANE";
            Panel(84,H-92,222,50,night);
            Text(label,84,H-92,222,44,16,now?honey:mint);
            Panel(96,H-51,198*Clamp01(left/1.35f),3,honey);
            break;
        }
    }
}
}
