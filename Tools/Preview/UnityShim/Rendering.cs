// Материалы, текстуры, сетки, камеры и отрисовка кадра на стенде.
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnityEngine.Rendering
{
    public enum CompareFunction { Disabled, Never, Less, Equal, LessEqual, Greater, NotEqual, GreaterEqual, Always }
    public enum StencilOp { Keep, Zero, Replace, IncrementSaturate, DecrementSaturate, Invert, IncrementWrap, DecrementWrap }
    [Flags] public enum ColorWriteMask { Alpha = 1, Blue = 2, Green = 4, Red = 8, All = 15 }
    public enum ShadowCastingMode { Off, On, TwoSided, ShadowsOnly }
    public enum LightProbeUsage { Off, BlendProbes }
    public enum ReflectionProbeUsage { Off, BlendProbes }
    public enum IndexFormat { UInt16, UInt32 }
    public enum CullMode { Off, Front, Back }
    public enum BlendMode { Zero, One, DstColor, SrcColor, OneMinusDstColor, SrcAlpha, OneMinusSrcColor, DstAlpha, OneMinusDstAlpha, SrcAlphaSaturate, OneMinusSrcAlpha }
    public class RenderPipelineAsset : Object { }
    public static class GraphicsSettings { public static RenderPipelineAsset currentRenderPipeline => null; }
    public static class OnDemandRendering { public static int renderFrameInterval { get; set; } = 1; }
}

namespace UnityEngine
{
    public enum MotionVectorGenerationMode { Camera, Object, ForceNoMotion }
    /// <summary>Низкоуровневая графика: реализуется консольным хостом (EGL) и браузерным (WebGL2).</summary>
    public interface IGfx
    {
        int CreateProgram(string name, string vertex, string fragment, string[] uniforms);
        int CreateTexture();
        /// <summary>channels: 1 — R8, 4 — RGBA8. flags: 1 — линейный фильтр, 2 — повтор, 4 — мипы.</summary>
        void UploadTexture(int texture, int width, int height, int channels, byte[] data, int flags);
        void DeleteTexture(int texture);
        int CreateMesh();
        /// <summary>23 числа на вершину: позиция 3, нормаль 3, цвет 4, uv0 4, uv1 4, uv2 4, кость 1.</summary>
        void UploadMesh(int mesh, float[] vertices, int floatCount, int[] indices, int indexCount, bool dynamic);
        void DeleteMesh(int mesh);
        /// <summary>Цель с глубиной и сглаживанием; возвращает номер, цвет доступен как текстура texture.</summary>
        int CreateTarget(int width, int height, int texture);
        void DeleteTarget(int target);
        void Submit(int[] commands, int commandCount, float[] data, int dataCount);
    }
    public static class GfxCommand { public const int Target = 1, Viewport = 2, Clear = 3, State = 4, Program = 5, Uniform4 = 6, Matrix = 7, Texture = 8, Draw = 9, EndTarget = 10, Uniform1 = 11, Uniform2 = 12, Uniform3 = 13; public const int VertexFloats = 23; }

