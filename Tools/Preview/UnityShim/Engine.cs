// Цикл кадра, время, экран, ввод, ресурсы и прочие службы движка на стенде.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;

namespace UnityEngine
{
    /// <summary>То, что стенд получает от хоста (консольного или браузерного).</summary>
    public interface IPreviewHost
    {
        /// <summary>Список ресурсов: относительный путь без папки Resources, с расширением → содержимое.</summary>
        IReadOnlyDictionary<string, byte[]> Resources { get; }
        IGfx Gfx { get; }
        IAudioHost Audio { get; }
        string PersistentPath { get; }
        SystemLanguage Language { get; }
        RuntimePlatform Platform { get; }
        void Log(LogType type, string message);
        string LoadPrefs();
        void SavePrefs(string text);
        /// <summary>Короткий отклик на касание: 3 — лёгкий, 1 — заметный, 0 — сильный (как в Android).</summary>
        void Haptic(int kind);
        void OpenUrl(string url);
        void Quit();
        /// <summary>Есть ли у телефона сеть. Интернет при этом может и не работать.</summary>
        bool Online { get; }
        /// <summary>Отправить короткий запрос. Ответ приходит в PreviewEngine.Respond.</summary>
        void Request(int id, string url);
        int NoticeState { get; }
        void NoticeAsk();
        void Notice(double seconds, string title, string text);
        /// <summary>Умеет ли устройство отдать картинку другому приложению.</summary>
        bool CanShare { get; }
        /// <summary>Снять следующий кадр выше нижней полосы (высота в точках) и предложить отправить. Ответ приходит в PreviewEngine.Shared.</summary>
        void Share(int bar, string text);
    }
    public interface IAudioHost
    {
        int Play(string resourcePath, float volume, float pitch, bool loop);
        void Stop(int voice);
        void SetVolume(int voice, float volume);
        void SetPitch(int voice, float pitch);
        bool IsPlaying(int voice);
        float Length(string resourcePath);
    }

    public static class PreviewEngine
    {
        internal static IPreviewHost Host;
        public static void Start(IPreviewHost host, Assembly[] gameAssemblies, int width, int height, float dpi, Rect safeArea)
        {
            Host = host; Screen.Set(width, height, dpi, safeArea);
            PlayerPrefs.LoadAll(host.LoadPrefs());
            Resources.Clear(); PlayerLoop.Boot(gameAssemblies);
        }
        public static void Resize(int width, int height, float dpi, Rect safeArea) => Screen.Set(width, height, dpi, safeArea);
        public static void Frame(float deltaTime) { PlayerLoop.Tick(deltaTime); }
        public static void Render() { FrameRenderer.Render(); }
        public static void Pause(bool paused) => PlayerLoop.Send(Message.OnApplicationPause, paused);
        public static void Focus(bool focused) => PlayerLoop.Send(Message.OnApplicationFocus, focused);
        /// <summary>Ответ на запрос: код (0 — связи нет) и время сервера в секундах с 1970 года.</summary>
        public static void Respond(int id, int code, double unixSeconds) => Networking.UnityWebRequest.Answer(id, code, unixSeconds);
        /// <summary>Чем закончилась отправка снимка: 0 — окно открыто, 1 — снимок сохранён, 2 — игрок передумал, 3 — не вышло.</summary>
        public static void Shared(int code) => PreviewDevice.EndShare(code);
        public static int DrawCalls => FrameRenderer.DrawCalls;
        public static int Triangles => FrameRenderer.Triangles;
        public static int ErrorCount => Debug.Errors;
        public static int ObjectCount => PlayerLoop.ObjectCount;
    }

    internal static class PlayerLoop
    {
        internal static readonly List<Transform> Roots = new List<Transform>();
        private static readonly List<MonoBehaviour> s_All = new List<MonoBehaviour>();
        private static readonly List<MonoBehaviour> s_Pending = new List<MonoBehaviour>();
        private static readonly List<MonoBehaviour> s_Active = new List<MonoBehaviour>();
        private static MonoBehaviour[] s_Snapshot = new MonoBehaviour[64];
        private static readonly List<(Object obj, float at)> s_Doomed = new List<(Object, float)>();
        private static bool s_Sorted = true, s_Reload;
        private static Assembly[] s_Game;

