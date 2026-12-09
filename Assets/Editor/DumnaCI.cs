// Entry point for GitHub Actions (game-ci/unity-builder). Runs the in-editor runner checks,
// then builds the development APK to Builds/Dumna-Shola.apk. Any failure throws, which fails the job.
public static class DumnaCI
{
    public static void Android()
    {
        RaceChecks.Run();
        DumnaBuild.Android();
    }
}
