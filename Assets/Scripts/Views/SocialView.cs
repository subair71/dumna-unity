using UnityEngine;
using static UnityEngine.Mathf;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // Firebase top-10 ranking and invite codes.
    sealed class SocialView : View
    {
        public SocialView(DumnaGame g) : base(g) { }
        public override void Draw(float H)
        {
            float y = (H - 574) / 2;
            var leaders = game.leaders;
            string mine = game.myCode;
            ui.Glass(13, y, 364, 574);
            Text("JUNGLE RANKS", 20, y + 10, 350, 43, 25, honey);
            Text("YOUR BEST   " + book.longest + " m", 25, y + 56, 340, 23, 14, mint);
            if (leaders.Length == 0)
            {
                Text(game.HasFirebase ? "Submit your best to join the top 10" : "OFFLINE   /   PERSONAL RECORDS", 20, y + 96, 350, 30, 15, Color.white);
                for (int j = 0; j < 3; j++) Text(Journal.Pace[j] + "     /     " + book.records[j] + " m", 25, y + 136 + j * 29, 340, 26, 15, mint);
            }
            for (int i = 0; i < 10 && i < leaders.Length; i++)
            {
                if (leaders[i] == "") break;
                bool you = mine.Length > 0 && leaders[i].StartsWith(mine, System.StringComparison.Ordinal);
                Text((i + 1) + "    " + leaders[i], 28, y + 82 + i * 20, 334, 20, 14, you ? honey : Color.white);
            }
            if (Btn("REFRESH", 28, y + 288, 135, 43)) game.RefreshSocial();
            if (Btn(mine == "" ? "INVITE CODE" : "COPY " + mine, 171, y + 288, 190, 43, true))
            {
                if (mine == "") game.RefreshSocial();
                else { GUIUtility.systemCopyBuffer = mine; game.notice = "Invite code copied"; }
            }
            Text("After 100 m, enter a friend's code once.", 21, y + 339, 348, 25, 14, mint);
            Text("Both players receive 50 coins on refresh.", 21, y + 362, 348, 24, 14, mint);
            game.inputCode = ui.Field("invite", game.inputCode, 28, y + 398, 193, 42, 10).Trim().ToUpperInvariant();
            if (Btn("REDEEM", 227, y + 398, 134, 42)) game.RefreshSocial(true);
            Text(game.notice, 20, y + 446, 350, 33, 13, honey);
            Text("Ranking shares a player ID and best distance.", 19, y + 477, 352, 26, 12, mint);
            if (Btn("BACK TO CAMP", 28, y + 512, 333, 46)) game.ReturnToCamp();
        }
    }
    // Free daily prize wheel.
    sealed class SpinView : View
    {
        const float Duration = 3.2f;
        Texture2D wheel;
        float spinStart = -10, fromAngle, endAngle;
        bool wasSpinning;
        public SpinView(DumnaGame g) : base(g) { }
        bool Spinning => Time.unscaledTime - spinStart < Duration;
        void Paint()
        {
            wheel = new Texture2D(512, 512, TextureFormat.RGBA32, false);
            var pixels = new Color32[512 * 512];
            Color[] colors = { new Color(.09f, .31f, .25f), new Color(.75f, .38f, .10f), new Color(.12f, .44f, .35f), new Color(.58f, .19f, .075f) };
            for (int j = 0; j < 512; j++) for (int i = 0; i < 512; i++)
            {
                float x = i - 255.5f, y = j - 255.5f, r = Sqrt(x * x + y * y);
                float a = Repeat(Atan2(x, y) * Rad2Deg + 22.5f, 360);
                Color c = colors[FloorToInt(a / 45) % 4];
                if (a % 45 < .65f || r > 242 || r < 43) c = honey;
                if (r > 249 && r < 253 || r < 33) c = dark;
                if (r > 255) c = Color.clear;
                pixels[j * 512 + i] = c;
            }
            wheel.SetPixels32(pixels); wheel.Apply(false, true);
            fromAngle = endAngle = -45 * book.spinSlot;
        }
        public override void Draw(float H)
        {
            if (!wheel) Paint();
            float y = (H - 534) / 2;
            ui.Glass(15, y, 360, 534);
            Text("JUNGLE SPIN", 25, y + 13, 340, 46, 27, honey);
            Text("One free spin daily    /    Resets at 00:00 UTC", 20, y + 58, 350, 27, 13, mint);
            Vector2 center = new Vector2(195, y + 237);
            float t = Clamp01((Time.unscaledTime - spinStart) / Duration);
            float angle = Lerp(fromAngle, endAngle, 1 - Pow(1 - t, 4));
            ui.Shadow(58, y + 106, 274, 274, 137, 16, new Color(0, 0, 0, .45f));
            ui.Rotate(angle, center);
            ui.Image(wheel, 58, y + 100, 274, 274, Color.white);
            ui.Unrotate();
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45 + angle) * Deg2Rad;
                Text(Journal.Prizes[i].ToString(), center.x + Sin(a) * 92 - 23, center.y - Cos(a) * 92 - 17, 46, 34, 20, Color.white);
            }
            for (int j = 0; j < 12; j++) Panel(181 + j, center.y - 147 + j * 2, 28 - 2 * j, 3, honey);
            bool ready = book.spinDay < Journal.Today, spinning = Spinning;
            if (wasSpinning && !spinning) ui.Chime(.5f);
            wasSpinning = spinning;
            Text(spinning ? "GOOD LUCK" : ready ? purse + " COINS" : "YOU WON " + Journal.Prizes[book.spinSlot] + " COINS", 24, y + 377, 342, 34, 18, honey);
            if (Btn(spinning ? "SPINNING" : ready ? "SPIN FREE" : "COME BACK TOMORROW", 35, y + 417, 320, 47, ready) && ready && !spinning)
            {
                int prize = book.Spin(Journal.Today, Random.Range(0, 8));
                if (prize > 0)
                {
                    book.Save(); game.LogEvent("daily_spin", prize);
                    spinStart = Time.unscaledTime; fromAngle = Repeat(endAngle, 360); endAngle = 2160 - 45 * book.spinSlot;
                }
            }
            if (Btn("BACK", 35, y + 473, 320, 44)) game.HomeMenu();
        }
        public override void Dispose()
        {
            if (wheel) Object.Destroy(wheel);
        }
    }
}
}