        internal static IEnumerable<T> All<T>(bool inactive) where T : Object
        {
            var l = new List<T>();
            void Walk(Transform t) { if (!inactive && !t.gameObject.activeInHierarchy) return; foreach (Component c in t.gameObject.m_Components) if (c is T k) l.Add(k); foreach (Transform c in t.m_Children) Walk(c); }
            foreach (Transform t in Roots.ToArray()) Walk(t);
            return l;
        }
        internal static void AddRoot(Transform t) => Roots.Add(t);
        internal static void RemoveRoot(Transform t) => Roots.Remove(t);
        internal static void ReplaceRoot(Transform a, Transform b) { int i = Roots.IndexOf(a); if (i >= 0) Roots[i] = b; else Roots.Add(b); }
        public static int ObjectCount => s_All.Count;
        internal static void Register(MonoBehaviour b) => s_All.Add(b);
        internal static void Unregister(Component c) { if (c is MonoBehaviour b) { s_All.Remove(b); s_Active.Remove(b); s_Pending.Remove(b); } FrameRenderer.Unregister(c); }
        internal static void Enable(MonoBehaviour b)
        {
            if (!b.m_Started) { if (!s_Pending.Contains(b)) s_Pending.Add(b); }
            MessageTable t = b.m_Table;
            if (t.Has(Message.Update) || t.Has(Message.LateUpdate) || t.Has(Message.FixedUpdate))
            {
                b.m_Update ??= t.Bind(b, Message.Update); b.m_LateUpdate ??= t.Bind(b, Message.LateUpdate); b.m_FixedUpdate ??= t.Bind(b, Message.FixedUpdate);
                if (!s_Active.Contains(b)) { s_Active.Add(b); s_Sorted = false; }
            }
        }
        internal static void Disable(MonoBehaviour b) => s_Active.Remove(b);
        internal static void ScheduleDestroy(Object o, float t) => s_Doomed.Add((o, Time.time + t));
        internal static void RequestReload() => s_Reload = true;

