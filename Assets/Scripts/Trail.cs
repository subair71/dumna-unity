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
    Magnet,
    // Crash causes only; never placed on the trail.
    Edge,
    Fire,
    // A break in the cliff path across all lanes: jump it or fall.
    Gap
}
public sealed class Marker
{
    public readonly Token type;
    public readonly int lane;
    // Coins can sit between lanes; hazards always use shift 0.
    public readonly float shift;
    public readonly float at;
    // Coin value, Temple Run style: gold 1, red 2, blue 3.
    public readonly int value;
    public bool used;
    public float Position(float distance)=>at;
    public float Lane => lane + shift;
    public bool IsHazard => type==Token.Log||type==Token.Rock||type==Token.Arch||type==Token.Gap;
    public int District => (int)(at/200)%4;
    public Marker(Token t, int l, float z, float s = 0, int v = 1)
    {
        value = v;
        type = t;
        lane = l;
        at = z;
        shift = s;
    }
}
// Independent of Unity timing, render rate and physics layers.
public sealed class Trail
{
    public readonly List<Marker> markers = new List<Marker>();
    public readonly Random rng;
    int chunks, coinSeq;
    float next = 12, lastHazard = -100;
    public float distance, x, air, crouch, shield, bonus;
    public int target, paws;
    public bool dead, revived, banked;
    public int pace=1, collected, chain, peak, powerCount, shieldLevel, magnetLevel, doubleLevel;
    public float magnet, protection, elapsed, near, riverTime;
    public int challenge, brushes;
    public bool won;
    // Wildfire chase: logs and branches make the tiger stumble and the fire closes in.
    // A second stumble before it falls back, or a boulder, ends the run. Missing a bend is a stumble.
    public float stumble, chase = 1.5f;
    public int stumbles, leaps, ducks, turns;
    // Phone tilt, -1..1. Nudges coin reach between lanes; never moves hazards' hit test.
    public float tilt;
    // 0 Bengal, 1 white tiger, 2 golden tiger, -1 none (tests).
    public int perk = -1, multiplier = 1;
    public const float Near = 2.2f, Far = 16;
    // On a boss level a stumble stays dangerous two seconds longer.
    public float StumbleWindow => (perk == 0 ? 5 : 7) + (Boss ? 2 : 0);
    public float Reach => RiverFork(distance) ? x : x + tilt * .3f;
    public int Score => (int)((distance - start) * multiplier) + 5 * collected * multiplier;
    public static bool Ford(float d)=>d%800>=100 && d%800<140;
    // Every other ford in Shola Falls is a fork. Both routes rejoin the regular lanes at 140 m.
    public const float RiverEntry = 100, RiverExit = 140, BridgeBreak = 119;
    public static float RiverLocal(float z) => z % 1600;
    public static bool RiverFork(float z) => RiverLocal(z) >= RiverEntry && RiverLocal(z) < RiverExit;
    public bool RiverChoice => RiverLocal(distance) >= RiverEntry - 24 && RiverLocal(distance) < RiverEntry;
    public static float RiverOffset(float z, float lane)
    {
        if (!RiverFork(z)) return 0;
        float t = (RiverLocal(z) - RiverEntry) / (RiverExit - RiverEntry);
        float wave = (float)Math.Sin(Math.PI * t);
        return lane * (lane < 0 ? 1 : 8) * wave * wave;
    }
    float RiverPace
    {
        get
        {
            if (!RiverFork(distance)) return 1;
            float slope = (RiverOffset(distance + .1f, target) - RiverOffset(distance - .1f, target)) / .2f;
            return 1 / (float)Math.Sqrt(1 + slope * slope);
        }
    }
    public float Swim {
        get {
            if (RiverFork(distance)) return 0;
            float d=distance%800;
            return Math.Max(0,Math.Min(1,Math.Min((d-100)/3,(140-d)/3)))*Math.Max(0,Math.Min(1,(Math.Abs(x)-.42f)*2))*(1-Rise);
        }
    }
    public bool Expired=>challenge==2&&elapsed>=60;
    public bool AdventureDone=>challenge==1&&distance-start>=LevelGoal(level);
    public float Climb=>distance%800>=160&&distance%800<180?1:0;
    public static readonly string[] Modes={"ENDLESS","LEVELS","60 SEC"};

