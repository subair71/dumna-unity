using System;
using UnityEngine;
namespace Dumna
{
// Mission sets raise the score multiplier, Subway Surfers style: finish all three missions of a set
// and the multiplier goes up by one (to x30) and the next, harder set begins. Progress is permanent.
public sealed partial class Journal
{
    public int missionSet;
    public int[] missionProgress = new int[3];
    // True for the run that just completed a set; for the result screen only.
    [NonSerialized] public bool setCompleted;
    public int Multiplier => Math.Min(30, 1 + missionSet);

    enum Kind { RunOnce, CoinsOnce, Leaps, Ducks, Turns, Powers, CloseCalls, RunTotal, ScoreOnce }
    const int Kinds = 9;
    static readonly int[] Base = { 500, 60, 12, 12, 8, 4, 3, 2500, 4000 };
    static readonly int[] Step = { 150, 15, 4, 4, 2, 1, 1, 600, 2500 };
    // Tiger coats double as characters with a perk each; index matches Names.
    public static readonly string[] Perks = {
        "Recovers from stumbles 2 s sooner",
        "Shields last 4 s longer",
        "10-coin chains pay 10",
        "Magnet lasts 3 s longer"
    };

    // Three different kinds per set; offsets 0, 3, 6 never collide modulo 9.
    Kind KindOf(int i) => (Kind)((missionSet * 4 + i * 3) % Kinds);
    public int MissionGoal(int i)
    {
        int k = (int)KindOf(i);
        return Base[k] + Step[k] * missionSet;
    }
    public string MissionText(int i)
    {
        int g = MissionGoal(i);
        switch (KindOf(i))
        {
        case Kind.RunOnce: return "Run " + g + " m in one run";
        case Kind.CoinsOnce: return "Collect " + g + " coins in one run";
        case Kind.Leaps: return "Jump " + g + " logs";
        case Kind.Ducks: return "Duck " + g + " branches";
        case Kind.Turns: return "Take " + g + " bends";
        case Kind.Powers: return "Use " + g + " power-ups";
        case Kind.CloseCalls: return "Make " + g + " close calls";
        case Kind.RunTotal: return "Run " + g + " m in total";
        default: return "Score " + g + " in one run";
        }
    }
    public bool MissionDone(int i) => missionProgress[i] >= MissionGoal(i);
    int Value(Kind k, Trail r, int distance)
    {
        switch (k)
        {
        case Kind.RunOnce: case Kind.RunTotal: return distance;
        case Kind.CoinsOnce: return r.collected;
        case Kind.Leaps: return r.leaps;
        case Kind.Ducks: return r.ducks;
        case Kind.Turns: return r.turns;
        case Kind.Powers: return r.powerCount;
        case Kind.CloseCalls: return r.brushes;
        default: return r.Score;
        }
    }
    void AdvanceMissions(Trail r, int distance)
    {
        setCompleted = false;
        for (int i = 0; i < 3; i++)
        {
            var k = KindOf(i);
            int v = Value(k, r, distance);
            bool once = k == Kind.RunOnce || k == Kind.CoinsOnce || k == Kind.ScoreOnce;
            missionProgress[i] = Math.Min(MissionGoal(i), once ? Math.Max(missionProgress[i], v) : missionProgress[i] + v);
        }
        if (MissionDone(0) && MissionDone(1) && MissionDone(2))
        {
            missionSet++;
            Array.Clear(missionProgress, 0, 3);
            setCompleted = true;
        }
    }
    void LoadMissions()
    {
        missionSet = Math.Max(0, Math.Min(10000, PlayerPrefs.GetInt("missionSet")));
        for (int i = 0; i < 3; i++) missionProgress[i] = Math.Max(0, PlayerPrefs.GetInt("missionProgress" + i));
    }
    void SaveMissions()
    {
        PlayerPrefs.SetInt("missionSet", missionSet);
        for (int i = 0; i < 3; i++) PlayerPrefs.SetInt("missionProgress" + i, missionProgress[i]);
    }
}
}
