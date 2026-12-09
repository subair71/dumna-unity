using UnityEngine;
namespace Dumna
{
public sealed partial class DumnaGame
{
    sealed class HomeView : View
    {
        public HomeView(DumnaGame g) : base(g) { }
        public override void Escape() { }
        public override void Draw(float H)
        {
            var white = Color.white;
            game.ui.Backdrop();
            Text("D U M N A", 13, 27, 364, 68, 50, honey);
            Text("R I S E   O F   T H E   W I L D", 10, 91, 370, 26, 14, white);
            if (Btn("DEN", 24, 124, 76, 42)) { book.Date(Journal.Today); game.OpenDen(0); }
            if (Btn("CAMP  " + (book.gift < Journal.Today || book.boxes > 0 ? "+" : ""), 106, 124, 95, 42, true)) game.OpenCamp();
            if (Btn(book.spinDay < Journal.Today ? "SPIN +" : "SPIN", 207, 124, 76, 42)) game.mode = Mode.Spin;
            if (Btn("GUIDE", 289, 124, 77, 42)) game.mode = Mode.Guide;
            float y = H - 313;
            Panel(17, y, 356, 229, night);
            if (Btn(Trail.Modes[prefs.challenge] + "  >", 30, y + 86, 162, 41))
            {
                prefs.challenge = (prefs.challenge + 1) % 3; prefs.SaveChallenge(); game.ResetTrail();
            }
            if (Btn(Journal.Pace[prefs.pace] + "  >", 198, y + 86, 162, 41))
            {
                prefs.pace = (prefs.pace + 1) % 3; prefs.SavePace(); game.ResetTrail();
            }
            Text("BEST   " + game.best + " m         /         " + purse + " COINS", 24, y + 4, 342, 30, 13, mint);
            if (Btn("<", 30, y + 37, 46, 42)) { game.selected = (game.selected + 3) % 4; game.ResetTrail(); }
            Text(Trail.Areas[game.selected], 76, y + 37, 238, 42, 16, white);
            if (Btn(">", 314, y + 37, 46, 42)) { game.selected = (game.selected + 1) % 4; game.ResetTrail(); }
            int area = game.selected;
            bool accessible = book.Open(area);
            if (Btn(accessible ? "START RUN" : "UNLOCK  /  " + Journal.Entry[area] + " COINS", 30, y + 135, 216, 55, accessible || purse >= Journal.Entry[area]))
            {
                if (accessible) game.StartRun();
                else if (book.Unlock(area, false)) { book.Save(); game.LogEvent("map_unlock", area); }
            }
            if (Btn("SETTINGS", 253, y + 135, 107, 55)) game.OpenSettings();
            Text(!accessible ? "Reach this jungle during a run to unlock it free" :
                 prefs.challenge == 0 ? "Swipe to steer, jump or duck" :
                 prefs.challenge == 1 ? "Finish 800 m for 60 extra coins" : "Survive 60 seconds for 20 extra coins",
                 20, y + 192, 350, 32, 12, white);
            if (!game.release && !game.ads.online && !book.adFree)
            {
                Panel(35, H - 69, 320, 50, dark);
                Text("DEMO AD", 40, H - 64, 84, 40, 12, honey);
                Text("Explore four wild jungles", 123, H - 64, 229, 40, 13, white);
            }
        }
    }
}
}