        internal static void Boot(Assembly[] game)
        {
            s_Game = game;
            foreach (RuntimeInitializeLoadType phase in new[] { RuntimeInitializeLoadType.SubsystemRegistration, RuntimeInitializeLoadType.AfterAssembliesLoaded, RuntimeInitializeLoadType.BeforeSplashScreen, RuntimeInitializeLoadType.BeforeSceneLoad, RuntimeInitializeLoadType.AfterSceneLoad })
            {
                foreach (Assembly a in game)
                    foreach (Type t in a.GetTypes())
                        foreach (MethodInfo m in t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                        {
                            var at = (RuntimeInitializeOnLoadMethodAttribute)Attribute.GetCustomAttribute(m, typeof(RuntimeInitializeOnLoadMethodAttribute));
                            if (at != null && at.loadType == phase) m.Invoke(null, null);
                        }
            }
        }

        internal static void Send(Message m, bool arg) { foreach (MonoBehaviour b in s_All.ToArray()) if (b.m_Awake && !b.m_Destroyed) b.m_Table.Call(b, m, arg); }

        internal static void Tick(float dt)
        {
            if (s_Reload) { s_Reload = false; foreach (Transform t in Roots.ToArray()) t.gameObject.DestroyNow(); Boot(s_Game); }
            Time.Advance(dt); Input.BeginFrame();
            StartPending();
            Run(0); Coroutines(Time.deltaTime); Run(1);
            for (int i = s_Doomed.Count - 1; i >= 0; i--)
            {
                if (i >= s_Doomed.Count || s_Doomed[i].at > Time.time) continue;
                Object o = s_Doomed[i].obj; s_Doomed.RemoveAt(i); if (o != null) o.DestroyNow();
            }
            Canvas.UpdateAll(); Input.EndFrame(); Time.frame++;
        }

        private static void StartPending()
        {
            for (int guard = 0; s_Pending.Count > 0 && guard < 20; guard++)
            {
                MonoBehaviour[] list = s_Pending.ToArray(); s_Pending.Clear();
                foreach (MonoBehaviour b in list) StartOne(b);
            }
        }
        private static void StartOne(MonoBehaviour b)
        {
            if (b.m_Destroyed || b.m_Started) return;
            if (!b.isActiveAndEnabled) return;
            b.m_Started = true; b.m_Table.Call(b, Message.Start);
        }
        private static void Run(int phase)
        {
            if (!s_Sorted) { Stable(s_Active); s_Sorted = true; }
            int n = s_Active.Count; if (s_Snapshot.Length < n) s_Snapshot = new MonoBehaviour[n * 2];
            s_Active.CopyTo(s_Snapshot);
            for (int i = 0; i < n; i++)
            {
                MonoBehaviour b = s_Snapshot[i]; s_Snapshot[i] = null; if (b.m_Destroyed || !b.m_Live) continue;
                Action a = phase == 0 ? b.m_Update : b.m_LateUpdate; if (a == null) continue;
                if (!b.m_Started) StartOne(b);
                try { a(); } catch (Exception e) { Debug.LogException(e, b); }
            }
        }
        private static void Stable(List<MonoBehaviour> l) { var c = new List<(MonoBehaviour b, int i)>(); for (int i = 0; i < l.Count; i++) c.Add((l[i], i)); c.Sort((x, y) => x.b.m_Table.order != y.b.m_Table.order ? x.b.m_Table.order.CompareTo(y.b.m_Table.order) : x.i.CompareTo(y.i)); for (int i = 0; i < l.Count; i++) l[i] = c[i].b; }
        private static void Coroutines(float dt)
        {
            for (int i = 0; i < s_All.Count; i++)
            {
                MonoBehaviour b = s_All[i]; if (b.m_Coroutines.Count == 0) continue;
                foreach (Coroutine c in b.m_Coroutines.ToArray()) { bool alive; try { alive = c.Step(dt); } catch (Exception e) { Debug.LogException(e, b); alive = false; } if (!alive) b.m_Coroutines.Remove(c); }
            }
        }
    }

    public static class Time
    {
        internal static int frame;
        private static float s_Scale = 1f;
        public static float time { get; private set; }
        public static double timeAsDouble => time;
        public static float unscaledTime { get; private set; }
        public static double unscaledTimeAsDouble => unscaledTime;
        public static float deltaTime { get; private set; }
        public static float unscaledDeltaTime { get; private set; }
        public static float smoothDeltaTime => deltaTime;
        public static float realtimeSinceStartup => unscaledTime;
        public static double realtimeSinceStartupAsDouble => unscaledTime;
        public static float timeSinceLevelLoad => time;
        public static float fixedDeltaTime { get; set; } = 0.02f;
        public static float maximumDeltaTime { get; set; } = 0.3333f;
        public static float timeScale { get => s_Scale; set => s_Scale = value; }
        public static int frameCount => frame;
        internal static void Advance(float dt) { unscaledDeltaTime = dt; unscaledTime += dt; deltaTime = Mathf.Min(dt, maximumDeltaTime) * s_Scale; time += deltaTime; }
    }

    public struct Resolution { public int width, height; }
    public static class Screen
    {
        public static int width { get; private set; } = 1080;
        public static int height { get; private set; } = 1920;
        public static float dpi { get; private set; } = 420;
        public static Rect safeArea { get; private set; } = new Rect(0, 0, 1080, 1920);
        public static ScreenOrientation orientation { get; set; } = ScreenOrientation.Portrait;
        public static int sleepTimeout { get; set; }
        public static bool fullScreen { get; set; }
        public static Resolution currentResolution => new Resolution { width = width, height = height };
        public static bool autorotateToPortrait { get; set; }
        public static bool autorotateToLandscapeLeft { get; set; }
        public static bool autorotateToLandscapeRight { get; set; }
        public static bool autorotateToPortraitUpsideDown { get; set; }
        internal static void Set(int w, int h, float d, Rect safe) { width = w; height = h; dpi = d; safeArea = safe; }
    }
    public static class SleepTimeout { public const int NeverSleep = -1, SystemSetting = -2; }

