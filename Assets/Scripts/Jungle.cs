using UnityEngine;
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
}
