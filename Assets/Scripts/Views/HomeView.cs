using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // Title, wallet, jungle picker and one big PLAY button in the thumb zone; the tiger stays in view.
    sealed class HomeView : View
    {
        float pickedAt = -1, walletAt = -9;
        int direction, wallet = -1;
        public HomeView(DumnaGame g) : base(g) { }
        public override void Enter() { direction = 0; }
        public override void Escape() { }
        public override void Draw(float H)
        {
            var white = Color.white;
            ui.Backdrop(300);
            TopBar();
            Logo();
            // Leave room below navigation for the Android banner.
            float bottom = H - (!book.adFree ? 62 : 0);
            int area = game.selected;
            bool open = book.Open(area);
            float y = bottom - 310;
            ui.Rise(-400, y - 28, 1190, bottom - y + 28, new Color(.01f, .05f, .04f, .8f));
            Tabs(bottom);
            JungleCard(y, area, open);
            if (ui.Choice("Mode", Trail.Modes[prefs.challenge], 22, y + 88, 169))
            {
                prefs.challenge = (prefs.challenge + 1) % 3; prefs.SaveChallenge(); game.ResetTrail();
            }
            if (ui.Choice("Pace", Journal.Pace[prefs.pace], 199, y + 88, 169))
            {
                prefs.pace = (prefs.pace + 1) % 3; prefs.SavePace(); game.ResetTrail();
            }
            if (open)
            {
                // A slow glow behind PLAY draws the eye to the one action that matters most.
                float breathe = prefs.steady ? .5f : .5f + .5f * Sin(Time.unscaledTime * 2.4f);
                ui.Glow(195, y + 172, 150 + 14 * breathe, new Color(1, .7f, .2f, .12f + .1f * breathe));
                if (ui.Action(IconArt.Id.Play, prefs.challenge == 1 ? "PLAY LEVEL " + book.levelPick : "PLAY", 22, y + 146, 346, 54)) game.StartRun();
            }
            else
            {
                int price = Journal.Entry[area];
                if (ui.Action(IconArt.Id.Lock, "UNLOCK  " + price, 22, y + 146, 346, 54, purse >= price) && book.Unlock(area, false))
                {
                    book.Save(); game.LogEvent("map_unlock", area);
                }
            }
            if (open && prefs.challenge == 1) LevelPicker(y + 196);
            else ui.Text(!open ? "Reach this jungle in a run to unlock it free" :
                    prefs.challenge == 0 ? "Swipe to steer, jump or duck" : "Survive 60 seconds for 20 extra coins",
                    20, y + 201, 350, 22, 13, white);
            if (!game.release && !game.ads.online && !book.adFree)
            {
                Panel(35, H - 58, 320, 46, dark);
                Text("DEMO AD", 40, H - 56, 84, 42, 13, honey);
                Text("Explore four wild jungles", 123, H - 56, 229, 42, 13, white);
            }
        }
        void TopBar()
        {
            ui.Glass(16, 14, 44, 44, 22);
            ui.Icon(IconArt.Id.Star, 22, 18, 32, honey);
            ui.Text(book.Level.ToString(), 16, 21, 44, 34, 15, dark, TextAnchor.MiddleCenter, true);
            ui.Glass(66, 18, 132, 36, 18);
            if (wallet != purse) { if (wallet >= 0) { walletAt = Time.unscaledTime; ui.Chime(); } wallet = purse; }
            float bump = prefs.steady ? 0 : Max(0, 1 - (Time.unscaledTime - walletAt) / .35f);
            if (bump > 0) ui.Glow(84, 36, 26 + 10 * bump, new Color(1, .8f, .3f, .5f * bump));
            ui.Coins(purse, 72, 18 - 2 * bump, 36, 18 + 3 * bump, Color.white);
            ui.Glass(204, 18, 84, 36, 18);
            ui.Gem(224, 36, 22);
            ui.Text(book.gems.ToString(), 240, 18, 44, 36, 18, Color.white, TextAnchor.MiddleLeft, true);
            if (ui.IconBtn(IconArt.Id.Gear, 326, 12, 48, Color.white)) game.OpenSettings();
        }
        void Logo()
        {
            ui.Shadowed("DUMNA", 0, 66, 390, 84, 64, honey);
            // Three claw marks after the wordmark.
            for (int i = 0; i < 3; i++)
            {
                ui.Rotate(20, new Vector2(306 + i * 11, 96));
                ui.Panel(304 + i * 11, 76, 4, 40, new Color(.98f, .55f, .12f, .85f), 2);
            }
            ui.Unrotate();
            ui.Text("R I S E   O F   T H E   W I L D", 10, 146, 370, 22, 14, Color.white);
        }
        // Arrows step through the open levels; the row shows the goal, reward and best stars.
        void LevelPicker(float y)
        {
            int n = book.levelPick;
            bool back = n > 1, next = n < book.levelOpen;
            if (ui.IconBtn(IconArt.Id.Back, 24, y, 34, back ? Color.white : new Color(1, 1, 1, .25f), null, false, false) && back) { book.PickLevel(-1); game.ResetTrail(); }
            if (ui.IconBtn(IconArt.Id.Next, 332, y, 34, next ? Color.white : new Color(1, 1, 1, .25f), null, false, false) && next) { book.PickLevel(1); game.ResetTrail(); }
            ui.Text(Trail.LevelGoal(n) + " m  /  +" + Trail.LevelReward(n) + " coins", 62, y + 4, 176, 26, 13, Color.white, TextAnchor.MiddleLeft);
            for (int i = 0; i < 3; i++)
                ui.Icon(IconArt.Id.Star, 240 + i * 28, y + 4, 26, i < book.levelStars[n] ? honey : new Color(1, 1, 1, .22f));
        }
        void JungleCard(float y, int area, bool open)
        {
            var accent = Ui.Jungle[area];
            ui.Glass(22, y, 346, 80, 18);
            ui.Panel(22, y, 346, 80, new Color(accent.r, accent.g, accent.b, .22f), 18);
            if (ui.IconBtn(IconArt.Id.Back, 30, y + 15, 48, Color.white, null, false, false)) Pick(-1);
            if (ui.IconBtn(IconArt.Id.Next, 312, y + 15, 48, Color.white, null, false, false)) Pick(1);
            float progress = prefs.steady ? 1 : SmoothStep(0, 1, (Time.unscaledTime - pickedAt) / .22f);
            float offset = direction * 13 * (1 - progress);
            ui.Text(Trail.Areas[area], 76 + offset, y + 6, 238, 33, 23, Color.white, TextAnchor.MiddleCenter, true);
            if (open) ui.Text(Journal.Pace[prefs.pace] + " BEST   " + game.best + " m", 76 + offset, y + 37, 238, 23, 13, mint);
            else
            {
                ui.Icon(IconArt.Id.Lock, 156 + offset, y + 40, 17, honey);
                ui.Text("LOCKED", 179 + offset, y + 37, 76, 23, 13, honey, TextAnchor.MiddleLeft);
            }
            float x = 144;
            for (int i = 0; i < Trail.Areas.Length; i++)
            {
                ui.Panel(x, y + 65, 21, 4, i == area ? accent : new Color(1, 1, 1, book.Open(i) ? .48f : .21f), 2);
                x += 27;
            }
        }
        void Pick(int step)
        {
            direction = step;
            pickedAt = Time.unscaledTime;
            game.selected = (game.selected + step + Trail.Areas.Length) % Trail.Areas.Length;
            game.ResetTrail();
        }
        void Tabs(float bottom)
        {
            float y = bottom - 76;
            ui.Glass(14, y - 5, 362, 74);
            if (ui.IconBtn(IconArt.Id.Paw, 37, y, 50, Color.white, "DEN", false, false)) { book.Date(Journal.Today); game.OpenDen(0); }
            if (ui.IconBtn(IconArt.Id.Gift, 125, y, 50, honey, "CAMP", book.gift < Journal.Today || book.boxes > 0, false)) game.OpenCamp();
            if (ui.IconBtn(IconArt.Id.Wheel, 213, y, 50, Color.white, "SPIN", book.spinDay < Journal.Today, false)) game.mode = Mode.Spin;
            if (ui.IconBtn(IconArt.Id.Book, 301, y, 50, Color.white, "GUIDE", false, false)) game.mode = Mode.Guide;
        }
    }
}
}
