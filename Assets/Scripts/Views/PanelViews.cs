using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // Pause and result share one panel.
    sealed class EndView : View
    {
        public EndView(DumnaGame g) : base(g) { }
        bool Ended => game.mode == Mode.Result;
        public override void Escape()
        {
            if (Ended) game.HomeMenu();
            else game.Resume();
        }
        public override void Draw(float H)
        {
            float y = H * .5f - 185;
            bool end = Ended;
            Panel(20, y, 350, 370, dark);
            Text(end ? (trail.won ? "COMPLETE" : game.record ? "NEW BEST" : "TRAIL ENDED") : "PAUSED", 26, y + 12, 338, 53, 29, honey);
            Text(game.Metres + " m     /     " + trail.paws * (game.doubled ? 2 : 1) + " COINS", 32, y + 66, 326, 36, 20, Color.white);
            Text(end ? (trail.won ? (prefs.challenge == 1 ? "800 m   /   +60 coins" : "60 seconds   /   +20 coins") : game.CrashTip()) : Trail.Areas[trail.zone],
                 28, y + 100, 334, 24, 14, mint);
            Text(game.dailyBonus > 0 ? "GOAL BONUS  +" + game.dailyBonus + " COINS" : Journal.Pace[prefs.pace] + "    /    BEST CHAIN  " + trail.peak,
                 28, y + 121, 334, 22, 12, honey);
            if (Btn(end ? "RUN AGAIN" : "RESUME", 39, y + 147, 312, 55, true))
            {
                if (end) game.StartRun(); else game.Resume();
            }
            if (!game.release && end && !game.doubled && trail.paws > 0)
            {
                if (Btn("WATCH DEMO AD   /   DOUBLE COINS", 39, y + 213, 312, 55)) game.ads.Begin(true);
            }
            else Text(game.doubled ? "DOUBLE COINS CLAIMED" : "BEST   " + game.best + " m", 38, y + 213, 314, 55, 15, honey);
            if (end && trail.dead && game.written >= 2)
            {
                if (Btn("REPLAY", 39, y + 279, 151, 54)) game.Replay();
            }
            else if (Btn("SETTINGS", 39, y + 279, 151, 54)) game.OpenSettings();
            if (Btn("HOME", 200, y + 279, 151, 54))
            {
                if (!end) game.Finish(false);
                game.HomeMenu();
            }
        }
    }
    sealed class SettingsView : View
    {
        public SettingsView(DumnaGame g) : base(g) { }
        public override void Escape() => game.Apply();
        public override void Draw(float H)
        {
            float y = H * .5f - 286;
            Panel(20, y, 350, 572, dark);
            Text("SETTINGS", 25, y + 9, 340, 54, 29, honey);
            if (Btn("Graphics      " + Performance.Graphics[prefs.quality], 38, y + 72, 314, 48)) prefs.quality = (prefs.quality + 1) % 4;
            if (Btn("Monsoon weather      " + (prefs.weather ? "ON" : "OFF"), 38, y + 127, 314, 48)) prefs.weather = !prefs.weather;
            if (Btn("Sound effects      " + (prefs.sound ? "ON" : "OFF"), 38, y + 182, 314, 48)) prefs.sound = !prefs.sound;
            if (Btn("Swipe sensitivity      " + (prefs.responsive ? "HIGH" : "NORMAL"), 38, y + 237, 314, 48)) prefs.responsive = !prefs.responsive;
            if (Btn("Steady camera      " + (prefs.steady ? "ON" : "OFF"), 38, y + 292, 314, 48)) prefs.steady = !prefs.steady;
            if (game.release)
            {
                if (Btn("PRIVACY AND SUPPORT", 38, y + 347, 314, 48)) Application.OpenURL(PrivacyPage);
                Text("Manage online data under Camp / Privacy.", 25, y + 397, 340, 46, 12, mint);
            }
            else
            {
                if (Btn("Google test ads      " + (game.ads.online ? "ON" : "OFF"), 38, y + 347, 314, 48)) game.ads.Connect(!game.ads.online);
                Text("ON connects to Google for this session.\nOFF uses local demos. No real ad revenue.", 25, y + 397, 340, 46, 12, mint);
            }
            if (Btn("Hints " + (prefs.hints ? "on" : "off"), 38, y + 447, 96, 46)) prefs.hints = !prefs.hints;
            if (Btn(prefs.fps == 3 ? "Auto FPS" : Performance.Targets[prefs.fps] + " FPS", 140, y + 447, 103, 46)) prefs.fps = (prefs.fps + 1) % 4;
            if (Btn(prefs.haptics ? "Buzz on" : "Buzz off", 249, y + 447, 103, 46)) prefs.haptics = !prefs.haptics;
            if (Btn("DONE", 38, y + 505, 314, 50, true)) game.Apply();
        }
    }
    sealed class RescueView : View
    {
        public RescueView(DumnaGame g) : base(g) { }
        public override void Escape() => game.Finish();
        public override void Draw(float H)
        {
            float y = (H - 354) / 2;
            Panel(16, y, 358, 354, dark);
            Text("CONTINUE?", 20, y + 13, 350, 45, 28, honey);
            Text(game.CrashTip(), 20, y + 64, 350, 24, 14, Color.white);
            Text("3 seconds of protection   /   Once per run", 20, y + 90, 350, 24, 14, mint);
            Text("AVAILABLE   " + purse + " COINS", 20, y + 115, 350, 24, 13, honey);
            if (game.release) Text("Spend coins to return to the trail.", 26, y + 152, 338, 52, 16, mint);
            if (!game.release && Btn("WATCH TEST AD   /   EXTRA LIFE", 32, y + 152, 326, 52, true)) { game.ads.Begin(true); return; }
            if (Btn(purse >= 25 ? "CONTINUE    /    25 COINS" : "NEED 25 COINS TO CONTINUE", 32, y + 216, 326, 51) && book.Rescue(trail))
            {
                book.Save(); game.Resume(); return;
            }
            if (Btn("END RUN", 32, y + 281, 326, 51)) game.Finish();
        }
    }
    sealed class GuideView : View
    {
        static readonly string[] help = {
            "Swipe left or right to steer", "Dodge rocks and fallen trees.",
            "Swipe up to jump", "Clear logs and fallen trees.",
            "Swipe down to duck", "Pass under branches or dive from a jump.",
            "Follow the gold trail", "Every 10 coins in a row adds 5 coins.",
            "Look for power-ups", "Green shields, red magnets and purple 2x.",
            "Spend coins in the Den", "Save 25 for one continue per run."
        };
        public GuideView(DumnaGame g) : base(g) { }
        public override void Draw(float H)
        {
            float y = (H - 544) / 2;
            Panel(16, y, 358, 544, dark);
            Text("HOW TO PLAY", 20, y + 11, 350, 46, 26, honey);
            for (int i = 0; i < 6; i++)
            {
                float a = y + 62 + i * 69;
                Text(help[2 * i], 36, a, 320, 28, 17, Color.white, TextAnchor.MiddleLeft);
                Text(help[2 * i + 1], 36, a + 27, 320, 25, 14, mint, TextAnchor.MiddleLeft);
            }
            if (Btn("GOT IT", 31, y + 480, 328, 49, true)) game.HomeMenu();
        }
    }
    sealed class ReplayView : View
    {
        public ReplayView(DumnaGame g) : base(g) { }
        // ReplayStep handles Escape while the replay plays.
        public override void Escape() { }
        public override void Draw(float H)
        {
            Panel(88, 24, 214, 40, night); Text("REPLAY     /     0.44x", 88, 24, 214, 40, 16, honey);
            if (Btn("SKIP", 125, H - 80, 140, 49)) game.playback = game.tick;
        }
    }
    // Full-screen overlay for the offline demo ad, or a placeholder while a Google test ad is up.
    sealed class AdView : View
    {
        public AdView(DumnaGame g) : base(g) { }
        public override void Draw(float H)
        {
            var ads = game.ads;
            Panel(-400, -300, 1190, H + 600, dark);
            if (ads.native) { Text("TEST AD", 0, H / 2 - 20, 390, 40, 16, honey); return; }
            float y = H * .5f - 155;
            Text("DUMNA    /    DEMO AD", 20, y, 350, 29, 13, mint);
            Text("FIREFLY GROVE", 15, y + 42, 360, 51, 36, Color.white);
            Text("Follow the lights under the canopy.", 15, y + 93, 360, 40, 15, Color.white);
            for (int i = 0; i < 28; i++)
            {
                float a = Sin(i * 8.3f + ads.elapsed) * 4;
                Panel(45 + Repeat(i * 91, 294), y + 140 + Repeat(i * 31, 71) + a, 4, 4, i % 3 == 0 ? honey : mint);
            }
            float wait = ads.bonus ? 5 : 2;
            Panel(35, y + 230, 320 * Clamp01(ads.elapsed / wait), 3, honey);
            bool ready = ads.elapsed >= wait;
            string label = ready ? (ads.bonus ? (game.mode == Mode.Rescue ? "CLAIM EXTRA LIFE" : "CLAIM DOUBLE COINS") : "CONTINUE")
                                 : "DEMO   /   " + CeilToInt(wait - ads.elapsed) + " s";
            if (Btn(label, 35, y + 251, 320, 52, ready) && ready)
            {
                if (ads.bonus) game.Pay();
                ads.Close();
            }
            if (Btn(ads.bonus ? "SKIP REWARD" : "CLOSE", 105, y + 316, 180, 46)) ads.Close();
        }
    }
}
}
