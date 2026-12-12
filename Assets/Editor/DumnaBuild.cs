using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class WildTextures : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith("Assets/Resources/Photo/"))
        {
            // Flipbook atlases from filmed animals: keep edges clean and the full 2048 page.
            var p = (TextureImporter)assetImporter;
            p.alphaIsTransparency = true;
            p.mipmapEnabled = true;
            p.wrapMode = TextureWrapMode.Clamp;
            p.maxTextureSize = 2048;
            p.anisoLevel = 2;
            p.textureCompression = TextureImporterCompression.CompressedHQ;
            return;
        }
        if (!assetPath.StartsWith("Assets/Resources/Wild/"))
            return;
        var t = (TextureImporter)assetImporter;
        t.anisoLevel = 4;
        t.mipmapEnabled = true;
        t.maxTextureSize = 2048;
        if (assetPath.Contains("Normal."))
            t.textureType = TextureImporterType.NormalMap;
    }
}

[InitializeOnLoad]
public static class DumnaBuild
{
    const string Art = "Assets/Resources/Art/";
    const string Scene = "Assets/Scenes/Shola.unity";
    const string Pipeline = "Assets/SholaPipeline.asset";
    // Bump when Prepare creates new materials so existing projects rebuild them on open.
    const string Version = "Shola 02";
    static bool Prepared => File.Exists(Art + "Ready.txt") && File.ReadAllText(Art + "Ready.txt").Trim() == Version && File.Exists(Pipeline);
    static DumnaBuild()
    {
        if (!Application.isBatchMode)
            EditorApplication.delayCall += FirstOpen;
    }
    static void FirstOpen()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;
        if (!Prepared)
            Prepare();
        var open = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!open.isDirty && string.IsNullOrEmpty(open.path))
            EditorSceneManager.OpenScene(Scene);
    }
    static Texture2D Texture(string key)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/Resources/Wild/" + key + (key.StartsWith("Skin") || key == "CoatNormal" ? ".png" : ".jpg"));
        if (!t)
            throw new FileNotFoundException(key);
        return t;
    }
    static Texture2D Cutout(string name)
    {
        string prefix = "Assets/Resources/Wild/" + name;
        var c = new Texture2D(2, 2);
        var mask = new Texture2D(2, 2);
        c.LoadImage(File.ReadAllBytes(prefix + ".jpg"));
        mask.LoadImage(File.ReadAllBytes(prefix + "Mask.jpg"));
        Color32[] pixels = c.GetPixels32();
        if (mask.width != c.width || mask.height != c.height)
            throw new InvalidDataException(name + " mask dimensions");
        var alpha = mask.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
            pixels[i].a = alpha[i].r;
        // JPEG import may change the texture to RGB24. Preserve the separate opacity mask.
        var rgba = new Texture2D(c.width, c.height, TextureFormat.RGBA32, false);
        UnityEngine.Object.DestroyImmediate(c);
        c = rgba;
        c.SetPixels32(pixels);
        c.Apply();
        string path = Art + name + ".png";
        File.WriteAllBytes(path, c.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(c);
        UnityEngine.Object.DestroyImmediate(mask);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
    static Material M(string name, string shader = "Universal Render Pipeline/Lit")
    {
        string filename = Art + name + ".mat";
        var s = Shader.Find(shader);
        if (!s)
            throw new InvalidOperationException("Missing shader " + shader);
        var m = AssetDatabase.LoadAssetAtPath<Material>(filename);
        if (!m)
        {
            m = new Material(s);
            AssetDatabase.CreateAsset(m, filename);
        }
        m.shader = s;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }
    static Material Surface(string name, string map, string normal, float shine, Color tint, bool both = false)
    {
        var m = M(name);
        m.SetColor("_BaseColor", tint);
        m.SetFloat("_Smoothness", shine);
        if (map != null)
            m.SetTexture("_BaseMap", Texture(map));
        if (normal != null)
        {
            m.SetTexture("_BumpMap", Texture(normal));
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", .82f);
        }
        if (both)
            m.SetFloat("_Cull", 0);
        return m;
    }
    static void Plant(string key, string file)
    {
        var m = Surface(key, null, null, .19f, Color.white, true);
        m.SetTexture("_BaseMap", Cutout(file));
        m.SetFloat("_AlphaClip", 1);
        m.EnableKeyword("_ALPHATEST_ON");
        m.SetFloat("_Cutoff", .36f);
        m.SetOverrideTag("RenderType", "TransparentCutout");
        m.renderQueue = 2450;
    }
    static void Jewel(string key, Color color)
    {
        var m = Surface(key, null, null, .72f, color);
        m.SetFloat("_Metallic", .46f);
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color * .39f);
    }
    [MenuItem("Dumna/Prepare forest")]
    public static void Prepare()
    {
        Directory.CreateDirectory(Art);
        AssetDatabase.Refresh();
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(Pipeline);
        if (!pipeline)
        {
            const string path = "Assets/SholaRenderer.asset";
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (!renderer)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, path);
            }
            ResourceReloader.ReloadAllNullIn(renderer, "Packages/com.unity.render-pipelines.universal");
            EditorUtility.SetDirty(renderer);
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.shadowDistance = 43;
            pipeline.supportsHDR = true;
            pipeline.mainLightShadowmapResolution = 2048;
            pipeline.msaaSampleCount = 2;
            AssetDatabase.CreateAsset(pipeline, Pipeline);
        }
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.companyName = "Bilvok";
        PlayerSettings.productName = "Dumna • Rise of the Wild";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.bilvok.dumna.shola");
        PlayerSettings.bundleVersion = "0.8.0";
        var badgePath="Assets/DumnaLauncher.jpg";
        File.WriteAllBytes(badgePath,Convert.FromBase64String(File.ReadAllText("Native/Launcher.jpg.b64")));
        AssetDatabase.ImportAsset(badgePath,ImportAssetOptions.ForceSynchronousImport);
        var badge=AssetDatabase.LoadAssetAtPath<Texture2D>(badgePath);
        if(badge==null)throw new BuildFailedException("Missing launcher icon");
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown,new[]{badge},IconKind.Any);
        PlayerSettings.Android.bundleVersionCode = 9;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        var white = Color.white;
        for (int i = 1; i <= 7; i++)
        {
            if (i == 1 || i == 7)
            {
                var coat = M("Skin" + i,"Dumna/BengalCoat");
                coat.SetTexture("_BaseMap",Texture("Skin1"));
                coat.SetFloat("_Fibre",i==7?1:0);
                coat.SetFloat("_Cull",i==7?0:2);
            }
            else Surface("Skin"+i,"Skin"+i,null,i==2||i==5?.82f:.18f,white);
        }
        Surface("Trail", "brown_mud_leaves_01", "brown_mud_leaves_01Normal", .18f, new Color(1, .88f, .71f));
        Surface("Earth", "forest_ground_05", null, .13f, white);
        Surface("Wood", "bark_brown_01", "bark_brown_01Normal", .18f, new Color(.83f, .72f, .53f));
        Surface("Stone", "rocky_terrain_02", "rocky_terrain_02Normal", .21f, white);
        Surface("Ink", null, null, .19f, new Color(.18f, .07f, .014f));
        Surface("Rice","forest_ground_05",null,.23f,new Color(.56f,.77f,.36f),true);
        var stream=M("River","Dumna/Current");
        stream.SetTexture("_BaseMap",Texture("rocky_terrain_02"));
        Plant("Fern", "fern");
        Plant("Leaves", "twigs");
        Jewel("Magnet",new Color(1,.19f,.095f));

        Jewel("Gold", new Color(1, .62f, .053f));
        Jewel("Ruby", new Color(1, .1f, .16f));
        Jewel("Sapphire", new Color(.12f, .45f, 1));
        Jewel("Steel", new Color(.42f, .45f, .5f));
        Jewel("Jade", new Color(.06f, .98f, .88f));
        Jewel("Violet", new Color(.92f, .35f, 1));
        Surface("Cane","bark_brown_01",null,.33f,new Color(.45f,.81f,.24f),true);
        Surface("Moss","rocky_terrain_02",null,.36f,new Color(.37f,.61f,.45f),true);
        var glow=M("Glow","Universal Render Pipeline/Unlit");
        glow.SetFloat("_Cull",0);glow.SetColor("_BaseColor",new Color(1.4f,2.4f,.37f));
        Jewel("Light", new Color(1,.73f,.34f));
        var sky = M("Dawn", "Skybox/Panoramic");
        sky.SetTexture("_MainTex", Texture("dusk"));
        sky.SetFloat("_Rotation", 109);
        var silt=M("Silt","Universal Render Pipeline/Unlit");silt.SetFloat("_Cull",0);silt.SetColor("_BaseColor",new Color(.11f,.085f,.066f));
        var rain = M("Rain", "Universal Render Pipeline/Unlit");
        rain.SetFloat("_Cull", 0);
        rain.SetColor("_BaseColor", new Color(.72f, .82f, .85f));
        // Filmed animals and the sun shafts through the canopy.
        var photo = M("Photo", "Dumna/Photo");
        photo.enableInstancing = false;
        photo.renderQueue = 3000;
        var shafts = M("Shafts", "Dumna/Shafts");
        shafts.renderQueue = 3050;
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
        AssetDatabase.SaveAssets();
        File.WriteAllText(Art + "Ready.txt", Version);
        AssetDatabase.Refresh();
    }
    [MenuItem("Dumna/Open forest scene")]
    public static void OpenForest()
    {
        if (!Prepared)
            Prepare();
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != Scene &&
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(Scene);
    }

    [MenuItem("Dumna/Build signed Android bundle")]
    public static void Bundle(){
        string Read(string name){
            string value=Environment.GetEnvironmentVariable(name);
            if(string.IsNullOrEmpty(value))throw new BuildFailedException("Missing signing input "+name);
            return value;
        }
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)throw new BuildFailedException("Switch to Android");
        Prepare();RaceChecks.Run();
        bool prior=EditorUserBuildSettings.buildAppBundle,custom=PlayerSettings.Android.useCustomKeystore;
        string file=PlayerSettings.Android.keystoreName,alias=PlayerSettings.Android.keyaliasName;
        try{
            PlayerSettings.Android.useCustomKeystore=true;
            PlayerSettings.Android.keystoreName=Read("DUMNA_STORE");
            PlayerSettings.Android.keyaliasName=Read("DUMNA_ALIAS");
            PlayerSettings.Android.keystorePass=Read("DUMNA_STORE_PASS");
            PlayerSettings.Android.keyaliasPass=Read("DUMNA_KEY_PASS");
            EditorUserBuildSettings.buildAppBundle=true;
            Directory.CreateDirectory("Builds");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},locationPathName="Builds/Dumna.aab",target=BuildTarget.Android,options=BuildOptions.StrictMode});
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException(report.summary.result.ToString());
        }finally{
            PlayerSettings.Android.keystorePass=PlayerSettings.Android.keyaliasPass="";
            PlayerSettings.Android.keystoreName=file;PlayerSettings.Android.keyaliasName=alias;
            PlayerSettings.Android.useCustomKeystore=custom;
            EditorUserBuildSettings.buildAppBundle=prior;
        }
    }
    [MenuItem("Dumna/Build Android APK")]
    public static void Android() => Apk(null, "Builds/Dumna-Shola.apk");
    // customize runs after Prepare, so callers such as DumnaCI can change the package ID or signing.
    public static void Apk(Action customize, string output)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            throw new BuildFailedException("Install Android Build Support including SDK, NDK and OpenJDK.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new BuildFailedException("Switch to Android in Build Profiles, or use the included script.");
        Prepare();
        customize?.Invoke();
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(
            new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = output,
                                     target = BuildTarget.Android, options = BuildOptions.StrictMode });
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException(report.summary.result.ToString());
        Debug.Log("Dumna built at " + report.summary.outputPath);
    }
}
