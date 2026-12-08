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
    public float Speed => Math.Min(22f, 10.5f + distance / 150);
    public float Rise => Math.Max(0, (float)Math.Sin(Math.PI *air / .86));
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
            air = .86f;
            crouch = 0;
        }
    }
    public void Slide()
    {
        air = 0;
        crouch = .78f;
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
        distance += Speed * dt;
        x += Math.Max(-dt * 7, Math.Min(dt * 7, target - x));
        air = Math.Max(air - dt, 0);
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
                dead = true;
                return;
            }
        }
        markers.RemoveAll(m => m.at < distance - 6);
        Fill();
    }
}
}
