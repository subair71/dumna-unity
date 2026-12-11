using UnityEngine;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // Mission sets (score multiplier), daily goals, skill upgrades and tigers with their perks.
    sealed class DenView : View
    {
        static readonly string[] tabs = { "MISSIONS", "DAILY", "SKILLS", "TIGERS" };
        public int page;
        public DenView(DumnaGame g) : base(g) { }
        public override void Draw(float H)
        {
            float y = (H - 548) / 2;
            ui.Glass(16, y, 358, 548);
            Text("THE DEN", 33, y + 9, 324, 46, 28, honey);
            Text(purse + " COINS     /     " + book.runs + " RUNS", 27, y + 55, 336, 23, 14, mint);
            for (int i = 0; i < 4; i++)
                if (Btn(tabs[i], 30 + i * 83, y + 90, 79, 45, page == i)) page = i;
            // The tigers page lists four coats in shorter rows.
            int rows = page == 3 ? Journal.Names.Length : 3;
            float step = page == 3 ? 72 : 91;
            for (int i = 0; i < rows; i++)
            {
                float a = y + 150 + step * i;
                ui.Inset(30, a, 330, step - 9);
                if (page == 0) Mission(i, a);
                else if (page == 1) Goal(i, a);
                else if (page == 2) Skill(i, a);
                else if (Coat(i, a)) return;
            }
            if (page == 2) HeadStart(y + 420);
            else if (page == 3) Text("Each tiger brings its own perk.", 20, y + 448, 350, 25, 12, mint);
            else Text(page == 0 ? (book.Multiplier < 30 ? "Finish all three for multiplier x" + (book.Multiplier + 1) : "Top multiplier reached") :
                 page == 1 ? "Paid at run end   /   Resets 00:00 UTC" : page == 2 ? "Each upgrade adds two seconds." : "Each tiger brings its own perk.",
                 20, y + 422, 350, 24, 12, mint);
            if (page < 2) Text("LIFETIME   " + book.metres + " m     /     BEST CHAIN   " + book.bestChain, 20, y + 448, 350, 25, 13, Color.white);
            if (Btn("BACK TO TRAIL", 31, y + 483, 327, 49, true)) game.HomeMenu();
        }
        void Mission(int i, float a)
        {
            int goal = book.MissionGoal(i), value = book.missionProgress[i];
            bool done = book.MissionDone(i);
            Text(book.MissionText(i), 43, a + 6, 270, 26, 15, Color.white, TextAnchor.MiddleLeft);
            if (done) ui.Icon(IconArt.Id.Star, 320, a + 8, 22, honey);
            Text(value + " / " + goal, 43, a + 33, 304, 20, 13, mint, TextAnchor.MiddleLeft);
            ui.Bar(43, a + 60, 304, 6, (float)value / goal, done ? mint : honey);
        }
        void Goal(int i, float a)
        {
            int goal = book.Goal(i), value = book.progress[i];
            bool done = (book.mask & (1 << i)) != 0;
            Text(book.Mission(i), 43, a + 6, 223, 26, 16, Color.white, TextAnchor.MiddleLeft);
            Text(done ? "PAID" : "+" + Journal.Prize[i] + " COINS", 249, a + 6, 98, 26, 13, honey, TextAnchor.MiddleRight);
            Text(value + " / " + goal, 43, a + 33, 304, 20, 13, mint, TextAnchor.MiddleLeft);
            Panel(43, a + 60, 304, 6, new Color(.15f, .26f, .23f));
            if (value > 0) Panel(43, a + 60, 304f * value / goal, 6, done ? mint : honey);
        }
        // A Temple Run 2 style consumable: nine seconds of Boost at the start of a run.
        void HeadStart(float a)
        {
            ui.Inset(30, a, 330, 56);
            Text("Head Start   x" + book.headStarts, 42, a + 3, 170, 27, 16, Color.white, TextAnchor.MiddleLeft);
            Text("Double tap at the start", 42, a + 29, 170, 21, 12, mint, TextAnchor.MiddleLeft);
            bool full = book.headStarts >= Journal.HeadStartMax;
            if (Btn(full ? "FULL" : Journal.HeadStartPrice + " COINS", 215, a + 5, 131, 46, !full && purse >= Journal.HeadStartPrice) && book.BuyHeadStart())
            {
                book.Save(); game.LogEvent("head_start_buy", book.headStarts);
            }
        }
        void Skill(int i, float a)
        {
            int level = book.levels[i], cost = book.Cost(i), duration = (i == 0 ? 8 : i == 1 ? 7 : 10) + 2 * level;
            Text(Journal.Skills[i], 42, a + 10, 167, 31, 17, Color.white, TextAnchor.MiddleLeft);
            Text("LEVEL " + level + " / 3     " + duration + " sec", 42, a + 42, 167, 23, 13, mint, TextAnchor.MiddleLeft);
            if (Btn(level == 3 ? "MAX" : cost + " COINS", 215, a + 17, 131, 48, level < 3 && purse >= cost) && book.Upgrade(i)) book.Save();
        }
        // Returns true when a coat was equipped and the screen closed.
        bool Coat(int i, float a)
        {
            bool own = (book.owned & (1 << i)) != 0;
            Text(Journal.Names[i], 42, a + 1, 170, 28, 17, Color.white, TextAnchor.MiddleLeft);
            Text(Journal.Perks[i], 42, a + 26, 172, 20, 12, mint, TextAnchor.MiddleLeft);
            // Coat swatch: orange, white, gold or near-black, crossed by stripes.
            var swatch = i == 0 ? new Color(.86f, .36f, .08f) : i == 1 ? Color.white : i == 2 ? honey : new Color(.12f, .11f, .1f);
            Panel(42, a + 50, 134, 8, swatch);
            for (int j = 0; j < 7; j++) Panel(51 + 19 * j, a + 50, 5, 8, i == 3 ? new Color(.2f, .19f, .17f) : dark);
            string label = i == book.outfit ? "WORN" : own ? "EQUIP" : Journal.Prices[i] + " COINS";
            if (Btn(label, 215, a + 9, 131, 46, i != book.outfit && (own || purse >= Journal.Prices[i])) && i != book.outfit && book.Equip(i))
            {
                game.cat.SetCoat(i); book.Save(); game.LogEvent("skin_equipped", i); game.HomeMenu();
                return true;
            }
            return false;
        }
    }
}
}
