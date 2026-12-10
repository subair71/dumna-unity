using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // Pause and result share one class. Results count up, celebrate a new best and show today's goals.
    sealed class EndView : View
    {
        static readonly Color[] confetti = { Ui.Honey, Ui.Mint, Ui.Ruby, Ui.Violet, Ui.Jade, Color.white };
        public EndView(DumnaGame g) : base(g) { }
        bool Ended => game.mode == Mode.Result;
        public override void Escape()
        {
            if (Ended) game.HomeMenu();
            else game.Resume();
        }
        public override void Draw(float H)
        {
            if (Ended) Result(H); else Pause(H);
        }
        void Pause(float H)
        {
            float y = H * .5f - 170;
            ui.Glass(20, y, 350, 330);
            ui.Shadowed("PAUSED", 20, y + 14, 350, 54, 34, honey);
            ui.Text(game.Metres + " m", 20, y + 70, 350, 44, 34, Color.white, TextAnchor.MiddleCenter, true);
            ui.Coins(trail.paws, 150, y + 114, 30, 18, Color.white);
            ui.Text(Trail.Areas[trail.zone], 20, y + 146, 350, 22, 14, Ui.Jungle[trail.zone]);
            if (ui.Action(IconArt.Id.Play, "RESUME", 40, y + 180, 310, 62)) game.Resume();
            if (ui.IconBtn(IconArt.Id.Gear, 110, y + 256, 46, Color.white, "SETTINGS")) game.OpenSettings();
            if (ui.IconBtn(IconArt.Id.Home, 234, y + 256, 46, Color.white, "HOME"))
            {
                game.Finish(false);
                game.HomeMenu();
            }
        }
        void Result(float H)
        {
            float age = Age, grow = prefs.steady ? 1 : SmoothStep(0, 1, (age - .08f) / .7f);
            float y = H * .5f - 252;
            if (game.record && !prefs.steady) Confetti(H, age, y, y + 504);
            ui.Glass(20, y, 350, 504);
            if (game.record) ui.Icon(IconArt.Id.Trophy, 167, y - 34, 56, honey);
            bool level = prefs.challenge == 1;
            string title = trail.won ? (level ? "LEVEL " + trail.level + " CLEAR" : "COMPLETE") : game.record ? "NEW BEST" : "TRAIL ENDED";
            ui.Shadowed(title, 20, y + 18, 350, 52, 34, honey);
            ui.Text(RoundToInt(game.Metres * grow) + " m", 20, y + 62, 350, 58, 48, Color.white, TextAnchor.MiddleCenter, true);
            int coins = trail.paws * (game.doubled ? 2 : 1);
            ui.Inset(38, y + 124, 314, 58, 12);
            ui.Panel(189, y + 133, 1, 40, new Color(1, 1, 1, .2f), 0);
            ui.Text("COINS", 51, y + 128, 127, 19, 13, mint, TextAnchor.MiddleLeft);
            ui.Coins(RoundToInt(coins * grow), 50, y + 148, 31, 21, honey);
            ui.Text("SCORE", 204, y + 128, 134, 19, 13, mint, TextAnchor.MiddleLeft);
            ui.Text(RoundToInt(trail.Score * grow).ToString("N0"), 204, y + 148, 134, 31, 22, Color.white, TextAnchor.MiddleLeft, true);
            if (trail.won && level) LevelStars(y + 186, age);
            else ui.Text(trail.won ? "60 seconds   /   +20 coins" : game.CrashTip(),
                    30, y + 183, 330, 42, 14, Color.white);
            Missions(y + 228, age);
            string again = !level ? "RUN AGAIN" : book.levelPick > trail.level ? "NEXT LEVEL" : trail.won ? "PLAY AGAIN" : "TRY AGAIN";
            if (ui.Action(IconArt.Id.Play, again, 38, y + 345, 314, 56)) game.StartRun();
            float row = y + 418;
            if (trail.dead && game.written >= 2)
            {
                if (ui.IconBtn(IconArt.Id.Replay, 62, row, 46, Color.white, "REPLAY")) game.Replay();
            }
            else if (ui.IconBtn(IconArt.Id.Gear, 62, row, 46, Color.white, "SETTINGS")) game.OpenSettings();
            if (!game.release && !game.doubled && trail.paws > 0)
            {
                if (ui.IconBtn(IconArt.Id.Double, 172, row, 46, Ui.Violet, "2x COINS AD")) game.ads.Begin(true);
            }
            else ui.Text(game.doubled ? "DOUBLED" : "BEST " + game.best + " m", 125, row, 140, 46, 15, honey, TextAnchor.MiddleCenter, true);
            if (ui.IconBtn(IconArt.Id.Home, 282, row, 46, Color.white, "HOME")) game.HomeMenu();
        }
        // Three stars pop in one after another: finish, coin target, no stumbles.
        void LevelStars(float y, float age)
        {
            for (int i = 0; i < 3; i++)
            {
                bool lit = i < trail.Stars;
                float pop = prefs.steady ? 1 : SmoothStep(0, 1, (age - .35f - i * .22f) / .25f);
                float size = 30 * (lit ? .6f + .4f * pop + .15f * Sin(pop * PI) : 1);
                ui.Icon(IconArt.Id.Star, 52 + i * 34 + (30 - size) / 2, y + (30 - size) / 2, size, lit ? honey : new Color(1, 1, 1, .2f));
            }
            string why = !trail.CoinStar ? "Collect " + Trail.CoinTarget(trail.level) + " coins for a star" :
                         !trail.CleanStar ? "Finish without stumbling for a star" :
                         book.levelOpened ? "Level " + (trail.level + 1) + " unlocked" : "+" + Trail.LevelReward(trail.level) + " coins";
            ui.Text(why, 160, y - 4, 190, 38, 13, book.levelOpened && trail.Stars == 3 ? mint : Color.white, TextAnchor.MiddleLeft);
        }
        // Mission set progress; a finished set celebrates the new multiplier instead.
        void Missions(float y, float age)
        {
            ui.Text(game.dailyBonus > 0 ? "GOAL BONUS  +" + game.dailyBonus : "BEST CHAIN  " + trail.peak,
                    193, y, 157, 20, 13, honey, TextAnchor.MiddleRight);
            if (book.setCompleted)
            {
                float s = 1 + (prefs.steady ? 0 : .12f * Max(0, Sin(age * 6)) * Clamp01(1 - age));
                ui.Text("SET COMPLETE", 40, y, 150, 20, 14, mint, TextAnchor.MiddleLeft);
                ui.Shadowed("MULTIPLIER  x" + book.Multiplier, 40 - 20 * (s - 1), y + 28, 310 + 40 * (s - 1), 52, (int)(32 * s), honey);
                ui.Text("Next missions are waiting in the Den", 40, y + 82, 310, 20, 13, Color.white);
                return;
            }
            ui.Text("MISSIONS   /   x" + book.Multiplier, 40, y, 150, 20, 13, mint, TextAnchor.MiddleLeft);
            for (int i = 0; i < 3; i++)
            {
                float r = y + 24 + i * 28;
                bool done = book.MissionDone(i);
                ui.Text(book.MissionText(i), 40, r, 200, 24, 13, done ? mint : Color.white, TextAnchor.MiddleLeft);
                float reveal = prefs.steady ? 1 : SmoothStep(0, 1, (age - .12f - i * .06f) / .42f);
                ui.Bar(244, r + 9, 82, 7, reveal * book.missionProgress[i] / book.MissionGoal(i), done ? Ui.Jade : honey);
                if (done) ui.Icon(IconArt.Id.Star, 330, r + 2, 20, honey);
            }
        }
        // Falls around the glass card, not across its text.
        void Confetti(float H, float age, float top, float bottom)
        {
            if (age > 4) return;
            float fade = Clamp01((4 - age) / .8f);
            for (int i = 0; i < 46; i++)
            {
                float seed = i * 12.9898f;
                float x = Repeat(Sin(seed) * 43758.5f, 390);
                float speed = 260 + Repeat(seed * 7.1f, 260);
                float y = age * speed - Repeat(seed * 3.3f, H * .7f);
                if (y < -20 || y > H || (x > 6 && x < 374 && y > top - 12 && y < bottom)) continue;
                float sway = 14 * Sin(age * 3 + i);
                float flip = Abs(Cos(age * 6 + i)) * 9 + 2;
                var c = confetti[i % confetti.Length];
                c.a = fade;
                ui.Panel(x + sway, y, flip, 12, c, 1);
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
            ui.Glass(20, y, 350, 572);
            Text("SETTINGS", 25, y + 9, 340, 54, 29, honey);
            if (Btn("Graphics      " + Performance.Graphics[prefs.quality], 38, y + 72, 314, 48)) prefs.quality = (prefs.quality + 1) % 4;
            if (Btn("Monsoon weather      " + (prefs.weather ? "ON" : "OFF"), 38, y + 127, 314, 48)) prefs.weather = !prefs.weather;
            if (Btn("Sound effects      " + (prefs.sound ? "ON" : "OFF"), 38, y + 182, 314, 48)) prefs.sound = !prefs.sound;
            if (Btn("Swipe sensitivity      " + (prefs.responsive ? "HIGH" : "NORMAL"), 38, y + 237, 314, 48)) prefs.responsive = !prefs.responsive;
            if (Btn("Steady camera      " + (prefs.steady ? "ON" : "OFF"), 38, y + 292, 314, 48)) prefs.steady = !prefs.steady;
            if (game.release)
            {
                if (Btn("PRIVACY AND SUPPORT", 38, y + 347, 314, 48)) Application.OpenURL(PrivacyPage);

            }
            else
            {
                if (Btn("Google test ads      " + (game.ads.online ? "ON" : "OFF"), 38, y + 347, 314, 48)) game.ads.Connect(!game.ads.online);

            }
            if (game.ads.NeedsPrivacyOptions())
            {
                if (Btn("AD PRIVACY CHOICES", 38, y + 399, 314, 42)) game.ads.OpenPrivacyOptions();
            }
            else Text(game.release ? "Manage online data under Camp / Privacy." : "OFF uses local demos. No real ad revenue.", 25, y + 397, 340, 46, 12, mint);
            if (Btn("Hints " + (prefs.hints ? "on" : "off"), 38, y + 447, 74, 46)) prefs.hints = !prefs.hints;
            if (Btn(prefs.fps == 3 ? "Auto FPS" : Performance.Targets[prefs.fps] + " FPS", 118, y + 447, 76, 46)) prefs.fps = (prefs.fps + 1) % 4;
            if (Btn(prefs.haptics ? "Buzz on" : "Buzz off", 200, y + 447, 74, 46)) prefs.haptics = !prefs.haptics;
            if (Btn(prefs.tilt ? "Tilt on" : "Tilt off", 280, y + 447, 72, 46)) prefs.tilt = !prefs.tilt;
            if (Btn("DONE", 38, y + 505, 314, 50, true)) game.Apply();
        }
    }
    sealed class RescueView : View
    {
        public RescueView(DumnaGame g) : base(g) { }
        public override void Enter()
        {
            if (game.release) game.ads.Connect(true);
        }
        public override void Escape() => game.Finish();
        public override void Draw(float H)
        {
            float y = (H - 464) / 2;
            ui.Glass(16, y, 358, 464);
            float beat = 1 + .08f * Max(0, Sin(Age * 7));
            ui.Coin(195 - 30 * beat, y + 14 + 30 * (1 - beat), 60 * beat);
            ui.Shadowed("CONTINUE?", 20, y + 76, 350, 46, 32, honey);
            ui.Text(game.CrashTip(), 20, y + 124, 350, 22, 14, Color.white);
            ui.Text(trail.revived ? "Coins and ads are used up   /   Gems still work" : "3 seconds of protection   /   Coins or ad once per run", 20, y + 148, 350, 22, 13, mint);
            ui.Coins(purse, 112, y + 172, 28, 16, honey);
            ui.Gem(236, y + 186, 20);
            ui.Text(book.gems.ToString(), 250, y + 172, 60, 28, 16, Ui.GemColor, TextAnchor.MiddleLeft, true);
            int cost = Journal.GemCost(trail);
            if (ui.Action(IconArt.Id.Heart, "SAVE ME   " + cost + (cost == 1 ? " GEM" : " GEMS"), 32, y + 336, 326, 54, book.gems >= cost) && book.GemRescue(trail))
            {
                book.Save(); game.LogEvent("gem_life", cost); game.Resume(); return;
            }
            if (trail.revived) ui.Text("Find gems on the trail and the zip line,\nand earn them from level stars and mission sets.", 26, y + 206, 338, 52, 14, Color.white);
            else if (game.ads.ExtraLifeReady())
            {
                if (ui.Action(IconArt.Id.Double, "WATCH AD FOR 1 EXTRA LIFE", 32, y + 206, 326, 54))
                {
                    game.ads.Begin(true, nativeOnly: true);
                    return;
                }
            }
            else
            {
                string status = !game.release && !game.ads.online ? "Enable test ads in Settings to watch." : "Extra life ad currently unavailable";
                ui.Text(status, 26, y + 206, 338, 52, 16, mint);
            }
            bool afford = purse >= 25 && !trail.revived;
            if (ui.Action(IconArt.Id.Coin, trail.revived ? "COIN CONTINUE USED" : afford ? "CONTINUE  25" : "NEED 25 COINS", 32, y + 270, 326, 54, game.release && afford) && book.Rescue(trail))
            {
                book.Save(); game.Resume(); return;
            }
            if (Btn("END RUN", 32, y + 400, 326, 48)) game.Finish();
        }
    }
    sealed class GuideView : View
    {
        static readonly string[] help = {
            "Swipe left or right to steer", "Dodge rocks and fallen trees.",
            "Swipe up to jump", "Clear logs and fallen trees.",
            "Swipe down to duck", "Pass under branches or dive from a jump.",
            "Follow the gold trail", "Red coins pay 2, blue pay 3. Ten in a row adds 5.",
            "Look for power-ups", "Green shields, red magnets and purple 2x.",
            "Double tap to boost", "Coins fill the meter. Head Starts are in the Den."
        };
        public GuideView(DumnaGame g) : base(g) { }
        public override void Draw(float H)
        {
            float y = (H - 544) / 2;
            ui.Glass(16, y, 358, 544);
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
            if (ads.native) { Text(game.release ? (ads.bonus ? "REWARDED AD" : "AD") : "TEST AD", 0, H / 2 - 20, 390, 40, 16, honey); return; }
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
            string label = ready ? (ads.bonus ? "CLAIM DOUBLE COINS" : "CONTINUE")
                                 : "DEMO   /   " + CeilToInt(wait - ads.elapsed) + " s";
            if (Btn(label, 35, y + 251, 320, 52, ready) && ready)
            {
                if (ads.bonus) game.DoubleCoins();
                ads.Close();
            }
            if (Btn(ads.bonus ? "SKIP REWARD" : "CLOSE", 105, y + 316, 180, 46)) ads.Close();
        }
    }
}
}
