// Консольный стенд: запускает настоящий код игры, нажимает по сценарию и сохраняет снимки экрана.
//   dotnet run -- --size 1080x2340 --out /tmp/shots --script сценарий.txt [--data папка] [--lang ru] [--shrink 2]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace MonsterMart.Preview
{
    internal sealed class Host : IPreviewHost, IAudioHost
    {
        private readonly Dictionary<string, byte[]> m_Res = new Dictionary<string, byte[]>();
        public readonly Dictionary<string, int> Played = new Dictionary<string, int>();
        public readonly List<string> Problems = new List<string>();
        public Host(string root, IGfx gfx, string data, SystemLanguage lang) { Gfx = gfx; PersistentPath = data; Language = lang; foreach (string f in Directory.GetFiles(root, "*", SearchOption.AllDirectories)) if (!f.EndsWith(".meta")) m_Res[Path.GetRelativePath(root, f).Replace('\\', '/')] = File.ReadAllBytes(f); Voices = new Voices(m_Res); }
        public IReadOnlyDictionary<string, byte[]> Resources => m_Res;
        public IGfx Gfx { get; }
        public IAudioHost Audio => this;
        public string PersistentPath { get; }
        public SystemLanguage Language { get; }
        public RuntimePlatform Platform => RuntimePlatform.Android;
        public bool Quiet;
        public void Log(LogType t, string m) { if (t != LogType.Log) Problems.Add(t + ": " + m); if (!Quiet || t != LogType.Log) Console.WriteLine($"[{t}] {m}"); }
        private string Prefs => Path.Combine(PersistentPath, "prefs.txt");
        public string LoadPrefs() => File.Exists(Prefs) ? File.ReadAllText(Prefs) : "";
        public void SavePrefs(string t) => File.WriteAllText(Prefs, t);
        public void Haptic(int kind) { }
        public void OpenUrl(string u) => Console.WriteLine("open " + u);
        public void Quit() => Console.WriteLine("quit");
        /// <summary>Проверка связи на стенде: сеть включает команда net.</summary>
        public bool Online { get; set; }
        public double ServerTime;
        public void Request(int id, string url) => PreviewEngine.Respond(id, ServerTime > 0 ? 204 : 0, ServerTime);
        public int NoticeState { get; private set; } = 1;
        public void NoticeAsk() { NoticeState = 2; Console.WriteLine("notice ask"); }
        public void Notice(double seconds, string title, string text) { if (seconds > 0) Console.WriteLine($"notice in {seconds:0} s: {title} {text}"); }
        public bool CanShare => true;
        /// <summary>Просьба поделиться снимком: стенд сохраняет то, что ушло бы в другое приложение.</summary>
        public int ShareBar = -1;
        public void Share(int bar, string text) { ShareBar = bar; Console.WriteLine($"share ({bar}): {text}"); }
        public readonly Voices Voices;
        public int Play(string p, float v, float pitch, bool loop) { Played.TryGetValue(p, out int n); Played[p] = n + 1; return Voices.Play(p, v, pitch, loop); }
        public void Stop(int v) => Voices.Stop(v);
        public void SetVolume(int v, float x) => Voices.Volume(v, x);
        public void SetPitch(int v, float x) => Voices.Pitch(v, x);
        public bool IsPlaying(int v) => Voices.On(v);
        public float Length(string p) => Voices.Length(p);
    }

    /// <summary>Какие типы чаще всего выделяются в куче: помогает искать мусор, создаваемый каждый кадр.</summary>
    internal sealed class AllocationWatch : System.Diagnostics.Tracing.EventListener
    {
        private readonly Dictionary<string, int> _types = new Dictionary<string, int>();
        protected override void OnEventSourceCreated(System.Diagnostics.Tracing.EventSource source) { if (source.Name == "Microsoft-Windows-DotNETRuntime") EnableEvents(source, System.Diagnostics.Tracing.EventLevel.Verbose, (System.Diagnostics.Tracing.EventKeywords)1); }
        protected override void OnEventWritten(System.Diagnostics.Tracing.EventWrittenEventArgs e)
        {
            if (_types == null || e.EventName == null || !e.EventName.StartsWith("GCAllocationTick")) return;
            int at = e.PayloadNames.IndexOf("TypeName"); if (at < 0) return;
            string t = (string)e.Payload[at]; lock (_types) { _types.TryGetValue(t, out int n); _types[t] = n + 1; }
        }
        public void Print() { lock (_types) foreach (var p in System.Linq.Enumerable.Take(System.Linq.Enumerable.OrderByDescending(_types, x => x.Value), 14)) Console.WriteLine($"  {p.Value,5} × ~100 КБ  {p.Key}"); }
    }

    internal static class Program
    {
        private static Host s_Host; private static GlesGfx s_Gfx; private static int s_W = 1080, s_H = 2340, s_Shrink = 2; private static string s_Out = "."; private static float s_Dt = 1f / 30f; private static long s_Frames; private static double s_WorstMs, s_SumMs; private static bool s_Failed; private static long s_Bytes, s_ByteFrames;

        private static int Main(string[] a)
        {
            string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../UnityProject/Assets/MonsterMart/Resources")), script = null, data = null; var lang = SystemLanguage.English; string chosen = null; float safeTop = 90, safeBottom = 48;
            var lines = new List<string>(); bool quiet = true;
            for (int i = 0; i < a.Length; i++)
                switch (a[i])
                {
                    case "--size": { string[] s = a[++i].Split('x'); s_W = int.Parse(s[0]); s_H = int.Parse(s[1]); break; }
                    case "--out": s_Out = a[++i]; break;
                    case "--script": script = a[++i]; break;
                    case "--do": lines.AddRange(a[++i].Split(';')); break;
                    case "--data": data = a[++i]; break;
                    case "--res": root = a[++i]; break;
                    case "--fps": s_Dt = 1f / float.Parse(a[++i], CultureInfo.InvariantCulture); break;
                    case "--shrink": s_Shrink = int.Parse(a[++i]); break;
                    case "--safe": { string[] s = a[++i].Split(','); safeTop = float.Parse(s[0]); safeBottom = float.Parse(s[1]); break; }
                    case "--verbose": quiet = false; break;
                    case "--phone": lang = a[++i] switch { "ru" => SystemLanguage.Russian, "cs" => SystemLanguage.Czech, "de" => SystemLanguage.German, _ => SystemLanguage.English }; break; // язык телефона
                    case "--lang": chosen = a[++i]; break; // язык, который выбрал игрок; без ключа — английский
                }
            Directory.CreateDirectory(s_Out); bool temp = data == null; if (temp) data = Path.Combine(Path.GetTempPath(), "mm-stand-" + Environment.ProcessId); Directory.CreateDirectory(data);
            s_Gfx = new GlesGfx(s_W, s_H); s_Host = new Host(root, s_Gfx, data, lang) { Quiet = quiet };
            if (chosen != null && s_Host.LoadPrefs().Length == 0) s_Host.SavePrefs("set.version=1\nset.language=" + chosen + "\n");
            if (script != null) lines.AddRange(File.ReadAllLines(script));
            var watch = Stopwatch.StartNew();
            PreviewEngine.Start(s_Host, new[] { typeof(MonsterMart.Game.GameManager).Assembly }, s_W, s_H, 420f * s_W / 1080f, new Rect(0, safeBottom, s_W, s_H - safeTop - safeBottom));
            foreach (string raw in lines) { string l = raw.Trim(); if (l.Length == 0 || l[0] == '#') continue; try { Execute(l.Split(' ', StringSplitOptions.RemoveEmptyEntries)); } catch (Exception e) { Fail(l + " → " + (e.InnerException ?? e)); } }
            Console.WriteLine($"Кадров: {s_Frames}, логика в среднем {s_SumMs / Math.Max(1, s_Frames):0.00} мс, худший кадр {s_WorstMs:0.0} мс; всего {watch.Elapsed.TotalSeconds:0.0} с; ошибок в журнале: {s_Host.Problems.Count}");
            if (temp) Directory.Delete(data, true); return s_Failed || PreviewEngine.ErrorCount > 0 ? 1 : 0;
        }
        internal static void Net(double time) { s_Host.Online = time > 0; s_Host.ServerTime = time; }
        internal static void Fail(string m) { s_Failed = true; Console.WriteLine("ОШИБКА СЦЕНАРИЯ: " + m); }

        internal static void Step(float seconds)
        {
            int n = Math.Max(1, (int)Math.Round(seconds / s_Dt)); var w = new Stopwatch();
            for (int i = 0; i < n; i++) { long before = GC.GetAllocatedBytesForCurrentThread(); w.Restart(); PreviewEngine.Frame(s_Dt); GameCommands.TickGallery(s_Dt); s_Bytes += GC.GetAllocatedBytesForCurrentThread() - before; s_ByteFrames++; double ms = w.Elapsed.TotalMilliseconds; if (s_Frames > 5) s_WorstMs = Math.Max(s_WorstMs, ms); s_SumMs += ms; s_Frames++; s_Host.Voices.Time += s_Dt; if (s_Rec != null) { PreviewEngine.Render(); s_Rec.Frame(s_Gfx.ReadMain()); } }
        }
        private static Recorder s_Rec;
        private static void Touch(int finger, int phase, float x, float y) { UnityEngine.Input.PreviewTouch(finger, phase, x, y); s_Rec?.Note($"touch {finger} {phase} {Voices.N(x / s_W)} {Voices.N(1f - y / s_H)}"); }
        private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        public static void TapWorld(Vector3 at) { Vector3 p = Camera.main.WorldToScreenPoint(at); Tap(p.x, p.y); }
        private static void Tap(float x, float y, float hold = 0f) { Touch(0, 0, x, y); Step(Math.Max(s_Dt * 2, hold)); Touch(0, 2, x, y); Step(s_Dt * 2); }

        private static void Execute(string[] c)
        {
            switch (c[0])
            {
                case "run": Step(F(c[1])); break;
                case "shot": PreviewEngine.Render(); s_Gfx.SaveMain(Path.Combine(s_Out, c[1] + ".png"), c.Length > 2 ? int.Parse(c[2]) : s_Shrink); Console.WriteLine($"снимок {c[1]}: вызовов отрисовки {PreviewEngine.DrawCalls}, треугольников {PreviewEngine.Triangles}"); break;
                case "rec": s_Rec?.Dispose(); s_Rec = new Recorder(Path.Combine(s_Out, c[1]), s_W, s_H, s_Dt, s_Host.Voices); break; // запись ролика: кадры и список звуков
                case "cut": s_Rec?.Dispose(); s_Rec = null; break;
                case "beat": { int to = (int)Math.Round(F(c[1]) * 60f / 128f / s_Dt); if (s_Rec == null) Fail("beat работает только во время записи"); while (s_Rec != null && s_Rec.Frames < to) Step(s_Dt); break; } // до удара музыки ролика: 128 в минуту
                case "shared": // снимок, которым игрок решил поделиться
                    if (s_Host.ShareBar < 0) { Fail("игра не просила поделиться снимком"); break; }
                    PreviewEngine.Render(); s_Gfx.SaveMain(Path.Combine(s_Out, c[1] + ".png"), s_Shrink, s_Host.ShareBar); s_Host.ShareBar = -1; PreviewEngine.Shared(c.Length > 2 ? int.Parse(c[2]) : 0); break;
                case "tap": Tap(F(c[1]) * s_W, (1f - F(c[2])) * s_H); break;
                case "click": { Vector2 p = Find(c[1]); Tap(p.x, p.y); break; }
                case "hold": { Vector2 p = Find(c[1]); Tap(p.x, p.y, F(c[2])); break; }
                case "spam": { Vector2 p = Find(c[1]); int n = int.Parse(c[2]); for (int i = 0; i < n; i++) { Touch(0, 0, p.x, p.y); Step(s_Dt); Touch(0, 2, p.x, p.y); Step(s_Dt * 2); } break; }
                case "world": { Vector3 p = Camera.main.WorldToScreenPoint(new Vector3(F(c[1]), F(c[2]), F(c[3]))); Tap(p.x, p.y, c.Length > 4 ? F(c[4]) : 0f); break; }
                case "drag":
                    {
                        float x0 = F(c[1]) * s_W, y0 = (1 - F(c[2])) * s_H, x1 = F(c[3]) * s_W, y1 = (1 - F(c[4])) * s_H; int n = Math.Max(2, (int)(F(c[5]) / s_Dt)); Touch(0, 0, x0, y0); Step(s_Dt);
                        for (int i = 1; i <= n; i++) { float t = (float)i / n; Touch(0, 1, x0 + (x1 - x0) * t, y0 + (y1 - y0) * t); Step(s_Dt); }
                        Touch(0, 2, x1, y1); Step(s_Dt); break;
                    }
                case "pinch":
                    {
                        float a = F(c[1]) * s_W, b = F(c[2]) * s_W, cx = s_W / 2f, cy = s_H / 2f; int n = 12; for (int i = 0; i <= n; i++) { float r = (a + (b - a) * i / n) / 2; Touch(0, i == 0 ? 0 : 1, cx - r, cy); Touch(1, i == 0 ? 0 : 1, cx + r, cy); Step(s_Dt); }
                        Touch(0, 2, cx - b / 2, cy); Touch(1, 2, cx + b / 2, cy); Step(s_Dt); break;
                    }
                case "memory": Console.WriteLine($"  выделено памяти за кадр в среднем {s_Bytes / Math.Max(1, s_ByteFrames)} байт ({s_ByteFrames} кадров), всего занято {GC.GetTotalMemory(true) / 1048576} МБ, объектов {PreviewEngine.ObjectCount}"); s_Bytes = s_ByteFrames = 0; break;
                case "alloc": using (var l = new AllocationWatch()) { Step(F(c[1])); System.Threading.Thread.Sleep(300); l.Print(); } break;
                case "back": UnityEngine.Input.PreviewKey(KeyCode.Escape, true); Step(s_Dt); UnityEngine.Input.PreviewKey(KeyCode.Escape, false); break;
                case "pause": PreviewEngine.Pause(true); break;
                case "resume": PreviewEngine.Pause(false); break;
                case "size": s_W = int.Parse(c[1]); s_H = int.Parse(c[2]); PreviewEngine.Resize(s_W, s_H, 420f, new Rect(0, 48, s_W, s_H - 138)); break;
                case "exists": if (FindObject(c[1]) == null) Fail("нет объекта " + c[1]); break;
                case "missing": if (FindObject(c[1]) != null) Fail("объект не должен быть виден: " + c[1]); break;
                case "dump": foreach (GameObject g in default(UnityEngine.SceneManagement.Scene).GetRootGameObjects()) Dump(g.transform, 0, c.Length > 1 ? int.Parse(c[1]) : 6); break;
                case "sounds": foreach (var p in s_Host.Played) Console.WriteLine($"  звук {p.Key}: {p.Value}"); break;
                case "echo": Console.WriteLine(string.Join(' ', c, 1, c.Length - 1)); break;
                default: GameCommands.Run(c); break;
            }
        }
        private static void Dump(Transform t, int d, int max) { if (d > max || !t.gameObject.activeInHierarchy) return; Console.WriteLine(new string(' ', d * 2) + t.name + (t is RectTransform r ? $"  [{r.rect.width:0}x{r.rect.height:0} @ {r.position.x:0},{r.position.y:0}]" : $"  ({t.position.x:0.0},{t.position.y:0.0},{t.position.z:0.0})")); foreach (Transform c in t) Dump(c, d + 1, max); }
        internal static Transform FindObject(string path)
        {
            string[] parts = path.Split('/'); Transform best = null;
            void Walk(Transform t) { if (best != null || !t.gameObject.activeInHierarchy) return; if (t.name == parts[^1]) { Transform k = t; int i = parts.Length - 1; while (i > 0 && k != null) { k = k.parent; while (k != null && k.name != parts[i - 1]) k = k.parent; i--; } if (k != null) { best = t; return; } } foreach (Transform c in t) Walk(c); }
            foreach (GameObject g in default(UnityEngine.SceneManagement.Scene).GetRootGameObjects()) Walk(g.transform); return best;
        }
        internal static bool Visible(string path) => FindObject(path) != null;
        /// <summary>Виден и помещается на экране: до остального живой игрок дотянется, только сдвинув камеру.</summary>
        internal static bool Reachable(string path) { try { return Visible(path) && Find(path).x >= 0; } catch (Exception) { return false; } }
        internal static void Click(string path) { Vector2 p = Find(path); Tap(p.x, p.y); }
        private static Vector2 Find(string path)
        {
            Transform t = FindObject(path) ?? throw new Exception("не найден активный объект " + path);
            if (t is RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); var p = (Vector2)((c[0] + c[2]) * 0.5f); if (p.x < 0 || p.y < 0 || p.x > s_W || p.y > s_H) throw new Exception($"объект {path} за пределами экрана ({p.x:0},{p.y:0})"); return p; }
            return Camera.main.WorldToScreenPoint(t.position);
        }
    }
}