    public static class Application
    {
        public static string persistentDataPath => PreviewEngine.Host.PersistentPath;
        public static string dataPath => ".";
        public static string version => PreviewDevice.Version;
        public static string identifier => "com.novagames.monstermart.preview";
        public static string productName => "Monster Mart: Idle Tycoon";
        public static string companyName => "NOVA Games";
        public static string unityVersion => "6000.3 (стенд)";
        public static bool isPlaying => true;
        public static bool isEditor => false;
        public static bool isFocused => true;
        public static bool isMobilePlatform => PreviewEngine.Host.Platform == RuntimePlatform.Android;
        public static bool isBatchMode => false;
        public static RuntimePlatform platform => PreviewEngine.Host.Platform;
        public static SystemLanguage systemLanguage => PreviewEngine.Host.Language;
        public static int targetFrameRate { get; set; } = 60;
        public static bool runInBackground { get; set; }
        public static NetworkReachability internetReachability => PreviewEngine.Host.Online ? NetworkReachability.ReachableViaLocalAreaNetwork : NetworkReachability.NotReachable;
        public static event Action quitting;
        public static event Action lowMemory;
        public static event Action<bool> focusChanged;
        public static void Quit() { quitting?.Invoke(); PreviewEngine.Host.Quit(); }
        public static void OpenURL(string u) => PreviewEngine.Host.OpenUrl(u);
        internal static void Unused() { lowMemory?.Invoke(); focusChanged?.Invoke(true); }
    }

    public static class Debug
    {
        internal static int Errors;
        public static bool isDebugBuild => true;
        public static void Log(object m) => PreviewEngine.Host.Log(LogType.Log, "" + m);
        public static void Log(object m, Object c) => Log(m);
        public static void LogFormat(string f, params object[] a) => Log(string.Format(f, a));
        public static void LogWarning(object m) => PreviewEngine.Host.Log(LogType.Warning, "" + m);
        public static void LogWarning(object m, Object c) => LogWarning(m);
        public static void LogWarningFormat(string f, params object[] a) => LogWarning(string.Format(f, a));
        public static void LogError(object m) { Errors++; PreviewEngine.Host.Log(LogType.Error, "" + m); }
        public static void LogError(object m, Object c) => LogError(m);
        public static void LogErrorFormat(string f, params object[] a) => LogError(string.Format(f, a));
        public static void LogException(Exception e) { Errors++; PreviewEngine.Host.Log(LogType.Exception, e.ToString()); }
        public static void LogException(Exception e, Object c) { Errors++; PreviewEngine.Host.Log(LogType.Exception, (c is null ? "" : c.GetType().Name + ": ") + e); }
        public static void Assert(bool c) { if (!c) LogError("Assert"); }
        public static void Assert(bool c, object m) { if (!c) LogError(m); }
        public static void DrawLine(Vector3 a, Vector3 b, Color c) { }
    }

