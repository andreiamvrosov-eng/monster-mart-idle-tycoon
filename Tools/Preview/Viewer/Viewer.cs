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
        public ViewerHost(string root, IGfx g) { Gfx = g; foreach (string f in Directory.GetFiles(root, "*", SearchOption.AllDirectories)) if (!f.EndsWith(".meta")) m_Res[Path.GetRelativePath(root, f).Replace('\\', '/')] = File.ReadAllBytes(f); }
        public IReadOnlyDictionary<string, byte[]> Resources => m_Res;
        public IGfx Gfx { get; }
        public IAudioHost Audio => this;
        public string PersistentPath => "/tmp";
        public SystemLanguage Language => SystemLanguage.Russian;
        public RuntimePlatform Platform => RuntimePlatform.LinuxPlayer;
        public void Log(LogType t, string m) => Console.WriteLine($"[{t}] {m}");
        public string LoadPrefs() => ""; public void SavePrefs(string t) { } public void Vibrate(int ms) { } public void OpenUrl(string u) { } public void Quit() { }
        public int Play(string p, float v, float pi, bool l) => 0; public void Stop(int v) { } public void SetVolume(int v, float x) { } public void SetPitch(int v, float x) { } public bool IsPlaying(int v) => false; public float Length(string p) => 1f;
    }

    internal static class Viewer
    {
        private static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        // viewer <модели через запятую> --out файл [--yaws 30,120,210] [--pitch 25] [--cell 420] [--zoom 1] [--icon] [--bg 171027]
        private static int Main(string[] a)
        {
            string[] names = a[0].Split(','); string outFile = "view.png"; float[] yaws = { 160, 215, 0 }; float pitch = 22, zoom = 1; int cell = 440; bool icon = false; string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../UnityProject/Assets/MonsterMart/Resources")); bool same = false; int cols = 0; bool ortho = true;
            for (int i = 1; i < a.Length; i++) switch (a[i]) { case "--out": outFile = a[++i]; break; case "--yaws": yaws = Array.ConvertAll(a[++i].Split(','), F); break; case "--pitch": pitch = F(a[++i]); break; case "--cell": cell = int.Parse(a[++i]); break; case "--zoom": zoom = F(a[++i]); break; case "--icon": icon = true; break; case "--same": same = true; break; case "--cols": cols = int.Parse(a[++i]); break; case "--res": root = a[++i]; break; }
            if (icon) { Icons(names, outFile, root, yaws[0], pitch, cell, zoom); return 0; }
            int total = names.Length * yaws.Length; if (cols == 0) cols = names.Length > 1 && yaws.Length > 1 ? yaws.Length : Math.Min(total, 6); int rows = (total + cols - 1) / cols;
            int W = cols * cell, H = rows * cell; var gfx = new GlesGfx(W, H); PreviewEngine.Start(new ViewerHost(root, gfx), new Assembly[0], W, H, 160, new Rect(0, 0, W, H));
            var light = new WorldLighting { fogStart = 9999, fogEnd = 10000 }; var cam = new GameObject("cam").AddComponent<Camera>(); cam.orthographic = true; cam.backgroundColor = new Color(0.20f, 0.15f, 0.31f); cam.nearClipPlane = 0.1f; cam.farClipPlane = 400; _ = ortho;
            Quaternion look = Quaternion.Euler(pitch, 0, 0); cam.transform.rotation = look; float biggest = 0; foreach (string n in names) biggest = Mathf.Max(biggest, ModelLibrary.Get(n).Bounds.size.magnitude);
            // Каждая модель стоит в своей клетке; масштаб подогнан, чтобы клетка была 1 условной единицей.
            cam.orthographicSize = rows * 0.5f; Vector3 right = Vector3.right, up = look * Vector3.up; cam.transform.position = look * Vector3.back * 100f;
            for (int k = 0; k < total; k++)
            {
                string n = names[k / yaws.Length]; float yaw = yaws[k % yaws.Length]; ModelAsset asset = ModelLibrary.Get(n); float size = same ? biggest : asset.Bounds.size.magnitude; float s = 0.92f / size * zoom;
                Vector3 centre = right * (k % cols + 0.5f - cols * 0.5f) + up * (rows * 0.5f - k / cols - 0.5f); var holder = new GameObject("h").transform; holder.position = centre; holder.rotation = Quaternion.Euler(0, yaw, 0); holder.localScale = new Vector3(s, s, s);
                ModelInstance m = ModelLibrary.Spawn(n, holder); Face(m, n); m.Transform.localPosition = -asset.Bounds.center; if (same) m.Transform.localPosition = new Vector3(-asset.Bounds.center.x, -biggest * 0.4f, -asset.Bounds.center.z);
                ModelAsset.Part lit = asset.Parts[0]; Console.WriteLine($"{n}: {asset.Bounds.size.x:0.00}×{asset.Bounds.size.y:0.00}×{asset.Bounds.size.z:0.00} м, {lit.triangles.Length / 3} т");
            }
            light.SetLight(0, new Vector3(-cols * 0.5f, rows * 0.5f, -1.5f), cols * 1.1f, new Color(1f, 0.8f, 0.5f), 0.35f); light.SetLight(1, new Vector3(cols * 0.5f, 0, -1f), cols * 0.9f, new Color(0.55f, 0.35f, 1f), 0.35f);
            light.Apply(cam.transform.forward); PreviewEngine.Frame(0.016f); light.Apply(cam.transform.forward); PreviewEngine.Render(); gfx.SaveMain(outFile, 1); Console.WriteLine("→ " + outFile); return 0;
        }

        private static void Face(ModelInstance m, string n) { PixelFace.Show(m, n == "byte" ? FaceFrame.Happy : n == "robot" ? FaceFrame.RobotHappy : FaceFrame.RegisterSale); }

        /// <summary>Иконки с прозрачным фоном: outFile — папка.</summary>
        private static void Icons(string[] names, string dir, string root, float yaw, float pitch, int cell, float zoom)
        {
            Directory.CreateDirectory(dir); var gfx = new GlesGfx(64, 64); PreviewEngine.Start(new ViewerHost(root, gfx), new Assembly[0], 64, 64, 160, new Rect(0, 0, 64, 64));
            var light = new WorldLighting { fogStart = 9999, fogEnd = 10000, sky = new Color(0.82f, 0.80f, 0.98f), ground = new Color(0.50f, 0.42f, 0.66f), key = new Color(0.62f, 0.58f, 0.52f) }; var cam = new GameObject("cam").AddComponent<Camera>(); cam.orthographic = true; cam.nearClipPlane = 0.1f; cam.farClipPlane = 60; cam.backgroundColor = new Color(0, 0, 0, 0);
            foreach (string spec in names)
            {
                // имя[:рысканье[:тангаж[:масштаб[:сдвиг по y[:добавка к имени файла]]]]]
                string[] p = spec.Split(':'); string n = p[0]; float y = p.Length > 1 ? F(p[1]) : yaw, t = p.Length > 2 ? F(p[2]) : pitch, z = (p.Length > 3 ? F(p[3]) : 1f) * zoom, dy = p.Length > 4 ? F(p[4]) : 0; var rt = new RenderTexture(cell * 2, cell * 2, 24); cam.targetTexture = rt; cam.aspect = 1;
                Quaternion look = Quaternion.Euler(t, 0, 0); cam.transform.rotation = look; cam.transform.position = look * Vector3.back * 30f; ModelAsset asset = ModelLibrary.Get(n); var holder = new GameObject("h").transform; holder.rotation = Quaternion.Euler(0, y, 0); ModelInstance m = ModelLibrary.Spawn(n, holder); Face(m, n); m.Transform.localPosition = -asset.Bounds.center;
                // Подбираем масштаб по реальной проекции вершин.
                Matrix4x4 v = cam.worldToCameraMatrix; float x0 = 9, x1 = -9, y0 = 9, y1 = -9; foreach (ModelAsset.Part part in asset.Parts) if (part.kind != MeshKind.Glow) foreach (Vector3 q in part.vertices) { Vector3 c = v.MultiplyPoint3x4(holder.TransformPoint(q - asset.Bounds.center)); x0 = Mathf.Min(x0, c.x); x1 = Mathf.Max(x1, c.x); y0 = Mathf.Min(y0, c.y); y1 = Mathf.Max(y1, c.y); }
                float half = Mathf.Max(x1 - x0, y1 - y0) * 0.5f; cam.orthographicSize = half / (0.94f * z); cam.transform.position += look * new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f + dy * half, 0);
                light.SetLight(0, new Vector3(-half * 2, half * 1.5f, -half * 3), half * 7, new Color(1f, 0.86f, 0.62f), 0.30f); light.SetLight(1, new Vector3(half * 2.4f, 0, -half), half * 5, new Color(0.62f, 0.42f, 1f), 0.45f); light.Apply(cam.transform.forward); cam.Render(); string file = Path.Combine(dir, n + (p.Length > 5 ? p[5] : "") + ".png"); gfx.SaveTarget(file, rt.target); UnityEngine.Object.DestroyImmediate(holder.gameObject); Console.WriteLine("→ " + file);
            }
        }
    }
}
