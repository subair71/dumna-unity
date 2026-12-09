using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // Title, wallet, jungle picker and one big PLAY button in the thumb zone; the tiger stays in view.
    sealed class HomeView : View
    {
        public HomeView(DumnaGame g) : base(g) { }
        public override void Escape() { }
        public override void Draw(float H)
        {
            var white = Color.white;
            ui.Backdrop(300);
            TopBar();
            Logo();
            // The test banner ad sits at the bottom edge when Google test ads are on.
            float bottom = H - (!game.release && !book.adFree ? 62 : 0);
            Tabs(bottom);
            int area = game.selected;
            bool open = book.Open(area);
            float y = bottom - 348;
            JungleCard(y, area, open);
            if (Chip(Trail.Modes[prefs.challenge], 22, y + 104, 170))
            {
                prefs.challenge = (prefs.challenge + 1) % 3; prefs.SaveChallenge(); game.ResetTrail();
            }
            if (Chip(Journal.Pace[prefs.pace], 198, y + 104, 170))
            {
                prefs.pace = (prefs.pace + 1) % 3; prefs.SavePace(); game.ResetTrail();
            }
            if (open)
            {
                if (ui.Action(IconArt.Id.Play, "PLAY", 22, y + 152, 346, 66)) game.StartRun();
            }
            else
            {
                int price = Journal.Entry[area];
                if (ui.Action(IconArt.Id.Lock, "UNLOCK  " + price, 22, y + 152, 346, 66, purse >= price) && book.Unlock(area, false))
                {
                    book.Save(); game.LogEvent("map_unlock", area);
                }
            }
            ui.Text(!open ? "Reach this jungle during a run to unlock it free" :
                    prefs.challenge == 0 ? "Swipe to steer, jump or duck" :
                    prefs.challenge == 1 ? "Finish 800 m for 60 extra coins" : "Survive 60 seconds for 20 extra coins",
                    20, y + 222, 350, 24, 13, white);
            if (!game.release && !game.ads.online && !book.adFree)
            {
                Panel(35, H - 58, 320, 46, dark);
                Text("DEMO AD", 40, H - 56, 84, 42, 13, honey);
                Text("Explore four wild jungles", 123, H - 56, 229, 42, 13, white);
            }
        }
        void TopBar()
        {
            ui.Panel(16, 14, 44, 44, Ui.Night, 22);
            ui.Icon(IconArt.Id.Star, 22, 18, 32, honey);
            ui.Text(book.Level.ToString(), 16, 21, 44, 34, 15, dark, TextAnchor.MiddleCenter, true);
            ui.Panel(66, 18, 132, 36, Ui.Night, 18);
            ui.Coins(purse, 72, 18, 36, 18, Color.white);
            if (ui.IconBtn(IconArt.Id.Gear, 326, 12, 48, Color.white)) game.OpenSettings();
        }
        void Logo()
        {
            ui.Shadowed("DUMNA", 0, 66, 390, 84, 64, honey);
            // Three claw marks after the wordmark.
            var m = GUI.matrix;
            for (int i = 0; i < 3; i++)
            {
                GUIUtility.RotateAroundPivot(20, new Vector2(306 + i * 11, 96));
                ui.Panel(304 + i * 11, 76, 4, 40, new Color(.98f, .55f, .12f, .85f), 2);
                GUI.matrix = m;
            }
            ui.Text("R I S E   O F   T H E   W I L D", 10, 146, 370, 22, 14, Color.white);
        }
        void JungleCard(float y, int area, bool open)
        {
            var accent = Ui.Jungle[area];
            ui.Panel(22, y + 3, 346, 92, Ui.Ink, 18);
            ui.Panel(22, y, 346, 92, new Color(accent.r * .32f, accent.g * .32f, accent.b * .32f, .95f), 18);
            ui.Panel(22, y, 8, 92, accent, 4);
            if (ui.IconBtn(IconArt.Id.Back, 34, y + 22, 48, Color.white, null, false, false)) { game.selected = (area + 3) % 4; game.ResetTrail(); }
            if (ui.IconBtn(IconArt.Id.Next, 308, y + 22, 48, Color.white, null, false, false)) { game.selected = (area + 1) % 4; game.ResetTrail(); }
            ui.Text(Trail.Areas[area], 82, y + 12, 226, 36, 23, Color.white, TextAnchor.MiddleCenter, true);
            if (open) ui.Text("BEST  " + game.best + " m", 82, y + 46, 226, 22, 14, mint);
            else
            {
                ui.Icon(IconArt.Id.Lock, 150, y + 49, 18, honey);
                ui.Text("LOCKED", 172, y + 46, 80, 22, 14, honey, TextAnchor.MiddleLeft);
            }
            float dot = 195 - (3 * 14 + 20) / 2f;
            for (int i = 0; i < 4; i++)
            {
                float w = i == area ? 20 : 8;
                ui.Panel(dot, y + 74, w, 8, i == area ? accent : new Color(1, 1, 1, book.Open(i) ? .45f : .18f), 4);
                dot += w + 6;
            }
        }
        bool Chip(string label, float x, float y, float w) => ui.Btn(label + "  >", x, y, w, 40);
        void Tabs(float bottom)
        {
            float y = bottom - 84;
            ui.Panel(14, y - 6, 362, 82, Ui.Night, 22);
            if (ui.IconBtn(IconArt.Id.Paw, 37, y, 50, Color.white, "DEN", false, false)) { book.Date(Journal.Today); game.OpenDen(0); }
            if (ui.IconBtn(IconArt.Id.Gift, 125, y, 50, honey, "CAMP", book.gift < Journal.Today || book.boxes > 0, false)) game.OpenCamp();
            if (ui.IconBtn(IconArt.Id.Wheel, 213, y, 50, Color.white, "SPIN", book.spinDay < Journal.Today, false)) game.mode = Mode.Spin;
            if (ui.IconBtn(IconArt.Id.Book, 301, y, 50, Color.white, "GUIDE", false, false)) game.mode = Mode.Guide;
        }
    }
}
}
