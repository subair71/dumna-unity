using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
namespace Dumna
{
// Player options kept in PlayerPrefs. Keys are unchanged from 0.7 so existing installs keep their choices.
sealed class Settings
{
    public int pace = 1, fps, quality, challenge;
    public bool haptics, hints, weather, sound, responsive, steady, metrics, tilt;
    public bool Ultra => quality >= 2;
    public void Load()
    {
        pace = Clamp(PlayerPrefs.GetInt("pace", 1), 0, 2);
        fps = Clamp(PlayerPrefs.GetInt("fps", PlayerPrefs.GetInt("lowPower") == 1 ? 0 : 3), 0, 3);
        quality = Clamp(PlayerPrefs.GetInt("quality", SystemInfo.systemMemorySize >= 5000 ? 3 : 1), 0, 3);
        // LEVELS is the default mode. Installs from before this change are moved to it once,
        // after which the player's own choice is kept.
        if (PlayerPrefs.GetInt("levelsDefault") != 1)
        {
            PlayerPrefs.SetInt("challenge", 1);
            PlayerPrefs.SetInt("levelsDefault", 1);
            PlayerPrefs.Save();
        }
        challenge = Clamp(PlayerPrefs.GetInt("challenge", 1), 0, 2);
        haptics = PlayerPrefs.GetInt("haptic", 1) == 1;
        hints = PlayerPrefs.GetInt("hints", 1) == 1;
        sound = PlayerPrefs.GetInt("effects", 1) == 1;
        responsive = PlayerPrefs.GetInt("fast", 0) == 1;
        steady = PlayerPrefs.GetInt("steady", 0) == 1;
        weather = PlayerPrefs.GetInt("rain", 1) == 1;
        metrics = PlayerPrefs.GetInt("metrics") == 1;
        tilt = PlayerPrefs.GetInt("tilt", 1) == 1;
    }
    // Written when the settings panel closes.
    public void SaveOptions()
    {
        PlayerPrefs.SetInt("rain", weather ? 1 : 0);
        PlayerPrefs.SetInt("ultra", Ultra ? 1 : 0);
        PlayerPrefs.SetInt("effects", sound ? 1 : 0);
        PlayerPrefs.SetInt("fast", responsive ? 1 : 0);
        PlayerPrefs.SetInt("steady", steady ? 1 : 0);
        PlayerPrefs.SetInt("hints", hints ? 1 : 0);
        PlayerPrefs.SetInt("quality", quality);
        PlayerPrefs.SetInt("fps", fps); PlayerPrefs.SetInt("haptic", haptics ? 1 : 0);
        PlayerPrefs.SetInt("tilt", tilt ? 1 : 0);
        PlayerPrefs.Save();
    }
    public void SavePace() => Store("pace", pace);
    public void SaveChallenge() => Store("challenge", challenge);
    public void SaveMetrics() => Store("metrics", metrics ? 1 : 0);
    static void Store(string key, int value) { PlayerPrefs.SetInt(key, value); PlayerPrefs.Save(); }
}
// Frame-rate target, URP scaling and the automatic downshift when a phone can't hold its target.
sealed class Performance
{
    public static readonly string[] Graphics = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
    public static readonly int[] Targets = { 30, 60, 90, 0 };
    static readonly float[] renderScales = { .68f, .81f, .91f, 1f }, shadowDistances = { 0f, 0f, 25f, 43f };
    int actualFPS, framesSeen;
    float sampleSeconds;
    public void Apply(Settings s)
    {
        actualFPS = Targets[s.fps];
        if (actualFPS == 0) actualFPS = Screen.currentResolution.refreshRateRatio.value >= 89 ? 90 : 60;
        Application.targetFrameRate = actualFPS;
        sampleSeconds = 0; framesSeen = 0;
        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (pipeline != null)
        {
            pipeline.renderScale = renderScales[s.quality];
            pipeline.shadowDistance = shadowDistances[s.quality];
            pipeline.msaaSampleCount = s.quality == 3 ? 2 : 1;
        }
    }
    public void Budget(Settings s)
    {
        if (s.fps != 3) return;
        sampleSeconds += Time.unscaledDeltaTime; framesSeen++;
        if (sampleSeconds < 4) return;
        if (framesSeen / sampleSeconds < actualFPS * .76f && actualFPS > 30)
        {
            actualFPS = actualFPS == 90 ? 60 : 30; Application.targetFrameRate = actualFPS;
        }
        sampleSeconds = 0; framesSeen = 0;
    }
}
}
