using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;
using MonsterMart.Game;

namespace MonsterMart.Preview
{
    internal sealed class ViewerHost : IPreviewHost, IAudioHost
    {
        private readonly Dictionary<string, byte[]> m_Res = new Dictionary<string, byte[]>();

        public ViewerHost(string roots, IGfx g)
        {
            Gfx = g;
            // Несколько папок через «;»: файлы из следующих заменяют одноимённые из предыдущих.
            foreach (string root in roots.Split(';'))
                foreach (string f in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
                    if (!f.EndsWith(".meta")) m_Res[Path.GetRelativePath(root, f).Replace('\\', '/')] = File.ReadAllBytes(f);
        }

        public IReadOnlyDictionary<string, byte[]> Resources => m_Res;
        public IGfx Gfx { get; }
        public IAudioHost Audio => this;
        public string PersistentPath => "/tmp";
        public SystemLanguage Language => SystemLanguage.Russian;
        public RuntimePlatform Platform => RuntimePlatform.LinuxPlayer;
        public void Log(LogType t, string m) => Console.WriteLine($"[{t}] {m}");
        public string LoadPrefs() => "";
        public void SavePrefs(string t) { }
        public void Haptic(int kind) { }
        public void OpenUrl(string u) { }
        public void Quit() { }
        public bool Online => false;
        public void Request(int id, string url) { }
        public int NoticeState => 0;
        public void NoticeAsk() { }
        public void Notice(double seconds, string title, string text) { }
        public bool CanShare => false;
        public void Share(int bar, string text) { }
        public int Play(string p, float v, float pi, bool l) => 0;
        public void Stop(int v) { }
        public void SetVolume(int v, float x) { }
        public void SetPitch(int v, float x) { }
        public bool IsPlaying(int v) => false;
        public float Length(string p) => 1f;
    }

    internal static class Viewer
    {
        /// <summary>Портрет: самый маленький квадрат от макушки вниз, в который фигура помещается по ширине.</summary>
        private static float Portrait(List<(ModelAsset asset, Transform at)> parts, Matrix4x4 v, float y0, float y1, ref float x0, ref float x1)
        {
            float full = y1 - y0;
            for (float f = 0.52f; f < 1f; f += 0.04f)
            {
                float low = y1 - full * f, a = 99, b = -99;
                foreach ((ModelAsset asset, Transform at) in parts)
                    foreach (ModelAsset.Part part in asset.Parts)
                        if (part.kind != MeshKind.Glow)
                            foreach (Vector3 q in part.vertices)
                            {
                                Vector3 c = v.MultiplyPoint3x4(at.TransformPoint(q));
                                if (c.y >= low) { a = Mathf.Min(a, c.x); b = Mathf.Max(b, c.x); }
                            }
                if (b - a > full * f * 1.04f) continue;
                float mid = (a + b) * 0.5f, side = full * f * 0.5f;
                x0 = mid - side; x1 = mid + side;
                return low;
            }
            return y0;
        }

