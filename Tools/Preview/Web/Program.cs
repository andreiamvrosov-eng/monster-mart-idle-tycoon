// Игра в браузере и в приложении Android: загружает ресурсы, передаёт касания, звук и сохранение. Тестовых команд здесь нет.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using UnityEngine;

namespace MonsterMart.Preview
{
    [SupportedOSPlatform("browser")]
    internal sealed partial class WebHost : IPreviewHost, IAudioHost
    {
        [JSImport("audio.play", "mm")] private static partial int JsPlay(string path, float volume, float pitch, bool loop);
        [JSImport("audio.stop", "mm")] private static partial void JsStop(int voice);
        [JSImport("audio.volume", "mm")] private static partial void JsVolume(int voice, float volume);
        [JSImport("audio.pitch", "mm")] private static partial void JsPitch(int voice, float pitch);
        [JSImport("audio.playing", "mm")] private static partial bool JsPlaying(int voice);
        [JSImport("audio.length", "mm")] private static partial float JsLength(string path);
        [JSImport("store.get", "mm")] internal static partial string StoreGet(string key);
        [JSImport("store.set", "mm")] internal static partial void StoreSet(string key, string text);
        [JSImport("store.remove", "mm")] internal static partial void StoreRemove(string key);
        [JSImport("store.names", "mm")] internal static partial string StoreNames();
        [JSImport("sys.log", "mm")] private static partial void JsLog(int type, string text);
        [JSImport("sys.haptic", "mm")] private static partial void JsHaptic(int kind);
        [JSImport("sys.quit", "mm")] private static partial void JsQuit();
        [JSImport("sys.quality", "mm")] internal static partial void JsQuality(bool low);
        [JSImport("sys.online", "mm")] private static partial bool JsOnline();
        [JSImport("sys.time", "mm")] private static partial void JsTime(int id);
        [JSImport("sys.noticeState", "mm")] private static partial int JsNoticeState();
        [JSImport("sys.noticeAsk", "mm")] private static partial void JsNoticeAsk();
        [JSImport("sys.notice", "mm")] private static partial void JsNotice(double seconds, string title, string text);
        [JSImport("sys.canShare", "mm")] private static partial bool JsCanShare();
        [JSImport("sys.share", "mm")] private static partial void JsShare(int bar, string text);
        private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>();
        public WebHost(string data, SystemLanguage language) { PersistentPath = data; Language = language; }
        public void Add(string path, byte[] data) => _files[path] = data;

        public IReadOnlyDictionary<string, byte[]> Resources => _files;
        public IGfx Gfx { get; } = new WebGfx();
        public IAudioHost Audio => this;
        public string PersistentPath { get; }
        public SystemLanguage Language { get; set; }
        public RuntimePlatform Platform => RuntimePlatform.Android;
        public void Log(LogType type, string message) => JsLog((int)type, message);
        public string LoadPrefs() => StoreGet("prefs") ?? "";
        public void SavePrefs(string text) => StoreSet("prefs", text);
        public void Haptic(int kind) => JsHaptic(kind);
        public void OpenUrl(string url) { }
        public void Quit() { Program.StoreFiles(); JsQuit(); }
        public bool Online => JsOnline();
        /// <summary>Игра спрашивает только время сервера, поэтому страница сама выбирает, у кого его узнать.</summary>
        public void Request(int id, string url) => JsTime(id);
        public int NoticeState => JsNoticeState();
        public void NoticeAsk() => JsNoticeAsk();
        public void Notice(double seconds, string title, string text) => JsNotice(seconds, title, text);
        public bool CanShare => JsCanShare();
        public void Share(int bar, string text) => JsShare(bar, text);
        public int Play(string path, float volume, float pitch, bool loop) => JsPlay(path, volume, pitch, loop);
        public void Stop(int voice) => JsStop(voice);
        public void SetVolume(int voice, float volume) => JsVolume(voice, volume);
        public void SetPitch(int voice, float pitch) => JsPitch(voice, pitch);
        public bool IsPlaying(int voice) => JsPlaying(voice);
        public float Length(string path) => JsLength(path);
    }

    [SupportedOSPlatform("browser")]
    public static partial class Program
    {
        private const string Data = "/monster-mart", FileKey = "file:";
        private static readonly WebHost s_Host = new WebHost(Data, SystemLanguage.English);
        private static readonly Dictionary<string, long> s_Stamps = new Dictionary<string, long>();
        private static float s_Wait; private static int s_Frames; private static bool s_Low;