    public static class PlayerPrefs
    {
        private static readonly SortedDictionary<string, string> s_V = new SortedDictionary<string, string>(StringComparer.Ordinal);
        internal static void LoadAll(string t) { s_V.Clear(); if (string.IsNullOrEmpty(t)) return; foreach (string line in t.Split('\n')) { int i = line.IndexOf('='); if (i > 0) s_V[Uri.UnescapeDataString(line.Substring(0, i))] = Uri.UnescapeDataString(line.Substring(i + 1)); } }
        public static void Save() { var b = new StringBuilder(); foreach (var p in s_V) b.Append(Uri.EscapeDataString(p.Key)).Append('=').Append(Uri.EscapeDataString(p.Value)).Append('\n'); PreviewEngine.Host.SavePrefs(b.ToString()); }
        public static bool HasKey(string k) => s_V.ContainsKey(k);
        public static void DeleteKey(string k) => s_V.Remove(k);
        public static void DeleteAll() => s_V.Clear();
        public static string GetString(string k, string d = "") => s_V.TryGetValue(k, out string v) ? v : d;
        public static void SetString(string k, string v) => s_V[k] = v;
        public static int GetInt(string k, int d = 0) => s_V.TryGetValue(k, out string v) && int.TryParse(v, out int i) ? i : d;
        public static void SetInt(string k, int v) => s_V[k] = v.ToString(CultureInfo.InvariantCulture);
        public static float GetFloat(string k, float d = 0f) => s_V.TryGetValue(k, out string v) && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : d;
        public static void SetFloat(string k, float v) => s_V[k] = v.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>Что известно об устройстве и о сборке. Заполняет хост.</summary>
    public static class PreviewDevice
    {
        public static int Memory = 6000, Cores = 8;
        public static string Version = "0.5.1";
        public static void Haptic(int kind) => PreviewEngine.Host.Haptic(kind);
        /// <summary>Напоминания: 0 — здесь их нет, 1 — телефон пока не разрешает, 2 — можно.</summary>
        public static int NoticeState() => PreviewEngine.Host.NoticeState;
        public static void NoticeAsk() => PreviewEngine.Host.NoticeAsk();
        /// <summary>Напомнить через столько секунд; ноль — отменить.</summary>
        public static void Notice(double seconds, string title, string text) => PreviewEngine.Host.Notice(seconds, title, text);
        private static Action<int> s_Shared;
        public static bool CanShare => PreviewEngine.Host.CanShare;
        public static void Share(int bar, string text, Action<int> done) { s_Shared = done; PreviewEngine.Host.Share(bar, text); }
        internal static void EndShare(int code) { Action<int> done = s_Shared; s_Shared = null; done?.Invoke(code); }
    }
    public static class SystemInfo
    {
        public static int systemMemorySize => PreviewDevice.Memory;
        public static int graphicsMemorySize => 2000;
        public static int processorCount => PreviewDevice.Cores;
        public static int processorFrequency => 2400;
        public static string deviceModel => "Стенд предпросмотра";
        public static string operatingSystem => "Preview";
        public static string graphicsDeviceName => "OpenGL ES 3";
        public static int graphicsShaderLevel => 35;
        public static int maxTextureSize => 4096;
        public static bool supportsVibration => true;
        public static bool supportsInstancing => false;
        public static DeviceType deviceType => DeviceType.Handheld;
    }
    public enum DeviceType { Unknown, Handheld, Console, Desktop }

    public static class QualitySettings { public static int vSyncCount { get; set; } public static int antiAliasing { get; set; } = 4; public static ColorSpace activeColorSpace => ColorSpace.Gamma; public static int GetQualityLevel() => 0; public static void SetQualityLevel(int i, bool b) { } public static int globalTextureMipmapLimit { get; set; } public static float lodBias { get; set; } = 1f; public static SkinWeights skinWeights { get; set; } }
    public enum SkinWeights { None, OneBone = 1, TwoBones = 2, FourBones = 4 }
    public enum ColorSpace { Uninitialized = -1, Gamma, Linear }
    public static class GUIUtility { public static string systemCopyBuffer { get; set; } = ""; }
    public static class Cursor { public static bool visible { get; set; } public static CursorLockMode lockState { get; set; } }
    public enum CursorLockMode { None, Locked, Confined }
    public struct LayerMask { private int m; public int value { get => m; set => m = value; } public static implicit operator int(LayerMask l) => l.m; public static implicit operator LayerMask(int i) => new LayerMask { m = i }; public static int NameToLayer(string n) => n == "UI" ? 5 : 0; public static string LayerToName(int i) => i == 5 ? "UI" : "Default"; public static int GetMask(params string[] n) { int v = 0; foreach (string s in n) v |= 1 << NameToLayer(s); return v; } }
    public class Display { private static readonly Display s_Main = new Display(); public static Display[] displays => new[] { s_Main }; public static Display main => s_Main; public int systemWidth => Screen.width; public int systemHeight => Screen.height; public int renderingWidth => Screen.width; public int renderingHeight => Screen.height; public bool active => true; public static Vector3 RelativeMouseAt(Vector3 p) => new Vector3(p.x, p.y, 0f); public static int activeEditorGameViewTarget => 0; }

