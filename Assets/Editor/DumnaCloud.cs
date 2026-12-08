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
