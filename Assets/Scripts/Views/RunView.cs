using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // In-run HUD drawn straight over the scene: distance, coins, power-up timers,
    // milestones, obstacle hints and route notes. Collected coins fly into the counter.
    sealed class RunView : View
    {
        readonly Label metres = new Label(), paws = new Label(), task = new Label(), milestone = new Label(), score = new Label();
        // Coin flight particles: start position and launch time, in a small ring buffer.
        readonly Vector2[] from = new Vector2[10];
        readonly float[] launched = new float[10];
        Trail displayedRun;
        int nextCoin, lastPaws, lastMark, lastStumbles, lastMultiplier;
        float popAt = -9, markAt = -9, stumbleAt = -9;
        static readonly Vector2 Counter = new Vector2(204, 34);
        public RunView(DumnaGame g) : base(g) { }
        public override void Escape() => game.mode = Mode.Pause;
        public override void Enter()
        {
            if (displayedRun == trail) return;
            displayedRun = trail;
            lastPaws = trail.paws;
            lastMark = lastStumbles = nextCoin = 0;
            popAt = markAt = stumbleAt = -9;
            for (int i = 0; i < launched.Length; i++) launched[i] = -9;
        }
        // Distance milestones: 100, 250, 500, then every 500 m.
        static int Mark(int m) => m < 100 ? 0 : m < 250 ? 100 : m < 500 ? 250 : m / 500 * 500;

        public override void Draw(float H)
        {
            float now = Time.unscaledTime;
            Track(now);
            Speed(H, now);
            Impact(H, now);
            Fire(H, now);
            Header(now);
            Flights(now);
            if (game.resume > 0)
            {
                float beat = prefs.steady ? 0 : 1 - SmoothStep(0, 1, (CeilToInt(game.resume) - game.resume) * 3);
                float size = 102 + 10 * beat;
                ui.Glass(195 - size / 2, (H - size) / 2, size, size, size / 2);
                ui.Shadowed(CeilToInt(game.resume).ToString(), 135, H / 2 - 60, 120, 120, (int)(57 + 7 * beat), honey);
                return;
            }
            Powers();
            Meter(now);
            Banner(now);
            // Boost steers itself, so the steering cues stay hidden while it runs.
            if (!trail.Boosting && !Bend(H)) Hint(H);
            Coach(H);
            Route(H);
        }
        void Header(float now)
        {
            var accent = Ui.Jungle[trail.zone];
            ui.Glass(14, 12, 304, 72, 16);
            ui.Panel(179, 23, 1, 42, new Color(1, 1, 1, .2f), 0);
            if (metres.Stale(game.Metres)) metres.text = game.Metres + " m";
            if (paws.Stale(trail.paws)) paws.text = trail.paws.ToString();
            ui.Text(metres.text, 26, 13, 148, 40, metres.text.Length > 7 ? 26 : 32, Color.white, TextAnchor.MiddleLeft, true);
            ui.Text(Trail.Areas[trail.zone], 27, 49, 147, 21, 13, mint, TextAnchor.MiddleLeft);
            float beat = prefs.steady ? 0 : 1 - SmoothStep(0, 1, (now - popAt) / .25f);
            float coin = 25 + 6 * beat;
            float since = now - popAt;
            if (since < .4f && !prefs.steady)
            {
                // Sparkle where the coin lands: a fading glow and a ring of sparks.
                float k = since / .4f;
                ui.Glow(Counter.x, Counter.y, 20 + 22 * k, new Color(1, .8f, .3f, .55f * (1 - k)));
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 1.047f + popAt * 3, r = 14 + 22 * k;
                    ui.Panel(Counter.x + Cos(a) * r - 2, Counter.y + Sin(a) * r - 2, 4, 4, new Color(1, .93f, .6f, 1 - k), 2);
                }
            }
            ui.Coin(Counter.x - coin / 2, Counter.y - coin / 2, coin);
            ui.Text(paws.text, 225, 14, 83, 38, (int)(24 + 2 * beat), honey, TextAnchor.MiddleLeft, true);
            if (score.Stale(trail.Score) || lastMultiplier != trail.multiplier)
            {
                lastMultiplier = trail.multiplier;
                score.text = "x" + lastMultiplier + "   " + trail.Score.ToString("N0");
            }
            ui.Text(score.text, 192, 49, 115, 21, 14, Color.white, TextAnchor.MiddleLeft);
            ui.Bar(27, 74, 277, 4, Repeat(trail.distance / 200, 1), accent);
            if (ui.IconBtn(IconArt.Id.Pause, 328, 15, 48, Color.white)) { game.mode = Mode.Pause; game.pad.Clear(); }
        }
        // Notices pickups and milestones.
        void Track(float now)
        {
            int gained = trail.paws - lastPaws;
            if (gained > 0)
            {
                lastPaws = trail.paws;
                popAt = now;
                Vector2 start = new Vector2(195, 430);
                if (game.eye && game.cat != null)
                {
                    var p = game.eye.WorldToScreenPoint(game.cat.root.position + Vector3.up * .9f);
                    if (p.z > 0) start = ui.FromScreen(p);
                }
                for (int i = 0; i < Min(3, gained); i++)
                {
                    from[nextCoin] = start + new Vector2(i * 14 - 14, i * 6);
                    launched[nextCoin] = now + i * .05f;
                    nextCoin = (nextCoin + 1) % from.Length;
                }
            }
            else if (gained < 0) lastPaws = trail.paws;
            if (trail.stumbles > lastStumbles) { lastStumbles = trail.stumbles; stumbleAt = now; }
            int mark = Mark(game.Metres);
            if (mark > lastMark) { lastMark = mark; markAt = now; if (milestone.Stale(mark)) milestone.text = mark + " m"; }
        }
        void Flights(float now)
        {
            for (int i = 0; i < from.Length; i++)
            {
                float t = (now - launched[i]) / .5f;
                if (t < 0 || t > 1) continue;
                float e = t * t * (3 - 2 * t);
                Vector2 mid = new Vector2((from[i].x + Counter.x) / 2 - 60, Min(from[i].y, Counter.y) - 40);
                Vector2 a = Vector2.Lerp(from[i], mid, e), b = Vector2.Lerp(mid, Counter, e);
                Vector2 p = Vector2.Lerp(a, b, e);
                float s = Lerp(26, 18, e);
                ui.Coin(p.x - s / 2, p.y - s / 2, s);
            }
        }
        // Active power-ups as icons with a draining bar; shapes differ so colour isn't the only cue.
        void Powers()
        {
            float x = 16;
            x = Power(x, IconArt.Id.Star, Ui.Jade, trail.protection, 3);
            x = Power(x, IconArt.Id.Shield, Ui.Jade, trail.shield, 8 + 2 * trail.shieldLevel);
            x = Power(x, IconArt.Id.Magnet, Ui.Ruby, trail.magnet, 7 + 2 * trail.magnetLevel);
            Power(x, IconArt.Id.Double, Ui.Violet, trail.bonus, 10 + 2 * trail.doubleLevel);
        }
        float Power(float x, IconArt.Id id, Color c, float left, float total)
        {
            if (left <= 0) return x;
            ui.Glass(x, 96, 48, 54, 14);
            ui.Icon(id, x + 9, 100, 30, c);
            ui.Bar(x + 7, 137, 34, 6, left / total, c);
            return x + 54;
        }
        // Temple Run 2 style power meter on the left edge: coins fill it, a double tap spends it on a Boost.
        // During a boost it drains; at the start of a run it offers an owned Head Start instead.
        void Meter(float now)
        {
            bool boosting = trail.Boosting, ready = trail.PowerReady;
            float fill = boosting ? trail.boost / trail.boostSpan : trail.power;
            var c = boosting ? Ui.Violet : ready ? honey : new Color(1, .62f, .2f);
            float pulse = prefs.steady ? 0 : .5f + .5f * Sin(now * 7);
            if (ready || boosting) ui.Glow(31, 236, 34 + 8 * pulse, new Color(c.r, c.g, c.b, .25f + .15f * pulse));
            ui.Glass(14, 166, 34, 140, 14);
            ui.Icon(IconArt.Id.Flame, 19, 170, 24, c);
            ui.Panel(25, 198, 12, 100, new Color(0, 0, 0, .35f), 6);
            float h = 100 * Clamp01(fill);
            if (h > 1) ui.Panel(25, 298 - h, 12, h, c, 6);
            if (boosting) ui.Shadowed("BOOST!", 12, 310, 130, 28, 20, Ui.Violet, TextAnchor.MiddleLeft);
            else if (book.headStarts > 0 && trail.CanHeadStart)
            {
                ui.Glass(70, 236, 250, 54, 16);
                ui.Text("DOUBLE TAP", 70, 238, 250, 24, 18, honey, TextAnchor.MiddleCenter, true);
                ui.Text("Head Start  x" + book.headStarts, 70, 262, 250, 24, 13, Color.white);
            }
            else if (ready) ui.Shadowed("DOUBLE TAP", 12, 310, 150, 28, 16, honey, TextAnchor.MiddleLeft);
        }
        void Banner(float now)
        {
            bool fresh = game.unlocked > game.tick;
            float age = now - markAt;
            if (now - stumbleAt < 1.1f)
            {
                float s = 1 + .3f * Max(0, 1 - (now - stumbleAt) / .18f);
                ui.Shadowed("STUMBLE!", 70 - 30 * (s - 1), 168, 250 + 60 * (s - 1), 56, (int)(40 * s), Ui.Danger);
            }
            else if (trail.Boss && game.Metres < 60)
            {
                // Boss level opening: the fire is already close behind.
                ui.Glass(50, 160, 290, 64, 16);
                ui.Shadowed("BOSS LEVEL", 50, 160, 290, 38, 28, new Color(1, .5f, .18f));
                ui.Text("Outrun the wildfire", 50, 196, 290, 24, 14, Color.white);
            }
            else if (fresh)
            {
                ui.Glass(70, 168, 250, 50, 16);
                ui.Text("UNLOCKED", 70, 168, 250, 22, 13, mint);
                ui.Text(game.newMap, 70, 186, 250, 30, 20, Ui.Jungle[trail.zone], TextAnchor.MiddleCenter, true);
            }
            else if (age < 1.4f)
            {
                float s = 1 + .25f * Max(0, 1 - age / .2f);
                float before = ui.alpha;
                ui.alpha = Min(before, Clamp01((1.4f - age) / .3f));
                ui.Shadowed(milestone.text, 95 - 40 * (s - 1), 168, 200 + 80 * (s - 1), 56, (int)(44 * s), honey);
                ui.alpha = before;
            }
            else if (game.streak > 0) ui.Shadowed("STREAK  +5", 70, 172, 250, 44, 28, honey);
            else if (trail.Hang > 0 && Trail.ZipAt(trail.distance - 12) <= 0) ui.Shadowed("ZIP LINE!", 70, 172, 250, 44, 30, mint);
            else if (trail.Cart > 0 && Trail.CartAt(trail.distance - 14) <= 0) ui.Shadowed("MINE CART!", 70, 172, 250, 44, 30, honey);
            else if (Repeat(trail.distance, 200) < 19) ui.Shadowed(Trail.Areas[trail.zone], 70, 172, 250, 44, 26, Color.white);
        }
        // Streaks rushing past the edges of the screen at the faster paces.
        void Speed(float H, float now)
        {
            float pace = trail.Boosting ? 1 : InverseLerp(13, 24, trail.RunSpeed);
            if (pace <= 0 || prefs.steady || game.resume > 0) return;
            Vector2 focus = new Vector2(195, H * .4f);
            for (int i = 0; i < 18; i++)
            {
                float seed = i * 2.399f, angle = seed % 6.283f;
                float life = Repeat(now * (1.6f + .9f * pace) + Repeat(seed * 1.7f, 1), 1);
                float r = 180 + 260 * life, length = 30 + 70 * life * pace;
                float x = focus.x + Cos(angle) * r, y = focus.y + Sin(angle) * r * 1.25f;
                // Keep the centre of the screen clear for the trail and the tiger.
                if (Abs(Sin(angle)) > .82f && y < H * .55f) continue;
                ui.Rotate(angle * Rad2Deg, new Vector2(x, y));
                ui.Panel(x - length / 2, y - 1, length, 2, new Color(1, 1, 1, .2f * pace * Sin(life * PI)), 1);
            }
            ui.Unrotate();
        }
        // A red pulse around the edges on a stumble.
        void Impact(float H, float now)
        {
            float k = (now - stumbleAt) / .45f;
            if (k < 0 || k > 1) return;
            float a = (1 - k) * (1 - k);
            ui.Rise(-40, H - 260, 470, 280, new Color(Ui.Ruby.r, Ui.Ruby.g, Ui.Ruby.b, .55f * a));
            ui.Rotate(180, new Vector2(195, 110));
            ui.Rise(-40, -60, 470, 340, new Color(Ui.Ruby.r, Ui.Ruby.g, Ui.Ruby.b, .4f * a));
            ui.Unrotate();
        }
        // Fire along the bottom edge: haze, flickering flames and rising embers, scaled by how close it is.
        void Fire(float H, float now)
        {
            float k = Wildfire.Heat(trail);
            if (k < .02f) return;
            ui.Rise(-40, H - 300 * k - 60, 470, 300 * k + 80, new Color(1, .35f, .05f, .55f * k));
            for (int i = 0; i < 10; i++)
            {
                float flick = .75f + .25f * Sin(now * (7 + i % 3) + i * 1.7f) * Sin(now * 3.1f + i);
                float h = (105 + 35 * Sin(i * 2.3f)) * k * flick, w = h * .62f, x = -24 + i * 44 + 8 * Sin(now * 2 + i);
                ui.Icon(IconArt.Id.Flame, x, H - h + 10, w, new Color(1, .38f, .06f, .9f * k));
                ui.Icon(IconArt.Id.Flame, x + w * .2f, H - h * .62f + 10, w * .6f, new Color(1, .82f, .3f, .9f * k));
            }
            for (int i = 0; i < 16; i++)
            {
                float seed = i * 7.31f, life = Repeat(now * (.5f + Repeat(seed, .4f)) + Repeat(seed * 3.7f, 1), 1);
                float ex = Repeat(seed * 53.1f, 390) + 14 * Sin(now * 3 + i), ey = H - 20 - life * 260 * k;
                ui.Panel(ex, ey, 4, 4, new Color(1, .7f, .25f, (1 - life) * k), 2);
            }
        }
        // Bend cue: a bent arrow toward the turn, with words while hints are on. Returns true when shown.
        bool Bend(float H)
        {
            if (!trail.TurnPending) return false;
            float left = Clamp01(trail.ToBend / trail.TurnWindow), y = H * .42f;
            bool right = trail.bendDir > 0;
            float nudge = 6 * Sin(Time.unscaledTime * 12);
            if (trail.bendFork)
            {
                // A fork: both ways are open, Temple Run style.
                ui.Mirrored(IconArt.Id.Turn, 95 - nudge, y, 80, honey);
                ui.Icon(IconArt.Id.Turn, 215 + nudge, y, 80, honey);
                ui.Shadowed("FORK  /  PICK A WAY", 40, y + 86, 310, 34, 22, honey);
                ui.Bar(120, y + 124, 150, 5, left, honey);
                return true;
            }
            if (right) ui.Icon(IconArt.Id.Turn, 155 + nudge, y, 80, honey);
            else ui.Mirrored(IconArt.Id.Turn, 155 - nudge, y, 80, honey);
            ui.Shadowed(right ? "SWIPE RIGHT" : "SWIPE LEFT", 60, y + 86, 270, 34, 22, honey);
            ui.Bar(120, y + 124, 150, 5, left, honey);
            return true;
        }
        // First three runs: how to play, shown over the opening metres, and obstacle hints even if
        // hints are switched off.
        bool Learning => book.runs < 3;
        void Coach(float H)
        {
            float d = game.Metres;
            if (!Learning || d > 70 || game.resume > 0) return;
            float before = ui.alpha;
            ui.alpha = Min(before, Clamp01((70 - d) / 15));
            float y = H * .42f;
            ui.Glass(30, y, 330, 132, 20);
            ui.Text("HOW TO PLAY", 30, y + 6, 330, 24, 14, mint);
            string[] words = { "STEER", "JUMP", "DUCK" };
            for (int i = 0; i < 3; i++)
            {
                float x = 52 + i * 104, bob = prefs.steady ? 0 : 5 * Sin(Time.unscaledTime * 6 + i);
                if (i == 0)
                {
                    ui.Icon(IconArt.Id.Back, x - 4 + bob, y + 40, 34, honey);
                    ui.Icon(IconArt.Id.Next, x + 26 - bob, y + 40, 34, honey);
                }
                else
                {
                    bool up = i == 1;
                    ui.Rotate(up ? 0 : 180, new Vector2(x + 30, y + 57 + (up ? -bob : bob)));
                    ui.Icon(IconArt.Id.Arrow, x + 13, y + 40 + (up ? -bob : bob), 34, honey);
                    ui.Unrotate();
                }
                ui.Text(words[i], x - 10, y + 80, 80, 22, 15, Color.white, TextAnchor.MiddleCenter, true);
                ui.Text(i == 0 ? "swipe sideways" : i == 1 ? "swipe up" : "swipe down", x - 14, y + 100, 88, 20, 12, mint);
            }
            ui.alpha = before;
        }
        void Hint(float H)
        {
            if (!prefs.hints && !Learning) return;
            foreach (var m in trail.markers)
            {
                if (m.used || !m.IsHazard || Abs(m.lane - trail.x) > .52f) continue;
                float left = (m.at - trail.distance - .52f) / trail.Speed;
                if (left > 1.35f || left < trail.protection) continue;
                bool now = left <= .69f || m.type == Token.Rock;
                Color c = now ? honey : mint;
                float bob = 6 * Sin(Time.unscaledTime * 12);
                float y = H - 150;
                if (m.type == Token.Rock)
                {
                    ui.Icon(IconArt.Id.Back, 128 + bob, y, 44, c);
                    ui.Icon(IconArt.Id.Next, 218 - bob, y, 44, c);
                }
                else
                {
                    bool up = m.type == Token.Log || m.type == Token.Gap;
                    var arrow = up ? 0f : 180f;
                    ui.Rotate(arrow, new Vector2(195, y + 22 + (up ? -bob : bob)));
                    ui.Icon(IconArt.Id.Arrow, 173, y + (up ? -bob : bob), 44, c);
                    ui.Unrotate();
                }
                string label = m.type == Token.Gap ? (now ? "JUMP THE GAP" : "GAP AHEAD") :
                               m.type == Token.Log ? (now ? "SWIPE UP" : "JUMP SOON") :
                               m.type == Token.Arch ? (now ? "SWIPE DOWN" : "DUCK SOON") : "CHANGE LANE";
                ui.Shadowed(label, 60, y + 50, 270, 32, 20, c);
                ui.Bar(120, y + 86, 150, 5, left / 1.35f, c);
                break;
            }
        }
        void Route(float H)
        {
            float d = trail.distance % 800;
            int challenge = prefs.challenge;
            int left = challenge == 2 ? CeilToInt(Max(0, 60 - trail.elapsed)) : challenge == 1 ? Max(0, Trail.LevelGoal(trail.level) - game.Metres) : -1;
            if (task.Stale(challenge * 10000 + left + trail.level * 100000))
                task.text = challenge == 2 ? left + " SEC" : challenge == 1 ? (trail.Boss ? "BOSS " : "LEVEL ") + trail.level + "  /  " + left + " m" : "";
            if (task.text != "")
            {
                float w = challenge == 1 ? 177 : 137;
                ui.Glass(376 - w, 96, w, 37, 12);
                ui.Text(task.text, 381 - w, 98, w - 10, 33, 15, mint, TextAnchor.MiddleCenter, true);
            }
            if (trail.RiverChoice)
            {
                ui.Glass(14, H - 150, 362, 78, 14);
                ui.Text("RIVER JUNCTION   /   SWIPE TO CHOOSE", 18, H - 146, 354, 28, 15, mint);
                ui.Text("<  LOG BRIDGE", 22, H - 118, 171, 21, 16, trail.target < 0 ? honey : Color.white);
                ui.Text("RIVERBANK  >", 197, H - 118, 171, 21, 16, trail.target >= 0 ? honey : Color.white);
                ui.Text("Jump for more coins", 22, H - 96, 171, 19, 12, mint);
                ui.Text("Longer, clear path", 197, H - 96, 171, 19, 12, mint);
                return;
            }
            string note = Trail.RiverFork(trail.distance) ? (trail.target < 0 ? "LOG BRIDGE" : "RIVERBANK") :
                trail.near > 0 ? "CLOSE CALL  +3" : d > 74 && d < 100 ? "LOGS IN CENTRE  /  SWIM AT SIDES" :
                d >= 100 && d < 140 ? (trail.Swim > .2f ? "RIVER SWIM" : "FALLEN LOGS") :
                d >= 160 && d < 180 ? "ROCK RIDGE" : "";
            if (note != "") ui.Shadowed(note, 20, H - 46, 350, 32, 17, trail.near > 0 ? honey : Color.white);
        }
    }
}
}