    public class Shader : Object
    {
        private static readonly Dictionary<string, int> s_Ids = new Dictionary<string, int>();
        private static readonly List<string> s_Names = new List<string>();
        private static readonly Dictionary<string, Shader> s_All = new Dictionary<string, Shader>();
        internal readonly Dictionary<int, ShaderProp> props = new Dictionary<int, ShaderProp>();
        internal readonly List<ShaderPass> passes = new List<ShaderPass>();
        internal static readonly PropertyBag Globals = new PropertyBag();
        public int renderQueue { get; internal set; } = 2000;
        public bool isSupported => true;
        public static int globalMaximumLOD { get; set; }
        public int maximumLOD { get; set; }
        internal static Shader FromSource(string src) { var s = new Shader(); ShaderLab.Parse(s, src); s_All[s.name] = s; return s; }
        public static Shader Find(string n)
        {
            if (s_All.TryGetValue(n, out Shader s)) return s;
            if (n == "UI/Default") return FromSource(BuiltinUi);
            foreach (string k in PreviewEngine.Host.Resources.Keys) if (k.EndsWith(".shader", StringComparison.Ordinal)) Resources.Load<Shader>(k.Substring(0, k.Length - 7));
            return s_All.TryGetValue(n, out s) ? s : null;
        }
        public static int PropertyToID(string n) { if (!s_Ids.TryGetValue(n, out int i)) { i = s_Names.Count; s_Ids[n] = i; s_Names.Add(n); } return i; }
        internal static string NameOf(int id) => s_Names[id];
        public static void SetGlobalFloat(string n, float v) => Globals.SetFloat(PropertyToID(n), v);
        public static void SetGlobalFloat(int n, float v) => Globals.SetFloat(n, v);
        public static void SetGlobalVector(string n, Vector4 v) => Globals.SetVector(PropertyToID(n), v);
        public static void SetGlobalVector(int n, Vector4 v) => Globals.SetVector(n, v);
        public static void SetGlobalColor(string n, Color v) => Globals.SetVector(PropertyToID(n), v);
        public static void SetGlobalColor(int n, Color v) => Globals.SetVector(n, v);
        public static void SetGlobalTexture(string n, Texture v) => Globals.SetTexture(PropertyToID(n), v);
        public static void SetGlobalTexture(int n, Texture v) => Globals.SetTexture(n, v);
        public static void SetGlobalMatrix(int n, Matrix4x4 v) => Globals.SetMatrix(n, v);
        public static void SetGlobalVectorArray(string n, Vector4[] v) => Globals.SetArray(PropertyToID(n), v);
        public static void SetGlobalVectorArray(int n, Vector4[] v) => Globals.SetArray(n, v);
        public static void WarmupAllShaders() { }
        internal static readonly HashSet<string> GlobalKeywords = new HashSet<string>();
        public static void EnableKeyword(string k) => GlobalKeywords.Add(k);
        public static void DisableKeyword(string k) => GlobalKeywords.Remove(k);
        public static bool IsKeywordEnabled(string k) => GlobalKeywords.Contains(k);
        private const string BuiltinUi = @"Shader ""UI/Default"" { Properties { _MainTex (""T"", 2D) = ""white"" {} _Color (""C"", Color) = (1,1,1,1) }
SubShader { Tags { ""Queue""=""Transparent"" } Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
Pass { CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_local _ UNITY_UI_CLIP_RECT
struct appdata_t { float4 vertex : POSITION; float4 color : COLOR; float2 texcoord : TEXCOORD0; };
struct v2f { float4 vertex : SV_POSITION; fixed4 color : COLOR; float2 texcoord : TEXCOORD0; float4 worldPosition : TEXCOORD1; };
sampler2D _MainTex;
fixed4 _Color;
fixed4 _TextureSampleAdd;
float4 _ClipRect;
float4 _MainTex_ST;
v2f vert(appdata_t v) { v2f OUT; OUT.worldPosition = v.vertex; OUT.vertex = UnityObjectToClipPos(v.vertex); OUT.texcoord = v.texcoord; OUT.color = v.color * _Color; return OUT; }
fixed4 frag(v2f IN) : SV_Target { float4 color = IN.color * (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd);
#ifdef UNITY_UI_CLIP_RECT
color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
#endif
return color; }
ENDCG } } }";
    }

    internal struct PropValue { public Vector4 v; public Texture tex; public Vector4[] array; public Matrix4x4 m; }
    internal sealed class PropertyBag
    {
        internal readonly Dictionary<int, PropValue> map = new Dictionary<int, PropValue>();
        internal int version;
        internal void SetFloat(int id, float f) => SetVector(id, new Vector4(f, 0, 0, 0));
        internal void SetVector(int id, Vector4 v) { map[id] = new PropValue { v = v }; version++; }
        internal void SetTexture(int id, Texture t) { map[id] = new PropValue { tex = t }; version++; }
        internal void SetMatrix(int id, Matrix4x4 m) { map[id] = new PropValue { m = m }; version++; }
        internal void SetArray(int id, Vector4[] a) { map[id] = new PropValue { array = (Vector4[])a.Clone() }; version++; }
    }

    public class MaterialPropertyBlock
    {
        internal readonly PropertyBag bag = new PropertyBag();
        public bool isEmpty => bag.map.Count == 0;
        public void Clear() => bag.map.Clear();
        public void SetFloat(string n, float v) => bag.SetFloat(Shader.PropertyToID(n), v);
        public void SetFloat(int n, float v) => bag.SetFloat(n, v);
        public void SetColor(string n, Color v) => bag.SetVector(Shader.PropertyToID(n), v);
        public void SetColor(int n, Color v) => bag.SetVector(n, v);
        public void SetVector(int n, Vector4 v) => bag.SetVector(n, v);
        public void SetVector(string n, Vector4 v) => bag.SetVector(Shader.PropertyToID(n), v);
        public void SetTexture(int n, Texture v) => bag.SetTexture(n, v);
    }

    public class Material : Object
    {
        internal readonly PropertyBag bag = new PropertyBag();
        internal readonly HashSet<string> keywords = new HashSet<string>();
        private int m_Queue = -1;
        private Shader m_Shader;
        public Material(Shader s) { m_Shader = s; if (s != null) name = s.name; }
        public Material(Material o) { m_Shader = o.m_Shader; CopyPropertiesFromMaterial(o); name = o.name; m_Queue = o.m_Queue; }
        public void CopyPropertiesFromMaterial(Material o) { foreach (var p in o.bag.map) bag.map[p.Key] = p.Value; keywords.Clear(); foreach (string k in o.keywords) keywords.Add(k); bag.version++; }
        public Shader shader { get => m_Shader; set => m_Shader = value; }
        public int renderQueue { get => m_Queue >= 0 ? m_Queue : m_Shader.renderQueue; set => m_Queue = value; }
        public bool enableInstancing { get; set; }
        public int passCount => m_Shader.passes.Count;
        public Color color { get => GetColor("_Color"); set => SetColor("_Color", value); }
        public Texture mainTexture { get => GetTexture("_MainTex"); set => SetTexture("_MainTex", value); }
        public Vector2 mainTextureOffset { get { Vector4 v = GetVector("_MainTex_ST"); return new Vector2(v.z, v.w); } set { Vector4 v = GetVector("_MainTex_ST"); v.z = value.x; v.w = value.y; SetVector("_MainTex_ST", v); } }
        public bool HasProperty(string n) => HasProperty(Shader.PropertyToID(n));
        public bool HasProperty(int id) => m_Shader.props.ContainsKey(id) || bag.map.ContainsKey(id);
        internal PropValue Get(int id)
        {
            if (bag.map.TryGetValue(id, out PropValue v)) return v;
            if (m_Shader.props.TryGetValue(id, out ShaderProp p)) return new PropValue { v = p.value, tex = p.kind == PropKind.Texture ? Texture2D.Builtin(p.texture) : null };
            if (Shader.Globals.map.TryGetValue(id, out v)) return v;
            if (Shader.NameOf(id).EndsWith("_ST", StringComparison.Ordinal)) return new PropValue { v = new Vector4(1, 1, 0, 0) };
            return default;
        }
        public void SetFloat(string n, float v) => bag.SetFloat(Shader.PropertyToID(n), v);
        public void SetFloat(int n, float v) => bag.SetFloat(n, v);
        public void SetInt(string n, int v) => SetFloat(n, v);
        public void SetInteger(string n, int v) => SetFloat(n, v);
        public void SetVector(string n, Vector4 v) => bag.SetVector(Shader.PropertyToID(n), v);
        public void SetVector(int n, Vector4 v) => bag.SetVector(n, v);
        public void SetColor(string n, Color v) => bag.SetVector(Shader.PropertyToID(n), v);
        public void SetColor(int n, Color v) => bag.SetVector(n, v);
        public void SetTexture(string n, Texture v) => bag.SetTexture(Shader.PropertyToID(n), v);
        public void SetTexture(int n, Texture v) => bag.SetTexture(n, v);
        public float GetFloat(string n) => Get(Shader.PropertyToID(n)).v.x;
        public float GetFloat(int n) => Get(n).v.x;
        public int GetInt(string n) => (int)GetFloat(n);
        public Vector4 GetVector(string n) => Get(Shader.PropertyToID(n)).v;
        public Color GetColor(string n) => Get(Shader.PropertyToID(n)).v;
        public Texture GetTexture(string n) => Get(Shader.PropertyToID(n)).tex;
        public void EnableKeyword(string k) => keywords.Add(k);
        public void DisableKeyword(string k) => keywords.Remove(k);
        public bool IsKeywordEnabled(string k) => keywords.Contains(k);
        public int ComputeCRC() => m_InstanceID;
        internal GpuProgram Program(ShaderPass p, bool skinned, bool clip)
        {
            string key = skinned ? "S" : ""; List<string> on = null;
            foreach (string k in p.keywords) if (keywords.Contains(k) || Shader.GlobalKeywords.Contains(k) || (clip && k == "UNITY_UI_CLIP_RECT")) { (on ??= new List<string>()).Add(k); key += "|" + k; }
            if (!p.variants.TryGetValue(key, out GpuProgram g)) p.variants[key] = g = ShaderLab.Compile(m_Shader, p, on ?? new List<string>(), skinned);
            return g;
        }
    }

    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureWrapMode { Repeat, Clamp, Mirror, MirrorOnce }
    public enum TextureFormat { Alpha8 = 1, RGB24 = 3, RGBA32 = 4, R8 = 63, ETC2_RGBA8 = 47, ASTC_4x4 = 48 }
    public enum RenderTextureFormat { ARGB32, Default = 7 }
    public class Texture : Object
    {
        internal int gpu = -1; internal int w, h;
        public virtual int width => w;
        public virtual int height => h;
        public Vector2 texelSize => new Vector2(1f / w, 1f / h);
        private FilterMode m_Filter = FilterMode.Bilinear; private TextureWrapMode m_Wrap = TextureWrapMode.Repeat;
        internal bool settingsDirty;
        public FilterMode filterMode { get => m_Filter; set { m_Filter = value; settingsDirty = true; } }
        public TextureWrapMode wrapMode { get => m_Wrap; set { m_Wrap = value; settingsDirty = true; } }
        public int anisoLevel { get; set; }
        public float mipMapBias { get; set; }
        internal virtual int Gpu() => gpu;
        internal override void DestroyNow() { if (gpu >= 0) PreviewEngine.Host.Gfx.DeleteTexture(gpu); gpu = -1; base.DestroyNow(); }
    }
    public class Texture2D : Texture
    {
        private byte[] m_Data; private readonly int m_Channels; private readonly bool m_Mips; private bool m_Dirty = true;
        private static readonly Dictionary<string, Texture2D> s_Builtin = new Dictionary<string, Texture2D>();
        public Texture2D(int w, int h) : this(w, h, TextureFormat.RGBA32, true) { }
        public Texture2D(int w, int h, TextureFormat f, bool mips) { this.w = w; this.h = h; format = f; m_Channels = f == TextureFormat.Alpha8 || f == TextureFormat.R8 ? 1 : 4; m_Mips = mips; m_Data = new byte[w * h * m_Channels]; }
        public Texture2D(int w, int h, TextureFormat f, bool mips, bool linear) : this(w, h, f, mips) { }
        public TextureFormat format { get; }
        public bool isReadable => true;
        public static Texture2D whiteTexture => Builtin("white");
        public static Texture2D blackTexture => Builtin("black");
        public Texture2D alphaTexture => null;
        internal static Texture2D Builtin(string n)
        {
            if (s_Builtin.TryGetValue(n, out Texture2D t)) return t; byte v = n == "black" ? (byte)0 : n == "gray" || n == "bump" ? (byte)128 : (byte)255;
            t = new Texture2D(4, 4, TextureFormat.RGBA32, false) { name = n }; for (int i = 0; i < t.m_Data.Length; i++) t.m_Data[i] = i % 4 == 3 ? (byte)255 : v; return s_Builtin[n] = t;
        }
        internal static Texture2D FromImage(byte[] file, string path)
        {
            StbImageSharp.ImageResult r = StbImageSharp.ImageResult.FromMemory(file, StbImageSharp.ColorComponents.RedGreenBlueAlpha);
            var t = new Texture2D(r.Width, r.Height, TextureFormat.RGBA32, true); int row = r.Width * 4; for (int y = 0; y < r.Height; y++) Buffer.BlockCopy(r.Data, y * row, t.m_Data, (r.Height - 1 - y) * row, row); return t;
        }
        public bool LoadImage(byte[] d) { Texture2D t = FromImage(d, ""); w = t.w; h = t.h; m_Data = t.m_Data; m_Dirty = true; return true; }
        public void SetPixels32(Color32[] c) { for (int i = 0; i < c.Length; i++) if (m_Channels == 1) m_Data[i] = c[i].a; else { m_Data[i * 4] = c[i].r; m_Data[i * 4 + 1] = c[i].g; m_Data[i * 4 + 2] = c[i].b; m_Data[i * 4 + 3] = c[i].a; } }
        public void SetPixels(Color[] c) { var k = new Color32[c.Length]; for (int i = 0; i < c.Length; i++) k[i] = c[i]; SetPixels32(k); }
        public void SetPixel(int x, int y, Color c) { Color32 k = c; int i = (y * w + x) * m_Channels; if (m_Channels == 1) m_Data[i] = k.a; else { m_Data[i] = k.r; m_Data[i + 1] = k.g; m_Data[i + 2] = k.b; m_Data[i + 3] = k.a; } }
        public Color32[] GetPixels32() { var c = new Color32[w * h]; for (int i = 0; i < c.Length; i++) c[i] = m_Channels == 1 ? new Color32(255, 255, 255, m_Data[i]) : new Color32(m_Data[i * 4], m_Data[i * 4 + 1], m_Data[i * 4 + 2], m_Data[i * 4 + 3]); return c; }
        public void LoadRawTextureData(byte[] d) { Buffer.BlockCopy(d, 0, m_Data, 0, Math.Min(d.Length, m_Data.Length)); }
        public byte[] GetRawTextureData() => m_Data;
        public Color GetPixel(int x, int y) { int i = (Mathf.Clamp(y, 0, h - 1) * w + Mathf.Clamp(x, 0, w - 1)) * m_Channels; return m_Channels == 1 ? new Color(1, 1, 1, m_Data[i] / 255f) : new Color(m_Data[i] / 255f, m_Data[i + 1] / 255f, m_Data[i + 2] / 255f, m_Data[i + 3] / 255f); }
        public Color GetPixelBilinear(float u, float v) => GetPixel((int)(u * w), (int)(v * h));
        public void Apply() { m_Dirty = true; }
        public void Apply(bool mips) { m_Dirty = true; }
        public void Apply(bool mips, bool noLongerReadable) { m_Dirty = true; }
        public void Compress(bool hq) { }
        internal override int Gpu()
        {
            if (gpu >= 0 && !m_Dirty && !settingsDirty) return gpu; if (gpu < 0) gpu = PreviewEngine.Host.Gfx.CreateTexture();
            PreviewEngine.Host.Gfx.UploadTexture(gpu, w, h, m_Channels, m_Data, (filterMode != FilterMode.Point ? 1 : 0) | (wrapMode == TextureWrapMode.Repeat ? 2 : 0) | (m_Mips ? 4 : 0));
            m_Dirty = settingsDirty = false; return gpu;
        }
    }
    public class RenderTexture : Texture
    {
        internal int target = -1;
        /// <summary>Номер цели рисования: нужен просмотрщику моделей, чтобы сохранить снимок с прозрачным фоном.</summary>
        public int PreviewTarget => target;
        public RenderTexture(int w, int h, int depth) { this.w = w; this.h = h; }
        public RenderTexture(int w, int h, int depth, RenderTextureFormat f) : this(w, h, depth) { }
        public int antiAliasing { get; set; }
        public static RenderTexture active { get; set; }
        public bool Create() { Gpu(); return true; }
        public void Release() { if (target >= 0) PreviewEngine.Host.Gfx.DeleteTarget(target); target = -1; }
        internal override int Gpu() { if (gpu < 0) { gpu = PreviewEngine.Host.Gfx.CreateTexture(); target = PreviewEngine.Host.Gfx.CreateTarget(w, h, gpu); } return gpu; }
    }

    public enum SpriteMeshType { FullRect, Tight }
    public enum SpritePackingMode { Tight, Rectangle }
    public sealed class Sprite : Object
    {
        public Texture2D texture { get; private set; } public Rect rect { get; private set; } public Vector2 pivot { get; private set; } public float pixelsPerUnit { get; private set; } public Vector4 border { get; private set; }
        public Rect textureRect => rect; public Vector2 textureRectOffset => Vector2.zero; public bool packed => false; public SpritePackingMode packingMode => SpritePackingMode.Rectangle; public Texture2D associatedAlphaSplitTexture => null; public Bounds bounds => new Bounds(Vector3.zero, new Vector3(rect.width / pixelsPerUnit, rect.height / pixelsPerUnit, 0f));
        public Vector2[] vertices => new Vector2[0]; public ushort[] triangles => new ushort[0]; public Vector2[] uv => new Vector2[0];
        public static Sprite Create(Texture2D t, Rect r, Vector2 p) => Create(t, r, p, 100f, 0, SpriteMeshType.FullRect, Vector4.zero);
        public static Sprite Create(Texture2D t, Rect r, Vector2 p, float ppu) => Create(t, r, p, ppu, 0, SpriteMeshType.FullRect, Vector4.zero);
        public static Sprite Create(Texture2D t, Rect r, Vector2 p, float ppu, uint ex, SpriteMeshType m, Vector4 b) => new Sprite { texture = t, rect = r, pivot = new Vector2(p.x * r.width, p.y * r.height), pixelsPerUnit = ppu, border = b, name = t.name };
        public static Sprite Create(Texture2D t, Rect r, Vector2 p, float ppu, uint ex, SpriteMeshType m, Vector4 b, bool phys) => Create(t, r, p, ppu, ex, m, b);
    }

    [Serializable] public struct BoneWeight { public int boneIndex0 { get; set; } public int boneIndex1 { get; set; } public int boneIndex2 { get; set; } public int boneIndex3 { get; set; } public float weight0 { get; set; } public float weight1 { get; set; } public float weight2 { get; set; } public float weight3 { get; set; } }
    public enum MeshTopology { Triangles, Quads = 2, Lines, LineStrip, Points }
    public class Mesh : Object
    {
        internal Vector3[] v = new Vector3[0]; internal Vector3[] n; internal Vector4[] tan; internal Color32[] c; internal readonly Vector4[][] uvs = new Vector4[4][]; internal int[] tri = new int[0]; internal BoneWeight[] bw; internal int count;
        internal int gpu = -1; internal bool dirty = true, dynamic; private readonly List<int[]> m_Sub = new List<int[]>();
        private static float[] s_Buffer = new float[4096];
        public Matrix4x4[] bindposes { get; set; }
        public Bounds bounds { get; set; }
        public Rendering.IndexFormat indexFormat { get; set; }
        public bool isReadable => true;
        public int vertexCount => count;
        public int subMeshCount { get => 1; set { } }
        public Vector3[] vertices { get => Trim(v); set { v = value; count = value.Length; dirty = true; } }
        public Vector3[] normals { get => n; set { n = value; dirty = true; } }
        public Vector4[] tangents { get => tan; set { tan = value; dirty = true; } }
        public Color32[] colors32 { get => c; set { c = value; dirty = true; } }
        public Color[] colors { get => c?.Select(x => (Color)x).ToArray(); set { c = value.Select(x => (Color32)x).ToArray(); dirty = true; } }
        public Vector2[] uv { get => uvs[0]?.Select(x => (Vector2)x).ToArray(); set => Uv(0, value); }
        public Vector2[] uv2 { get => uvs[1]?.Select(x => (Vector2)x).ToArray(); set => Uv(1, value); }
        public Vector2[] uv3 { get => uvs[2]?.Select(x => (Vector2)x).ToArray(); set => Uv(2, value); }
        public int[] triangles { get => tri; set { tri = value; dirty = true; RecalculateBounds(); } }
        public BoneWeight[] boneWeights { get => bw; set { bw = value; dirty = true; } }
        private Vector3[] Trim(Vector3[] a) { if (a.Length == count) return a; var r = new Vector3[count]; Array.Copy(a, r, count); return r; }
        private void Uv(int ch, Vector2[] a) { uvs[ch] = a?.Select(x => (Vector4)x).ToArray(); dirty = true; }
        public void Clear() { count = 0; v = new Vector3[0]; n = null; c = null; tan = null; for (int i = 0; i < 4; i++) uvs[i] = null; tri = new int[0]; dirty = true; }
        public void Clear(bool keep) => Clear();
        public void MarkDynamic() { dynamic = true; }
        public void SetVertices(List<Vector3> l) { v = l.ToArray(); count = v.Length; dirty = true; }
        public void SetVertices(Vector3[] a) { v = a; count = a.Length; dirty = true; }
        public void SetVertices(Vector3[] a, int start, int len) { v = a; count = len; dirty = true; }
        public void SetNormals(List<Vector3> l) { n = l.ToArray(); dirty = true; }
        public void SetNormals(Vector3[] a) { n = a; dirty = true; }
        public void SetNormals(Vector3[] a, int start, int len) { n = a; dirty = true; }
        public void SetTangents(List<Vector4> l) { tan = l.ToArray(); dirty = true; }
        public void SetColors(List<Color32> l) { c = l.ToArray(); dirty = true; }
        public void SetColors(List<Color> l) { c = l.Select(x => (Color32)x).ToArray(); dirty = true; }
        public void SetColors(Color32[] a) { c = a; dirty = true; }
        public void SetColors(Color32[] a, int start, int len) { c = a; dirty = true; }
        public void SetUVs(int ch, List<Vector4> l) { if (ch < 4) uvs[ch] = l.ToArray(); dirty = true; }
        public void SetUVs(int ch, List<Vector3> l) { if (ch < 4) uvs[ch] = l.Select(x => (Vector4)x).ToArray(); dirty = true; }
        public void SetUVs(int ch, List<Vector2> l) { if (ch < 4) uvs[ch] = l.Select(x => (Vector4)x).ToArray(); dirty = true; }
        public void SetUVs(int ch, Vector4[] a) { if (ch < 4) uvs[ch] = a; dirty = true; }
        public void SetUVs(int ch, Vector4[] a, int start, int len) { if (ch < 4) uvs[ch] = a; dirty = true; }
        public void SetTriangles(List<int> l, int sub) { tri = l.ToArray(); dirty = true; RecalculateBounds(); }
        public void SetTriangles(List<int> l, int sub, bool bounds) { tri = l.ToArray(); dirty = true; if (bounds) RecalculateBounds(); }
        public void SetTriangles(int[] l, int sub) { tri = l; dirty = true; RecalculateBounds(); }
        public void SetTriangles(int[] l, int sub, bool bounds) { tri = l; dirty = true; if (bounds) RecalculateBounds(); }
        public void SetTriangles(int[] l, int start, int len, int sub, bool bounds) { if (l.Length == len && start == 0) tri = l; else { tri = new int[len]; Array.Copy(l, start, tri, 0, len); } dirty = true; if (bounds) RecalculateBounds(); }
        public void SetTriangles(int[] l, int start, int len, int sub, bool bounds, int baseVertex) => SetTriangles(l, start, len, sub, bounds);
        public void SetIndices(int[] l, MeshTopology t, int sub) { tri = l; dirty = true; }
        public int[] GetTriangles(int sub) => tri;
        public int[] GetIndices(int sub) => tri;
        public void GetUVs(int ch, List<Vector4> l) { l.Clear(); if (uvs[ch] != null) for (int i = 0; i < count; i++) l.Add(uvs[ch][i]); }
        public uint GetIndexCount(int sub) => (uint)tri.Length;
        public void UploadMeshData(bool noLongerReadable) { }
        public void Optimize() { }
        public void RecalculateBounds() { if (count == 0) { bounds = default; return; } Vector3 a = v[0], b = v[0]; for (int i = 1; i < count; i++) { a = Vector3.Min(a, v[i]); b = Vector3.Max(b, v[i]); } var r = new Bounds(); r.SetMinMax(a, b); bounds = r; }
        public void RecalculateNormals()
        {
            var r = new Vector3[count]; for (int i = 0; i + 2 < tri.Length; i += 3) { Vector3 f = Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]); r[tri[i]] += f; r[tri[i + 1]] += f; r[tri[i + 2]] += f; }
            for (int i = 0; i < count; i++) r[i] = r[i].normalized; n = r; dirty = true;
        }
        internal int Gpu() { if (gpu >= 0 && !dirty) return gpu; if (gpu < 0) gpu = PreviewEngine.Host.Gfx.CreateMesh(); Upload(gpu); dirty = false; return gpu; }
        internal void Upload(int id)
        {
            const int F = GfxCommand.VertexFloats; int need = count * F; if (s_Buffer.Length < need) s_Buffer = new float[need * 2]; float[] b = s_Buffer; int k = 0;
            Vector4[] u0 = uvs[0], u1 = uvs[1], u2 = uvs[2]; bool hn = n != null && n.Length >= count, hc = c != null && c.Length >= count, h0 = u0 != null && u0.Length >= count, h1 = u1 != null && u1.Length >= count, h2 = u2 != null && u2.Length >= count, hb = bw != null && bw.Length >= count; const float S = 1f / 255f;
            for (int i = 0; i < count; i++, k += F)
            {
                Vector3 p = v[i]; b[k] = p.x; b[k + 1] = p.y; b[k + 2] = p.z;
                if (hn) { p = n[i]; b[k + 3] = p.x; b[k + 4] = p.y; b[k + 5] = p.z; } else { b[k + 3] = 0; b[k + 4] = 0; b[k + 5] = -1; }
                if (hc) { Color32 q = c[i]; b[k + 6] = q.r * S; b[k + 7] = q.g * S; b[k + 8] = q.b * S; b[k + 9] = q.a * S; } else { b[k + 6] = b[k + 7] = b[k + 8] = b[k + 9] = 1f; }
                Vector4 w = h0 ? u0[i] : default; b[k + 10] = w.x; b[k + 11] = w.y; b[k + 12] = w.z; b[k + 13] = w.w; w = h1 ? u1[i] : default; b[k + 14] = w.x; b[k + 15] = w.y; b[k + 16] = w.z; b[k + 17] = w.w; w = h2 ? u2[i] : default; b[k + 18] = w.x; b[k + 19] = w.y; b[k + 20] = w.z; b[k + 21] = w.w;
                b[k + 22] = hb ? bw[i].boneIndex0 : 0f;
            }
            PreviewEngine.Host.Gfx.UploadMesh(id, b, need, tri, tri.Length, dynamic);
        }
        internal override void DestroyNow() { if (gpu >= 0) PreviewEngine.Host.Gfx.DeleteMesh(gpu); gpu = -1; base.DestroyNow(); }
    }

    public class MeshFilter : Component { public Mesh sharedMesh { get; set; } public Mesh mesh { get => sharedMesh; set => sharedMesh = value; } }
    public class Renderer : Component
    {
        internal bool m_Active; private MaterialPropertyBlock m_Block; private bool m_Enabled = true;
        public bool enabled { get => m_Enabled; set => m_Enabled = value; }
        public Material sharedMaterial { get; set; }
        public Material material { get => sharedMaterial; set => sharedMaterial = value; }
        public Material[] sharedMaterials { get => new[] { sharedMaterial }; set => sharedMaterial = value.Length > 0 ? value[0] : null; }
        public Rendering.ShadowCastingMode shadowCastingMode { get; set; }
        public bool receiveShadows { get; set; }
        public Rendering.LightProbeUsage lightProbeUsage { get; set; }
        public Rendering.ReflectionProbeUsage reflectionProbeUsage { get; set; }
        public MotionVectorGenerationMode motionVectorGenerationMode { get; set; }
        public bool allowOcclusionWhenDynamic { get; set; }
        public int sortingOrder { get; set; }
        public int sortingLayerID { get; set; }
        public bool isVisible => true;
        public virtual Bounds bounds => default;
        public void SetPropertyBlock(MaterialPropertyBlock b) { m_Block = b; }
        public void GetPropertyBlock(MaterialPropertyBlock b) { }
        internal MaterialPropertyBlock Block => m_Block;
        internal virtual Mesh DrawMesh => null;
        internal override void OnAttached() => FrameRenderer.Register(this);
        internal override void OnActiveChanged(bool a) => m_Active = a;
        internal static Bounds Transform(Bounds b, Matrix4x4 m) { Vector3 c = m.MultiplyPoint3x4(b.center), e = b.extents; var x = new Vector3(Math.Abs(m.m00) * e.x + Math.Abs(m.m01) * e.y + Math.Abs(m.m02) * e.z, Math.Abs(m.m10) * e.x + Math.Abs(m.m11) * e.y + Math.Abs(m.m12) * e.z, Math.Abs(m.m20) * e.x + Math.Abs(m.m21) * e.y + Math.Abs(m.m22) * e.z); return new Bounds(c, x * 2f); }
    }
    public class MeshRenderer : Renderer { private MeshFilter m_F; internal override Mesh DrawMesh { get { if (m_F is null || m_F.m_Destroyed) m_F = m_GameObject.GetComponent<MeshFilter>(); return m_F?.sharedMesh; } } public override Bounds bounds { get { Mesh m = DrawMesh; return m == null ? default : Transform(m.bounds, transform.localToWorldMatrix); } } }
    public enum SkinQuality { Auto, Bone1, Bone2, Bone4 = 4 }
    public class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh { get; set; } public Transform[] bones { get; set; } public Transform rootBone { get; set; } public Bounds localBounds { get; set; } public bool updateWhenOffscreen { get; set; } public SkinQuality quality { get; set; } public bool skinnedMotionVectors { get; set; } internal override Mesh DrawMesh => sharedMesh; public override Bounds bounds => Transform(localBounds, (rootBone != null ? rootBone : transform).localToWorldMatrix); }

    public enum CameraClearFlags { Skybox = 1, SolidColor = 2, Depth = 3, Nothing = 4 }
    [Flags] public enum DepthTextureMode { None, Depth }
    public enum TransparencySortMode { Default, Perspective, Orthographic, CustomAxis }
    public class Camera : Behaviour
    {
        internal static readonly List<Camera> All = new List<Camera>();
        internal override void Enabled() { All.Add(this); }
        internal override void Disabled() { All.Remove(this); }
        public static Camera main { get { foreach (Camera c in All) if (c.targetTexture == null) return c; return null; } }
        public static Camera current => main;
        public static int allCamerasCount => All.Count;
        public static Camera[] allCameras => All.ToArray();
        public bool orthographic { get; set; }
        public float orthographicSize { get; set; } = 5f;
        public float fieldOfView { get; set; } = 60f;
        public float nearClipPlane { get; set; } = 0.3f;
        public float farClipPlane { get; set; } = 1000f;
        public CameraClearFlags clearFlags { get; set; } = CameraClearFlags.SolidColor;
        public Color backgroundColor { get; set; }
        public int cullingMask { get; set; } = -1;
        public int eventMask { get; set; }
        public float depth { get; set; }
        public Rect rect { get; set; } = new Rect(0, 0, 1, 1);
        public bool allowHDR { get; set; }
        public bool allowMSAA { get; set; }
        public bool useOcclusionCulling { get; set; }
        public DepthTextureMode depthTextureMode { get; set; }
        public TransparencySortMode transparencySortMode { get; set; }
        public RenderTexture targetTexture { get; set; }
        public int targetDisplay { get; set; }
        public int pixelWidth => targetTexture != null ? targetTexture.width : Screen.width;
        public int pixelHeight => targetTexture != null ? targetTexture.height : Screen.height;
        public Rect pixelRect => new Rect(0, 0, pixelWidth, pixelHeight);
        private float m_Aspect; public float aspect { get => m_Aspect > 0 ? m_Aspect : (float)pixelWidth / pixelHeight; set => m_Aspect = value; }
        public void ResetAspect() { m_Aspect = 0; }
        public Matrix4x4 worldToCameraMatrix { get { Matrix4x4 m = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one).inverse; m.m20 = -m.m20; m.m21 = -m.m21; m.m22 = -m.m22; m.m23 = -m.m23; return m; } }
        public Matrix4x4 projectionMatrix => orthographic ? Matrix4x4.Ortho(-orthographicSize * aspect, orthographicSize * aspect, -orthographicSize, orthographicSize, nearClipPlane, farClipPlane) : Matrix4x4.Perspective(fieldOfView, aspect, nearClipPlane, farClipPlane);
        public Vector3 WorldToViewportPoint(Vector3 p) { Vector3 v = (projectionMatrix * worldToCameraMatrix).MultiplyPoint(p); float z = Vector3.Dot(p - transform.position, transform.forward); return new Vector3(v.x * 0.5f + 0.5f, v.y * 0.5f + 0.5f, z); }
        public Vector3 WorldToScreenPoint(Vector3 p) { Vector3 v = WorldToViewportPoint(p); return new Vector3(v.x * pixelWidth, v.y * pixelHeight, v.z); }
        public Vector3 ScreenToWorldPoint(Vector3 p) { Ray r = ScreenPointToRay(p); return r.origin + r.direction * ((p.z - (orthographic ? nearClipPlane : 0f)) / Vector3.Dot(r.direction, transform.forward)); }
        public Vector3 ViewportToWorldPoint(Vector3 p) => ScreenToWorldPoint(new Vector3(p.x * pixelWidth, p.y * pixelHeight, p.z));
        public Vector3 ScreenToViewportPoint(Vector3 p) => new Vector3(p.x / pixelWidth, p.y / pixelHeight, p.z);
        public Vector3 ViewportToScreenPoint(Vector3 p) => new Vector3(p.x * pixelWidth, p.y * pixelHeight, p.z);
        public Ray ViewportPointToRay(Vector3 p) => ScreenPointToRay(new Vector3(p.x * pixelWidth, p.y * pixelHeight, 0f));
        public Ray ScreenPointToRay(Vector3 p)
        {
            float x = p.x / pixelWidth * 2f - 1f, y = p.y / pixelHeight * 2f - 1f; Transform t = transform;
            if (orthographic) return new Ray(t.position + t.right * (x * orthographicSize * aspect) + t.up * (y * orthographicSize) + t.forward * nearClipPlane, t.forward);
            float h = Mathf.Tan(fieldOfView * Mathf.Deg2Rad * 0.5f); return new Ray(t.position, t.forward + t.right * (x * h * aspect) + t.up * (y * h));
        }
        public void Render() => FrameRenderer.RenderCamera(this);
    }
    public enum LightType { Spot, Directional, Point }
    public class Light : Behaviour { public LightType type { get; set; } public Color color { get; set; } public float intensity { get; set; } public float range { get; set; } }
    public static class RenderSettings { public static bool fog { get; set; } public static Color ambientLight { get; set; } public static Material skybox { get; set; } public static Rendering.AmbientMode ambientMode { get; set; } }
}
namespace UnityEngine.Rendering { public enum AmbientMode { Skybox, Trilight, Flat = 3 } }