    // ---- Levels (LEVELS mode): numbered courses that get longer and harder.
    // Level 1 is 600 m of gentle chunks; each level adds 200 m up to 2400 m, and every third level
    // raises the lowest obstacle tier. Stars: one for finishing, one for the coin target, one for no stumbles.
    // 100 levels in four chapters of 25 on the level map. Every tenth level is a boss run: the wildfire
    // holds much closer behind the tiger, and the reward is doubled.
    public const int MaxLevel = 100;
    public static bool BossLevel(int n) => Clamp(n) % 10 == 0;
    public bool Boss => challenge == 1 && BossLevel(level);
    public int level = 1;
    public static int LevelGoal(int n) => Math.Min(2400, 400 + 200 * Clamp(n));
    public static int LevelFloor(int n) => Math.Min(3, (Clamp(n) - 1) / 3);
    public static int LevelReward(int n) => (40 + 20 * Math.Min(10, Clamp(n))) * (BossLevel(n) ? 2 : 1);
    public static int CoinTarget(int n) => LevelGoal(n) * CoinsPer100 / 100;
    // Roughly half the coins placed on the trail; Checks recalculates it from the chunk library.
    public const int CoinsPer100 = 4;
    static int Clamp(int n) => Math.Max(1, Math.Min(MaxLevel, n));
    public bool CoinStar => collected >= CoinTarget(level);
    public bool CleanStar => stumbles == 0;
    public int Stars => !won || challenge != 1 ? 0 : 1 + (CoinStar ? 1 : 0) + (CleanStar ? 1 : 0);
    public float RunSpeed => SpeedAt(distance);
    float SpeedAt(float d) => pace==0?Math.Min(15f,8f+(d-start)/215):
                              pace==2?Math.Min(24f,14f+(d-start)/110):
                              Math.Min(22f,10.5f+(d-start)/150);
    public void Configure(int speed,int[] levels,int coat=-1,int bonusMultiplier=1)
    {
        pace=Math.Min(2,Math.Max(0,speed));
        shieldLevel=levels[0];magnetLevel=levels[1];doubleLevel=levels[2];
        perk=coat;multiplier=Math.Max(1,bonusMultiplier);
    }
    public bool Revive()
    {
        if(!dead||revived||banked)return false;
        revived=true;dead=false;air=crouch=impact=velocity=queuedLeap=0;
        quickDuck=false;descent=1;boost=0;
        x=target;
        // Fallen into a gap: start again on the far edge.
        if(crash==Token.Gap){while(InGap(distance)||InGap(distance+1))distance+=.5f;distance+=1;}
        protection=3;
        stumble=0;
        foreach(var m in markers)if(m.IsHazard&&m.at<distance+4)m.used=true;
        return true;
    }
    public float velocity, impact, cycles;
    float queuedLeap, descent = 1, slowed;
    bool quickDuck;
    public Token crash;
    public int zone => ((int)distance / 200) % 4;
    public static readonly string[] Areas = { "SHOLA FALLS", "BAMBOO HOLLOW", "MOSS CAVERNS", "FIREFLY GROVE" };
    float start;
    public float Speed=>RunSpeed*RiverPace*(1-.42f*Swim-.12f*Climb)*(slowed>0?.78f:1)*(boost>0?BoostSpeed:1);