        private static void Main() { }

        [JSExport] internal static void AddFile(string path, [JSMarshalAs<JSType.Array<JSType.Number>>] byte[] data) => s_Host.Add(path, data);

        [JSExport]
        internal static void Start(string version, string language, int memoryMb, int cores, int width, int height, int left, int top, int right, int bottom)
        {
            s_Host.Language = language.StartsWith("ru") ? SystemLanguage.Russian : language.StartsWith("cs") ? SystemLanguage.Czech : SystemLanguage.English;
            PreviewDevice.Version = version; PreviewDevice.Memory = memoryMb; PreviewDevice.Cores = cores;
            RestoreFiles();
            PreviewEngine.Start(s_Host, new[] { typeof(MonsterMart.Game.GameManager).Assembly }, width, height, Dpi(width), Safe(width, height, left, top, right, bottom));
        }

        [JSExport] internal static void Resize(int width, int height, int left, int top, int right, int bottom) => PreviewEngine.Resize(width, height, Dpi(width), Safe(width, height, left, top, right, bottom));
        /// <summary>Часть экрана без выреза камеры и системных полос. Отсчёт снизу, как в Unity.</summary>
        private static Rect Safe(int width, int height, int left, int top, int right, int bottom) => new Rect(left, bottom, width - left - right, height - top - bottom);
        private static float Dpi(int width) => 420f * width / 1080f;

        [JSExport]
        internal static void Frame(double seconds)
        {
            s_Wait += (float)Math.Min(seconds, 0.1); int limit = Application.targetFrameRate;
            if (limit > 0 && s_Wait < 1f / limit - 0.004f) return;
            float dt = s_Wait; s_Wait = 0f;
            PreviewEngine.Frame(dt); PreviewEngine.Render();
            bool low = QualitySettings.antiAliasing == 0; if (low != s_Low) { s_Low = low; WebHost.JsQuality(low); }
            if (++s_Frames % 60 == 0) StoreFiles();
        }

        [JSExport] internal static void Touch(int finger, int phase, float x, float y) => UnityEngine.Input.PreviewTouch(finger, phase, x, y);
        [JSExport] internal static void Wheel(float amount, float x, float y) => UnityEngine.Input.PreviewScroll(amount, x, y);
        [JSExport] internal static void Back(bool down) => UnityEngine.Input.PreviewKey(KeyCode.Escape, down);
        [JSExport] internal static void Pause(bool paused) { PreviewEngine.Pause(paused); if (paused) StoreFiles(); }
        [JSExport] internal static void Time(int id, int code, double unixSeconds) => PreviewEngine.Respond(id, code, unixSeconds);
        [JSExport] internal static void Shared(int code) => PreviewEngine.Shared(code);
        [JSExport] internal static string Stats() => $"{PreviewEngine.DrawCalls};{PreviewEngine.Triangles};{PreviewEngine.ErrorCount};{PreviewEngine.ObjectCount};{GC.GetTotalMemory(false) / 1048576}";

        // Файлы сохранения живут в памяти страницы, поэтому их копия всегда лежит в хранилище браузера или на диске телефона.
        private static void RestoreFiles()
        {
            Directory.CreateDirectory(Data);
            foreach (string name in WebHost.StoreNames().Split('\n'))
            {
                if (!name.StartsWith(FileKey, StringComparison.Ordinal)) continue;
                string path = Path.Combine(Data, name.Substring(FileKey.Length)); Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, WebHost.StoreGet(name)); s_Stamps[path] = File.GetLastWriteTimeUtc(path).Ticks;
            }
        }
        internal static void StoreFiles()
        {
            string[] files = Directory.GetFiles(Data, "*", SearchOption.AllDirectories);
            foreach (string path in files)
            {
                long stamp = File.GetLastWriteTimeUtc(path).Ticks; if (s_Stamps.TryGetValue(path, out long old) && old == stamp) continue;
                s_Stamps[path] = stamp; WebHost.StoreSet(Key(path), File.ReadAllText(path));
            }
            if (files.Length == s_Stamps.Count) return;
            foreach (string path in new List<string>(s_Stamps.Keys)) if (!File.Exists(path)) { s_Stamps.Remove(path); WebHost.StoreRemove(Key(path)); }
        }
        private static string Key(string path) => FileKey + path.Substring(Data.Length + 1);
    }
}