    public class TextAsset : Object { private readonly byte[] m_B; public TextAsset(byte[] b) { m_B = b; } public TextAsset(string s) { m_B = Encoding.UTF8.GetBytes(s); } public byte[] bytes => m_B; public string text { get { int o = m_B.Length >= 3 && m_B[0] == 0xEF && m_B[1] == 0xBB ? 3 : 0; return Encoding.UTF8.GetString(m_B, o, m_B.Length - o); } } }

    public static class Resources
    {
        private static readonly Dictionary<string, Object> s_Cache = new Dictionary<string, Object>();
        internal static void Clear() => s_Cache.Clear();
        private static readonly string[] s_Text = { ".txt", ".bytes", ".json" }, s_Img = { ".png", ".jpg" }, s_Audio = { ".wav", ".ogg", ".mp3" }, s_Shader = { ".shader" }, s_Font = { ".ttf", ".otf" };
        private static bool Find(string path, string[] ext, out string full, out byte[] data)
        {
            foreach (string e in ext) { full = path + e; if (PreviewEngine.Host.Resources.TryGetValue(full, out data)) return true; }
            full = null; data = null; return false;
        }
        public static T Load<T>(string path) where T : Object => (T)Load(path, typeof(T));
        public static Object Load(string path) => Load(path, typeof(TextAsset)) ?? Load(path, typeof(Texture2D));
        public static Object Load(string path, Type t)
        {
            string key = t.Name + ":" + path; if (s_Cache.TryGetValue(key, out Object o) && o != null) return o;
            byte[] d; string full; o = null;
            if (t == typeof(TextAsset)) { if (Find(path, s_Text, out full, out d)) o = new TextAsset(d); }
            else if (t == typeof(Texture2D) || t == typeof(Texture)) { if (Find(path, s_Img, out full, out d)) o = Texture2D.FromImage(d, path); }
            else if (t == typeof(Sprite)) { if (Load(path, typeof(Texture2D)) is Texture2D x) o = Sprite.Create(x, new Rect(0, 0, x.width, x.height), new Vector2(.5f, .5f)); }
            else if (t == typeof(AudioClip)) { if (Find(path, s_Audio, out full, out d)) o = new AudioClip(full); }
            else if (t == typeof(Shader)) { if (Find(path, s_Shader, out full, out d)) o = Shader.FromSource(Encoding.UTF8.GetString(d)); }
            if (!(o is null)) { int i = path.LastIndexOf('/'); if (!(o is Shader)) o.name = path.Substring(i + 1); s_Cache[key] = o; }
            return o;
        }
        public static T[] LoadAll<T>(string path) where T : Object
        {
            var names = new SortedSet<string>(StringComparer.Ordinal); string prefix = path.Length == 0 ? "" : path + "/";
            foreach (string k in PreviewEngine.Host.Resources.Keys) if (k.StartsWith(prefix, StringComparison.Ordinal)) names.Add(k.Substring(0, k.LastIndexOf('.')));
            var l = new List<T>(); foreach (string n in names) { T t = Load<T>(n); if (t != null) l.Add(t); }
            return l.ToArray();
        }
        public static T GetBuiltinResource<T>(string n) where T : Object => null;
        public static void UnloadAsset(Object o) { }
        public static AsyncOperation UnloadUnusedAssets() => new AsyncOperation();
    }