    // ---- Set pieces in every 800 m circuit (fixed by distance so the forest can build them):
    // cliff gaps in Bamboo Hollow and Firefly Grove, a mine cart through Moss Caverns and a zip line
    // over the end of Firefly Grove. Forks are every 400 m (see Route).
    public static readonly float[] Gaps = { 240, 650 };
    public const float GapLength = 3, CartStart = 488, CartEnd = 592, ZipStart = 752, ZipLength = 63;
    static float Local(float z) => z - (float)Math.Floor(z / 800) * 800;
    public static bool InGap(float z)
    {
        float l = Local(z);
        foreach (float g in Gaps) if (l >= g && l < g + GapLength) return true;
        return false;
    }
    static float Ramp(float u, float length, float ease) =>
        u < 0 || u >= length ? 0 : Math.Min(1, Math.Min(u / ease, (length - u) / ease));
    // 0..1: how far into the mine cart or the zip line the course is at z.
    public static float CartAt(float z) => Ramp(Local(z) - CartStart, CartEnd - CartStart, 3);
    public static float ZipAt(float z) => z < ZipStart ? 0 : Ramp(Local(z - ZipStart), ZipLength, 4);
    public float Cart => CartAt(distance);
    public float Hang => ZipAt(distance);
    // Gaps first, then the zip line's coin rope, in course order.
    static float NextFixed(float from)
    {
        float best = float.MaxValue, cycle = (float)Math.Floor(from / 800) * 800;
        for (int c = 0; c < 2; c++, cycle += 800)
        {
            if (RiverFork(cycle + RiverEntry) && cycle + RiverEntry >= from) best = Math.Min(best, cycle + RiverEntry);
            foreach (float g in Gaps) if (cycle + g >= from) best = Math.Min(best, cycle + g);
            if (cycle + ZipStart >= from) best = Math.Min(best, cycle + ZipStart);
        }
        return best;
    }
    void AddFixed(float z)
    {
        if (RiverFork(z))
        {
            // Centreline progress is shared; the bank curves further out and takes longer to run.
            for (int offset = 5; offset < 40; offset += 5)
                markers.Add(new Marker(Token.Paw, -1, z + offset, 0, 2));
            markers.Add(new Marker(Token.Gap, -1, z + BridgeBreak - RiverEntry));
            markers.Add(new Marker(Token.Gap, -1, z + BridgeBreak - RiverEntry + 1.8f));
            markers.Add(new Marker(Token.Paw, 1, z + 12));
            markers.Add(new Marker(Token.Paw, 1, z + 28));
            return;
        }
        if (InGap(z + .01f))
        {
            for (int l = -1; l <= 1; l++) { markers.Add(new Marker(Token.Gap, l, z)); markers.Add(new Marker(Token.Gap, l, z + GapLength - .2f)); }
            lastHazard = Math.Max(lastHazard, z + GapLength);
            return;
        }
        // Zip line: a centre line of coins, red ones halfway.
        for (float c = z + 6; c < z + ZipLength - 4; c += 5)
            markers.Add(new Marker(Token.Paw, 0, c, 0, Math.Abs(c - (z + ZipLength / 2)) < 6 ? 2 : 1));
    }
    float fixedAt;
    public int forks;

    // ---- Power meter and Boost (Temple Run 2): coins fill the meter; a double tap spends it on a
    // few seconds of fast, untouchable running that steers, jumps and ducks by itself.
    // Head Start is the same boost bought before the run and used in its first 40 m.
    public const int PowerCoins = 60;
    public const float BoostTime = 5, HeadStartTime = 9, BoostSpeed = 1.55f;
    public float power, boost, boostSpan;
    public int boosts;
    public bool headStarted;
    public bool Boosting => boost > 0;
    public bool PowerReady => power >= 1 && boost <= 0 && !dead && !won;
    public bool CanHeadStart => !headStarted && boost <= 0 && !dead && !won && distance - start < 40;
    public bool Boost()
    {
        if (!PowerReady) return false;
        power = 0; boost = boostSpan = BoostTime; boosts++;
        return true;
    }
    public bool HeadStart()
    {
        if (!CanHeadStart) return false;
        headStarted = true; boost = boostSpan = HeadStartTime;
        return true;
    }
    // Picks the safest lane for the next hazard row and clears logs, branches and bends on its own.
    void Autopilot()
    {
        if (TurnPending) Turn(bendDir);
        float row = -1;
        foreach (var m in markers)
            if (!m.used && m.IsHazard && m.at > distance + .3f && (row < 0 || m.at < row)) row = m.at;
        if (row < 0 || row - distance > Speed * 1.1f) return;
        int c0 = 0, c1 = 0, c2 = 0;
        foreach (var m in markers)
            if (!m.used && m.at == row)
            {
                int c = m.type == Token.Rock ? 3 : 1;
                if (m.lane < 0) c0 = Math.Max(c0, c); else if (m.lane == 0) c1 = Math.Max(c1, c); else c2 = Math.Max(c2, c);
            }
        int Cost(int l) => l < 0 ? c0 : l == 0 ? c1 : c2;
        int best = target;
        for (int l = -1; l <= 1; l++)
            if (Cost(l) < Cost(best) || (Cost(l) == Cost(best) && Math.Abs(l - target) < Math.Abs(best - target))) best = l;
        if (!RiverFork(distance)) target = best;
        float t = (row - distance) / Speed;
        foreach (var m in markers)
            if (!m.used && m.at == row && m.lane == target)
            {
                if ((m.type == Token.Log || m.type == Token.Gap) && t < .3f && air <= 0) Jump();
                if (m.type == Token.Arch && t < .25f && crouch <= 0) Slide();
            }
    }

