using Dumna;
using System;
using System.IO;
using System.Linq;
class Checks
{
    static void Require(bool ok, string name)
    {
        if (!ok)
            throw new Exception(name);
    }
    static Trail Hit(Token item)
    {
        var r = new Trail(1);
        r.markers.Clear();
        r.markers.Add(new Marker(item, 0, 1.1f));
        return r;
    }
    static void Main()
    {
        foreach (var k in new[] { Token.Log, Token.Arch, Token.Rock })
        {
            var r = Hit(k);
            r.Tick(.07f);
            Require(r.dead, "collision " + k);
            var s = Hit(k);
            s.shield = 3;
            s.Tick(.07f);
            Require(!s.dead && s.shield == 0, "shield");
        }
        var jump = Hit(Token.Log);
        jump.Jump();
        jump.Tick(.2f);
        Require(!jump.dead, "jump");
        var slide = Hit(Token.Arch);
        slide.Slide();
        slide.Tick(.1f);
        Require(!slide.dead, "slide");
        var p = Hit(Token.Paw);
        p.bonus = 1;
        p.Tick(.1f);
        p.Tick(.1f);
        Require(p.paws == 2, "double / no duplicates");
        var j = Hit(Token.Shield);
        j.Tick(.1f);
        Require(j.shield == 8, "shield pickup");
        var x = Hit(Token.Double);
        x.Tick(.1f);
        Require(x.bonus == 10, "multiplier");
        var lanes = Hit(Token.Paw);
        lanes.Steer(1);
        lanes.Steer(1);
        lanes.Tick(.25f);
        Require(lanes.x == 1, "lane edge");
        for (int seed = 0; seed < 25; seed++)
        {
            var run = new Trail(seed);
            for (int i = 0; i < 6000; i++)
            {
                if (i % 60 == 0)
                    foreach (var group in run.markers.Where(m => m.IsHazard).GroupBy(m => m.at))
                        Require(group.Select(m => m.lane).Distinct().Count() < 3, "blocked row");
                run.shield = 2;
                run.Tick(1f / 60);
                Require(run.markers.Count < 32 && !run.dead && run.Speed <= 22, "pool bound");
                Require(run.markers.All(m => m.at >= run.distance - 6), "stale markers pruned");
            }
        }
        Console.WriteLine(
            "Gameplay PASS: pickups, shield, lane limits, collision, leap, slide, 150000 simulation steps.");
        string file = Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "../../../../Assets/Resources/Wild/Bengal.bytes"));
        using var b = new BinaryReader(File.OpenRead(file));
        Require(b.ReadInt32() == 4301 && b.ReadInt32() == 24, "rig header");
        for (int i = 0; i < 24; i++)
        {
            int parent = b.ReadInt32();
            Require(parent < i && parent >= (i == 0 ? -1 : 0), "hierarchy");
            b.ReadBytes(12);
        }
        int parts = b.ReadInt32(), total = 0, tris = 0;
        Require(parts == 7, "surface count");
        for (int part = 0; part < parts; part++)
        {
            int slot = b.ReadInt32(), v = b.ReadInt32();
            total += v;
            Require(slot == part + 1 && v > 0 && v < 65535, "submesh");
            for (int i = 0; i < v; i++)
            {
                for (int m = 0; m < 8; m++)
                    Require(float.IsFinite(b.ReadSingle()), "attribute");
                for (int m = 0; m < 4; m++)
                {
                    float k = b.ReadSingle();
                    Require(k >= 0 && k < 24, "joint");
                }
                float sum = 0;
                for (int m = 0; m < 4; m++)
                    sum += b.ReadSingle();
                Require(Math.Abs(sum - 1) < .0001f, "weight");
            }
            int idx = b.ReadInt32();
            tris += idx / 3;
            for (int i = 0; i < idx; i++)
            {
                int j0 = b.ReadInt32();
                Require(j0 >= 0 && j0 < v, "index");
            }
        }
        int frames = b.ReadInt32();
        Require(frames == 96, "samples");
        for (int i = 0; i < 3 * frames; i++)
        {
            Require(float.IsFinite(b.ReadSingle()), "lift");
            for (int k = 0; k < 24; k++)
            {
                double norm = 0;
                for (int m = 0; m < 4; m++)
                    norm += Math.Pow(b.ReadSingle(), 2);
                Require(Math.Abs(norm - 1) < .0001, "quaternion");
            }
        }
        Require(b.BaseStream.Position == b.BaseStream.Length, "layout");
        Console.WriteLine($"Rig PASS: {total} vertices / {tris} triangles, 24 bones, three 96-frame tracks.");
    }
}
