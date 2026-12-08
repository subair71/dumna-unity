using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class Journal
{
    public int maps=1,spinDay,spinSlot,referralTotal;
    public static readonly int[] Entry={0,60,110,180};
    public static readonly int[] Prizes={10,20,15,50,10,25,15,75};
    public bool Open(int area)=>(maps&(1<<area))!=0;
    public bool Unlock(int area,bool discovered){
        if(area<0||area>3||Open(area))return false;
        if(!discovered){
            if(wallet<Entry[area])return false;
            wallet-=Entry[area];
        }
        maps|=1<<area;return true;
    }
    public int Spin(int today,int slot){
        if(today<=spinDay||slot<0||slot>=8||today<day)return 0;
        spinDay=today;spinSlot=slot;wallet+=Prizes[slot];return Prizes[slot];
    }
    public bool FreeLife(Trail run){
        if(!run.Revive())return false;
        saved++;return true;
    }
}
public sealed partial class DumnaGame
{
    Texture2D wheel;
    float spinStart=-10,fromAngle,endAngle,unlocked;
    string newMap="";
    bool Spinning=>Time.unscaledTime-spinStart<3.2f;
    void InitWheel(){
        wheel=new Texture2D(512,512,TextureFormat.RGBA32,false);
        var pixels=new Color32[512*512];
        Color[] colors={new Color(.09f,.31f,.25f),new Color(.75f,.38f,.10f),new Color(.12f,.44f,.35f),new Color(.58f,.19f,.075f)};
        for(int j=0;j<512;j++)for(int i=0;i<512;i++){
            float x=i-255.5f,y=j-255.5f,r=Sqrt(x*x+y*y);
            float a=Repeat(Atan2(x,y)*Rad2Deg+22.5f,360);
            Color c=colors[FloorToInt(a/45)%4];
            if(a%45<.65f||r>242||r<43)c=honey;
            if(r>249&&r<253||r<33)c=dark;
            if(r>255)c=Color.clear;
            pixels[j*512+i]=c;
        }
        wheel.SetPixels32(pixels);wheel.Apply(false,true);
        fromAngle=endAngle=-45*book.spinSlot;
    }
    void SpinMenu(float H){
        if(!wheel)InitWheel();
        float y=(H-534)/2;
        Panel(15,y,360,534,dark);
        Text("JUNGLE SPIN",25,y+13,340,46,27,honey);
        Text("One free spin daily    /    Resets at 00:00 UTC",20,y+58,350,27,13,mint);
        Vector2 center=new Vector2(195,y+237);
        float t=Clamp01((Time.unscaledTime-spinStart)/3.2f);
        float angle=Lerp(fromAngle,endAngle,1-Pow(1-t,4));
        var m=GUI.matrix;
        GUIUtility.RotateAroundPivot(angle,center);
        GUI.DrawTexture(new Rect(58,y+100,274,274),wheel);
        GUI.matrix=m;
        for(int i=0;i<8;i++){
            float a=(i*45+angle)*Deg2Rad;
            Text(Journal.Prizes[i].ToString(),center.x+Sin(a)*92-23,center.y-Cos(a)*92-17,46,34,20,Color.white);
        }
        for(int j=0;j<12;j++)Panel(181+j,center.y-147+j*2,28-2*j,3,honey);
        bool ready=book.spinDay<Journal.Today;
        Text(Spinning?"GOOD LUCK":ready?purse+" COINS":"YOU WON "+Journal.Prizes[book.spinSlot]+" COINS",24,y+377,342,34,18,honey);
        if(Btn(Spinning?"SPINNING":ready?"SPIN FREE":"COME BACK TOMORROW",35,y+417,320,47,ready)&&ready&&!Spinning){
            int prize=book.Spin(Journal.Today,Random.Range(0,8));
            if(prize>0){
                book.Save();LogEvent("daily_spin",prize);
                spinStart=Time.unscaledTime;fromAngle=Repeat(endAngle,360);endAngle=2160-45*book.spinSlot;
            }
        }
        if(Btn("BACK",35,y+473,320,44))HomeMenu();
    }
    void Discover(){
        if(!book.Unlock(trail.zone,true))return;
        book.Save();unlocked=tick+2.1f;newMap=Trail.Areas[trail.zone];
        LogEvent("map_discovered",trail.zone);
    }
}
}
