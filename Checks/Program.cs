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
    static void Bot(Trail r)
    {
        if (r.TurnPending && r.ToBend < r.TurnWindow * .6f) r.Turn(r.bendDir);
        // Look at the next hazard row within reach.
        float row = -1;
        foreach (var m in r.markers)
            if (!m.used && m.IsHazard && m.at > r.distance + .3f && (row < 0 || m.at < row)) row = m.at;
        if (row < 0 || row - r.distance > r.Speed * 1.1f) return;
        int[] cost = new int[3];
        foreach (var m in r.markers)
            if (!m.used && m.at == row) cost[m.lane + 1] = Math.Max(cost[m.lane + 1], m.type == Token.Rock ? 3 : 1);
        int best = r.target;
        for (int l = -1; l <= 1; l++)
            if (cost[l + 1] < cost[best + 1] || (cost[l + 1] == cost[best + 1] && Math.Abs(l - r.target) < Math.Abs(best - r.target))) best = l;
        if (best != r.target) r.Steer(Math.Sign(best - r.target));
        float t = (row - r.distance) / r.Speed;
        foreach (var m in r.markers)
            if (!m.used && m.at == row && m.lane == r.target)
            {
                if ((m.type == Token.Log || m.type == Token.Gap) && t < .3f && r.air <= 0) r.Jump();
                if (m.type == Token.Arch && t < .25f && r.crouch <= 0) r.Slide();
            }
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
            // Boulders end the run; logs and branches only make the tiger stumble.
            Require(k == Token.Rock ? r.dead : !r.dead && r.stumbles == 1 && r.stumble > 0, "collision " + k);
            var s = Hit(k);
            s.shield = 3;
            s.Tick(.07f);
            Require(!s.dead && s.shield == 0, "shield");
        }
        // A second stumble while the fire is close is fatal; after it falls back it is just a stumble again.
        var twice = Hit(Token.Log);
        twice.Tick(.07f);
        for (int i = 0; i < 10; i++) twice.Tick(.05f);
        twice.markers.Add(new Marker(Token.Arch, 0, twice.distance + .3f));
        twice.Tick(.05f);
        Require(twice.dead && twice.crash == Token.Fire, "caught by the fire");
        var later = Hit(Token.Log);
        later.Tick(.07f);
        for (int i = 0; i < 160; i++) { later.protection = 1; later.Tick(.05f); }
        later.protection = 0;
        Require(later.stumble == 0 && later.chase > 10, "fire falls back");
        later.markers.Add(new Marker(Token.Arch, (int)later.x, later.distance + .3f));
        later.Tick(.05f);
        Require(!later.dead && later.stumbles == 2, "second stumble after recovery");
        foreach (int fps in new[] { 30, 60, 120 })
        {
            Trail Cross(int choice, bool jump)
            {
                var river = new Trail(7);
                // Skip the tutorial hazards but keep the actual fork marker generator.
                while (!river.RiverChoice) { river.protection = 1; river.Tick(1f / fps); }
                river.protection = 0;
                if (choice != 0) river.Steer(choice);
                while (!river.dead && river.distance < Trail.RiverExit)
                {
                    if (Trail.RiverFork(river.distance))
                    {
                        int locked = river.target;
                        river.Steer(-locked);
                        Require(river.target == locked, "cannot switch across the river");
                    }
                    if (jump && !river.dead && river.air == 0 && river.distance >= Trail.BridgeBreak - 4 &&
                        river.distance < Trail.BridgeBreak) river.Jump();
                    river.Tick(1f / fps);
                }
                return river;
            }
            var bank = Cross(1, false);
            var bridge = Cross(-1, true);
            var fallInRiver = Cross(-1, false);
            Require(!bank.dead && !bridge.dead && bridge.elapsed < bank.elapsed && bridge.paws > bank.paws,
                "shorter bridge rewards a timed jump");
            Require(fallInRiver.dead && fallInRiver.crash == Token.Gap, "broken bridge needs a jump");
            Require(Cross(0, false).target == 1 && bank.Swim == 0, "default to the dry bank");
            bank.Steer(-1);
            Require(bank.target == 0, "normal steering after the junction");
        }
        // Bends: a swipe toward the bend inside the window takes it; doing nothing runs off the edge.
        var bend = new Trail(3);
        bend.markers.Clear();
        while (bend.distance < 100) { bend.markers.Clear(); bend.Tick(.02f); }
        while (bend.ToBend > bend.TurnWindow + 1) { bend.markers.Clear(); bend.Tick(.02f); }
        Require(!bend.Turn(-bend.bendDir), "wrong way is a lane change");
        for (int i = 0; i < 20; i++) { bend.markers.Clear(); bend.Tick(.02f); }
        Require(bend.TurnPending && bend.Turn(bend.bendDir) && !bend.TurnPending, "turn in window");
        for (int i = 0; i < 200; i++) { bend.markers.Clear(); bend.Tick(.02f); }
        Require(!bend.dead && bend.turns == 1 && bend.stumbles == 0 && bend.paws == Trail.TurnBonus, "turned bend is safe and pays");
        // Missing a bend is a stumble, not a fall; missing another while the fire is close gets you caught.
        var fall = new Trail(4);
        for (int i = 0; i < 2000 && fall.stumbles == 0; i++) { fall.markers.Clear(); fall.Tick(.02f); }
        Require(!fall.dead && fall.stumbles == 1 && fall.distance > 310 && fall.distance < 314, "missed bend stumbles");
        var start = new Trail(9);
        for (int i = 0; i < 400; i++) { start.markers.Clear(); start.Tick(.02f); }
        Require(start.distance > 60 && start.stumbles == 0 && !start.dead, "first bend is automatic");
        var caught = new Trail(4);
        for (int i = 0; i < 2000 && caught.stumbles == 0; i++) { caught.markers.Clear(); caught.Tick(.02f); }
        for (int i = 0; i < 30; i++) { caught.markers.Clear(); caught.Tick(.02f); }
        caught.markers.Add(new Marker(Token.Log, (int)caught.x, caught.distance + .3f));
        caught.Tick(.05f);
        Require(caught.dead && caught.crash == Token.Fire && caught.Revive() && !caught.dead, "caught after a missed bend, then revive");
        // Tilt widens coin reach but never the hazard hit test.
        var lean = Hit(Token.Paw);
        lean.markers.Clear();
        lean.markers.Add(new Marker(Token.Paw, 0, 1.1f, .7f));
        lean.tilt = 1;
        lean.Tick(.07f);
        Require(lean.paws == 1, "tilt reach");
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
                    foreach (var group in run.markers.Where(m => m.type == Token.Rock).GroupBy(m => m.at))
                        Require(group.Select(m => m.lane).Distinct().Count() < 3, "blocked row");
                run.shield = 2;
                run.Tick(1f / 60);
                Require(run.markers.Count < 32 && !run.dead && run.Speed <= 22, "pool bound");
                Require(run.markers.All(m => m.at >= run.distance - 6), "stale markers pruned");
            }
        }
        // A simple bot must be able to clear every chunk at every pace without shields: proves each
        // row leaves a usable lane and that consecutive rows leave enough time to react.
        int botTurns = 0, botLeaps = 0, botDucks = 0, botBrushes = 0;
        foreach (int speed in new[] { 0, 1, 2 })
            for (int seed = 0; seed < 12; seed++)
            {
                var run = new Trail(100 + seed);
                run.Configure(speed, new int[3]);
                run.StartAt(seed % 4);
                float origin = run.distance;
                while (run.distance - origin < 2400)
                {
                    Bot(run);
                    int before = run.stumbles;
                    run.Tick(1f / 60);
                    if (run.stumbles != before || run.dead)
                    {
                        Console.WriteLine($"FAIL d={run.distance:0.0} x={run.x:0.00} target={run.target} air={run.air:0.00} rise={run.Rise:0.00} crouch={run.crouch:0.00} speed={run.Speed:0.0}");
                        foreach (var m in run.markers.Where(m => m.at > run.distance - 12 && m.at < run.distance + 30)) Console.WriteLine($"  {m.at - run.distance:0.0} {m.type} {m.Lane} used={m.used}");
                    }
                    Require(!run.dead && run.stumbles == 0, $"bot run pace {speed} seed {seed} at {run.distance - origin:0} m ({run.crash}, {run.stumbles} stumbles)");
                }
                botTurns += run.turns; botLeaps += run.leaps; botDucks += run.ducks; botBrushes += run.brushes;
            }
        Require(botTurns > 300 && botLeaps > 150 && botDucks > 100, "bot met turns, logs and arches");
        Console.WriteLine($"Bot: 36 runs x 2400 m, {botTurns} bends, {botLeaps} logs, {botDucks} arches, {botBrushes} close calls, no stumbles.");
        // Levels: each one is finishable, ends exactly at its goal, pays once, and later levels are denser.
        Require(Trail.LevelGoal(1) == 600 && Trail.LevelGoal(2) == 800 && Trail.LevelGoal(10) == 2400 && Trail.LevelGoal(99) == 2400, "level goals");
        Require(Trail.LevelFloor(1) == 0 && Trail.LevelFloor(4) == 1 && Trail.LevelFloor(10) == 3, "level floors");
        Require(Trail.MaxLevel == 100 && Trail.BossLevel(10) && Trail.BossLevel(100) && !Trail.BossLevel(9) && !Trail.BossLevel(1), "boss levels every tenth");
        Require(Trail.LevelReward(10) == 2 * Trail.LevelReward(11) && Trail.LevelReward(9) == 40 + 20 * 9, "boss reward doubled");
        double coinShare = 0, hazardsEarly = 0, hazardsLate = 0;
        int levelRuns = 0;
        foreach (int lv in new[] { 1, 2, 4, 7, 10, 30, 100 })
            foreach (int speed in new[] { 0, 1, 2 })
                for (int seed = 0; seed < 4; seed++)
                {
                    var run = new Trail(500 + seed);
                    run.Configure(speed, new int[3]);
                    run.challenge = 1; run.level = lv;
                    run.StartAt(seed % 4);
                    var seen = new System.Collections.Generic.HashSet<Marker>();
                    int steps = 0, hazards = 0;
                    while (!run.won && !run.dead && steps++ < 60 * 400)
                    {
                        foreach (var m in run.markers) if (seen.Add(m) && m.IsHazard) hazards++;
                        Bot(run);
                        run.Tick(1f / 60);
                    }
                    int coins = seen.Count(m => m.type == Token.Paw);
                    Require(run.won && !run.dead && run.stumbles == 0, $"bot clears level {lv} pace {speed} seed {seed} d={run.distance:0.0} crash={run.crash} st={run.stumbles} won={run.won} steps={steps}");
                    Require(run.Score >= 0 && Math.Abs(run.distance - (seed % 4) * 200 - Trail.LevelGoal(lv)) < .01f, $"level {lv} ends at goal");
                    int paws = run.paws; run.Tick(1f / 60);
                    Require(run.paws == paws && run.Stars >= 2 && run.CleanStar, $"level {lv} pays once, clean star");
                    coinShare += (double)Trail.CoinTarget(lv) / coins;
                    if (lv == 1) hazardsEarly += hazards * 100.0 / Trail.LevelGoal(lv);
                    if (lv == 10) hazardsLate += hazards * 100.0 / Trail.LevelGoal(lv);
                    levelRuns++;
                }
        coinShare /= levelRuns;
        Require(coinShare > .35 && coinShare < .65, $"coin star target is {coinShare:P0} of placed coins");
        Require(hazardsLate > hazardsEarly * 1.15, $"level 10 denser than level 1 ({hazardsLate / 12:0.0} vs {hazardsEarly / 12:0.0} per 100 m)");
        // Power meter and Boost: coins fill it, a boost runs untouched through dense trail, and ends with grace.
        var power = new Trail(77);
        power.Configure(2, new int[3]);
        power.StartAt(0);
        Require(power.CanHeadStart && power.HeadStart() && !power.HeadStart() && power.Boosting, "head start once");
        float slow = power.RunSpeed;
        Require(Math.Abs(power.Speed - slow * Trail.BoostSpeed) < .01f, "boost speed");
        int boostedHits = 0, clipped = 0;
        for (int bn = 0; bn < 25; bn++)
        {
            while (power.Boosting && !power.dead)
            {
                int s0 = power.stumbles;
                var due = power.markers.Where(m => !m.used && m.IsHazard && m.at <= power.distance + power.Speed / 60 + .52f).ToList();
                power.Tick(1f / 60);
                boostedHits += power.stumbles - s0;
                foreach (var m in due) if (m.used && Math.Abs(power.x - m.Lane) <= .475f && !((m.type == Token.Log || m.type == Token.Gap) && power.Rise > .32f) && !(m.type == Token.Arch && power.crouch > 0)) clipped++;
            }
            Require(!power.dead && power.protection > 0, $"boost {bn} leaves grace");
            power.power = 1;
            Require(power.Boost() && !power.Boost() && power.power == 0, "boost spends the meter");
        }
        Require(clipped <= power.distance / 1000, $"autopilot ran through {clipped} hazards");
        Require(boostedHits == 0 && power.boosts == 25 && !power.CanHeadStart && power.distance > 2500, $"25 boosts untouched to {power.distance:0} m");
        var fill = Hit(Token.Paw); fill.markers.Clear();
        for (int i = 0; i < Trail.PowerCoins / 2; i++) fill.markers.Add(new Marker(Token.Paw, 0, 1.1f, 0, 2));
        fill.Tick(.07f);
        Require(fill.PowerReady && fill.paws == Trail.PowerCoins + 5 * (Trail.PowerCoins / 20), "red coins pay 2 and fill the meter");
        var tiers = new Trail(3); tiers.Configure(2, new int[3]); tiers.StartAt(0);
        var values = new System.Collections.Generic.HashSet<int>();
        while (tiers.distance < 1500) { foreach (var m in tiers.markers) if (m.type == Token.Paw) values.Add(m.value); tiers.markers.Clear(); tiers.power = 1; tiers.Boost(); tiers.Tick(.05f); }
        Require(values.SetEquals(new[] { 1, 2, 3 }), "gold, red and blue coins appear");
        Console.WriteLine($"Boost: head start + 25 boosts to {power.distance:0} m with no hits, {clipped} hazards clipped; red and blue coins appear.");
        // Forks: taking the other way mirrors the rest of the course, which stays continuous and smooth.
        Route.Reset();
        var fork = new Trail(8);
        while (!(fork.TurnPending && fork.bendFork)) { fork.markers.Clear(); fork.Tick(.02f); }
        Require(fork.bendDir == -1 && fork.Turn(1) && fork.forks == 1 && Route.Flipped(310) && Route.Sign(400) == -1, "fork turn the other way");
        for (int i = 0; i < 50; i++) { fork.markers.Clear(); fork.Tick(.02f); }
        while (!fork.TurnPending) { fork.markers.Clear(); fork.Tick(.02f); }
        Require(!fork.dead && fork.stumbles == 0 && !fork.bendFork && fork.bendDir == -1 && fork.Turn(-1), "mirrored course after fork: next bend turns left");
        for (int i = 0; i < 50; i++) { fork.markers.Clear(); fork.Tick(.02f); }
        while (!(fork.TurnPending && fork.bendFork)) { fork.markers.Clear(); fork.Tick(.02f); }
        Require(fork.bendDir == 1 && fork.Turn(1) && Route.Flips == 1 && fork.forks == 2, "second fork the usual way");
        Route.Choose(1110);
        float worst = 0, turnJump = 0;
        for (float z = -20; z < 1600; z += .5f)
        {
            Route.Center(z, out float ax, out _, out float af); Route.Center(z + .5f, out float bx, out _, out float bf); Route.Center(z + 1, out float cx, out _, out float cf);
            float step = (float)Math.Sqrt((bx - ax) * (bx - ax) + (bf - af) * (bf - af));
            worst = Math.Max(worst, Math.Abs(step - .5f));
            double h1 = Math.Atan2(bx - ax, bf - af), h2 = Math.Atan2(cx - bx, cf - bf), dh = Math.Abs(Math.IEEERemainder(h2 - h1, 2 * Math.PI));
            turnJump = Math.Max(turnJump, (float)dh);
        }
        Require(worst < .01f && turnJump < .04f, $"forked course continuous (step error {worst:0.000}, heading step {turnJump:0.000})");
        Route.Alternate(350, 310, out float altX, out _, out float altF); Route.Base(350, out float baseX, out float baseF);
        Require(Math.Abs(altX - baseX) < .01f && Math.Abs(altF - baseF) < .01f, "untaken branch is the original course");
        Route.Reset();
        // Cliff gaps: jump or fall; a shield springs you over; a continue lands on the far edge.
        Trail GapRun(bool jump, bool shield)
        {
            var g = new Trail(12);
            while (g.distance < Trail.Gaps[0] - 30 && !g.dead) { g.markers.RemoveAll(m => m.type != Token.Gap); g.Tick(.02f); }
            while (!g.dead && g.distance < Trail.Gaps[0] + 8)
            {
                g.markers.RemoveAll(m => m.type != Token.Gap);
                if (shield) g.shield = 1;
                if (jump && g.air <= 0 && Trail.Gaps[0] - g.distance < g.Speed * .3f && Trail.Gaps[0] > g.distance) g.Jump();
                g.Tick(.02f);
            }
            return g;
        }
        var fallen = GapRun(false, false);
        Require(fallen.dead && fallen.crash == Token.Gap, "no jump falls");
        Require(fallen.Revive() && !Trail.InGap(fallen.distance) && fallen.distance > Trail.Gaps[0] + Trail.GapLength, "continue lands past the gap");
        Require(!GapRun(true, false).dead && !GapRun(false, true).dead, "jump or shield clears the gap");
        // Zip line: centred, no hazards, coins; mine cart section exists.
        var zip = new Trail(21); zip.Configure(1, new int[3]); zip.Steer(1);
        int zipHazards = 0; bool hung = false;
        while (zip.distance < Trail.ZipStart + Trail.ZipLength + 2 && !zip.dead)
        {
            if (zip.distance < Trail.ZipStart - 40) zip.markers.RemoveAll(m => m.IsHazard);
            foreach (var m in zip.markers) if (m.IsHazard && Trail.ZipAt(m.at) > 0) zipHazards++;
            if (zip.Hang > .5f) { hung = true; zip.Steer(1); zip.Jump(); Require(zip.target == 0 && zip.air == 0, "zip keeps the tiger on the rope"); }
            zip.shield = 1; zip.protection = 1;
            zip.Tick(.02f);
        }
        Require(hung && zipHazards == 0 && zip.paws > 0, $"zip line: hung, {zipHazards} hazards, {zip.paws} coins");
        Require(Trail.CartAt(540) == 1 && Trail.CartAt(300) == 0 && Trail.CartAt(1340) == 1, "mine cart in Moss Caverns");
        Console.WriteLine($"Set pieces: forks mirror the course (step error {worst:0.000}), gaps, shield spring, zip line with coins, cart.");
        Console.WriteLine($"Levels: {levelRuns} bot runs cleared; coin star asks {coinShare:P0} of placed coins; hazards per 100 m L1 {hazardsEarly / 12:0.0}, L10 {hazardsLate / 12:0.0}.");
        Console.WriteLine(
            "Gameplay PASS: pickups, shield, lane limits, stumble and fire, bends, tilt, leap, slide, 150000 simulation steps.");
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