    // ---------- звук ----------
    public class AudioClip : Object { internal readonly string path; internal AudioClip(string p) { path = p; } public float length => PreviewEngine.Host.Audio.Length(path); public int samples => (int)(length * 44100); public int frequency => 44100; public bool LoadAudioData() => true; }
    public class AudioListener : Behaviour { public static float volume { get; set; } = 1f; public static bool pause { get; set; } }
    public class AudioSource : Behaviour
    {
        private int m_Voice = -1; private float m_Volume = 1f, m_Pitch = 1f;
        public AudioClip clip { get; set; }
        public bool loop { get; set; }
        public bool playOnAwake { get; set; }
        public bool mute { get; set; }
        public bool ignoreListenerPause { get; set; }
        public float spatialBlend { get; set; }
        public int priority { get; set; }
        public float panStereo { get; set; }
        public float volume { get => m_Volume; set { m_Volume = value; if (m_Voice >= 0) PreviewEngine.Host.Audio.SetVolume(m_Voice, value); } }
        public float pitch { get => m_Pitch; set { m_Pitch = value; if (m_Voice >= 0) PreviewEngine.Host.Audio.SetPitch(m_Voice, value); } }
        public bool isPlaying => m_Voice >= 0 && PreviewEngine.Host.Audio.IsPlaying(m_Voice);
        public float time { get; set; }
        public void Play() { Stop(); if (clip != null) m_Voice = PreviewEngine.Host.Audio.Play(clip.path, m_Volume, m_Pitch, loop); }
        public void PlayOneShot(AudioClip c) => PlayOneShot(c, 1f);
        public void PlayOneShot(AudioClip c, float v) { if (c != null) PreviewEngine.Host.Audio.Play(c.path, m_Volume * v, m_Pitch, false); }
        public void Stop() { if (m_Voice >= 0) PreviewEngine.Host.Audio.Stop(m_Voice); m_Voice = -1; }
        public void Pause() { if (m_Voice >= 0) PreviewEngine.Host.Audio.SetVolume(m_Voice, 0f); }
        public void UnPause() { if (m_Voice >= 0) PreviewEngine.Host.Audio.SetVolume(m_Voice, m_Volume); }
    }

