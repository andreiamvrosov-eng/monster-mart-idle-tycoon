// Мелкие типы движка, на которые ссылается исходник uGUI.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public interface ISerializationCallbackReceiver { void OnBeforeSerialize(); void OnAfterDeserialize(); }
    [Flags] public enum PenStatus { None = 0, Contact = 1, Barrel = 2, Inverted = 4, Eraser = 8 }
    public struct SecondarySpriteTexture
    {
        public string name; public Texture2D texture;
        public static bool operator ==(SecondarySpriteTexture a, SecondarySpriteTexture b) => a.name == b.name && a.texture == b.texture;
        public static bool operator !=(SecondarySpriteTexture a, SecondarySpriteTexture b) => !(a == b);
    }
    public class UnityException : Exception { public UnityException(string m) : base(m) { } }
    internal class UGUIHelpURLAttribute : Attribute { public UGUIHelpURLAttribute(string s) { } }
}
namespace UnityEngine.U2D
{
    public class SpriteAtlas : Object { public bool CanBindTo(Sprite s) => false; }
    public static class SpriteAtlasManager { public static event Action<SpriteAtlas> atlasRegistered; internal static void Unused() => atlasRegistered?.Invoke(null); }
}
namespace UnityEngine.Experimental.Rendering
{
    public enum GraphicsFormat { None }
    public static class GraphicsFormatUtility { public static bool HasAlphaChannel(GraphicsFormat f) => true; public static bool IsAlphaOnlyFormat(GraphicsFormat f) => false; public static bool IsAlphaOnlyFormat(TextureFormat f) => f == TextureFormat.Alpha8; public static bool HasAlphaChannel(TextureFormat f) => true; public static bool IsCrunchFormat(TextureFormat f) => false; }
}
namespace UnityEngine.Sprites
{
    public static class DataUtility
    {
        public static Vector4 GetInnerUV(Sprite s) { Rect r = s.rect; Vector4 b = s.border; float w = s.texture.width, h = s.texture.height; return new Vector4((r.x + b.x) / w, (r.y + b.y) / h, (r.xMax - b.z) / w, (r.yMax - b.w) / h); }
        public static Vector4 GetOuterUV(Sprite s) { Rect r = s.rect; float w = s.texture.width, h = s.texture.height; return new Vector4(r.x / w, r.y / h, r.xMax / w, r.yMax / h); }
        public static Vector4 GetPadding(Sprite s) => Vector4.zero;
        public static Vector2 GetMinSize(Sprite s) => new Vector2(s.border.x + s.border.z, s.border.y + s.border.w);
    }
}
namespace UnityEngineInternal { public static class DisplayInternal { public static bool IsASecondaryDisplayIndex(int i) => false; } }
namespace UnityEngine.UIElements { internal static class Unused { } }
namespace UnityEngine.Pool
{
    public class ObjectPool<T> where T : class
    {
        private readonly Stack<T> m_S = new Stack<T>(); private readonly Func<T> m_New; private readonly Action<T> m_Get, m_Rel;
        public ObjectPool(Func<T> create, Action<T> get = null, Action<T> release = null, Action<T> destroy = null, bool check = true, int cap = 10, int max = 10000) { m_New = create; m_Get = get; m_Rel = release; }
        public T Get() { T t = m_S.Count > 0 ? m_S.Pop() : m_New(); m_Get?.Invoke(t); return t; }
        public PooledObject<T> Get(out T v) { v = Get(); return new PooledObject<T>(v, this); }
        public void Release(T t) { m_Rel?.Invoke(t); m_S.Push(t); }
    }
    public struct PooledObject<T> : IDisposable where T : class { private readonly T m_V; private readonly ObjectPool<T> m_P; internal PooledObject(T v, ObjectPool<T> p) { m_V = v; m_P = p; } public void Dispose() => m_P.Release(m_V); }
    public class CollectionPool<C, I> where C : class, ICollection<I>, new()
    {
        internal static readonly ObjectPool<C> s = new ObjectPool<C>(() => new C(), null, l => l.Clear());
        public static C Get() => s.Get(); public static PooledObject<C> Get(out C v) => s.Get(out v); public static void Release(C c) => s.Release(c);
    }
    public class ListPool<T> : CollectionPool<List<T>, T> { }
    public class HashSetPool<T> : CollectionPool<HashSet<T>, T> { }
    public class DictionaryPool<K, V> : CollectionPool<Dictionary<K, V>, KeyValuePair<K, V>> { }
    public static class GenericPool<T> where T : class, new() { private static readonly ObjectPool<T> s = new ObjectPool<T>(() => new T()); public static T Get() => s.Get(); public static PooledObject<T> Get(out T v) => s.Get(out v); public static void Release(T t) => s.Release(t); }
}
