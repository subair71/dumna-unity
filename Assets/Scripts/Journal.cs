using System;
using UnityEngine;
namespace Dumna
{
    // Rewards are local to the installation. No network, account, or purchases.
    [System.Serializable]
    public sealed partial class Journal
    {
        public int wallet, runs, metres, longest, bestChain, pickups, saved, outfit, owned=1, day, mask;
        public int[] progress = new int[3], levels = new int[3], records = new int[3];
        public static readonly string[] Names={"Bengal","White tiger","Golden tiger"};
        public static readonly int[] Prices={0,120,220};
        public static readonly string[] Skills={"Shield","Coin magnet","Double coins"};
        public static readonly string[] Pace={"RELAXED","CLASSIC","SPRINT"};
        public static readonly int[] Prize={20,25,30};
        public int Goal(int i) => i==0?300+50*(day%4):i==1?25+5*(day%3):3+day%3;
        public string Mission(int i) => i==0?"Run "+Goal(i)+" m":i==1?"Collect "+Goal(i)+" coins":"Use "+Goal(i)+" power-ups";
        public static int Today => (int)(DateTime.UtcNow.Date-new DateTime(2020,1,1)).TotalDays;
        public void Date(int value)
        {
            if(day>=value)return;
            day=value;
            mask=0;
            Array.Clear(progress,0,progress.Length);
        }
        public void Load()
        {
            int Get(string key)=>Math.Max(0,PlayerPrefs.GetInt(key));
            wallet=Get("wallet");runs=Get("runs");metres=Get("metres");
            bestChain=Get("chain");pickups=Get("pickups");saved=Get("revives");
            day=Get("day");mask=Get("missionMask");owned=Get("owned")|1;
            outfit=Math.Min(2,Get("outfit"));
            if((owned&(1<<outfit))==0)outfit=0;
            for(int i=0;i<3;i++)
            {
                progress[i]=Get("mission"+i);levels[i]=Math.Min(3,Get("skill"+i));
                records[i]=Get("paceBest"+i);
            }
            records[1]=Math.Max(records[1],Get("record"));
            longest=Math.Max(records[0],Math.Max(records[1],records[2]));
            maps=(Get("maps")&15)|1;
            spinDay=Get("spinDay");spinSlot=Math.Min(7,Get("spinSlot"));
            referralTotal=Get("referralTotal");
            Date(Today);LoadSeason();LoadMissions();LoadLevels();
        }
        public void Save()
        {
            void Put(string key,int v)=>PlayerPrefs.SetInt(key,v);
            Put("wallet",wallet);Put("runs",runs);Put("metres",metres);Put("record",records[1]);
            Put("chain",bestChain);Put("pickups",pickups);Put("revives",saved);
            Put("day",day);Put("missionMask",mask);Put("owned",owned);Put("outfit",outfit);
            for(int i=0;i<3;i++){
                Put("mission"+i,progress[i]);Put("skill"+i,levels[i]);Put("paceBest"+i,records[i]);
            }
            Put("maps",maps);Put("spinDay",spinDay);Put("spinSlot",spinSlot);Put("referralTotal",referralTotal);
            SaveSeason();SaveMissions();SaveLevels();PlayerPrefs.Save();
        }
        public int Cost(int i)=>40*(levels[i]+1);
        public bool Upgrade(int i)
        {
            if(levels[i]>=3||wallet<Cost(i))return false;
            wallet-=Cost(i);levels[i]++;return true;
        }
        public bool Equip(int i)
        {
            if((owned&(1<<i))==0){
                if(wallet<Prices[i])return false;
                wallet-=Prices[i];owned|=1<<i;
            }
            outfit=i;return true;
        }
        // Save Me with gems, Temple Run 2 style: 1, 2, 4, 8 ... gems per extra continue in one run.
        public static int GemCost(Trail r)=>1<<Math.Min(6,r.gemRevives);
        public bool GemRescue(Trail r)
        {
            int cost=GemCost(r);
            if(gems<cost||!r.Revive(true))return false;
            gems-=cost;r.gemRevives++;saved++;return true;
        }
        public bool Rescue(Trail r)
        {
            if(wallet<25||!r.Revive())return false;
            wallet-=25;saved++;return true;
        }
        public int Complete(Trail r,int distance,int date)
        {
            if(r.banked)return 0;
            r.banked=true;
            Date(date);
            runs++;metres+=distance;pickups+=r.collected;
            records[r.pace]=Math.Max(records[r.pace],distance);
            longest=Math.Max(longest,distance);
            bestChain=Math.Max(bestChain,r.peak);
            wallet+=r.paws;gems+=r.gems;
            int award=SeasonReward(r,distance);
            for(int i=0;i<3;i++){
                progress[i]=Math.Min(Goal(i),progress[i]+(i==0?distance:i==1?r.collected:r.powerCount));
                if(progress[i]<Goal(i)||(mask&(1<<i))!=0)continue;
                mask|=1<<i;award+=Prize[i];
            }
            wallet+=award;
            AdvanceMissions(r,distance);
            AdvanceLevel(r);
            return award;
        }
    }
}
