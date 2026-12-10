using UnityEngine;
namespace Dumna
{
public sealed partial class DumnaGame
{
    // Events, badges, store and sync (or privacy in Play builds).
    sealed class CampView : View
    {
        static readonly string[] pages = { "EVENTS", "BADGES", "STORE", "SYNC" };
        public int section;
        bool confirmDelete;
        float openingAt = -9, burstAt = -9;
        public CampView(DumnaGame g) : base(g) { }
        public override void Enter() { openingAt = -9; }
        public override void Draw(float H)
        {
            float y = (H - 552) / 2;
            ui.Glass(14, y, 362, 552);
            Text("TRAIL CAMP", 21, y + 10, 348, 45, 27, honey);
            Text("LEVEL " + book.Level + "     /     " + purse + " COINS     /     " + book.metres + " m", 20, y + 57, 350, 24, 14, mint);
            for (int i = 0; i < 4; i++)
                if (Btn(game.release && i == 3 ? "PRIVACY" : pages[i], 24 + 86 * i, y + 92, 82, 43, i == section))
                {
                    section = i; confirmDelete = false; game.notice = ""; game.confirmRestore = false;
                }
            if (section == 0) Events(y);
            if (section == 1) Badges(y);
            if (section == 2) Shop(y);
            if (section == 3) { if (game.release) Privacy(y); else Sync(y); }
            Text(game.notice, 23, y + 439, 344, 39, 13, honey);
            if (Btn("BACK TO TRAIL", 31, y + 486, 328, 49, true)) game.HomeMenu();
        }
        void Events(float y)
        {
            Text("DAILY VISIT    /    " + book.consecutive + " DAYS", 24, y + 151, 342, 30, 16, Color.white);
            bool available = book.gift < book.day;
            if (Btn(available ? "CLAIM " + book.daily + " COINS" : "COLLECTED TODAY", 31, y + 187, 328, 48, available) && available)
            {
                int gained = book.Claim(Journal.Today); game.notice = "Received " + gained + " coins"; book.Save(); game.LogEvent("daily_reward", gained);
            }
            Text("WEEKLY    /    " + book.weekly + " of 3000 m", 24, y + 250, 342, 30, 16, Color.white);
            Panel(35, y + 287, 320, 7, night);
            if (book.weekly > 0) Panel(35, y + 287, 320f * book.weekly / 3000, 7, mint);
            Text(book.weeklyPaid ? "WEEKLY REWARD COLLECTED" : "Finish for 125 coins and a chest", 25, y + 304, 340, 26, 14, mint);
            Chest(y + 347);
            if (Btn("LEADERBOARD   /   INVITE FRIENDS", 31, y + 405, 328, 42)) game.OpenSocial();
        }
        // Shake, then burst: the reward is decided after the anticipation so leaving early opens nothing.
        void Chest(float y)
        {
            float now = Time.unscaledTime;
            bool opening = openingAt > 0 && now - openingAt < .75f;
            if (Btn(opening ? "OPENING..." : "OPEN MYSTERY CHEST    /    " + book.boxes, 31, y, 328, 49, book.boxes > 0) && !opening)
            {
                if (book.boxes > 0) openingAt = now;
                else game.notice = "Earn chests with badges and levels";
            }
            float shake = opening ? 4 * Mathf.Sin((now - openingAt) * 60) * (now - openingAt) / .75f : 0;
            ui.Icon(IconArt.Id.Chest, 44 + shake, y + 9, 30, opening ? honey : Color.white);
            if (openingAt > 0 && !opening)
            {
                openingAt = -9;
                int win = book.OpenBox();
                game.notice = win > 0 ? "Found " + win + " coins" : "Earn chests with badges and levels";
                book.Save();
                burstAt = now;
                if (win > 0) ui.Chime(.5f);
            }
            float t = (now - burstAt) / .7f;
            if (t >= 0 && t < 1)
            {
                float before = ui.alpha;
                ui.alpha = before * (1 - t);
                for (int i = 0; i < 10; i++)
                {
                    float a = i * .628f, r = 20 + 90 * t;
                    ui.Coin(59 + Mathf.Cos(a) * r - 10, y + 24 + Mathf.Sin(a) * r * .6f - 10 - 30 * t, 20);
                }
                ui.alpha = before;
            }
        }
        void Badges(float y)
        {
            for (int i = 0; i < 6; i++)
            {
                bool got = (book.medals & (1 << i)) != 0;
                float a = y + 150 + 42 * i;
                Text(Journal.Badges[i], 37, a, 222, 35, 16, Color.white, TextAnchor.MiddleLeft);
                Text(got ? "EARNED" : "LOCKED", 246, a, 102, 35, 13, got ? honey : mint, TextAnchor.MiddleRight);
            }
            Text("Best 60 seconds    /    " + book.bestTrial + " m", 25, y + 410, 340, 27, 16, mint);
        }
        void Shop(float y)
        {
            if (game.release)
            {
                Text("JUNGLE STORE", 20, y + 145, 350, 30, 18, honey);
                if (Btn("TIGERS    /    " + purse + " COINS", 31, y + 188, 328, 48, true)) { game.OpenDen(3); return; }
                if (Btn("UPGRADE SKILLS", 31, y + 246, 328, 47)) { game.OpenDen(2); return; }
                Text("Optional Firebase Analytics uses an install ID,\ndevice details and events to measure play.", 19, y + 303, 352, 53, 13, mint);
                if (Btn(prefs.metrics ? "TURN ANALYTICS OFF" : "TURN ANALYTICS ON", 31, y + 366, 328, 47)) game.ToggleMetrics("Analytics unavailable");
                return;
            }
            bool store = game.PlayStore;
            Text(store ? "GOOGLE PLAY" : "TEST STORE    /    NO REAL PAYMENTS", 21, y + 143, 348, 31, 14, mint);
            if (Btn("TIGERS    /    " + purse + " COINS", 31, y + 179, 328, 43, true)) { game.OpenDen(3); return; }
            string first = book.adFree ? (store ? "ADS REMOVED" : "RESTORE TEST ADS") : store ? "REMOVE ADS    " + game.priceAds : "TEST REMOVE ADS";
            if (Btn(first, 31, y + 229, 328, 44))
            {
                if (!store) { book.adFree = !book.adFree; book.Save(); if (book.adFree) game.ads.Connect(false); }
                else if (!book.adFree) game.Buy(0);
            }
            if (Btn(book.starter ? "STARTER CLAIMED" : store ? "STARTER PACK   " + game.pricePack : "TEST STARTER PACK", 31, y + 280, 328, 44) && !book.starter)
            {
                if (store) game.Buy(1);
                else if (book.Starter()) { book.Save(); game.notice = "White tiger and 60 coins added"; }
            }
            Text("Starter pack includes a white tiger and 60 coins.", 20, y + 329, 350, 26, 13, mint);
            if (Btn("RESTORE", 31, y + 365, 135, 47)) game.RestorePurchases();
            if (Btn(prefs.metrics ? "Analytics on" : "Analytics off", 173, y + 365, 186, 47)) game.ToggleMetrics("Firebase configuration required");
            Text("Opt in to share game events with Firebase.", 20, y + 414, 350, 24, 12, mint);
        }
        void Privacy(float y)
        {
            Text("PLAYER PRIVACY", 20, y + 139, 350, 35, 19, honey);
            Text("Running and rewards work offline. Ranking shares\nyour guest ID, best distance and referral activity.", 22, y + 180, 346, 54, 13, mint);
            if (Btn("PRIVACY POLICY AND SUPPORT", 31, y + 242, 328, 44)) Application.OpenURL(PrivacyPage);
            if (Btn(confirmDelete ? "CONFIRM DELETE GUEST" : "DELETE ONLINE PROFILE", 31, y + 297, 328, 44))
            {
                if (!confirmDelete) { confirmDelete = true; game.notice = "Tap again to permanently delete online data."; }
                else { confirmDelete = false; game.DeleteOnlineProfile(); }
            }
            Text("Deletes the guest account, score and referral record.\nLocal progress stays on this device.", 20, y + 349, 350, 50, 13, Color.white);
            if (confirmDelete && Btn("CANCEL", 70, y + 400, 250, 36)) { confirmDelete = false; game.notice = ""; }
        }
        void Sync(float y)
        {
            if (game.busy) { Text("Connecting...", 28, y + 206, 334, 54, 16, mint); return; }
            Text("Private server URL   /   HTTPS", 26, y + 143, 338, 27, 14, mint);
            game.hostUrl = ui.Field("host", game.hostUrl, 31, y + 173, 328, 36, 160).Trim().TrimEnd('/');
            Text("Private sync key   /   32 hex digits", 25, y + 213, 340, 25, 13, mint);
            game.pairing = ui.Field("pairing", game.pairing, 31, y + 242, 328, 36, 32, true);
            if (Btn("NEW KEY", 31, y + 288, 140, 42))
            {
                game.pairing = System.Guid.NewGuid().ToString("N"); game.notice = "Save your key before switching phones.";
            }
            if (Btn("COPY KEY", 179, y + 288, 180, 42) && game.pairing.Length == 32)
            {
                GUIUtility.systemCopyBuffer = game.pairing; game.notice = "Private key copied. Keep it safe.";
            }
            if (Btn("SAVE", 31, y + 339, 104, 42)) game.Request("save");
            if (Btn(game.confirmRestore ? "REPLACE?" : "LOAD", 141, y + 339, 106, 42))
            {
                if (game.confirmRestore) game.Request("load");
                else { game.confirmRestore = true; game.notice = "Load replaces progress on this device."; }
            }
            if (Btn("TOP 3", 253, y + 339, 106, 42)) game.Request("board");
            Text(game.board == "" ? "Save shares your record under a random ID." : game.board, 21, y + 382, 348, 30, 13, Color.white);
            if (Btn("SEND ERROR COUNT   /   " + game.failures, 32, y + 412, 326, 27)) game.Request("errors");
        }
    }
}
}
