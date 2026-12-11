// Compile-and-preview stand-ins for the Unity APIs the gameplay/UI scripts touch. Not shipped.
// GUI calls are recorded (with the GUI matrix applied) so screens can be rendered to PNG outside Unity.
#pragma warning disable CS0067, CS8618, CS0649, CS0414
using System;
using System.Collections;
using System.Collections.Generic;
namespace UnityEngine
{
    public class Object { public string name; public static void Destroy(Object o) { } public static T Instantiate<T>(T o) where T : Object => o; public static implicit operator bool(Object o) => o != null; }
    public class Component : Object { Transform t; public Transform transform => t ??= (this as Transform) ?? new Transform(); public GameObject gameObject; public string tag; public T GetComponent<T>() => default; }
    public class Behaviour : Component { public bool enabled; }
    public class MonoBehaviour : Behaviour { public Coroutine StartCoroutine(IEnumerator e) => null; }
    public class Coroutine { }
    public class GameObject : Object { public GameObject(string n) { } public Transform transform = new Transform(); public bool activeSelf; public void SetActive(bool v) { } public T AddComponent<T>() where T : Component, new() => new T(); }
    public class Transform : Component { public Vector3 position, localPosition, localScale; public Quaternion rotation, localRotation; public void SetPositionAndRotation(Vector3 p, Quaternion q) { } public void LookAt(Vector3 p) { } public void Rotate(float x, float y, float z) { } public void SetParent(Transform t, bool w) { } }
    public class Camera : Behaviour { public RenderTexture targetTexture; public float nearClipPlane, farClipPlane, fieldOfView, aspect = .46f, depth; public int cullingMask; public Color backgroundColor; public bool allowHDR, allowMSAA; public CameraClearFlags clearFlags; public Vector3 WorldToScreenPoint(Vector3 p) => new Vector3(Screen.width * .5f, Screen.height * .38f, 5); }
    public enum CameraClearFlags { Skybox , SolidColor }
    public class AudioClip : Object { public static AudioClip Create(string n, int len, int ch, int f, bool s) => new AudioClip(); public bool SetData(float[] d, int o) => true; }
    public class AudioSource : Behaviour { public float spatialBlend, volume; public bool ignoreListenerPause, playOnAwake, loop; public AudioClip clip; public void PlayOneShot(AudioClip c, float v) { } public void Play() { } }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public class Light : Behaviour { public LightType type; public Color color; public float range, intensity; public LightShadows shadows; }
    public class Font : Object { }
    public static class Resources { public static T Load<T>(string p) where T : Object { if (typeof(T) == typeof(Font)) return (T)(Object)new Font();
        // Images under Resources are handed to render.py by path.
        if (typeof(T) == typeof(Texture2D)) foreach (var ext in new[] { ".png", ".jpg" }) { var f = "../../Assets/Resources/" + p + ext; if (System.IO.File.Exists(f)) return (T)(Object)new Texture2D(1, 1, TextureFormat.RGBA32, false) { path = f }; }
        return null; } }
    public class Texture : Object { public TextureWrapMode wrapMode; public FilterMode filterMode; }
    public class Texture2D : Texture
    {
        static int next; public readonly int id = ++next; public readonly int width, height; public Color32[] pixels; public string path;
        public Texture2D(int w, int h, TextureFormat f, bool m) { width = w; height = h; pixels = new Color32[w * h]; }
        public static Texture2D whiteTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        public void SetPixel(int x, int y, Color c) { pixels[y * width + x] = c; }
        public void SetPixels32(Color32[] c) { pixels = c; }
        public void Apply() { } public void Apply(bool a, bool b) { }
    }
    public class RenderTexture : Texture
    {
        public readonly int width, height; public RenderTexture(int w, int h, int d) { width = w; height = h; }
        public void Release() { }
        public static RenderTexture GetTemporary(int w, int h, int d) => new RenderTexture(w, h, d); public static void ReleaseTemporary(RenderTexture t) { }
    }
    public static class Graphics { public static void Blit(Texture a, RenderTexture b) { } }
    public enum TextureFormat { RGBA32 }
    public enum TextureWrapMode { Clamp }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public class TextAsset : Object { public string text; public byte[] bytes; }
    public class AudioListener { public static bool pause; }
    public struct Vector2
    {
        public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float sqrMagnitude => x * x + y * y;
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) => new Vector2(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t);
        public static implicit operator Vector2(Vector3 v) => new Vector2(v.x, v.y);
    }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 zero => default;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b); public static Vector3 operator *(float b, Vector3 a) => a * b;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * t; public static float SignedAngle(Vector3 a, Vector3 b, Vector3 c) => 0;
    }
    public struct Quaternion { public static Quaternion identity; public static Quaternion Euler(float x, float y, float z) => default; public static Quaternion operator *(Quaternion a, Quaternion b) => a; public static Vector3 operator *(Quaternion a, Vector3 b) => b; }
    public struct Color
    {
        public float r, g, b, a; public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0); public static Color clear => new Color(0, 0, 0, 0);
        public static Color Lerp(Color x, Color y, float t) => new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t);
        public static Color operator *(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a * f);
    }
    public struct Color32
    {
        public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static implicit operator Color32(Color c) => new Color32((byte)(Mathf.Clamp01(c.r) * 255), (byte)(Mathf.Clamp01(c.g) * 255), (byte)(Mathf.Clamp01(c.b) * 255), (byte)(Mathf.Clamp01(c.a) * 255));
    }
    public struct Rect
    {
        public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; }
        public float yMax => y + height; public float xMax => x + width; public bool Contains(Vector2 p) => p.x >= x && p.x < x + width && p.y >= y && p.y < y + height;
        public Vector2 center => new Vector2(x + width / 2, y + height / 2); public Vector2 position => new Vector2(x, y);
    }
    // Translation + uniform scale + one rotation about a local pivot: enough for the game's GUI use.
    public struct Matrix4x4
    {
        public float tx, ty, s, angle, px, py;
        public static Matrix4x4 identity => new Matrix4x4 { s = 1 };
        public static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 sc) => new Matrix4x4 { tx = p.x, ty = p.y, s = sc.x };
    }
    public struct Resolution { public RefreshRate refreshRateRatio; }
    public struct RefreshRate { public double value; }
    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180, Rad2Deg = 180 / PI;
        public static float Abs(float v) => Math.Abs(v); public static int Abs(int v) => Math.Abs(v);
        public static float Min(float a, float b) => Math.Min(a, b); public static int Min(int a, int b) => Math.Min(a, b); public static float Max(float a, float b) => Math.Max(a, b); public static int Max(int a, int b) => Math.Max(a, b);
        public static float Clamp(float v, float a, float b) => Math.Max(a, Math.Min(b, v)); public static int Clamp(int v, int a, int b) => Math.Max(a, Math.Min(b, v)); public static float Clamp01(float v) => Clamp(v, 0, 1);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float InverseLerp(float a, float b, float v) => a == b ? 0 : Clamp01((v - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = -2 * t * t * t + 3 * t * t; return b * t + a * (1 - t); }
        public static float Sin(float v) => MathF.Sin(v); public static float Cos(float v) => MathF.Cos(v); public static float Exp(float v) => MathF.Exp(v); public static float Pow(float a, float b) => MathF.Pow(a, b); public static float Sqrt(float a) => MathF.Sqrt(a); public static float Atan2(float a, float b) => MathF.Atan2(a, b);
        public static float Repeat(float t, float l) => Clamp(t - MathF.Floor(t / l) * l, 0, l); public static int CeilToInt(float a) => (int)MathF.Ceiling(a); public static int FloorToInt(float a) => (int)MathF.Floor(a); public static int RoundToInt(float a) => (int)MathF.Round(a); public static float Floor(float a) => MathF.Floor(a); public static float Sign(float v) => v < 0 ? -1 : 1;
    }
    public static class Random { static System.Random r = new System.Random(3); public static int Range(int a, int b) => r.Next(a, b); public static float Sign(float v) => v < 0 ? -1 : 1; public static float Range(float a, float b) => a + (float)r.NextDouble() * (b - a); }
    public static class Time { public static float deltaTime = 1 / 60f, unscaledDeltaTime = 1 / 60f, unscaledTime, realtimeSinceStartup; public static int frameCount; }
    public static class Screen { public static Rect safeArea; public static int width, height; public static float dpi; public static int sleepTimeout; public static Resolution currentResolution; }
    public static class SleepTimeout { public const int NeverSleep = -1; }
    public static class SystemInfo { public static int systemMemorySize = 6000; }
    public static class Application { public static int targetFrameRate; public static bool isMobilePlatform; public static void OpenURL(string u) { } public delegate void LogCallback(string m, string s, LogType t); public static event LogCallback logMessageReceived; }
    public enum LogType { Error, Assert, Warning, Log, Exception }
    public static class PlayerPrefs { public static int GetInt(string k, int d = 0) => d; public static bool HasKey(string k) => false; public static void SetInt(string k, int v) { } public static string GetString(string k, string d = "") => d; public static void SetString(string k, string v) { } public static void Save() { } }
    public static class JsonUtility { public static string ToJson(object o) => ""; public static T FromJson<T>(string s) => default; }
    public static class Debug { public static void Log(object o) { } public static void LogWarning(object o) { } }
    public enum KeyCode { B, A, D, S, Space, Escape, LeftArrow, RightArrow, UpArrow, DownArrow }
    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }
    public struct Touch { public int fingerId; public Vector2 position; public TouchPhase phase; }
    public static class Input { public static Vector3 acceleration; public static bool GetKeyDown(KeyCode k) => false; public static bool GetMouseButton(int b) => false; public static bool GetMouseButtonDown(int b) => false; public static bool GetMouseButtonUp(int b) => false; public static Vector3 mousePosition; public static int touchCount; public static bool touchSupported; public static Touch GetTouch(int i) => default; }
    public enum EventType { Layout, Repaint }
    public class Event { public static Event current = new Event(); public EventType type = EventType.Repaint; public Vector2 mousePosition = new Vector2(-999, -999); }
    public enum TextAnchor { MiddleCenter, MiddleLeft, MiddleRight }
    public enum FontStyle { Normal, Bold }
    public enum ScaleMode { StretchToFill }
    public class RectOffset { }
    public class GUIStyleState { public Color textColor; }
    public class GUIStyle
    {
        public GUIStyle() { } public GUIStyle(GUIStyle o) { if (o != null) { fontStyle = o.fontStyle; font = o.font; fontSize = o.fontSize; } }
        public static GUIStyle none => new GUIStyle(); public FontStyle fontStyle; public Font font; public RectOffset padding; public int fontSize; public TextAnchor alignment; public GUIStyleState normal = new GUIStyleState();
        public Vector2 CalcSize(GUIContent c) => new Vector2(c.text.Length * fontSize * (font != null ? .5f : .62f), fontSize * 1.2f);
    }
    public class GUIContent { public string text = ""; public GUIContent() { } public GUIContent(string t) { text = t; } public static GUIContent none => new GUIContent(); }
    public class GUISkin { public GUIStyle label = new GUIStyle(); }
    public static class GUI
    {
        public static Color color = Color.white; public static Matrix4x4 matrix = Matrix4x4.TRS(default, default, Vector3.one); public static GUISkin skin = new GUISkin();
        public static void DrawTexture(Rect r, Texture t) => Record.Draw(r, t, color, 0, 0);
        public static void DrawTexture(Rect r, Texture t, ScaleMode m, bool a, float ar, Color c, float bw, float br) => Record.Draw(r, t, c, bw, br);
        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv) { Record.Draw(r, t, color, 0, 0); Record.Calls[Record.Calls.Count - 1]["mirror"] = uv.width < 0; }
        public static void Label(Rect r, string s, GUIStyle st) => Record.Label(r, s, st);
        public static bool Button(Rect r, GUIContent c, GUIStyle s) => false;
        public static string TextField(Rect r, string s, int max) { Record.Field(r, s); return s; }
        public static string PasswordField(Rect r, string s, char m, int max) { Record.Field(r, new string('*', s.Length)); return s; }
    }
    public static class GUIUtility
    {
        public static string systemCopyBuffer;
        public static void RotateAroundPivot(float a, Vector2 p) { var m = GUI.matrix; m.angle += a; m.px = p.x; m.py = p.y; GUI.matrix = m; }
    }
    public static class Record
    {
        public static readonly List<Dictionary<string, object>> Calls = new List<Dictionary<string, object>>();
        public static readonly Dictionary<int, Texture2D> Textures = new Dictionary<int, Texture2D>();
        static Dictionary<string, object> Box(Rect r)
        {
            var m = GUI.matrix;
            return new Dictionary<string, object> { ["x"] = m.tx + r.x * m.s, ["y"] = m.ty + r.y * m.s, ["w"] = r.width * m.s, ["h"] = r.height * m.s,
                ["angle"] = m.angle, ["px"] = m.tx + m.px * m.s, ["py"] = m.ty + m.py * m.s };
        }
        static float[] C(Color c) => new[] { c.r, c.g, c.b, c.a };
        public static void Draw(Rect r, Texture tex, Color c, float border, float radius)
        {
            var d = Box(r); d["color"] = C(c); d["radius"] = radius * GUI.matrix.s; d["border"] = border * GUI.matrix.s;
            if (tex is Texture2D t) { d["kind"] = t == Texture2D.whiteTexture ? "rect" : "tex"; d["tex"] = t.id; Textures[t.id] = t; }
            else d["kind"] = "blur";
            Calls.Add(d);
        }
        public static void Label(Rect r, string s, GUIStyle st)
        {
            var d = Box(r); d["kind"] = "text"; d["text"] = s; d["size"] = st.fontSize * GUI.matrix.s; d["font"] = st.font != null ? "display" : "bold";
            d["align"] = st.alignment.ToString(); d["color"] = C(st.normal.textColor); Calls.Add(d);
        }
        public static void Field(Rect r, string s) { var d = Box(r); d["kind"] = "field"; d["text"] = s; Calls.Add(d); }
    }
    public class AndroidJavaObject : IDisposable { public AndroidJavaObject(string c, params object[] a) { } public void Dispose() { } public T GetStatic<T>(string f) => default; public void CallStatic(string m, params object[] a) { } public T CallStatic<T>(string m, params object[] a) => default; }
    public class AndroidJavaClass : AndroidJavaObject { public AndroidJavaClass(string c) : base(c) { } }
}
namespace UnityEngine.Rendering { public class RenderPipelineAsset : UnityEngine.Object { } public static class GraphicsSettings { public static RenderPipelineAsset currentRenderPipeline; } }
namespace UnityEngine.Rendering.Universal { public class UniversalRenderPipelineAsset : UnityEngine.Rendering.RenderPipelineAsset { public float renderScale, shadowDistance; public int msaaSampleCount; } }
namespace UnityEngine.Networking
{
    public class UploadHandler { } public class UploadHandlerRaw : UploadHandler { public UploadHandlerRaw(byte[] b) { } }
    public class DownloadHandler { public string text; } public class DownloadHandlerBuffer : DownloadHandler { }
    public class UnityWebRequestAsyncOperation { }
    public class UnityWebRequest : IDisposable { public enum Result { InProgress, Success, ConnectionError, ProtocolError, DataProcessingError } public UnityWebRequest(string u, string m) { } public int timeout, redirectLimit; public long responseCode; public Result result; public UploadHandler uploadHandler; public DownloadHandler downloadHandler; public void SetRequestHeader(string k, string v) { } public UnityWebRequestAsyncOperation SendWebRequest() => null; public void Dispose() { } }
}
namespace Dumna
{
    using UnityEngine;
    // Public surface of the rendering classes, which are compiled by Unity only.
    public sealed class Bengal { public readonly Transform root = new Transform(); public void SetCoat(int t) { } public void Dispose() { } public bool Fur { set { } } public void Weather(float w) { } public void Pose(Trail run, float slide, float lean, float idle, float time, float swim) { } }
    public sealed partial class Forest { public static Vector3 Point(float z, float x) => default; public static Quaternion Heading(float z) => default; public void Update(float d, bool dense = true) { } }
    public sealed class Pickups { public void Draw(Trail r) { } }
    public sealed class Rides { public void Draw(Trail r, Transform t) { } }
    public sealed class Monsoon { public float Wet { get; private set; } public void Restore() { } public void Draw(float d, float t, Camera c, bool u, bool w) { } }
    public sealed class Atmosphere { public Atmosphere(Camera c) { } public void Call() { } public void Hit() { } public void Draw(Trail r, bool a, bool b, bool c, float w, bool d, bool e, bool f, bool home = false) { } }
    public sealed class Wildlife { public void Reset() { } public void Draw(Trail r, Bengal c, float t, bool a, bool d) { } }
    public sealed class Herds { public void Reset() { } public void Draw(Trail r, Camera c, float t, bool a, int q) { } public void Dispose() { } }
    public sealed class Sunbeams { public void Draw(float d, Camera c, float w, int q, int z) { } }
}
