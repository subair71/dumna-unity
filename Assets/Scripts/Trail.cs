using System;
using System.Collections.Generic;

namespace Dumna
{
public enum Token
{
    Paw,
    Shield,
    Double,
    Log,
    Arch,
    Rock,
    Magnet
}
public sealed class Marker
{
    public readonly Token type;
    public readonly int lane;
    public readonly float at;
    public bool used;
    public float Position(float distance)=>at;
    public bool IsHazard => type==Token.Log||type==Token.Rock||type==Token.Arch;
    public int District => (int)(at/200)%4;
    public Marker(Token t, int l, float z)
    {
        type = t;
        lane = l;
        at = z;
    }
}
// Independent of Unity timing, render rate and physics layers.
public sealed class Trail
{
    public readonly List<Marker> markers = new List<Marker>();
    public readonly Random rng;
    int row;
    float next = 12;
    public float distance, x, air, crouch, shield, bonus;
    public int target, paws;
    public bool dead, revived, banked;
    public int pace=1, collected, chain, peak, powerCount, shieldLevel, magnetLevel, doubleLevel;
    public float magnet, protection, elapsed, near, riverTime;
    public int challenge, brushes;
    public bool won;
    public static bool Ford(float d)=>d%800>=100 && d%800<140;
    public float Swim {
        get {
            float d=distance%800;
            return Math.Max(0,Math.Min(1,Math.Min((d-100)/3,(140-d)/3)))*Math.Max(0,Math.Min(1,(Math.Abs(x)-.42f)*2))*(1-Rise);
        }
    }
    public bool Expired=>challenge==2&&elapsed>=60;
    public bool AdventureDone=>challenge==1&&distance-start>=800;
    public float Climb=>distance%800>=160&&distance%800<180?1:0;
    public static readonly string[] Modes={"ENDLESS","ADVENTURE","60 SEC"};
    public float RunSpeed=>pace==0?Math.Min(15f,8f+(distance-start)/215):
                          pace==2?Math.Min(24f,14f+(distance-start)/110):
                          Math.Min(22f,10.5f+(distance-start)/150);
    public void Configure(int speed,int[] levels)
    {
        pace=Math.Min(2,Math.Max(0,speed));
        shieldLevel=levels[0];magnetLevel=levels[1];doubleLevel=levels[2];
    }
    public bool Revive()
    {
        if(!dead||revived||banked)return false;
        revived=true;dead=false;air=crouch=impact=velocity=queuedLeap=0;
        quickDuck=false;descent=1;
        x=target;
        protection=3;
        foreach(var m in markers)if(m.IsHazard&&m.at<distance+4)m.used=true;
        return true;
    }
    public float velocity, impact, cycles;
    float queuedLeap, descent = 1;
    bool quickDuck;
    public Token crash;
    public int zone => ((int)distance / 200) % 4;
    public static readonly string[] Areas = { "SHOLA FALLS", "BAMBOO HOLLOW", "MOSS CAVERNS", "FIREFLY GROVE" };
    float start;
    public float Speed=>RunSpeed*(1-.42f*Swim-.12f*Climb);
    public void StartAt(int area)
    {
        start = distance = 200 * Math.Max(0,Math.Min(3,area));
        next = start + 12;
        row = 0;
        markers.Clear();
        Fill();
    }
    public float Rise => Math.Max(0, 4 * (air / .86f) * (1 - air / .86f));
    public Trail(int seed)
    {
        rng = new Random(seed);
        Fill();
    }
    public void Steer(int dir)
    {
        target = Math.Min(1, Math.Max(-1, target + dir));
    }
    public void Jump()
    {
        if (air <= 0)
        {
            descent = 1;
            quickDuck = false;
            queuedLeap = 0;
            air = .86f;
            crouch = 0;
        }
        else if (air < .18f) queuedLeap = .2f;
    }
    public void Slide()
    {
        queuedLeap = 0;
        if (air > 0) { quickDuck = true; descent = 3.6f; }
        else crouch = .78f;
    }
    void Fill()
    {
        while (next < distance + 104)
        {
            int l = row == 0 ? 0 : rng.Next(3) - 1;
            for (int k = 0; k < 4; k++)
            {
                Token kind = k != 2         ? Token.Paw
                             : row % 6 == 1 ? Token.Magnet
                             : row % 6 == 2 ? Token.Shield
                             : row % 6 == 4 ? Token.Double
                                            : Token.Paw;
                markers.Add(new Marker(kind, l, next + k * 3));
            }
            // Keep the water crossing and its approaches open for both routes.
            float local=(next+20)%800;
            if(local<96||local>146){
            markers.Add(new Marker(row < 3 ? (Token)(row + 3) : (Token)rng.Next(3, 6), l, next + 20));
            if (pace!=0 && row > (pace==2?2:5) && row % 2 == 0)
                markers.Add(new Marker(Token.Rock, l == 1 ? 0 : l + 1, next + 20));
            }
            row++;
            next += pace==0?36:pace==2?30:32;
        }
    }
    public void Tick(float dt)
    {
        if(dead||won)return;
        elapsed+=dt;
        near=Math.Max(0,near-dt);
        riverTime+=dt*Swim;
        float advance = Speed * dt;
        // The slight stride lengthening at top speed avoids a rapid double-time gait.
        cycles += advance / (5.12f + Math.Max(0,Speed-11)*.13f);
        distance += advance;
        if(AdventureDone||Expired){
            if(AdventureDone)distance=start+800;
            won=true;
            paws+=challenge==1?60:20;
            return;
        }
        // Critically damped steering integrates consistently at different frame rates.
        float delta = x - target, spring = 29, decay = (float)Math.Exp(-spring * dt);
        float v = velocity + spring * delta;
        x = target + (delta + v * dt) * decay;
        velocity = (velocity - spring * v * dt) * decay;
        if (Math.Abs(x - target) < .008f) { x = target; velocity = 0; }
        impact = Math.Max(0, impact - dt * 5);
        queuedLeap = Math.Max(0, queuedLeap - dt);
        if (air > 0)
        {
            air = Math.Max(air - dt * descent, 0);
            if (air == 0)
            {
                impact = 1;
                if (queuedLeap > 0) Jump();
                else if (quickDuck) { crouch = .78f; quickDuck = false; }
            }
        }
        crouch = Math.Max(crouch - dt, 0);
        shield = Math.Max(shield - dt, 0);
        protection = Math.Max(protection - dt, 0);
        magnet = Math.Max(magnet - dt, 0);
        bonus = Math.Max(bonus - dt, 0);
        foreach (var m in markers)
        {
            if (m.used || m.Position(distance) > distance + .52f)
                continue;
            m.used = true;
            if (Math.Abs(x-m.lane)>(m.IsHazard?.475f:.57f) && !(m.type==Token.Paw&&magnet>0))
            {
                if(m.type==Token.Paw)chain=0;
                if(m.IsHazard&&Math.Abs(x-m.lane)<.89f&&near<=0&&protection<=0){
                    near=.7f;brushes++;paws+=3;
                }
                continue;
            }
            switch (m.type)
            {
            case Token.Paw:
                collected++;
                chain++;
                peak=Math.Max(peak,chain);
                paws += (bonus > 0 ? 2 : 1) + (chain%10==0?5:0);
                break;
            case Token.Shield:
                powerCount++; shield = 8+2*shieldLevel;
                break;
            case Token.Double:
                powerCount++; bonus = 10+2*doubleLevel;
                break;
            case Token.Magnet:
                powerCount++; magnet = 7+2*magnetLevel;
                break;
            default:
                if ((m.type == Token.Log && Rise > .32f) || (m.type == Token.Arch && crouch > 0))
                    break;
                if(protection>0)break;
                if (shield > 0)
                {
                    shield = 0;
                    protection=.6f;
                    break;
                }
                crash = m.type;
                dead = true;
                return;
            }
        }
        Prune(distance - 6);
        Fill();
    }
    // In-place compaction: RemoveAll with a capturing lambda allocated a delegate on every
    // physics sub-step (several per frame), which fed the GC during runs.
    void Prune(float cutoff)
    {
        int keep = 0;
        for (int i = 0; i < markers.Count; i++)
        {
            var m = markers[i];
            if (m.at >= cutoff) markers[keep++] = m;
        }
        if (keep < markers.Count) markers.RemoveRange(keep, markers.Count - keep);
    }
}
}