    // ---------- ввод ----------
    public enum TouchPhase { Began, Moved, Stationary, Ended, Canceled }
    public enum TouchType { Direct, Indirect, Stylus }
    public struct Touch
    {
        public int fingerId { get; set; } public Vector2 position { get; set; } public Vector2 rawPosition { get; set; } public Vector2 deltaPosition { get; set; } public float deltaTime { get; set; } public int tapCount { get; set; } public TouchPhase phase { get; set; } public TouchType type { get; set; }
        public float pressure { get; set; } public float maximumPossiblePressure { get; set; } public float radius { get; set; } public float radiusVariance { get; set; } public float altitudeAngle { get; set; } public float azimuthAngle { get; set; }
    }
    public enum IMECompositionMode { Auto, On, Off }
    public static class Input
    {
        private sealed class Finger { public int id; public Vector2 pos, last; public TouchPhase phase; public bool fresh, released; }
        private static readonly List<Finger> s_F = new List<Finger>();
        private static readonly HashSet<KeyCode> s_Down = new HashSet<KeyCode>(), s_Held = new HashSet<KeyCode>(), s_NextDown = new HashSet<KeyCode>();
        private static Vector3 s_Mouse; private static bool s_MouseHeld, s_MouseDown, s_MouseUp, s_NextDownM, s_NextUpM; private static Vector2 s_Scroll, s_NextScroll;
        private static Touch[] s_Touches = new Touch[0];
        // --- вызывается хостом ---
        public static void PreviewTouch(int id, int phase, float x, float y)
        {
            Finger f = s_F.Find(k => k.id == id && !k.released);
            if (phase == 0) { s_F.RemoveAll(k => k.id == id); s_F.Add(new Finger { id = id, pos = new Vector2(x, y), last = new Vector2(x, y), phase = TouchPhase.Began, fresh = true }); }
            else if (f != null) { f.pos = new Vector2(x, y); if (phase == 2) f.released = true; }
        }
        public static void PreviewMouse(int phase, float x, float y) { s_Mouse = new Vector3(x, y, 0f); if (phase == 0) s_NextDownM = true; else if (phase == 2) s_NextUpM = true; }
        public static void PreviewScroll(float dy, float x, float y) { s_NextScroll.y += dy; s_Mouse = new Vector3(x, y, 0f); }
        public static void PreviewKey(KeyCode k, bool down) { if (down) { s_NextDown.Add(k); s_Held.Add(k); } else s_Held.Remove(k); }
        internal static void BeginFrame()
        {
            var l = new List<Touch>();
            foreach (Finger f in s_F)
            {
                TouchPhase p = f.fresh ? TouchPhase.Began : f.released ? TouchPhase.Ended : f.pos == f.last ? TouchPhase.Stationary : TouchPhase.Moved;
                l.Add(new Touch { fingerId = f.id, position = f.pos, rawPosition = f.pos, deltaPosition = f.pos - f.last, phase = p, tapCount = 1, deltaTime = Time.unscaledDeltaTime, pressure = 1, maximumPossiblePressure = 1 }); f.phase = p;
            }
            s_Touches = l.ToArray();
            s_MouseDown = s_NextDownM; if (s_NextDownM) s_MouseHeld = true; s_NextDownM = false;
            // Нажатие и отпускание в одном кадре разносим на два, чтобы клик не потерялся.
            if (s_NextUpM && !s_MouseDown) { s_MouseUp = true; s_MouseHeld = false; s_NextUpM = false; } else s_MouseUp = false;
            s_Scroll = s_NextScroll; s_NextScroll = Vector2.zero;
            s_Down.Clear(); foreach (KeyCode k in s_NextDown) s_Down.Add(k); s_NextDown.Clear();
        }
        internal static void EndFrame() { for (int i = s_F.Count - 1; i >= 0; i--) { Finger f = s_F[i]; f.last = f.pos; if (f.phase == TouchPhase.Ended) s_F.RemoveAt(i); f.fresh = false; } }
        public static int touchCount => s_Touches.Length;
        public static Touch[] touches => s_Touches;
        public static Touch GetTouch(int i) => s_Touches[i];
        public static bool touchSupported => true;
        public static bool multiTouchEnabled { get; set; } = true;
        public static bool mousePresent => true;
        public static bool simulateMouseWithTouches { get; set; }
        public static Vector3 mousePosition => s_Mouse;
        public static Vector2 mouseScrollDelta => s_Scroll;
        public static bool GetMouseButton(int b) => b == 0 && s_MouseHeld;
        public static bool GetMouseButtonDown(int b) => b == 0 && s_MouseDown;
        public static bool GetMouseButtonUp(int b) => b == 0 && s_MouseUp;
        public static bool GetKey(KeyCode k) => s_Held.Contains(k);
        public static bool GetKeyDown(KeyCode k) => s_Down.Contains(k);
        public static bool GetKeyUp(KeyCode k) => false;
        public static bool anyKeyDown => s_MouseDown || s_Down.Count > 0 || (s_Touches.Length > 0 && s_Touches[0].phase == TouchPhase.Began);
        public static float GetAxisRaw(string n) => 0f;
        public static float GetAxis(string n) => 0f;
        public static bool GetButtonDown(string n) => false;
        public static bool GetButton(string n) => false;
        public static string inputString => "";
        public static string compositionString => "";
        public static IMECompositionMode imeCompositionMode { get; set; }
        public static Vector2 compositionCursorPos { get; set; }
    }
    public enum KeyCode { None = 0, Backspace = 8, Tab = 9, Return = 13, Escape = 27, Space = 32, Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9, A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z, KeypadEnter = 271, UpArrow = 273, DownArrow, RightArrow, LeftArrow, Home = 278, End, LeftShift = 304, F1 = 282, F2, F3, Menu = 319 }
    [Flags] public enum EventModifiers { None = 0, Shift = 1, Control = 2, Alt = 4, Command = 8, FunctionKey = 64 }
    public enum EventType { MouseDown, MouseUp, KeyDown, KeyUp, ValidateCommand, ExecuteCommand, Ignore, Used }
    public class Event { public EventType rawType; public EventType type; public KeyCode keyCode; public char character; public EventModifiers modifiers; public string commandName; public static bool PopEvent(Event e) => false; public static Event current => null; }
}