namespace UnityEngine
{
    internal static class FrameRenderer
    {
        private static readonly List<Renderer> s_All = new List<Renderer>();
        private static readonly List<Item> s_Queue = new List<Item>();
        private struct Item { public Renderer r; public Mesh mesh; public Material mat; public int queue, order; public float depth; }
        private static int[] s_Cmd = new int[8192]; private static float[] s_Data = new float[65536]; private static int s_C, s_D;
        private static Material s_LastMat; private static GpuProgram s_LastProgram; private static int s_LastState = -1; private static MaterialPropertyBlock s_LastBlock; private static int s_MatVersion, s_GlobalVersion;
        private static readonly int[] s_St = new int[9];
        private static Matrix4x4 s_VP, s_V; private static Vector3 s_Cam; private static int s_W, s_H, s_ViewSerial;
        internal static int DrawCalls, Triangles;
        internal static void Register(Renderer r) => s_All.Add(r);
        internal static void Unregister(Component c) { if (c is Renderer r) s_All.Remove(r); }

        private static void C(int v) { if (s_C >= s_Cmd.Length) Array.Resize(ref s_Cmd, s_Cmd.Length * 2); s_Cmd[s_C++] = v; }
        private static void F(float v) { if (s_D >= s_Data.Length) Array.Resize(ref s_Data, s_Data.Length * 2); s_Data[s_D++] = v; }
        private static void M(in Matrix4x4 m) { F(m.m00); F(m.m10); F(m.m20); F(m.m30); F(m.m01); F(m.m11); F(m.m21); F(m.m31); F(m.m02); F(m.m12); F(m.m22); F(m.m32); F(m.m03); F(m.m13); F(m.m23); F(m.m33); }
        private static void Begin() { s_C = s_D = 0; DrawCalls = Triangles = 0; Invalidate(); }
        private static void Invalidate() { s_LastMat = null; s_LastProgram = null; s_LastBlock = null; s_LastState = -1; s_ViewSerial++; }
        private static void Flush() { PreviewEngine.Host.Gfx.Submit(s_Cmd, s_C, s_Data, s_D); s_C = s_D = 0; }

