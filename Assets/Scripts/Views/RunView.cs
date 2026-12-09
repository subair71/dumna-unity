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
        readonly Label metres = new Label(), paws = new Label(), task = new Label(), milestone = new Label();
        // Coin flight particles: start position and launch time, in a small ring buffer.
        readonly Vector2[] from = new Vector2[10];
        readonly float[] launched = new float[10];
        int nextCoin, lastPaws, lastMark;
        float popAt = -9, markAt = -9;
        static readonly Vector2 Counter = new Vector2(318, 38);
        public RunView(DumnaGame g) : base(g) { }
        public override void Escape() => game.mode = Mode.Pause;
        public override void Enter()
        {
            if (trail.paws == 0) { lastPaws = 0; lastMark = 0; for (int i = 0; i < launched.Length; i++) launched[i] = -9; }
        }
        // Distance milestones: 100, 250, 500, then every 500 m.
        static int Mark(int m) => m < 100 ? 0 : m < 250 ? 100 : m < 500 ? 250 : m / 500 * 500;

        public override void Draw(float H)
        {
            float now = Time.unscaledTime;
            Track(now);
            if (metres.Stale(game.Metres)) metres.text = game.Metres + " m";
            if (paws.Stale(trail.paws)) paws.text = trail.paws.ToString();
            ui.Shadowed(metres.text, 20, 10, 200, 52, 38, Color.white, TextAnchor.MiddleLeft);
            ui.Shadowed(Trail.Areas[trail.zone], 22, 54, 220, 20, 14, Ui.Jungle[trail.zone], TextAnchor.MiddleLeft);
            float pop = 1 + .35f * Max(0, 1 - (now - popAt) / .25f);
            float coin = 30 * pop;
            ui.Coin(Counter.x - coin / 2 - 36, Counter.y - coin / 2, coin);
            ui.Shadowed(paws.text, Counter.x - 18, 16, 80, 44, (int)(24 * (1 + (pop - 1) * .5f)), honey, TextAnchor.MiddleLeft);
            ui.Panel(22, 80, 346, 5, new Color(0, 0, 0, .35f), 2.5f);
            ui.Panel(22, 80, 346 * Repeat(trail.distance / 200, 1), 5, Ui.Jungle[trail.zone], 2.5f);
            if (ui.IconBtn(IconArt.Id.Pause, 336, 96, 40, Color.white)) { game.mode = Mode.Pause; game.pad.Clear(); }
            Flights(now);
            if (game.resume > 0)
            {
                ui.Panel(135, H / 2 - 60, 120, 120, night, 60);
                ui.Shadowed(CeilToInt(game.resume).ToString(), 135, H / 2 - 60, 120, 120, 64, honey);
                return;
            }
            Powers();
            Banner(now);
            Hint(H);
            Route(H);
        }
        // Notices pickups and milestones; runs once per frame even though OnGUI repeats.
        void Track(float now)
        {
            int gained = trail.paws - lastPaws;
            if (gained > 0 && Event.current.type == EventType.Repaint)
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
            float x = 22;
            x = Power(x, IconArt.Id.Heart, Ui.Jade, trail.protection, 3);
            x = Power(x, IconArt.Id.Shield, Ui.Jade, trail.shield, 8 + 2 * trail.shieldLevel);
            x = Power(x, IconArt.Id.Magnet, Ui.Ruby, trail.magnet, 7 + 2 * trail.magnetLevel);
            Power(x, IconArt.Id.Double, Ui.Violet, trail.bonus, 10 + 2 * trail.doubleLevel);
        }
        float Power(float x, IconArt.Id id, Color c, float left, float total)
        {
            if (left <= 0) return x;
            ui.Panel(x, 96, 48, 54, night, 14);
            ui.Icon(id, x + 9, 100, 30, c);
            ui.Bar(x + 7, 137, 34, 6, left / total, c);
            return x + 54;
        }
        void Banner(float now)
        {
            bool fresh = game.unlocked > game.tick;
            float age = now - markAt;
            if (fresh)
            {
                ui.Panel(70, 168, 250, 50, night, 16);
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
            else if (Repeat(trail.distance, 200) < 19) ui.Shadowed(Trail.Areas[trail.zone], 70, 172, 250, 44, 26, Color.white);
        }
        void Hint(float H)
        {
            if (!prefs.hints) return;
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
                    var arrow = m.type == Token.Log ? 0f : 180f;
                    var mtx = GUI.matrix;
                    GUIUtility.RotateAroundPivot(arrow, new Vector2(195, y + 22 + (m.type == Token.Log ? -bob : bob)));
                    ui.Icon(IconArt.Id.Arrow, 173, y + (m.type == Token.Log ? -bob : bob), 44, c);
                    GUI.matrix = mtx;
                }
                string label = m.type == Token.Log ? (now ? "SWIPE UP" : "JUMP SOON") :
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
            int left = challenge == 2 ? CeilToInt(Max(0, 60 - trail.elapsed)) : challenge == 1 ? Max(0, 800 - game.Metres) : -1;
            if (task.Stale(challenge * 10000 + left)) task.text = challenge == 2 ? left + " SEC" : challenge == 1 ? left + " m LEFT" : "";
            if (task.text != "") ui.Shadowed(task.text, 220, 56, 150, 22, 15, mint, TextAnchor.MiddleRight);
            string note = trail.near > 0 ? "CLOSE CALL  +3" : d > 74 && d < 100 ? "LOGS IN CENTRE  /  SWIM AT SIDES" :
                d >= 100 && d < 140 ? (trail.Swim > .2f ? "RIVER SWIM" : "FALLEN LOGS") :
                d >= 160 && d < 180 ? "ROCK RIDGE" : "";
            if (note != "") ui.Shadowed(note, 20, H - 46, 350, 32, 17, trail.near > 0 ? honey : Color.white);
        }
    }
}
}
