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
    Rock
}
public sealed class Marker
{
    public readonly Token type;
    public readonly int lane;
    public readonly float at;
    public bool used;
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
    public bool dead;
    public float velocity, impact, cycles;
    float queuedLeap, descent = 1;
    bool quickDuck;
    public Token crash;
    public int zone => ((int)distance / 200) % 4;
    public static readonly string[] Areas = { "SHOLA FOREST", "HILL VILLAGE", "MARKET ROAD", "CITY LIGHTS" };
    float start;
    public float Speed => Math.Min(22f, 10.5f + (distance-start) / 150);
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
                             : row % 6 == 2 ? Token.Shield
                             : row % 6 == 4 ? Token.Double
                                            : Token.Paw;
                markers.Add(new Marker(kind, l, next + k * 3));
            }
            markers.Add(new Marker(row < 3 ? (Token)(row + 3) : (Token)rng.Next(3, 6), l, next + 20));
            if (row > 5 && row % 2 == 0)
                markers.Add(new Marker(Token.Rock, l == 1 ? 0 : l + 1, next + 20));
            row++;
            next += 32;
        }
    }
    public void Tick(float dt)
    {
        if (dead)
            return;
        float advance = Speed * dt;
        // The slight stride lengthening at top speed avoids a rapid double-time gait.
        cycles += advance / (5.12f + Math.Max(0,Speed-11)*.13f);
        distance += advance;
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
        bonus = Math.Max(bonus - dt, 0);
        foreach (var m in markers)
        {
            if (m.used || m.at > distance + .52f)
                continue;
            m.used = true;
            if (Math.Abs(x - m.lane) > .51f)
                continue;
            switch (m.type)
            {
            case Token.Paw:
                paws += bonus > 0 ? 2 : 1;
                break;
            case Token.Shield:
                shield = 8;
                break;
            case Token.Double:
                bonus = 10;
                break;
            default:
                if ((m.type == Token.Log && Rise > .32f) || (m.type == Token.Arch && crouch > 0))
                    break;
                if (shield > 0)
                {
                    shield = 0;
                    break;
                }
                crash = m.type;
                dead = true;
                return;
            }
        }
        markers.RemoveAll(m => m.at < distance - 6);
        Fill();
    }
}
}