        internal static void Render()
        {
            Begin(); var cams = new List<Camera>(Camera.All); cams.Sort((a, b) => a.depth.CompareTo(b.depth));
            foreach (Camera c in cams) if (c.targetTexture == null) DrawCamera(c);
            Canvas.RenderAll(); Flush();
        }
        internal static void RenderCamera(Camera c) { Begin(); DrawCamera(c); Flush(); }

        private static void DrawCamera(Camera cam)
        {
            Invalidate(); s_W = cam.pixelWidth; s_H = cam.pixelHeight;
            if (cam.targetTexture != null) { cam.targetTexture.Gpu(); C(GfxCommand.Target); C(cam.targetTexture.target); }
            C(GfxCommand.Viewport); C(0); C(0); C(s_W); C(s_H);
            if (cam.clearFlags != CameraClearFlags.Nothing) { C(GfxCommand.Clear); C(cam.clearFlags == CameraClearFlags.Depth ? 2 : 3); Color b = cam.backgroundColor; F(b.r); F(b.g); F(b.b); F(b.a); }
            s_V = cam.worldToCameraMatrix; s_VP = cam.projectionMatrix * s_V; s_Cam = cam.transform.position; s_Queue.Clear();
            Vector3 fwd = cam.transform.forward;
            foreach (Renderer r in s_All)
            {
                if (!r.m_Active || !r.enabled || r.sharedMaterial == null || (cam.cullingMask & (1 << r.gameObject.layer)) == 0) continue;
                Mesh m = r.DrawMesh; if (m == null || m.count == 0 || m.tri.Length == 0) continue;
                Bounds b = r.bounds; if (!Visible(b)) continue;
                s_Queue.Add(new Item { r = r, mesh = m, mat = r.sharedMaterial, queue = r.sharedMaterial.renderQueue, order = r.sortingOrder, depth = Vector3.Dot(b.center - s_Cam, fwd) });
            }
            s_Queue.Sort((a, b) =>
            {
                bool ta = a.queue > 2500, tb = b.queue > 2500; if (ta != tb) return ta ? 1 : -1;
                if (a.order != b.order) return a.order.CompareTo(b.order);
                if (a.queue != b.queue) return a.queue.CompareTo(b.queue);
                if (!ta && a.mat.m_InstanceID != b.mat.m_InstanceID) return a.mat.m_InstanceID.CompareTo(b.mat.m_InstanceID);
                int d = ta ? b.depth.CompareTo(a.depth) : a.depth.CompareTo(b.depth); return d != 0 ? d : a.r.m_InstanceID.CompareTo(b.r.m_InstanceID);
            });
            foreach (Item i in s_Queue)
            {
                var skin = i.r as SkinnedMeshRenderer; bool skinned = skin != null && skin.bones != null && i.mesh.bindposes != null;
                Matrix4x4 o2w = skinned ? Matrix4x4.identity : i.r.transform.localToWorldMatrix; if (Broken(o2w)) Report(i.r.transform);
                foreach (ShaderPass p in i.mat.shader.passes) Draw(i.mesh.Gpu(), i.mesh.tri.Length, i.mat, p, i.r.Block, o2w, skinned ? skin : null, Color.white, null, null);
            }
            if (cam.targetTexture != null) { C(GfxCommand.EndTarget); C(cam.targetTexture.target); }
        }
        private static bool Visible(Bounds b)
        {
            Vector3 c = b.center, e = b.extents; Vector4 k = s_VP * new Vector4(c.x, c.y, c.z, 1f);
            float X(float m0, float m1, float m2) => Math.Abs(m0) * e.x + Math.Abs(m1) * e.y + Math.Abs(m2) * e.z;
            float w = k.w + X(s_VP.m30, s_VP.m31, s_VP.m32);
            return Math.Abs(k.x) - X(s_VP.m00, s_VP.m01, s_VP.m02) <= w && Math.Abs(k.y) - X(s_VP.m10, s_VP.m11, s_VP.m12) <= w;
        }

