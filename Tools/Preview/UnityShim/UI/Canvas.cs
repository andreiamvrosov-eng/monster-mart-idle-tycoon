// Холсты: размер по экрану, сбор элементов в общие сетки и порядок отрисовки.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    [Flags] public enum AdditionalCanvasShaderChannels { None = 0, TexCoord1 = 1, TexCoord2 = 2, TexCoord3 = 4, Normal = 8, Tangent = 16 }

    public struct UIVertex
    {
        public Vector3 position; public Color32 color; public Vector4 uv0, uv1, uv2;
        public static UIVertex simpleVert = new UIVertex { color = new Color32(255, 255, 255, 255) };
    }

    /// <summary>Корневой холст поверх экрана. Все видимые элементы складываются в одну сетку и рисуются за один-два вызова.</summary>
    public sealed class Canvas : Behaviour
    {
        private struct Batch { public int from, count; public Material material; public Vector4 clip; public bool clipped; }
        private struct Entry { public CanvasRenderer renderer; public float alpha; public int clip; }

        private static readonly List<Canvas> s_All = new List<Canvas>();
        private static readonly List<Canvas> s_Sorted = new List<Canvas>();
        private static readonly List<Entry> s_Entries = new List<Entry>();
        private static readonly List<Vector4> s_Clips = new List<Vector4>();
        private static float[] s_Vertices = new float[4096];
        private static int[] s_Indices = new int[4096];
        private static int s_Width, s_Height;
        private static ulong s_Hash;

        private readonly List<Batch> m_Batches = new List<Batch>();
        private float m_Scale = 1f;
        private ulong m_Hash;
        private int m_Mesh = -1;

        public RenderMode renderMode { get; set; }
        public int sortingOrder { get; set; }
        public AdditionalCanvasShaderChannels additionalShaderChannels { get; set; }
        internal UI.GraphicRaycaster m_Raycaster;
        internal UI.CanvasScaler m_Scaler;

        /// <summary>Сколько точек экрана в одной единице макета.</summary>
        public float scaleFactor { get => m_Scale; set { if (Mathf.Approximately(m_Scale, value)) return; m_Scale = value; Fit(); } }

        internal override void OnAttached() { s_All.Add(this); m_GameObject.m_Canvas = this; Fit(); }
        internal override void OnDetached()
        {
            s_All.Remove(this); m_GameObject.m_Canvas = null;
            if (m_Mesh >= 0) PreviewEngine.Host.Gfx.DeleteMesh(m_Mesh);
            m_Mesh = -1;
        }

        private void Fit() { if (transform is RectTransform r) r.DriveByCanvas(new Vector2(Screen.width / m_Scale, Screen.height / m_Scale), m_Scale); }

        /// <summary>Холсты сверху вниз по порядку показа: нужно для касаний и отрисовки.</summary>
        internal static List<Canvas> Sorted()
        {
            s_Sorted.Clear();
            foreach (Canvas c in s_All)
            {
                if (!c.isActiveAndEnabled) continue;
                int i = s_Sorted.Count;
                while (i > 0 && s_Sorted[i - 1].sortingOrder > c.sortingOrder) i--;
                s_Sorted.Insert(i, c);
            }
            return s_Sorted;
        }

        internal static void UpdateAll()
        {
            bool resized = s_Width != Screen.width || s_Height != Screen.height;
            s_Width = Screen.width;
            s_Height = Screen.height;
            foreach (Canvas c in s_All)
            {
                if (c.m_Scaler is object) c.m_Scaler.Apply();
                if (resized) c.Fit();
            }
            UI.Graphic.RebuildAll();
        }

        internal static void RenderAll()
        {
            List<Canvas> list = Sorted();
            if (list.Count == 0) return;
            FrameRenderer.BeginCanvas();
            foreach (Canvas c in list) c.Render();
        }

        private void Render()
        {
            s_Entries.Clear();
            s_Clips.Clear();
            s_Hash = 14695981039346656037UL;
            Collect(m_GameObject, 1f, -1);
            // Пока на холсте ничего не сдвинулось и не перекрасилось, готовая сетка остаётся прежней.
            if (s_Hash != m_Hash) { m_Hash = s_Hash; Merge(); }
            foreach (Batch b in m_Batches)
                foreach (ShaderPass p in b.material.shader.passes)
                    FrameRenderer.Draw(m_Mesh, b.count, b.material, p, null, Matrix4x4.identity, null, Color.white, null, b.clipped ? b.clip : (Vector4?)null, b.from);
        }

        private static void Mix(int v) { s_Hash = (s_Hash ^ (uint)v) * 1099511628211UL; }

        private static void Collect(GameObject g, float alpha, int clip)
        {
            if (!g.activeSelf) return;
            CanvasGroup group = g.m_Group;
            if (group is object && group.enabled) alpha *= group.alpha;
            if (alpha <= 0.002f) return;
            Transform t = g.m_Transform;
            UI.RectMask2D mask = g.m_Mask;
            if (mask is object && mask.enabled)
            {
                Vector4 r = ScreenRect((RectTransform)t);
                if (clip >= 0) { Vector4 o = s_Clips[clip]; r = new Vector4(Mathf.Max(r.x, o.x), Mathf.Max(r.y, o.y), Mathf.Min(r.z, o.z), Mathf.Min(r.w, o.w)); }
                if (r.x >= r.z || r.y >= r.w) return;
                clip = s_Clips.Count;
                s_Clips.Add(r);
                Mix(BitConverter.SingleToInt32Bits(r.x)); Mix(BitConverter.SingleToInt32Bits(r.y)); Mix(BitConverter.SingleToInt32Bits(r.z)); Mix(BitConverter.SingleToInt32Bits(r.w));
            }
            CanvasRenderer c = g.m_Renderer;
            if (c is object && c.count > 0)
            {
                float a = alpha * c.GetAlpha();
                if (a > 0.002f)
                {
                    Mix(c.m_InstanceID); Mix(c.version); Mix(t.m_Version); Mix(BitConverter.SingleToInt32Bits(a));
                    s_Entries.Add(new Entry { renderer = c, alpha = a, clip = clip });
                }
            }
            List<Transform> children = t.m_Children;
            for (int i = 0; i < children.Count; i++) Collect(children[i].m_GameObject, alpha, clip);
        }

        private static Vector4 ScreenRect(RectTransform t)
        {
            Rect r = t.rect;
            Matrix4x4 m = t.localToWorldMatrix;
            Vector3 a = m.MultiplyPoint3x4(new Vector3(r.xMin, r.yMin)), b = m.MultiplyPoint3x4(new Vector3(r.xMax, r.yMax));
            return new Vector4(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private void Merge()
        {
            const int F = GfxCommand.VertexFloats;
            m_Batches.Clear();
            int floats = 0, indices = 0;
            var batch = new Batch();
            foreach (Entry e in s_Entries)
            {
                CanvasRenderer c = e.renderer;
                Vector4 clip = e.clip >= 0 ? s_Clips[e.clip] : default;
                Matrix4x4 m = c.transform.localToWorldMatrix;
                if (e.clip >= 0 && Outside(c, m, clip)) continue;
                if (batch.count > 0 && (batch.material != c.material || batch.clipped != e.clip >= 0 || !batch.clip.Equals(clip))) { m_Batches.Add(batch); batch = default; }
                if (batch.count == 0) batch = new Batch { from = indices, material = c.material, clip = clip, clipped = e.clip >= 0 };
                if (s_Vertices.Length < floats + c.floats) Array.Resize(ref s_Vertices, (floats + c.floats) * 2);
                if (s_Indices.Length < indices + c.count) Array.Resize(ref s_Indices, (indices + c.count) * 2);
                Array.Copy(c.vertices, 0, s_Vertices, floats, c.floats);
                float[] v = s_Vertices;
                for (int k = floats, end = floats + c.floats; k < end; k += F)
                {
                    float x = v[k], y = v[k + 1], z = v[k + 2];
                    v[k] = m.m00 * x + m.m01 * y + m.m02 * z + m.m03;
                    v[k + 1] = m.m10 * x + m.m11 * y + m.m12 * z + m.m13;
                    v[k + 2] = 0f;
                    v[k + 9] *= e.alpha;
                }
                int first = floats / F;
                int[] from = c.indices, to = s_Indices;
                for (int i = 0; i < c.count; i++) to[indices + i] = from[i] + first;
                floats += c.floats;
                indices += c.count;
                batch.count += c.count;
            }
            if (batch.count == 0) return;
            m_Batches.Add(batch);
            if (m_Mesh < 0) m_Mesh = PreviewEngine.Host.Gfx.CreateMesh();
            PreviewEngine.Host.Gfx.UploadMesh(m_Mesh, s_Vertices, floats, s_Indices, indices, true);
        }

        /// <summary>Строки списка за пределами окна прокрутки не рисуем вовсе.</summary>
        private static bool Outside(CanvasRenderer c, in Matrix4x4 m, Vector4 clip)
        {
            Vector2 lo = c.min, hi = c.max;
            float cx = (lo.x + hi.x) * 0.5f, cy = (lo.y + hi.y) * 0.5f, ex = (hi.x - lo.x) * 0.5f, ey = (hi.y - lo.y) * 0.5f;
            float x = m.m00 * cx + m.m01 * cy + m.m03, y = m.m10 * cx + m.m11 * cy + m.m13;
            float w = Math.Abs(m.m00) * ex + Math.Abs(m.m01) * ey, h = Math.Abs(m.m10) * ex + Math.Abs(m.m11) * ey;
            return x + w <= clip.x || x - w >= clip.z || y + h <= clip.y || y - h >= clip.w;
        }
    }

    /// <summary>Общая прозрачность ветки и отключение касаний для неё.</summary>
    public sealed class CanvasGroup : Behaviour
    {
        public float alpha { get; set; } = 1f;
        public bool interactable { get; set; } = true;
        public bool blocksRaycasts { get; set; } = true;
        internal override void OnAttached() { m_GameObject.m_Group = this; }
        internal override void OnDetached() { m_GameObject.m_Group = null; }
    }

    /// <summary>Готовая геометрия одного элемента в его собственных координатах.</summary>
    public sealed class CanvasRenderer : Component
    {
        internal float[] vertices = Array.Empty<float>();
        internal int[] indices = Array.Empty<int>();
        internal int floats, count, version;
        internal Vector2 min, max;
        internal Material material;
        private float m_Alpha = 1f;

        public bool cullTransparentMesh { get; set; }
        public void SetAlpha(float a) => m_Alpha = a;
        public float GetAlpha() => m_Alpha;
        public void Clear() { count = 0; version++; }
        internal override void OnAttached() { m_GameObject.m_Renderer = this; }
        internal override void OnDetached() { m_GameObject.m_Renderer = null; }

        internal void Set(UI.VertexHelper from, Material with)
        {
            const int F = GfxCommand.VertexFloats;
            version++;
            material = with;
            count = with != null ? from.indices : 0;
            floats = from.floats;
            if (count == 0) return;
            if (vertices.Length < floats) vertices = new float[floats + floats / 4];
            if (indices.Length < count) indices = new int[count + count / 4];
            Array.Copy(from.vertex, vertices, floats);
            Array.Copy(from.index, indices, count);
            var lo = new Vector2(float.MaxValue, float.MaxValue);
            var hi = new Vector2(float.MinValue, float.MinValue);
            for (int k = 0; k < floats; k += F)
            {
                float x = vertices[k], y = vertices[k + 1];
                if (x < lo.x) lo.x = x; if (x > hi.x) hi.x = x;
                if (y < lo.y) lo.y = y; if (y > hi.y) hi.y = y;
            }
            min = lo; max = hi;
        }
    }

    public static class RectTransformUtility
    {
        /// <summary>Точка экрана в координатах прямоугольника. Холсты лежат прямо на экране, поэтому камера не нужна.</summary>
        public static bool ScreenPointToLocalPointInRectangle(RectTransform r, Vector2 p, Camera c, out Vector2 local)
        {
            local = r.InverseTransformPoint(new Vector3(p.x, p.y, 0f));
            return true;
        }

        public static bool RectangleContainsScreenPoint(RectTransform r, Vector2 p) => r.rect.Contains((Vector2)r.InverseTransformPoint(new Vector3(p.x, p.y, 0f)));
    }
}

namespace UnityEngine.UI
{
    /// <summary>Подбирает масштаб холста под экран.</summary>
    public sealed class CanvasScaler : EventSystems.UIBehaviour
    {
        public enum ScaleMode { ConstantPixelSize, ScaleWithScreenSize, ConstantPhysicalSize }
        public enum ScreenMatchMode { MatchWidthOrHeight, Expand, Shrink }
        private Canvas m_Canvas;
        private Vector2 m_Reference = new Vector2(800f, 600f);
        private float m_Match;
        public ScaleMode uiScaleMode { get; set; }
        public ScreenMatchMode screenMatchMode { get; set; }
        public Vector2 referenceResolution { get => m_Reference; set { m_Reference = value; Apply(); } }
        public float matchWidthOrHeight { get => m_Match; set { m_Match = value; Apply(); } }

        internal override void OnAttached() { base.OnAttached(); m_Canvas = GetComponent<Canvas>(); m_Canvas.m_Scaler = this; }

        internal void Apply()
        {
            if (uiScaleMode != ScaleMode.ScaleWithScreenSize || m_Reference.x <= 0f || m_Reference.y <= 0f) return;
            float w = Screen.width / m_Reference.x, h = Mathf.Max(1, Screen.height) / m_Reference.y, scale;
            if (screenMatchMode == ScreenMatchMode.Expand) scale = Mathf.Min(w, h);
            else if (screenMatchMode == ScreenMatchMode.Shrink) scale = Mathf.Max(w, h);
            // Среднее в степенях двойки: вдвое шире и вдвое ниже дают масштаб без изменений.
            else scale = Mathf.Pow(2f, Mathf.Lerp(Mathf.Log(w, 2f), Mathf.Log(h, 2f), m_Match));
            m_Canvas.scaleFactor = scale;
        }
    }
}
