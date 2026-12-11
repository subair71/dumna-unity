using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;

// In Unity Build Automation, set the pre-export method to DumnaCloud.PreExport.
// UBA performs the actual player build and controls signing.
public static class DumnaCloud
{
    public static void PreExport()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new BuildFailedException("Select the Android target for Dumna.");
        DumnaBuild.Prepare();
        PlayerSettings.bundleVersion = "0.7.1";
        PlayerSettings.Android.bundleVersionCode = 8;
        RaceChecks.Run();
        EditorUserBuildSettings.buildAppBundle = true;
        EditorUserBuildSettings.development = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        foreach (string path in new[] { "Assets/Scenes/Shola.unity", "Assets/Resources/Wild/Bengal.bytes",
                   "Assets/Resources/Art/Skin1.mat", "Assets/Resources/Art/Trail.mat", "Assets/SholaPipeline.asset" })
            if (!File.Exists(path)) throw new BuildFailedException("Missing Dumna asset " + path);
        UnityEngine.Debug.Log("Dumna forest prepared for Android ARM64 Play bundle.");
    }
}

#if UNITY_ANDROID
// Export the release bundle unsigned. Its Play upload signature is applied offline.
public sealed class DumnaOfflineSigning : UnityEditor.Android.IPostGenerateGradleAndroidProject
{
    public int callbackOrder => int.MaxValue;

    public void OnPostGenerateGradleAndroidProject(string unityLibrary)
    {
        if (!EditorUserBuildSettings.buildAppBundle) return;
        string launcher = Path.GetFullPath(Path.Combine(unityLibrary, "..", "launcher", "build.gradle"));
        if (!File.Exists(launcher))
            throw new BuildFailedException("Could not locate the Android launcher Gradle file.");
        File.AppendAllText(launcher, "\nandroid.buildTypes.release.signingConfig = null\n");
    }
}
#endif