        internal static void BeginCanvas() { Invalidate(); s_W = Screen.width; s_H = Screen.height; s_V = Matrix4x4.identity; s_VP = Matrix4x4.Ortho(0, s_W, 0, s_H, -1000, 1000); s_Cam = Vector3.zero; C(GfxCommand.Viewport); C(0); C(0); C(s_W); C(s_H); }

        internal static void Draw(int mesh, int indexCount, Material mat, ShaderPass pass, MaterialPropertyBlock block, in Matrix4x4 o2w, SkinnedMeshRenderer skin, Color tint, Texture main, Vector4? clip, int from = 0)
        {
            GpuProgram g = mat.Program(pass, skin != null, clip.HasValue); bool fresh = g != s_LastProgram;
            if (fresh) { C(GfxCommand.Program); C(g.handle); s_LastProgram = g; }
            State(pass, mat);
            bool view = g.oldFrame != s_ViewSerial; g.oldFrame = s_ViewSerial;
            if (fresh || view || mat != s_LastMat || block != s_LastBlock || main != null || clip.HasValue || mat.bag.version != s_MatVersion || Shader.Globals.version != s_GlobalVersion || (block != null))
            {
                int unit = 0;
                foreach (GpuUniform u in g.uniforms)
                {
                    if (u == g.objectToWorld || u == g.bones || u == g.canvasColor) continue; PropValue v;
                    switch (u.name)
                    {
                        case "unity_MatrixVP": Mat(u, s_VP); continue; case "unity_MatrixV": Mat(u, s_V); continue; case "unity_WorldToObject": Mat(u, o2w.inverse); continue;
                        case "_Time": { float t = Time.time; Vec(u, new Vector4(t / 20f, t, t * 2f, t * 3f)); continue; }
                        case "_ScreenParams": Vec(u, new Vector4(s_W, s_H, 1f + 1f / s_W, 1f + 1f / s_H)); continue; case "_WorldSpaceCameraPos": Vec(u, s_Cam); continue;
                        case "_ClipRect": Vec(u, clip ?? Vector4.zero); continue;
                        case "_TextureSampleAdd": Vec(u, main is Texture2D a && a.format == TextureFormat.Alpha8 ? new Vector4(1, 1, 1, 0) : Vector4.zero); continue;
                    }
                    if (block == null || !block.bag.map.TryGetValue(u.id, out v)) v = mat.Get(u.id);
                    if (u.type == 't')
                    {
                        Texture t = main != null && u.name == "_MainTex" ? main : v.tex; if (t == null) t = Texture2D.whiteTexture;
                        int id = t.Gpu(); C(GfxCommand.Texture); C(unit++); C(u.index); C(id);
                    }
                    else if (u.type == 'm') Mat(u, v.m);
                    else if (u.count > 1) { C(GfxCommand.Uniform4); C(u.index); C(u.count); for (int k = 0; k < u.count; k++) { Vector4 q = v.array != null && k < v.array.Length ? v.array[k] : default; F(q.x); F(q.y); F(q.z); F(q.w); } }
                    else Vec(u, v.v);
                }
                s_LastMat = mat; s_LastBlock = block; s_MatVersion = mat.bag.version; s_GlobalVersion = Shader.Globals.version;
            }
            if (g.objectToWorld != null) Mat(g.objectToWorld, o2w); if (g.canvasColor != null) Vec(g.canvasColor, tint);
            if (skin != null && g.bones != null)
            {
                Transform[] bones = skin.bones; Matrix4x4[] bind = skin.sharedMesh.bindposes; C(GfxCommand.Matrix); C(g.bones.index); C(bones.Length); for (int i = 0; i < bones.Length; i++) { Matrix4x4 m = bones[i].localToWorldMatrix * bind[i]; if (Broken(m)) Report(bones[i]); M(m); }
            }
            C(GfxCommand.Draw); C(mesh); C(from); C(indexCount); DrawCalls++; Triangles += indexCount / 3;
        }
        /// <summary>Модель «взорвалась»: масштаб или место стали огромными либо нечислом. В игре такого быть не должно.</summary>
        private static bool Broken(in Matrix4x4 m) => !(Mathf.Abs(m.m00) + Mathf.Abs(m.m01) + Mathf.Abs(m.m02) + Mathf.Abs(m.m10) + Mathf.Abs(m.m11) + Mathf.Abs(m.m12) + Mathf.Abs(m.m20) + Mathf.Abs(m.m21) + Mathf.Abs(m.m22) < 200f && Mathf.Abs(m.m03) + Mathf.Abs(m.m13) + Mathf.Abs(m.m23) < 5000f);
        private static readonly HashSet<string> s_Reported = new HashSet<string>();
        private static void Report(Transform t) { string path = t.name; for (Transform k = t.parent; k != null; k = k.parent) path = k.name + "/" + path; if (s_Reported.Add(path)) Debug.LogError("Сломанная модель: " + path); }
        private static void Mat(GpuUniform u, in Matrix4x4 m) { C(GfxCommand.Matrix); C(u.index); C(1); M(m); }
        private static void Vec(GpuUniform u, Vector4 v) { switch (u.type) { case '1': C(GfxCommand.Uniform1); C(u.index); F(v.x); break; case '2': C(GfxCommand.Uniform2); C(u.index); F(v.x); F(v.y); break; case '3': C(GfxCommand.Uniform3); C(u.index); F(v.x); F(v.y); F(v.z); break; default: C(GfxCommand.Uniform4); C(u.index); C(1); F(v.x); F(v.y); F(v.z); F(v.w); break; } }
        private static void State(ShaderPass p, Material m)
        {
            int a = p.blend ? 1 : 0, b = (int)p.srcRGB.Get(m), c = (int)p.dstRGB.Get(m), d = (int)p.srcA.Get(m), e = (int)p.dstA.Get(m), f = (int)p.zwrite.Get(m), g = (int)p.ztest.Get(m), h = (int)p.cull.Get(m), i = (int)p.colorMask.Get(m);
            if (s_LastState >= 0 && s_St[0] == a && s_St[1] == b && s_St[2] == c && s_St[3] == d && s_St[4] == e && s_St[5] == f && s_St[6] == g && s_St[7] == h && s_St[8] == i) return;
            s_LastState = 1; s_St[0] = a; s_St[1] = b; s_St[2] = c; s_St[3] = d; s_St[4] = e; s_St[5] = f; s_St[6] = g; s_St[7] = h; s_St[8] = i; C(GfxCommand.State); for (int k = 0; k < 9; k++) C(s_St[k]);
        }
    }
}
