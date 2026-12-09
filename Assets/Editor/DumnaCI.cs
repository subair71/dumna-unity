using System.IO;
using UnityEditor;
using UnityEngine;

// Entry point for GitHub Actions (game-ci/unity-builder). Runs the in-editor runner checks, then builds
// a test APK as a separate app ("Dumna CI", com.bilvok.dumna.shola.ci) so it installs next to the
// player's own Dumna without a package conflict and without touching its progress.
// The workflow writes these files into the workspace before the build (all gitignored):
//   ci.keystore          stable CI signing key, so each CI build installs as an update of the last one
//   ci-keystore.txt      its password (store and key use the same one)
//   ci-build.txt         GitHub run number, used as the Android version code
public static class DumnaCI
{
    const string AppId = "com.bilvok.dumna.shola.ci";
    const string Keystore = "ci.keystore", Password = "ci-keystore.txt", BuildNumber = "ci-build.txt";

    public static void Android()
    {
        RaceChecks.Run();
        DumnaBuild.Apk(Customize, "Builds/Dumna-CI.apk");
    }

    static void Customize()
    {
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, AppId);
        PlayerSettings.productName = "Dumna CI";
        if (File.Exists(BuildNumber) && int.TryParse(File.ReadAllText(BuildNumber).Trim(), out int run) && run > 0)
            PlayerSettings.Android.bundleVersionCode = run;
        if (File.Exists(Keystore) && File.Exists(Password))
        {
            string pass = File.ReadAllText(Password).Trim();
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(Keystore);
            PlayerSettings.Android.keystorePass = pass;
            PlayerSettings.Android.keyaliasName = "dumnaci";
            PlayerSettings.Android.keyaliasPass = pass;
        }
        else
        {
            PlayerSettings.Android.useCustomKeystore = false;
            Debug.LogWarning("CI keystore missing: APK is signed with a throwaway debug key and will not update earlier CI installs.");
        }
    }
}