    // ---- Bends: the path turns right at 40 m and left at 310 m of every 400 m block (see Forest.Line).
    // Swipe toward the bend inside the window for a coin bonus; missing it makes the tiger stumble.
    // Bends in the first 60 m of a run are taken automatically while the camera settles.
    float bendStart;
    bool bendTurned;
    public int bendDir;
    public static float NextBend(float from, out int dir)
    {
        float block = (float)Math.Floor(from / 400) * 400;
        foreach (var (local, d) in new[] { (40f, 1), (310f, -1), (440f, 1) })
            if (block + local >= from) { dir = d; return block + local; }
        dir = 1; return block + 440;
    }
    // Metres before the bend in which a turn swipe counts: at least 0.75 s of running.
    public float TurnWindow => Math.Max(12, Speed * .75f);
    public float ToBend => bendStart - distance;
    public bool TurnPending => !bendTurned && ToBend <= TurnWindow;
    public const int TurnBonus = 2;
    public bool bendFork;
    void Schedule(float from)
    {
        bendStart = NextBend(from, out bendDir);
        bendDir *= Route.Sign(bendStart);
        bendFork = Route.IsFork(bendStart);
        bendTurned = bendStart < start + 60;
    }
    // Returns true when the swipe was used to take a bend rather than to change lane.
    public bool Turn(int dir)
    {
        if (dead || bendTurned || ToBend > TurnWindow) return false;
        if (dir != bendDir)
        {
            // At a fork either way is open: the other way mirrors the rest of the course.
            if (!bendFork || dir == 0) return false;
            Route.Choose(bendStart);
            bendDir = dir; forks++;
        }
        else if (bendFork) forks++;
        bendTurned = true; turns++; paws += TurnBonus;
        return true;
    }

    public void StartAt(int area)
    {
        start = distance = 200 * Math.Max(0,Math.Min(3,area));
        next = start + 12;
        lastHazard = -100;
        chunks = 0; coinSeq = 0;
        fixedAt = NextFixed(start + 20);
        markers.Clear();
        Schedule(start + 1);
        Fill();
    }
    const float JumpDuration = .86f;
    public float JumpProgress => air > 0 ? 1 - air / JumpDuration : 0;
    public float Rise => Math.Max(Math.Max(0, 4 * (air / JumpDuration) * (1 - air / JumpDuration)), .7f * Hang);
    public Trail(int seed)
    {
        rng = new Random(seed);
        fixedAt = NextFixed(start + 20);
        Schedule(start + 1);
        Fill();
    }
    public void Steer(int dir)
    {
        if (Hang > 0 || RiverFork(distance)) return;
        if (RiverChoice) { target = Math.Sign(dir); return; }
        target = Math.Min(1, Math.Max(-1, target + dir));
    }
    public void Jump()
    {
        if (Hang > 0) return;
        if (air <= 0)
        {
            descent = 1;
            quickDuck = false;
            queuedLeap = 0;
            air = JumpDuration;
            crouch = 0;
        }
        else if (air < .18f) queuedLeap = .2f;
    }
    public void Slide()
    {
        if (Hang > 0) return;
        queuedLeap = 0;
        if (air > 0) { quickDuck = true; descent = 3.6f; }
        else crouch = .78f;
    }