        private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        // viewer <снимки через запятую или @файл> --out папка [--cell 256] [--res папка;папка]
        // Снимок: имя=модель[+модель…][;цвет экрана][;-кость…]:рысканье:тангаж:масштаб:сдвиг_по_y
        private static int Main(string[] a)
        {
            string[] specs = a[0].StartsWith("@") ? File.ReadAllLines(a[0].Substring(1)) : a[0].Split(',');
            string dir = "view", root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../UnityProject/Assets/MonsterMart/Resources"));
            int cell = 256;
            for (int i = 1; i < a.Length; i++)
                switch (a[i])
                {
                    case "--out": dir = a[++i]; break;
                    case "--cell": cell = int.Parse(a[++i]); break;
                    case "--res": root = a[++i]; break;
                }
            Directory.CreateDirectory(dir);
            var gfx = new GlesGfx(64, 64);
            PreviewEngine.Start(new ViewerHost(root, gfx), new Assembly[0], 64, 64, 160, new Rect(0, 0, 64, 64));
            var light = new WorldLighting { fogStart = 9999, fogEnd = 10000, sky = new Color(0.82f, 0.80f, 0.98f), ground = new Color(0.50f, 0.42f, 0.66f), key = new Color(0.62f, 0.58f, 0.52f) };
            var cam = new GameObject("cam").AddComponent<Camera>();
            cam.orthographic = true; cam.nearClipPlane = 0.1f; cam.farClipPlane = 60; cam.backgroundColor = new Color(0, 0, 0, 0);
            var rt = new RenderTexture(cell * 2, cell * 2, 24);
            cam.targetTexture = rt; cam.aspect = 1;
            foreach (string spec in specs)
            {
                if (spec.Trim().Length == 0) continue;
                int eq = spec.IndexOf('=');
                string[] p = spec.Substring(eq + 1).Split(':');
                string file = Path.Combine(dir, spec.Substring(0, eq) + ".png");
                float yaw = p.Length > 1 ? F(p[1]) : 200, pitch = p.Length > 2 ? F(p[2]) : 12, zoom = p.Length > 3 && p[3] != "p" ? F(p[3]) : 1, dy = p.Length > 4 ? F(p[4]) : 0;
                var holder = new GameObject("h").transform;
                holder.rotation = Quaternion.Euler(0, yaw, 0);
                string[] what = p[0].Split(';');
                var parts = new List<(ModelAsset asset, Transform at)>();
                Vector3 centre = Vector3.zero;
                foreach (string n in what[0].Split('+'))
                {
                    ModelAsset asset = ModelLibrary.Get(n);
                    ModelInstance m = ModelLibrary.Spawn(n, holder);
                    if (parts.Count == 0) centre = asset.Bounds.center;
                    m.Transform.localPosition = -centre;
                    string bare = n.Split(ModelLibrary.Marks)[0];
                    PixelFace.Show(m, bare == "byte" || bare == "i_hero" ? FaceFrame.Happy : bare.StartsWith("checkout") || bare == "i_register" ? FaceFrame.RegisterSale : FaceFrame.RobotHappy);
                    for (int k = 1; k < what.Length; k++)
                    {
                        if (what[k].StartsWith("-")) { Transform b = m.Bone(what[k].Substring(1)); if (b != null) b.localScale = Vector3.one * 0.0001f; }
                        else m.SetColor(MeshKind.Screen, Materials.Tint, UiTheme.Parse("#" + what[k]));
                    }
                    parts.Add((asset, m.Transform));
                }
                Quaternion look = Quaternion.Euler(pitch, 0, 0);
                cam.transform.rotation = look; cam.transform.position = look * Vector3.back * 30f;
                // Подбираем масштаб по реальной проекции вершин.
                Matrix4x4 v = cam.worldToCameraMatrix;
                float x0 = 99, x1 = -99, y0 = 99, y1 = -99;
                foreach ((ModelAsset asset, Transform at) in parts)
                    foreach (ModelAsset.Part part in asset.Parts)
                        if (part.kind != MeshKind.Glow)
                            foreach (Vector3 q in part.vertices)
                            {
                                Vector3 c = v.MultiplyPoint3x4(at.TransformPoint(q));
                                x0 = Mathf.Min(x0, c.x); x1 = Mathf.Max(x1, c.x); y0 = Mathf.Min(y0, c.y); y1 = Mathf.Max(y1, c.y);
                            }
                if (p.Length > 3 && p[3] == "p") y0 = Portrait(parts, v, y0, y1, ref x0, ref x1);
                float half = Mathf.Max(x1 - x0, y1 - y0) * 0.5f;
                cam.orthographicSize = half / (0.94f * zoom);
                cam.transform.position += look * new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f + dy * half, 0);
                light.SetLight(0, new Vector3(-half * 2, half * 1.5f, -half * 3), half * 7, new Color(1f, 0.86f, 0.62f), 0.30f);
                light.SetLight(1, new Vector3(half * 2.4f, 0, -half), half * 5, new Color(0.62f, 0.42f, 1f), 0.45f);
                light.Apply(cam.transform.forward);
                cam.Render();
                gfx.SaveTarget(file, rt.PreviewTarget);
                UnityEngine.Object.DestroyImmediate(holder.gameObject);
            }
            Console.WriteLine($"{specs.Length} снимков");
            return 0;
        }
    }
}
