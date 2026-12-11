using System;
using UnityEngine;
namespace Dumna
{
// LEVELS mode progress: the highest open level, the level picked on Home and the best stars per level.
// Rules for each level (length, difficulty, reward, star targets) live in Trail so Checks can test them.
public sealed partial class Journal
{
    public int levelOpen = 1, levelPick = 1;
    // Head Starts (Temple Run 2): bought in the Den, used with a double tap in a run's first 40 m.
    public int headStarts;
    public const int HeadStartPrice = 50, HeadStartMax = 9;
    public bool BuyHeadStart()
    {
        if (wallet < HeadStartPrice || headStarts >= HeadStartMax) return false;
        wallet -= HeadStartPrice; headStarts++; return true;
    }
    public int[] levelStars = new int[Trail.MaxLevel + 1];
    // Level map: chapters of 25 levels, one per jungle. Finishing a chapter's last level pays its chest once.
    public const int ChapterSize = 25;
    public int chests;
    public const int ChestCoins = 150;
    public static int Chapter(int level) => (Math.Max(1, Math.Min(Trail.MaxLevel, level)) - 1) / ChapterSize;
    public bool ChestReady(int chapter) => (chests & (1 << chapter)) == 0 && levelStars[(chapter + 1) * ChapterSize] > 0;
    public bool OpenChest(int chapter)
    {
        if (!ChestReady(chapter)) return false;
        chests |= 1 << chapter; boxes++; wallet += ChestCoins; return true;
    }
    // For the result screen only: the run that just opened a new level.
    [NonSerialized] public bool levelOpened;
    public int StarTotal { get { int s = 0; foreach (int v in levelStars) s += v; return s; } }
    public bool LevelOpen(int n) => n >= 1 && n <= levelOpen;
    public void PickLevel(int step) => levelPick = Math.Max(1, Math.Min(levelOpen, levelPick + step));
    void AdvanceLevel(Trail r)
    {
        levelOpened = false;
        if (r.challenge != 1 || !r.won) return;
        int n = Math.Max(1, Math.Min(Trail.MaxLevel, r.level));
        levelStars[n] = Math.Max(levelStars[n], r.Stars);
        if (n == levelOpen && n < Trail.MaxLevel)
        {
            levelOpen = n + 1;
            levelOpened = true;
        }
        // RUN AGAIN after a win moves straight on to the next level.
        if (levelPick == n && n < levelOpen) levelPick = n + 1;
    }
    void LoadLevels()
    {
        // Players who already finished the old 800 m adventure start with levels 1 and 2 cleared.
        int carried = PlayerPrefs.HasKey("levelOpen") ? 1 : PlayerPrefs.GetInt("adventures") > 0 ? 3 : 1;
        levelOpen = Math.Max(1, Math.Min(Trail.MaxLevel, PlayerPrefs.GetInt("levelOpen", carried)));
        levelPick = Math.Max(1, Math.Min(levelOpen, PlayerPrefs.GetInt("levelPick", levelOpen)));
        headStarts = Math.Max(0, Math.Min(HeadStartMax, PlayerPrefs.GetInt("headStarts")));
        chests = Math.Max(0, Math.Min(15, PlayerPrefs.GetInt("chapterChests")));
        for (int i = 1; i <= Trail.MaxLevel; i++)
            levelStars[i] = Math.Max(0, Math.Min(3, PlayerPrefs.GetInt("levelStars" + i)));
        if (!PlayerPrefs.HasKey("levelOpen") && carried == 3) levelStars[1] = levelStars[2] = 1;
    }
    void SaveLevels()
    {
        PlayerPrefs.SetInt("levelOpen", levelOpen);
        PlayerPrefs.SetInt("levelPick", levelPick);
        PlayerPrefs.SetInt("headStarts", headStarts);
        PlayerPrefs.SetInt("chapterChests", chests);
        for (int i = 1; i <= Trail.MaxLevel; i++) PlayerPrefs.SetInt("levelStars" + i, levelStars[i]);
    }
}
}
