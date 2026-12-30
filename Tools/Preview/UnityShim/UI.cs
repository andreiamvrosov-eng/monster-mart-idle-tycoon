// Холсты и отрисовка интерфейса: слой, на который опирается настоящий uGUI.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public enum RenderMode { ScreenSpaceOverlay, ScreenSpaceCamera, WorldSpace }
    [Flags] public enum AdditionalCanvasShaderChannels { None = 0, TexCoord1 = 1, TexCoord2 = 2, TexCoord3 = 4, Normal = 8, Tangent = 16 }
    public enum StandaloneRenderResize { Enabled, Disabled }

    public struct UIVertex
    {
        public Vector3 position, normal; public Vector4 tangent; public Color32 color; public Vector4 uv0, uv1, uv2, uv3;
        public static UIVertex simpleVert = new UIVertex { normal = Vector3.back, tangent = new Vector4(1, 0, 0, -1), color = new Color32(255, 255, 255, 255) };
    }
    public interface ICanvasRaycastFilter { bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera); }

    public sealed class Canvas : Behaviour
    {
        public delegate void WillRenderCanvases();
        public static event WillRenderCanvases preWillRenderCanvases;
        public static event WillRenderCanvases willRenderCanvases;
        private static readonly List<Canvas> s_All = new List<Canvas>();
        private RenderMode m_Mode = RenderMode.ScreenSpaceOverlay; private float m_Scale = 1f; private int m_Order; private bool m_Override;
        internal bool orderDirty = true;
        private readonly List<CanvasRenderer> m_Draw = new List<CanvasRenderer>();
        internal override void OnAttached() { s_All.Add(this); UpdateCanvasRectTransform(); }
        internal override void OnDetached() { s_All.Remove(this); }
        internal override void Enabled() { Drive(); m_GameObject.BroadcastDown(Message.OnCanvasHierarchyChanged); }
        internal override void Disabled() { m_GameObject.BroadcastDown(Message.OnCanvasHierarchyChanged); }
        public RenderMode renderMode { get => isRootCanvas ? m_Mode : rootCanvas.m_Mode; set { m_Mode = value; Drive(); } }
        public bool isRootCanvas { get { Transform p = m_GameObject.transform.parent; return p == null || p.GetComponentInParent<Canvas>(true) == null; } }
        public Canvas rootCanvas { get { Canvas r = this; for (Transform t = transform.parent; t != null; t = t.parent) { Canvas c = t.GetComponent<Canvas>(); if (c != null) r = c; } return r; } }
        public float scaleFactor { get => isRootCanvas ? m_Scale : rootCanvas.m_Scale; set { if (Mathf.Approximately(m_Scale, value)) return; m_Scale = value; Drive(); } }
        public float referencePixelsPerUnit { get; set; } = 100f;
        public bool pixelPerfect { get; set; }
        public bool overridePixelPerfect { get; set; }
        public bool overrideSorting { get => m_Override; set { m_Override = value; } }
        public int sortingOrder { get => m_Order; set { m_Order = value; } }
        public int sortingLayerID { get; set; }
        public string sortingLayerName { get; set; } = "Default";
        public int renderOrder => m_Order;
        public int targetDisplay { get; set; }
        public Camera worldCamera { get; set; }
        public float planeDistance { get; set; } = 100f;
        public float normalizedSortingGridSize { get; set; }
        public bool vertexColorAlwaysGammaSpace { get; set; }
        public AdditionalCanvasShaderChannels additionalShaderChannels { get; set; }
        public Rect pixelRect => new Rect(0, 0, Screen.width, Screen.height);
        public Vector2 renderingDisplaySize => new Vector2(Screen.width, Screen.height);
        public StandaloneRenderResize updateRectTransformForStandalone { get; set; }
        public int cachedSortingLayerValue => 0;
        internal void UpdateCanvasRectTransform() => Drive();
        private void Drive()
        {
            if (m_GameObject == null || !isRootCanvas || m_Mode == RenderMode.WorldSpace || !(transform is RectTransform r)) return;
            r.DriveByCanvas(new Vector2(Screen.width / m_Scale, Screen.height / m_Scale), m_Scale);
        }
        public static Material GetDefaultCanvasMaterial() => s_Default ??= new Material(Shader.Find("UI/Default")) { name = "Default UI Material" };
        public static Material GetDefaultCanvasTextMaterial() => GetDefaultCanvasMaterial();
        public static Material GetETC1SupportedCanvasMaterial() => GetDefaultCanvasMaterial();
        private static Material s_Default;
        public static void ForceUpdateCanvases() { preWillRenderCanvases?.Invoke(); willRenderCanvases?.Invoke(); }

        private static int s_W, s_H;
        internal static void UpdateAll()
        {
            bool resized = s_W != Screen.width || s_H != Screen.height; s_W = Screen.width; s_H = Screen.height;
            if (resized) foreach (Canvas c in s_All.ToArray()) if (c.isActiveAndEnabled) c.Drive();
            ForceUpdateCanvases();
            // Как и в Unity, порядок касаний обновляется каждый кадр вместе с порядком отрисовки.
            for (int i = 0; i < s_All.Count; i++) { Canvas c = s_All[i]; if (c.isActiveAndEnabled && (c.isRootCanvas || c.m_Override)) { c.m_Draw.Clear(); int depth = 0; c.Collect(c.transform, 1f, ref depth, true); } }
        }
        internal static void RenderAll()
        {
            var list = new List<(Canvas c, int order, int index)>();
            for (int i = 0; i < s_All.Count; i++) { Canvas c = s_All[i]; if (c.isActiveAndEnabled && (c.isRootCanvas || c.m_Override) && c.renderMode == RenderMode.ScreenSpaceOverlay) list.Add((c, c.m_Order, i)); }
            if (list.Count == 0) return; list.Sort((a, b) => a.order != b.order ? a.order.CompareTo(b.order) : a.index.CompareTo(b.index));
            FrameRenderer.BeginCanvas();
            foreach (var (c, _, _) in list)
            {
                c.m_Draw.Clear(); int depth = 0; c.Collect(c.transform, 1f, ref depth, true);
                foreach (CanvasRenderer r in c.m_Draw) r.Draw();
            }
        }
        private void Collect(Transform t, float alpha, ref int depth, bool self)
        {
            GameObject g = t.gameObject; if (!g.activeInHierarchy) return;
            if (!self && g.TryGetComponent(out Canvas nested) && (nested.m_Override || !nested.enabled)) return;
            if (g.TryGetComponent(out CanvasGroup group) && group.enabled) alpha = group.ignoreParentGroups ? group.alpha : alpha * group.alpha;
            if (g.TryGetComponent(out CanvasRenderer r)) { r.m_AbsoluteDepth = depth++; r.m_Inherited = alpha; if (alpha > 0.001f && !r.cull && r.HasMesh) m_Draw.Add(r); }
            for (int i = 0; i < t.childCount; i++) Collect(t.GetChild(i), alpha, ref depth, false);
        }
    }

    public sealed class CanvasGroup : Behaviour, ICanvasRaycastFilter
    {
        private float m_Alpha = 1f; private bool m_Interactable = true, m_Blocks = true, m_Ignore;
        public float alpha { get => m_Alpha; set => m_Alpha = value; }
        public bool interactable { get => m_Interactable; set { if (m_Interactable == value) return; m_Interactable = value; Notify(); } }
        public bool blocksRaycasts { get => m_Blocks; set => m_Blocks = value; }
        public bool ignoreParentGroups { get => m_Ignore; set { m_Ignore = value; Notify(); } }
        private void Notify() { if (m_GameObject != null && m_GameObject.activeInHierarchy) m_GameObject.BroadcastDown(Message.OnCanvasGroupChanged); }
        internal override void Enabled() => Notify(); internal override void Disabled() => Notify();
        public bool IsRaycastLocationValid(Vector2 sp, Camera c) => m_Blocks;
    }

    public sealed class CanvasRenderer : Component
    {
        private Mesh m_Mesh; private readonly List<Material> m_Mats = new List<Material>(); private Texture m_Tex, m_AlphaTex; private Color m_Color = Color.white; private Vector4? m_Clip; private int m_Gpu = -1; private int m_Count;
        internal int m_AbsoluteDepth = -1; internal float m_Inherited = 1f;
        internal bool HasMesh => m_Count > 0 && m_Mats.Count > 0 && m_Mats[0] != null;
        public bool cull { get; set; }
        public bool cullTransparentMesh { get; set; }
        public bool hasPopInstruction { get; set; }
        public int popMaterialCount { get; set; }
        public int materialCount { get => m_Mats.Count; set { while (m_Mats.Count > value) m_Mats.RemoveAt(m_Mats.Count - 1); while (m_Mats.Count < value) m_Mats.Add(null); } }
        public int absoluteDepth => m_AbsoluteDepth;
        public int relativeDepth => m_AbsoluteDepth;
        public bool hasMoved => false;
        public bool hasRectClipping => m_Clip.HasValue;
        public Vector2 clippingSoftness { get; set; }
        public void SetMaterial(Material m, int i) { while (m_Mats.Count <= i) m_Mats.Add(null); m_Mats[i] = m; }
        public void SetMaterial(Material m, Texture t) { materialCount = Math.Max(1, materialCount); m_Mats[0] = m; m_Tex = t; }
        public Material GetMaterial() => m_Mats.Count > 0 ? m_Mats[0] : null;
        public Material GetMaterial(int i) => m_Mats[i];
        public void SetPopMaterial(Material m, int i) { }
        public Material GetPopMaterial(int i) => null;
        public void SetTexture(Texture t) => m_Tex = t;
        public void SetAlphaTexture(Texture t) => m_AlphaTex = t;
        public void SetSecondaryTextureCount(int n) { }
        public void SetSecondaryTexture(int i, string n, Texture2D t) { }
        public void SetColor(Color c) => m_Color = c;
        public Color GetColor() => m_Color;
        public void SetAlpha(float a) => m_Color.a = a;
        public float GetAlpha() => m_Color.a;
        public float GetInheritedAlpha() => m_Inherited;
        public void SetMesh(Mesh m)
        {
            m_Mesh = m; m_Count = m.tri.Length; if (m_Count == 0) return;
            if (m_Gpu < 0) m_Gpu = PreviewEngine.Host.Gfx.CreateMesh(); m.dynamic = true; m.Upload(m_Gpu);
        }
        public Mesh GetMesh() => m_Mesh;
        public void Clear() { m_Mesh = null; m_Count = 0; m_Mats.Clear(); m_Tex = null; m_AbsoluteDepth = -1; }
        public void EnableRectClipping(Rect r) => m_Clip = new Vector4(r.xMin, r.yMin, r.xMax, r.yMax);
        public void DisableRectClipping() => m_Clip = null;
        internal override void OnDetached() { if (m_Gpu >= 0) PreviewEngine.Host.Gfx.DeleteMesh(m_Gpu); m_Gpu = -1; }
        internal void Draw()
        {
            Color c = m_Color; c.a *= m_Inherited; if (c.a <= 0.002f) return; Material m = m_Mats[0]; Vector4? clip = null;
            if (m_Clip.HasValue)
            {
                // Прямоугольник отсечения задан в координатах корневого холста, а элемент рисуется в собственных — переводим.
                Canvas root = null; for (Transform t = transform; t != null; t = t.parent) if (t.gameObject.TryGetComponent(out Canvas k)) root = k;
                Matrix4x4 w = transform.worldToLocalMatrix * root.transform.localToWorldMatrix; Vector4 r = m_Clip.Value;
                Vector3 a = w.MultiplyPoint3x4(new Vector3(r.x, r.y)), b = w.MultiplyPoint3x4(new Vector3(r.z, r.w)); clip = new Vector4(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            }
            foreach (ShaderPass p in m.shader.passes) FrameRenderer.Draw(m_Gpu, m_Count, m, p, null, transform.localToWorldMatrix, null, c, m_Tex != null ? m_Tex : Texture2D.whiteTexture, clip);
        }

        public static void SplitUIVertexStreams(List<UIVertex> v, List<Vector3> p, List<Color32> c, List<Vector4> u0, List<Vector4> u1, List<Vector4> u2, List<Vector4> u3, List<Vector3> n, List<Vector4> t, List<int> ind)
        {
            Split(v, p, c, u0, u1, u2, u3, n, t); ind.Clear(); for (int i = 0; i < v.Count; i++) ind.Add(i);
        }
        public static void SplitUIVertexStreams(List<UIVertex> v, List<Vector3> p, List<Color32> c, List<Vector4> u0, List<Vector4> u1, List<Vector3> n, List<Vector4> t, List<int> ind) => SplitUIVertexStreams(v, p, c, u0, u1, new List<Vector4>(), new List<Vector4>(), n, t, ind);
        public static void AddUIVertexStream(List<UIVertex> v, List<Vector3> p, List<Color32> c, List<Vector4> u0, List<Vector4> u1, List<Vector4> u2, List<Vector4> u3, List<Vector3> n, List<Vector4> t) => Split(v, p, c, u0, u1, u2, u3, n, t);
        private static void Split(List<UIVertex> v, List<Vector3> p, List<Color32> c, List<Vector4> u0, List<Vector4> u1, List<Vector4> u2, List<Vector4> u3, List<Vector3> n, List<Vector4> t)
        {
            p.Clear(); c.Clear(); u0.Clear(); u1.Clear(); u2.Clear(); u3.Clear(); n.Clear(); t.Clear();
            foreach (UIVertex x in v) { p.Add(x.position); c.Add(x.color); u0.Add(x.uv0); u1.Add(x.uv1); u2.Add(x.uv2); u3.Add(x.uv3); n.Add(x.normal); t.Add(x.tangent); }
        }
        public static void CreateUIVertexStream(List<UIVertex> v, List<Vector3> p, List<Color32> c, List<Vector4> u0, List<Vector4> u1, List<Vector4> u2, List<Vector4> u3, List<Vector3> n, List<Vector4> t, List<int> ind)
        {
            v.Clear(); foreach (int i in ind) v.Add(new UIVertex { position = p[i], color = c[i], uv0 = u0[i], uv1 = u1[i], uv2 = u2[i], uv3 = u3[i], normal = n[i], tangent = t[i] });
        }
    }

    public static class RectTransformUtility
    {
        public static bool RectangleContainsScreenPoint(RectTransform r, Vector2 p) => RectangleContainsScreenPoint(r, p, null, Vector4.zero);
        public static bool RectangleContainsScreenPoint(RectTransform r, Vector2 p, Camera c) => RectangleContainsScreenPoint(r, p, c, Vector4.zero);
        public static bool RectangleContainsScreenPoint(RectTransform r, Vector2 p, Camera c, Vector4 o)
        {
            if (!ScreenPointToLocalPointInRectangle(r, p, c, out Vector2 l)) return false; Rect q = r.rect; q.xMin += o.x; q.yMin += o.y; q.xMax -= o.z; q.yMax -= o.w; return q.Contains(l);
        }
        public static Vector2 WorldToScreenPoint(Camera c, Vector3 w) => c == null ? new Vector2(w.x, w.y) : (Vector2)c.WorldToScreenPoint(w);
        public static bool ScreenPointToWorldPointInRectangle(RectTransform r, Vector2 p, Camera c, out Vector3 w)
        {
            Ray ray = ScreenPointToRay(c, p); var plane = new Plane(r.rotation * Vector3.back, r.position); w = Vector3.zero;
            if (!plane.Raycast(ray, out float d)) return false; w = ray.GetPoint(d); return true;
        }
        public static bool ScreenPointToLocalPointInRectangle(RectTransform r, Vector2 p, Camera c, out Vector2 l) { l = Vector2.zero; if (!ScreenPointToWorldPointInRectangle(r, p, c, out Vector3 w)) return false; l = r.InverseTransformPoint(w); return true; }
        public static Ray ScreenPointToRay(Camera c, Vector2 p) => c != null ? c.ScreenPointToRay(p) : new Ray(new Vector3(p.x, p.y, -100f), Vector3.forward);
        public static Rect PixelAdjustRect(RectTransform r, Canvas c) => r.rect;
        public static Vector2 PixelAdjustPoint(Vector2 p, Transform e, Canvas c) => p;
        private static readonly Vector3[] s_C = new Vector3[4];
        public static Bounds CalculateRelativeRectTransformBounds(Transform root, Transform child)
        {
            RectTransform[] all = child.GetComponentsInChildren<RectTransform>(false); if (all.Length == 0) return new Bounds(Vector3.zero, Vector3.zero);
            var lo = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue); Vector3 hi = -lo; Matrix4x4 m = root.worldToLocalMatrix;
            foreach (RectTransform r in all) { r.GetWorldCorners(s_C); for (int i = 0; i < 4; i++) { Vector3 v = m.MultiplyPoint3x4(s_C[i]); lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); } }
            var b = new Bounds(lo, Vector3.zero); b.Encapsulate(hi); return b;
        }
        public static Bounds CalculateRelativeRectTransformBounds(Transform t) => CalculateRelativeRectTransformBounds(t, t);
        public static void FlipLayoutOnAxis(RectTransform r, int a, bool k, bool rec) { }
        public static void FlipLayoutAxes(RectTransform r, bool k, bool rec) { }
    }

    public class Font : Object { public static event Action<Font> textureRebuilt; internal static void Unused() => textureRebuilt?.Invoke(null); public bool dynamic => true; public Material material => null; public int fontSize => 0; }
    public struct RaycastHit { public Collider collider; public float distance; public Vector3 point, normal; public Transform transform => null; }
    public class Collider : Component { } public class BoxCollider : Collider { public Vector3 center { get; set; } public Vector3 size { get; set; } }
    public class SpriteRenderer : Renderer { public Sprite sprite { get; set; } }
    public struct SortingLayer { public static int GetLayerValueFromID(int id) => 0; public static int NameToID(string n) => 0; public static bool IsValid(int i) => true; }

    public enum AnimatorControllerParameterType { Float = 1, Int = 3, Bool = 4, Trigger = 9 }
    public class RuntimeAnimatorController : Object { }
    public class Animator : Behaviour { public RuntimeAnimatorController runtimeAnimatorController { get; set; } public bool hasBoundPlayables => false; public void ResetTrigger(string s) { } public void SetTrigger(string s) { } }
}
