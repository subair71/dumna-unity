using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // In-run HUD: distance, coins, power-up timers, obstacle hints and route notes.
    sealed class RunView : View
    {
        readonly Label metres = new Label(), paws = new Label(), power = new Label(), task = new Label();
        public RunView(DumnaGame g) : base(g) { }
        public override void Escape() => game.mode = Mode.Pause;
        static int Seconds(float t) => t > 0 ? Min(63, CeilToInt(t)) : 0;
        public override void Draw(float H)
        {
            var white = Color.white;
            Panel(15, 12, 296, 64, night);
            if (metres.Stale(game.Metres)) metres.text = game.Metres + " m";
            if (paws.Stale(trail.paws)) paws.text = trail.paws + " COINS";
            Text(metres.text, 26, 10, 150, 44, 25, white, TextAnchor.MiddleLeft);
            Text(Trail.Areas[trail.zone], 27, 47, 164, 20, 12, mint, TextAnchor.MiddleLeft);
            Text(paws.text, 172, 16, 124, 49, game.flash > 0 ? 21 : 16, honey, TextAnchor.MiddleRight);
            Panel(22, 71, 282 * Repeat(trail.distance / 200, 1), 3, honey);
            if (Btn("II", 318, 12, 56, 64)) { game.mode = Mode.Pause; game.pad.Clear(); }
            if (game.resume > 0)
            {
                Panel(123, H / 2 - 47, 144, 94, night);
                Text(CeilToInt(game.resume).ToString(), 123, H / 2 - 47, 144, 94, 48, honey);
                return;
            }
            Tips(H);
            Route(H);
        }
        void Tips(float H)
        {
            int safe = Seconds(trail.protection), shield = Seconds(trail.shield), bonus = Seconds(trail.bonus), magnet = Seconds(trail.magnet);
            if (power.Stale(safe | shield << 6 | bonus << 12 | magnet << 18))
                power.text = (safe > 0 ? "SAFE " + safe + "s    " : "") + (shield > 0 ? "SHIELD " + shield + "s    " : "") +
                    (bonus > 0 ? "2x " + bonus + "s    " : "") + (magnet > 0 ? "MAGNET " + magnet + "s" : "");
            if (power.text.Length > 0) { Panel(22, 86, 346, 33, night); Text(power.text, 22, 86, 346, 33, 13, honey); }
            bool fresh = game.unlocked > game.tick;
            if (fresh || game.streak > 0 || Repeat(trail.distance, 200) < 19)
            {
                Panel(76, 134, 238, 42, night);
                Text(fresh ? "UNLOCKED  /  " + game.newMap : game.streak > 0 ? "STREAK    +5 COINS" : Trail.Areas[trail.zone],
                     76, 134, 238, 42, fresh ? 14 : 17, game.streak > 0 ? honey : Color.white);
            }
            if (!prefs.hints) return;
            foreach (var m in trail.markers)
            {
                if (m.used || !m.IsHazard || Abs(m.lane - trail.x) > .52f) continue;
                float left = (m.at - trail.distance - .52f) / trail.Speed;
                if (left > 1.35f || left < trail.protection) continue;
                bool now = left <= .69f || m.type == Token.Rock;
                string label = m.type == Token.Log ? (now ? "SWIPE UP" : "GET READY TO JUMP") :
                               m.type == Token.Arch ? (now ? "SWIPE DOWN" : "GET READY TO DUCK") : "CHANGE LANE";
                Panel(84, H - 92, 222, 50, night);
                Text(label, 84, H - 92, 222, 44, 16, now ? honey : mint);
                Panel(96, H - 51, 198 * Clamp01(left / 1.35f), 3, honey);
                break;
            }
        }
        void Route(float H)
        {
            float d = trail.distance % 800;
            int challenge = prefs.challenge;
            int left = challenge == 2 ? CeilToInt(Max(0, 60 - trail.elapsed)) : challenge == 1 ? Max(0, 800 - game.Metres) : -1;
            if (task.Stale(challenge * 10000 + left)) task.text = challenge == 2 ? left + " SEC" : challenge == 1 ? left + " m LEFT" : "";
            if (task.text != "") { Panel(114, 182, 162, 32, night); Text(task.text, 114, 182, 162, 32, 15, mint); }
            string note = trail.near > 0 ? "CLOSE CALL   +3" : d > 74 && d < 100 ? "LOGS IN CENTRE   /   SWIM AT SIDES" :
                d >= 100 && d < 140 ? (trail.Swim > .2f ? "RIVER SWIM" : "FALLEN LOGS") :
                d >= 160 && d < 180 ? "ROCK RIDGE" : "";
            if (note != "") { Panel(28, H - 144, 334, 37, night); Text(note, 28, H - 144, 334, 37, 14, honey); }
        }
    }
}
}
