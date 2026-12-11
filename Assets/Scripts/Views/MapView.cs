using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // Level map: 100 levels on a winding trail, climbing from the bottom of the screen through four
    // chapters, one per jungle. Drag to scroll. Tap an open level for its goals and PLAY; boss levels
    // carry a flame; a chest waits at the end of each chapter. After a win the tiger marker walks on
    // to the newly opened level.
    sealed class MapView : View
    {
        const float Gap = 92, Header = 150, Bottom = 150;
        float scroll, velocity, dragFrom, scrollFrom, lastY, walkAt = -9;
        bool dragging;
        int picked, walkFrom;
        public MapView(DumnaGame g) : base(g) { }
        static float NodeY(int n) => (n - 1) * Gap + Journal.Chapter(n) * Header;
        static float NodeX(int n) => 195 + 108 * Sin(n * .86f) * (n % 25 == 1 ? .4f : 1);
        static float ChestY(int chapter) => NodeY((chapter + 1) * Journal.ChapterSize) + Gap * .8f;
        public override void Enter()
        {
            picked = 0; velocity = 0; dragging = false; game.notice = "";
            // Arriving after a win: walk the marker from the level just finished to the one it opened.
            if (book.levelOpened) { walkFrom = book.levelOpen - 1; walkAt = Time.unscaledTime + .35f; book.levelOpened = false; }
            else walkAt = -9;
            scroll = NodeY(book.levelOpen) - 260;
        }
        public override void Escape()
        {
            if (picked > 0) picked = 0;
            else game.HomeMenu();
        }
        float ScreenY(float contentY, float H) => H - Bottom - (contentY - scroll);
        public override void Draw(float H)
        {
            float now = Time.unscaledTime;
            float top = NodeY(Trail.MaxLevel) + Gap;
            Scroll(H, top);
            Backgrounds(H);
            Path(H);
            for (int c = 0; c < 4; c++) Chest(c, H);
            for (int n = 1; n <= Trail.MaxLevel; n++) Node(n, H, now);
            Marker(H, now);
            TopBar();
            if (picked > 0) Card(H);
        }
        void Scroll(float H, float top)
        {
            float dt = Min(Time.unscaledDeltaTime, .05f);
            if (picked == 0 && ui.Down)
            {
                if (ui.Pressed) { dragFrom = ui.Pointer.y; scrollFrom = scroll; lastY = ui.Pointer.y; dragging = false; velocity = 0; }
                else
                {
                    float moved = ui.Pointer.y - dragFrom;
                    if (Abs(moved) > 10) dragging = true;
                    if (dragging) scroll = scrollFrom + moved;
                    if (dt > 0) velocity = Lerp(velocity, (ui.Pointer.y - lastY) / dt, .35f);
                    lastY = ui.Pointer.y;
                }
            }
            else
            {
                if (ui.Released && dragging) ui.CancelTap();
                if (!ui.Down) dragging = false;
                // Fling with friction.
                scroll += velocity * dt;
                velocity *= Exp(-4.5f * dt);
                if (Abs(velocity) < 4) velocity = 0;
            }
            scroll = Clamp(scroll, -40, Max(0, top - H + Bottom + 40));
        }
        // Painted top-down forest for each chapter (SourceArt/MapArt/paint_maps.py), stacked to fill the
        // chapter, with a title banner at its foot. Tiles are 390 x 780 canvas units and seamless top to bottom.
        readonly Texture2D[] art = new Texture2D[4];
        const float Tile = 780;
        Texture2D Art(int c) => art[c] ? art[c] : (art[c] = Resources.Load<Texture2D>("MapArt/Forest" + c));
        void Backgrounds(float H)
        {
            ui.Panel(-400, -50, 1190, H + 100, new Color(.012f, .03f, .026f, 1), 0);
            // Lower chapters first, so each chapter covers the overhang of the one below.
            for (int c = 0; c < 4; c++)
            {
                float start = NodeY(c * Journal.ChapterSize + 1) - Gap * .7f;
                float from = ScreenY(start, H);
                float to = ScreenY(ChestY(c) + Gap * .55f, H);
                if (from < -20 || to > H + 20) continue;
                var tint = Ui.Jungle[c];
                // Wider screens: the jungle colour fills beyond the painted strip.
                ui.Panel(-400, to, 1190, from - to, new Color(tint.r * .3f, tint.g * .3f, tint.b * .3f, 1), 0);
                var tex = Art(c);
                if (tex)
                    for (int k = 0; ; k++)
                    {
                        float bottom = ScreenY(start + k * Tile, H);
                        if (bottom - Tile > H + 20) continue;
                        if (bottom < -20 || bottom <= to) break;
                        ui.Image(tex, 0, bottom - Tile, 390, Tile + 1, new Color(.9f, .9f, .9f, 1));
                    }
                // Soft seam where the next chapter's forest begins.
                if (c > 0) ui.Rise(-400, from - 70, 1190, 70, new Color(0, 0, 0, .55f));
                float banner = ScreenY(NodeY(c * Journal.ChapterSize + 1) - Gap * .62f, H);
                if (banner > -60 && banner < H + 60)
                {
                    int stars = 0;
                    for (int n = c * Journal.ChapterSize + 1; n <= (c + 1) * Journal.ChapterSize; n++) stars += book.levelStars[n];
                    ui.Panel(60, banner - 4, 270, 50, new Color(0, 0, 0, .55f), 16);
                    ui.Outline(60, banner - 4, 270, 50, new Color(tint.r, tint.g, tint.b, .8f), 16, 1.5f);
                    ui.Text(Trail.Areas[c], 60, banner - 4, 270, 30, 17, Color.white, TextAnchor.MiddleCenter, true);
                    ui.Text("LEVELS " + (c * 25 + 1) + "-" + (c * 25 + 25) + "    " + stars + " / 75", 60, banner + 22, 270, 20, 12, mint);
                }
            }
        }
        // Dotted trail between consecutive levels.
        void Path(float H)
        {
            for (int n = 1; n < Trail.MaxLevel; n++)
            {
                float y0 = ScreenY(NodeY(n), H), y1 = ScreenY(NodeY(n + 1), H);
                if (Max(y0, y1) < -20 || Min(y0, y1) > H + 20) continue;
                float x0 = NodeX(n), x1 = NodeX(n + 1);
                bool walked = n + 1 <= book.levelOpen;
                var c = walked ? new Color(1, .82f, .45f, .55f) : new Color(1, 1, 1, .14f);
                for (int i = 1; i < 6; i++)
                {
                    float t = i / 6f;
                    float x = Lerp(x0, x1, t), y = Lerp(y0, y1, t);
                    ui.Panel(x - 3, y - 3, 6, 6, c, 3);
                }
            }
        }
        void Node(int n, float H, float now)
        {
            float x = NodeX(n), y = ScreenY(NodeY(n), H);
            if (y < -60 || y > H + 40) return;
            bool open = book.LevelOpen(n), current = n == book.levelOpen, boss = Trail.BossLevel(n);
            int stars = book.levelStars[n];
            float r = boss ? 33 : 27;
            if (current && !prefs.steady) ui.Glow(x, y, r + 22 + 6 * Sin(now * 3), new Color(1, .75f, .3f, .32f));
            ui.Panel(x - r, y - r + 4, r * 2, r * 2, new Color(0, 0, 0, .35f), r);
            Color face = !open ? new Color(.18f, .22f, .21f) : boss ? new Color(.86f, .3f, .1f) : stars > 0 ? honey : new Color(.98f, .9f, .7f);
            ui.Panel(x - r, y - r, r * 2, r * 2, face, r);
            ui.Outline(x - r, y - r, r * 2, r * 2, new Color(1, 1, 1, open ? .55f : .15f), r, 2);
            if (!open)
            {
                ui.Icon(IconArt.Id.Lock, x - 11, y - 15, 22, new Color(1, 1, 1, .45f));
                ui.Text("LEVEL " + n, x - 40, y + 6, 80, 14, 9, new Color(1, 1, 1, .5f));
                if (boss) ui.Icon(IconArt.Id.Flame, x - 12, y - r - 18, 24, new Color(1, .6f, .2f, .45f));
            }
            else
            {
                if (boss) ui.Icon(IconArt.Id.Flame, x - 12, y - r - 18, 24, new Color(1, .6f, .2f));
                // "LEVEL" over the number, so every stop reads as Level 1, Level 2...
                ui.Text("LEVEL", x - r, y - r * .62f, r * 2, 12, boss ? 9 : 8, boss ? Color.white : dark, TextAnchor.MiddleCenter, true);
                ui.Text(n.ToString(), x - r, y - r * .35f, r * 2, r * 1.3f, n >= 100 ? 16 : 19, boss ? Color.white : dark, TextAnchor.MiddleCenter, true);
                for (int i = 0; i < 3; i++)
                    ui.Icon(IconArt.Id.Star, x - 30 + i * 20, y + r - 4 + (i == 1 ? 4 : 0), 20, i < stars ? honey : new Color(0, 0, 0, .45f));
            }
            // A tap that did not scroll the map picks the level.
            if (picked == 0 && open && ui.Released && !dragging && (ui.Pointer - new Vector2(x, y)).sqrMagnitude < (r + 8) * (r + 8)
                && (ui.PressedAt - new Vector2(x, y)).sqrMagnitude < (r + 8) * (r + 8))
            {
                ui.CancelTap(); ui.Chime(.25f); picked = n;
            }
        }
        void Chest(int c, float H)
        {
            float x = 195, y = ScreenY(ChestY(c), H);
            if (y < -60 || y > H + 60) return;
            bool paid = (book.chests & (1 << c)) != 0, ready = book.ChestReady(c);
            if (ready && !prefs.steady) ui.Glow(x, y, 54 + 6 * Sin(Time.unscaledTime * 4), new Color(1, .8f, .3f, .4f));
            ui.Icon(IconArt.Id.Chest, x - 26, y - 26, 52, paid ? new Color(1, 1, 1, .3f) : ready ? honey : new Color(1, 1, 1, .55f));
            ui.Text(paid ? "OPENED" : ready ? "TAP TO OPEN" : "FINISH LEVEL " + ((c + 1) * 25), x - 90, y + 26, 180, 20, 12, ready ? honey : mint);
            if (picked == 0 && ready && ui.Released && !dragging && Abs(ui.Pointer.x - x) < 40 && Abs(ui.Pointer.y - y) < 40)
            {
                ui.CancelTap();
                if (book.OpenChest(c)) { book.Save(); ui.Chime(.5f); game.notice = "+" + Journal.ChestCoins + " coins and a chest"; game.LogEvent("chapter_chest", c); }
            }
        }
        // The tiger's paw marks the newest open level, walking there after a win.
        void Marker(float H, float now)
        {
            int n = book.levelOpen;
            float t = SmoothStep(0, 1, (now - walkAt) / .9f);
            float x = NodeX(n), y = ScreenY(NodeY(n), H);
            if (walkAt > 0 && t < 1 && walkFrom >= 1)
            {
                x = Lerp(NodeX(walkFrom), x, t);
                y = Lerp(ScreenY(NodeY(walkFrom), H), y, t) - 30 * Sin(PI * t);
            }
            float bob = prefs.steady ? 0 : 4 * Sin(now * 4);
            ui.Panel(x - 21, y - 78 + bob, 42, 42, new Color(1, 1, 1, .95f), 21);
            ui.Icon(IconArt.Id.Paw, x - 15, y - 72 + bob, 30, new Color(.86f, .36f, .08f));
        }
        void TopBar()
        {
            ui.Panel(-400, -60, 1190, 136, new Color(.01f, .03f, .025f, .92f), 0);
            if (ui.IconBtn(IconArt.Id.Back, 16, 14, 46, Color.white)) { game.HomeMenu(); return; }
            ui.Shadowed("LEVEL MAP", 70, 12, 250, 50, 26, honey);
            ui.Icon(IconArt.Id.Star, 318, 22, 26, honey);
            ui.Text(book.StarTotal.ToString(), 340, 18, 44, 34, 15, Color.white, TextAnchor.MiddleLeft, true);
            if (game.notice != "") ui.Text(game.notice, 20, 60, 350, 20, 13, mint);
        }
        // Goals for the picked level and PLAY.
        void Card(float H)
        {
            int n = picked;
            bool boss = Trail.BossLevel(n);
            ui.Panel(-400, -60, 1190, H + 120, new Color(0, 0, 0, .55f), 0);
            float y = H / 2 - 190;
            // Solid card: frosted glass is drawn beneath the map's own shapes.
            ui.Panel(28, y + 6, 334, 380, new Color(0, 0, 0, .4f), 24);
            ui.Panel(28, y, 334, 380, new Color(.035f, .085f, .075f, .98f), 24);
            ui.Outline(28, y, 334, 380, new Color(1, 1, 1, .2f), 24, 1.4f);
            ui.Shadowed((boss ? "BOSS  " : "LEVEL ") + n, 28, y + 10, 334, 50, 30, boss ? new Color(1, .55f, .2f) : honey);
            ui.Text(Trail.Areas[Journal.Chapter(n)], 28, y + 58, 334, 22, 13, mint);
            if (boss) ui.Text("The wildfire stays close all the way", 28, y + 80, 334, 22, 13, new Color(1, .7f, .45f));
            string[] goals = { "Run " + Trail.LevelGoal(n) + " m", "Collect " + Trail.CoinTarget(n) + " coins", "Never stumble" };
            for (int i = 0; i < 3; i++)
            {
                float a = y + 112 + i * 50;
                ui.Panel(46, a, 298, 42, new Color(1, 1, 1, .07f), 12);
                ui.Icon(IconArt.Id.Star, 56, a + 8, 26, i < book.levelStars[n] ? honey : new Color(1, 1, 1, .3f));
                ui.Text(goals[i], 92, a, 240, 42, 16, Color.white, TextAnchor.MiddleLeft);
            }
            ui.Text("Reward  +" + Trail.LevelReward(n) + " coins", 28, y + 266, 334, 24, 15, honey);
            if (ui.Action(IconArt.Id.Play, "PLAY", 46, y + 298, 220, 58)) Play(n);
            if (ui.Btn("CLOSE", 272, y + 298, 72, 58)) picked = 0;
        }
        void Play(int n)
        {
            book.levelPick = n;
            book.Save();
            if (prefs.challenge != 1) { prefs.challenge = 1; prefs.SaveChallenge(); }
            // Start in the chapter's own jungle once it is open; otherwise keep the jungle picked on Home.
            int area = Journal.Chapter(n);
            if (book.Open(area)) game.selected = area;
            picked = 0;
            game.StartRun();
        }
    }
}
}