    // ---- Hand-designed chunks. Entries are "<metres><token><lane>": token c coin, p power-up,
    // L log, A arch, R rock; lane 0 left, 1 centre, 2 right, 3 between left and centre, 4 between centre and right.
    // No row puts boulders in all three lanes; full-width logs and branches must be jumped or ducked.
    static readonly string[][] Library = {
        // Tier 0: one obstacle at a time, coins lead the way.
        new[] { "32|0c1 3c1 6c1 9c1 20L1", "32|0c0 3c0 6c0 9c0 20A0", "32|0c2 3c2 6c2 9c2 20R1",
                "32|0c1 3c3 6c0 9c0 20L0", "32|0c2 3c4 6c1 9c1 20A1", "34|0c0 3c0 6p0 9c0 22R1 22R2" },
        // Tier 1: two hazards, weaving coins.
        new[] { "34|0c0 3c3 6c1 9c4 12c2 22L0 22L1", "34|0c0 3c0 6c0 9c0 12c0 18A1 18A2", "36|0c2 3c2 6c2 9c2 12R1 24L0",
                "34|0c1 3c1 6p1 9c1 14R0 14R2 26A1", "34|4c4 7c4 10c4 16L1 16L2 28c0",
                "34|0c1 3c1 6c1 9c1 20L0 20L1 20L2", "34|0c1 3c1 6c1 9c1 20A0 20A1 20A2" },
        // Tier 2: lane changes between obstacles.
        new[] { "36|0c1 3c1 6c1 14R0 14R2 26A1", "38|0c2 3c2 10L1 10L2 24A0 24A1 30c2", "38|0c0 3c3 6c1 12A1 12A2 24R0 24R1",
                "36|0c1 3c1 6p1 14L0 14L1 14c2 26R2", "38|0c0 4c0 8c0 14R1 22A0 30L2",
                "36|0c1 3c1 14A0 14A1 14A2 26R1", "38|0c2 3c2 12L0 12L1 12A2 26R0 26R2", "38|0c1 3c1 10L0 10L1 10L2 22c1 26A0 26A1 26A2" },
        // Tier 3: tight sequences.
        new[] { "36|0c2 3c2 8R0 8R1 18R1 18R2 28c0", "38|0c0 6A0 6A1 16L1 16L2 26R0 30c2", "36|0c1 8L0 8L2 16A1 16A2 24R0 24R1",
                "40|0c1 3c4 6c2 12R1 12R0 20A2 20A1 30L0 30L1", "38|0c0 3c0 6p0 12L0 12L1 22R1 22R2 32c0",
                "38|0c1 8L0 8L1 8L2 20A0 20A1 20A2 30R0 30R2", "38|0c1 3c1 10A0 10L1 10A2 22R1 22R2 32L0 32L1 32L2" },
    };
    struct Entry { public float z; public Token type; public int lane; public float shift; }
    static readonly List<Entry>[][] Chunks = Parse();
    static List<Entry>[][] Parse()
    {
        var all = new List<Entry>[Library.Length][];
        int id = 0;
        for (int t = 0; t < Library.Length; t++)
        {
            all[t] = new List<Entry>[Library[t].Length];
            for (int c = 0; c < Library[t].Length; c++, id++)
            {
                var parts = Library[t][c].Split('|');
                var list = new List<Entry>();
                foreach (var item in parts[1].Split(' '))
                {
                    char kind = item[item.Length - 2], lane = item[item.Length - 1];
                    float z = float.Parse(item.Substring(0, item.Length - 2), System.Globalization.CultureInfo.InvariantCulture);
                    int l = lane == '0' || lane == '3' ? -1 : lane == '1' || lane == '4' ? 0 : 1;
                    list.Add(new Entry { z = z, lane = l, shift = lane == '3' || lane == '4' ? .5f : 0,
                        type = kind == 'c' ? Token.Paw : kind == 'p' ? Token.Magnet : kind == 'L' ? Token.Log : kind == 'A' ? Token.Arch : Token.Rock });
                }
                list.Sort((a, b) => a.z.CompareTo(b.z));
                all[t][c] = list;
            }
        }
        return all;
    }
    static float Length(int tier, int index) => float.Parse(Library[tier][index].Split('|')[0], System.Globalization.CultureInfo.InvariantCulture);
    int Tier()
    {
        float run = next - start;
        int tier = (int)(run / (pace == 0 ? 420 : pace == 2 ? 220 : 300));
        if (challenge == 1) tier = Math.Max(tier, LevelFloor(level));
        return Math.Min(pace == 0 ? 2 : 3, tier);
    }
    // Hazards stay off the river crossing and the moment of each bend.
    bool Clear(float z)
    {
        float local = z % 800;
        if (local >= 96 && local <= 146) return false;
        foreach (float g in Gaps) if (local >= g - 24 && local <= g + GapLength + 22) return false;
        if (z >= ZipStart - 8 && Local(z - ZipStart + 8) < ZipLength + 16) return false;
        float block = z % 400;
        return !(block >= 37 && block <= 46) && !(block >= 307 && block <= 316);
    }
    void Fill()
    {
        float spacing = pace == 0 ? 1.12f : pace == 2 ? .94f : 1;
        // Pickups draws up to 66 m ahead, so a chunk only needs to exist once it starts within 70 m.
        while (fixedAt < distance + 70) { AddFixed(fixedAt); fixedAt = NextFixed(fixedAt + GapLength + .5f); }
        while (next < distance + 70)
        {
            int tier = Tier(), index;
            // The first three chunks teach jump, duck and dodge in that order.
            if (chunks < 3) { tier = 0; index = chunks; }
            else
            {
                if (tier > 0 && rng.Next(4) == 0) tier--;
                index = rng.Next(Chunks[tier].Length);
            }
            // Keep at least a second of running between the last hazard of one chunk and the first of the next.
            var chunk = Chunks[tier][index];
            int first = chunk.FindIndex(e => e.type == Token.Log || e.type == Token.Arch || e.type == Token.Rock);
            if (first >= 0)
            {
                float z = next + chunk[first].z * spacing;
                float need = lastHazard + SpeedAt(z) * 1.05f;
                if (z < need) next += need - z;
            }
            Token power = (chunks / 2) % 3 == 0 ? Token.Magnet : (chunks / 2) % 3 == 1 ? Token.Shield : Token.Double;
            // Every other chunk swaps its third coin for a power-up if it has no slot of its own.
            int coin = 0;
            bool slot = chunks % 2 == 1 && !Chunks[tier][index].Exists(e => e.type == Token.Magnet);
            foreach (var e in Chunks[tier][index])
            {
                float z = next + e.z * spacing;
                var type = e.type == Token.Magnet ? power : e.type;
                if (type == Token.Paw && slot && coin++ == 2) type = power;
                bool hazard = type == Token.Log || type == Token.Arch || type == Token.Rock;
                if (hazard && !Clear(z)) continue;
                if (RiverLocal(z) >= RiverEntry - 24 && RiverLocal(z) < RiverExit + 3) continue;
                if (ZipAt(z) > 0 || InGap(z)) continue;
                // Red (2) and blue (3) coins appear once the trail gets harder.
                int value = 1;
                if (type == Token.Paw)
                {
                    if (tier >= 1 && coinSeq % 7 == 6) value = 2;
                    if (tier >= 2 && coinSeq % 13 == 12) value = 3;
                    coinSeq++;
                }
                markers.Add(new Marker(type, e.lane, z, e.shift, value));
                if (hazard) lastHazard = Math.Max(lastHazard, z);
            }
            chunks++;
            next += Length(tier, index) * spacing;
        }
    }
    // A log or branch hit: stumble, or get caught if the fire is still close behind.
    void Hit(Token type, bool lethal)
    {
        if (protection > 0 || boost > 0) return;
        if (type == Token.Gap)
        {
            // A shield springs the tiger over the gap instead of letting it fall.
            if (shield > 0) { shield = 0; air = JumpDuration; descent = 1; crouch = 0; return; }
            crash = Token.Gap; dead = true; impact = 1; return;
        }
        if (shield > 0) { shield = 0; protection = .6f; return; }
        impact = 1;
        if (lethal || stumble > 0)
        {
            crash = lethal ? type : Token.Fire;
            dead = true;
            return;
        }
        stumble = StumbleWindow;
        stumbles++;
        slowed = .7f;
        protection = .45f;
    }
    public void Tick(float dt)
    {
        if(dead||won)return;
        elapsed+=dt;
        near=Math.Max(0,near-dt);
        riverTime+=dt*Swim;
        stumble=Math.Max(0,stumble-dt);
        slowed=Math.Max(0,slowed-dt);
        // The fire rushes in on a stumble and falls back over the stumble window, so its distance
        // always shows how dangerous a second stumble would be.
        float fall = 1 - stumble / StumbleWindow;
        if (boost > 0)
        {
            Autopilot();
            boost = Math.Max(0, boost - dt);
            // A short grace period so the first hazard after a boost is never a surprise.
            if (boost == 0) protection = Math.Max(protection, 1.2f);
            stumble = 0;
        }
        // On a boss level the fire never drops back to the safe distance.
        float rest = Boss ? Near + (Far - Near) * .42f : Far;
        float want = stumble > 0 ? Near + (rest - Near) * fall * fall : rest;
        chase = want < chase ? Math.Max(want, chase - 14 * dt) : Math.Min(want, chase + 6 * dt);
        float advance = Speed * dt;
        // The slight stride lengthening at top speed avoids a rapid double-time gait.
        cycles += advance / (5.12f + Math.Max(0,Speed-11)*.13f);
        bool wasAtRiver = RiverFork(distance);
        distance += advance;
        if (!wasAtRiver && RiverFork(distance))
            target = target < 0 ? -1 : 1; // With no choice, take the safe bank.
        if(AdventureDone||Expired){
            if(AdventureDone)distance=start+LevelGoal(level);
            won=true;
            paws+=challenge==1?LevelReward(level):20;
            return;
        }
        if (distance >= bendStart + 2)
        {
            if (!bendTurned)
            {
                Schedule(bendStart + 1);
                Hit(Token.Edge, false);
                if (dead) return;
            }
            Schedule(bendStart + 1);
        }
        if (Hang > 0) { target = 0; air = 0; crouch = 0; }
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
                impact = Math.Max(impact, 1);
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
            if (RiverFork(m.at) && m.lane != target) continue;
            float gap = Math.Abs((m.IsHazard ? x : Reach) - m.Lane);
            if (gap>(m.IsHazard?.475f:.57f) && !(m.type==Token.Paw&&(magnet>0||boost>0)))
            {
                if(m.type==Token.Paw)chain=0;
                if(m.IsHazard&&gap<.89f&&near<=0&&protection<=0&&boost<=0){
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
                paws += m.value * (bonus > 0 ? 2 : 1) + (chain%10==0?(perk==2?10:5):0);
                if (boost <= 0) power = Math.Min(1, power + m.value / (float)PowerCoins);
                break;
            case Token.Shield:
                powerCount++; shield = 8+2*shieldLevel+(perk==1?4:0);
                break;
            case Token.Double:
                powerCount++; bonus = 10+2*doubleLevel;
                break;
            case Token.Magnet:
                powerCount++; magnet = 7+2*magnetLevel+(perk==3?3:0);
                break;
            default:
                if (m.type == Token.Log && Rise > .32f) { leaps++; break; }
                if (m.type == Token.Gap && Rise > .32f) { if (m.lane == 0 && InGap(m.at + 1)) leaps++; break; }
                if (m.type == Token.Arch && crouch > 0) { ducks++; break; }
                Hit(m.type, m.type == Token.Rock);
                if (dead) return;
                break;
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
