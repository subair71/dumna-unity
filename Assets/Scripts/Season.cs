using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class Journal
{
    public int gift, consecutive, week, weekly, medals, boxes, adventures, trials, nearCount, bestTrial;
    public bool weeklyPaid, starter, adFree;
    public int Level=>1+metres/500;
    public static readonly string[] Badges={"First 100 m","Chain of 20","Close call","River swimmer","First level cleared","Clock finisher"};
    public int daily=>10+5*(gift==day?Max(0,consecutive-1):gift+1==day?consecutive%7:0);
    public void Week(int today){
        int current=(today+2)/7;
        if(current<=week)return;
        week=current;weekly=0;weeklyPaid=false;
    }
    public int Claim(int today){
        Date(today);
        if(gift>=day)return 0;
        int add=daily;
        consecutive=gift+1==day?consecutive%7+1:1;
        gift=day;wallet+=add;return add;
    }
    public int OpenBox(){
        if(boxes<=0)return 0;
        boxes--;int reward=Random.Range(8,29);wallet+=reward;return reward;
    }
    public bool Starter(){
        if(starter)return false;
        starter=true;wallet+=60;owned|=2;return true;
    }
    int SeasonReward(Trail r,int distance){
        Week(day);
        int award=0;
        weekly=Min(3000,weekly+distance);
        if(weekly==3000&&!weeklyPaid){weeklyPaid=true;award+=125;boxes++;}
        if(r.won&&r.challenge==1)adventures++;
        if(r.won&&r.challenge==2){trials++;bestTrial=Max(bestTrial,distance);}
        nearCount+=r.brushes;
        int flags=(distance>=100?1:0)|(r.peak>=20?2:0)|(r.brushes>0?4:0)|(r.riverTime>=1?8:0)|(adventures>0?16:0)|(trials>0?32:0);
        for(int bit=1;bit<=32;bit*=2)if((flags&bit)!=0&&(medals&bit)==0)boxes++;
        medals|=flags;
        boxes+=metres/500-(metres-distance)/500;
        return award;
    }
    void LoadSeason(){
        gift=PlayerPrefs.GetInt("gift");consecutive=PlayerPrefs.GetInt("consecutive");
        week=PlayerPrefs.GetInt("week");weekly=PlayerPrefs.GetInt("weekly");
        medals=PlayerPrefs.GetInt("medals");boxes=PlayerPrefs.GetInt("boxes");
        adventures=PlayerPrefs.GetInt("adventures");trials=PlayerPrefs.GetInt("trials");
        nearCount=PlayerPrefs.GetInt("nearCount");bestTrial=PlayerPrefs.GetInt("bestTrial");
        weeklyPaid=PlayerPrefs.GetInt("weeklyPaid")==1;starter=PlayerPrefs.GetInt("starter")==1;
        adFree=PlayerPrefs.GetInt("adFree")==1;Week(Today);
    }
    void SaveSeason(){
        PlayerPrefs.SetInt("gift",gift);PlayerPrefs.SetInt("consecutive",consecutive);
        PlayerPrefs.SetInt("week",week);PlayerPrefs.SetInt("weekly",weekly);
        PlayerPrefs.SetInt("medals",medals);PlayerPrefs.SetInt("boxes",boxes);
        PlayerPrefs.SetInt("adventures",adventures);PlayerPrefs.SetInt("trials",trials);
        PlayerPrefs.SetInt("nearCount",nearCount);PlayerPrefs.SetInt("bestTrial",bestTrial);
        PlayerPrefs.SetInt("weeklyPaid",weeklyPaid?1:0);PlayerPrefs.SetInt("starter",starter?1:0);
        PlayerPrefs.SetInt("adFree",adFree?1:0);
    }
}
}
