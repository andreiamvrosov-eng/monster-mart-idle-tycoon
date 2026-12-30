// Объекты, компоненты, трансформы и жизненный цикл MonoBehaviour на стенде.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace UnityEngine
{
    public class Object
    {
        private static int s_Next = 1;
        internal readonly int m_InstanceID = s_Next++;
        internal bool m_Destroyed;
        private string m_Name = "";
        public virtual string name { get => m_Name; set => m_Name = value; }
        public HideFlags hideFlags { get; set; }
        public int GetInstanceID() => m_InstanceID;
        public override int GetHashCode() => m_InstanceID;
        public override bool Equals(object o) => o is Object u ? this == u : o == null && m_Destroyed;
        public override string ToString() => name + " (" + GetType().FullName + ")";
        public static bool operator ==(Object a, Object b)
        {
            bool an = a is null || a.m_Destroyed, bn = b is null || b.m_Destroyed;
            if (an || bn) return an == bn;
            return ReferenceEquals(a, b);
        }
        public static bool operator !=(Object a, Object b) => !(a == b);
        public static implicit operator bool(Object o) => !(o == null);
        public static void Destroy(Object o) => Destroy(o, 0f);
        public static void Destroy(Object o, float t) { if (o != null) PlayerLoop.ScheduleDestroy(o, t); }
        public static void DestroyImmediate(Object o) { if (o != null) o.DestroyNow(); }
        public static void DestroyImmediate(Object o, bool allowAssets) => DestroyImmediate(o);
        public static void DontDestroyOnLoad(Object o) { }
        internal virtual void DestroyNow() { m_Destroyed = true; }
        public static T FindFirstObjectByType<T>() where T : Object { foreach (T t in PlayerLoop.All<T>(false)) return t; return null; }
        public static T FindAnyObjectByType<T>() where T : Object => FindFirstObjectByType<T>();
        public static T FindObjectOfType<T>() where T : Object => FindFirstObjectByType<T>();
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object => new List<T>(PlayerLoop.All<T>(false)).ToArray();
        public static T[] FindObjectsByType<T>(FindObjectsInactive i, FindObjectsSortMode m) where T : Object => new List<T>(PlayerLoop.All<T>(i == FindObjectsInactive.Include)).ToArray();
        public static T[] FindObjectsOfType<T>() where T : Object => new List<T>(PlayerLoop.All<T>(false)).ToArray();
        public static T Instantiate<T>(T o) where T : Object => throw new NotSupportedException("Instantiate на стенде не поддерживается");
    }

    public class ScriptableObject : Object
    {
        public static T CreateInstance<T>() where T : ScriptableObject => (T)Activator.CreateInstance(typeof(T), true);
        public static ScriptableObject CreateInstance(Type t) => (ScriptableObject)Activator.CreateInstance(t, true);
    }

    public class Component : Object
    {
        internal GameObject m_GameObject;
        public GameObject gameObject => m_GameObject;
        public Transform transform => m_GameObject.transform;
        public string tag { get => "Untagged"; set { } }
        public override string name { get => m_GameObject != null ? m_GameObject.name : ""; set { if (m_GameObject != null) m_GameObject.name = value; } }
        public T GetComponent<T>() => m_GameObject.GetComponent<T>();
        public Component GetComponent(Type t) => m_GameObject.GetComponent(t);
        public bool TryGetComponent<T>(out T c) => m_GameObject.TryGetComponent(out c);
        public bool TryGetComponent(Type t, out Component c) { c = m_GameObject.GetComponent(t); return c != null; }
        public T GetComponentInParent<T>() => m_GameObject.GetComponentInParent<T>();
        public T GetComponentInParent<T>(bool inactive) => m_GameObject.GetComponentInParent<T>(inactive);
        public T GetComponentInChildren<T>() => m_GameObject.GetComponentInChildren<T>(false);
        public T GetComponentInChildren<T>(bool inactive) => m_GameObject.GetComponentInChildren<T>(inactive);
        public T[] GetComponents<T>() => m_GameObject.GetComponents<T>();
        public void GetComponents<T>(List<T> r) => m_GameObject.GetComponents(r);
        public void GetComponents(Type t, List<Component> r) => m_GameObject.GetComponents(t, r);
        public T[] GetComponentsInChildren<T>() => m_GameObject.GetComponentsInChildren<T>(false);
        public T[] GetComponentsInChildren<T>(bool inactive) => m_GameObject.GetComponentsInChildren<T>(inactive);
        public void GetComponentsInChildren<T>(List<T> r) => m_GameObject.GetComponentsInChildren(false, r);
        public void GetComponentsInChildren<T>(bool inactive, List<T> r) => m_GameObject.GetComponentsInChildren(inactive, r);
        public T[] GetComponentsInParent<T>() => m_GameObject.GetComponentsInParent<T>(false);
        public T[] GetComponentsInParent<T>(bool inactive) => m_GameObject.GetComponentsInParent<T>(inactive);
        public void GetComponentsInParent<T>(bool inactive, List<T> r) => m_GameObject.GetComponentsInParent(inactive, r);
        internal virtual void OnAttached() { }
        internal virtual void OnDetached() { }
        internal virtual void OnActiveChanged(bool active) { }
        internal override void DestroyNow()
        {
            if (m_Destroyed) return;
            if (this is Transform) { m_GameObject.DestroyNow(); return; }
            OnActiveChanged(false); OnDetached();
            m_GameObject.m_Components.Remove(this); PlayerLoop.Unregister(this); m_Destroyed = true;
        }
    }

    public class Behaviour : Component
    {
        private bool m_Enabled = true;
        internal bool m_Live;
        public bool enabled { get => m_Enabled; set { if (m_Enabled == value) return; m_Enabled = value; Refresh(); } }
        public bool isActiveAndEnabled => !m_Destroyed && m_Enabled && m_GameObject != null && m_GameObject.activeInHierarchy;
        internal override void OnActiveChanged(bool active) => Refresh(active);
        internal void Refresh() => Refresh(m_GameObject.activeInHierarchy);
        private void Refresh(bool active)
        {
            bool live = active && m_Enabled;
            if (active) EnsureAwake();
            if (live == m_Live) return;
            m_Live = live;
            if (live) Enabled(); else Disabled();
        }
        internal virtual void EnsureAwake() { }
        internal virtual void Enabled() { }
        internal virtual void Disabled() { }
    }

    public class YieldInstruction { }
    public sealed class WaitForSeconds : YieldInstruction { internal float s; public WaitForSeconds(float s) { this.s = s; } }
    public sealed class WaitForEndOfFrame : YieldInstruction { }
    public sealed class WaitForFixedUpdate : YieldInstruction { }
    public abstract class CustomYieldInstruction : IEnumerator { public abstract bool keepWaiting { get; } public object Current => null; public bool MoveNext() => keepWaiting; public virtual void Reset() { } }
    public class WaitForSecondsRealtime : CustomYieldInstruction { private float m_Until = -1; private readonly float m_S; public WaitForSecondsRealtime(float s) { m_S = s; } public override bool keepWaiting { get { if (m_Until < 0) m_Until = Time.realtimeSinceStartup + m_S; return Time.realtimeSinceStartup < m_Until; } } }
    public sealed class WaitUntil : CustomYieldInstruction { private readonly Func<bool> m_P; public WaitUntil(Func<bool> p) { m_P = p; } public override bool keepWaiting => !m_P(); }
    public class AsyncOperation : YieldInstruction { public bool isDone => true; public float progress => 1f; }

    public sealed class Coroutine : YieldInstruction
    {
        internal readonly Stack<IEnumerator> stack = new Stack<IEnumerator>();
        internal float wait; internal Coroutine child; internal bool done;
        internal bool Step(float dt)
        {
            if (done) return false;
            if (wait > 0f) { wait -= dt; if (wait > 0f) return true; }
            if (child != null) { if (!child.done) return true; child = null; }
            while (stack.Count > 0)
            {
                IEnumerator e = stack.Peek();
                if (!e.MoveNext()) { stack.Pop(); continue; }
                object c = e.Current;
                if (c is WaitForSeconds w) wait = w.s; else if (c is Coroutine k) child = k; else if (c is IEnumerator n) { stack.Push(n); continue; }
                return true;
            }
            done = true; return false;
        }
    }

    public class MonoBehaviour : Behaviour
    {
        internal bool m_Awake, m_Started;
        internal Action m_Update, m_LateUpdate, m_FixedUpdate;
        internal readonly List<Coroutine> m_Coroutines = new List<Coroutine>();
        internal MessageTable m_Table;
        internal override void OnAttached() { m_Table = MessageTable.For(GetType()); PlayerLoop.Register(this); }
        internal override void EnsureAwake() { if (m_Awake) return; m_Awake = true; m_Table ??= MessageTable.For(GetType()); m_Table.Call(this, Message.Awake); }
        internal override void Enabled() { PlayerLoop.Enable(this); m_Table.Call(this, Message.OnEnable); }
        internal override void Disabled() { PlayerLoop.Disable(this); m_Table.Call(this, Message.OnDisable); if (!m_GameObject.activeInHierarchy) m_Coroutines.Clear(); }
        internal override void OnDetached() { if (m_Awake) m_Table.Call(this, Message.OnDestroy); m_Coroutines.Clear(); }
        public Coroutine StartCoroutine(IEnumerator e) { var c = new Coroutine(); c.stack.Push(e); if (c.Step(0f)) m_Coroutines.Add(c); return c; }
        public void StopCoroutine(Coroutine c) { if (c != null) { c.done = true; m_Coroutines.Remove(c); } }
        public void StopCoroutine(IEnumerator e) { m_Coroutines.RemoveAll(c => c.stack.Contains(e)); }
        public void StopAllCoroutines() { foreach (Coroutine c in m_Coroutines) c.done = true; m_Coroutines.Clear(); }
        public static void print(object o) => Debug.Log(o);
        protected void MarkDirty() { }
        public bool useGUILayout { get; set; }
        public bool destroyCancellationTokenRaised => false;
    }

    internal enum Message { Awake, OnEnable, OnDisable, OnDestroy, Start, Update, LateUpdate, FixedUpdate, OnRectTransformDimensionsChange, OnChildRectTransformDimensionsChange, OnBeforeTransformParentChanged, OnTransformParentChanged, OnTransformChildrenChanged, OnCanvasGroupChanged, OnCanvasHierarchyChanged, OnApplicationPause, OnApplicationFocus, OnApplicationQuit, Count }

    internal sealed class MessageTable
    {
        private static readonly Dictionary<Type, MessageTable> s_Cache = new Dictionary<Type, MessageTable>();
        private static readonly string[] s_Names = Enum.GetNames(typeof(Message));
        private readonly MethodInfo[] m_Methods = new MethodInfo[(int)Message.Count];
        internal int order;
        internal static MessageTable For(Type type)
        {
            if (s_Cache.TryGetValue(type, out MessageTable t)) return t;
            t = new MessageTable();
            for (int i = 0; i < (int)Message.Count; i++)
                for (Type k = type; k != null && k != typeof(MonoBehaviour); k = k.BaseType)
                {
                    MethodInfo m = k.GetMethod(s_Names[i], BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                    if (m == null) continue; t.m_Methods[i] = m; break;
                }
            var order = (DefaultExecutionOrder)Attribute.GetCustomAttribute(type, typeof(DefaultExecutionOrder));
            t.order = order != null ? order.order : 0;
            s_Cache[type] = t; return t;
        }
        internal bool Has(Message m) => m_Methods[(int)m] != null;
        internal Action Bind(MonoBehaviour b, Message m) => m_Methods[(int)m] == null ? null : (Action)Delegate.CreateDelegate(typeof(Action), b, m_Methods[(int)m]);
        internal void Call(MonoBehaviour b, Message m, object arg = null)
        {
            MethodInfo f = m_Methods[(int)m]; if (f == null) return;
            try
            {
                if (f.GetParameters().Length == 0) ((Action)Delegate.CreateDelegate(typeof(Action), b, f))();
                else ((Action<bool>)Delegate.CreateDelegate(typeof(Action<bool>), b, f))((bool)arg);
            }
            catch (Exception e) { Debug.LogException(e, b); }
        }
    }

    public sealed class GameObject : Object
    {
        internal readonly List<Component> m_Components = new List<Component>();
        internal Transform m_Transform;
        private bool m_ActiveSelf = true;
        internal bool m_ActiveInHierarchy;
        public int layer { get; set; }
        public string tag { get; set; } = "Untagged";
        public bool isStatic { get; set; }
        public GameObject() : this("New Game Object") { }
        public GameObject(string n) { name = n; Init(null); }
        public GameObject(string n, params Type[] types) { name = n; Init(types); }
        private void Init(Type[] types)
        {
            bool rect = false; if (types != null) foreach (Type t in types) if (t == typeof(RectTransform) || NeedsRect(t)) rect = true;
            m_Transform = rect ? new RectTransform() : new Transform();
            m_Transform.m_GameObject = this; m_Components.Add(m_Transform);
            m_ActiveInHierarchy = true; PlayerLoop.AddRoot(m_Transform);
            if (types != null) foreach (Type t in types) if (t != typeof(RectTransform) && t != typeof(Transform)) AddComponent(t);
        }
        private static bool NeedsRect(Type t) { foreach (RequireComponent r in t.GetCustomAttributes(typeof(RequireComponent), true)) if (r.m_Type0 == typeof(RectTransform) || r.m_Type1 == typeof(RectTransform)) return true; return t == typeof(Canvas); }
        public Transform transform => m_Transform;
        public GameObject gameObject => this;
        public bool activeSelf => m_ActiveSelf;
        public bool activeInHierarchy => m_ActiveInHierarchy;
        public SceneManagement.Scene scene => default;
        public void SetActive(bool v) { if (m_ActiveSelf == v || m_Destroyed) return; m_ActiveSelf = v; UpdateActive(); }
        internal void UpdateActive()
        {
            bool parent = m_Transform.parent == null || m_Transform.parent.m_GameObject.m_ActiveInHierarchy, now = parent && m_ActiveSelf;
            if (now == m_ActiveInHierarchy) return;
            m_ActiveInHierarchy = now;
            foreach (Component c in m_Components.ToArray()) if (!c.m_Destroyed) c.OnActiveChanged(now);
            for (int i = 0; i < m_Transform.childCount; i++) m_Transform.GetChild(i).m_GameObject.UpdateActive();
        }
        public T AddComponent<T>() where T : Component => (T)AddComponent(typeof(T));
        public Component AddComponent(Type t)
        {
            foreach (RequireComponent r in t.GetCustomAttributes(typeof(RequireComponent), true)) { Need(r.m_Type0); Need(r.m_Type1); Need(r.m_Type2); }
            if (typeof(Transform).IsAssignableFrom(t))
            {
                if (t == typeof(RectTransform) && !(m_Transform is RectTransform)) UpgradeToRect();
                return m_Transform;
            }
            if (t == typeof(Canvas) && !(m_Transform is RectTransform)) UpgradeToRect();
            var c = (Component)Activator.CreateInstance(t, true);
            c.m_GameObject = this; m_Components.Add(c); c.OnAttached();
            if (m_ActiveInHierarchy) c.OnActiveChanged(true);
            return c;
        }
        private void Need(Type t) { if (t != null && GetComponent(t) == null) AddComponent(t); }
        private void UpgradeToRect()
        {
            Transform old = m_Transform; var r = new RectTransform { m_GameObject = this };
            r.TakeOver(old); m_Transform = r; m_Components[m_Components.IndexOf(old)] = r; old.m_Destroyed = true;
        }
        public T GetComponent<T>() { foreach (Component c in m_Components) if (c is T t) return t; return default; }
        public Component GetComponent(Type t) { foreach (Component c in m_Components) if (t.IsInstanceOfType(c)) return c; return null; }
        public bool TryGetComponent<T>(out T r) { foreach (Component c in m_Components) if (c is T t) { r = t; return true; } r = default; return false; }
        public T[] GetComponents<T>() { var l = new List<T>(); GetComponents(l); return l.ToArray(); }
        public void GetComponents<T>(List<T> l) { l.Clear(); foreach (Component c in m_Components) if (c is T t) l.Add(t); }
        public void GetComponents(Type type, List<Component> l) { l.Clear(); foreach (Component c in m_Components) if (type.IsInstanceOfType(c)) l.Add(c); }
        public T GetComponentInParent<T>() => GetComponentInParent<T>(false);
        public T GetComponentInParent<T>(bool inactive) { for (Transform t = m_Transform; t != null; t = t.parent) if (inactive || t.m_GameObject.activeInHierarchy) { T c = t.m_GameObject.GetComponent<T>(); if (c != null) return c; } return default; }
        public T[] GetComponentsInParent<T>(bool inactive) { var l = new List<T>(); GetComponentsInParent(inactive, l); return l.ToArray(); }
        public void GetComponentsInParent<T>(bool inactive, List<T> l) { l.Clear(); for (Transform t = m_Transform; t != null; t = t.parent) if (inactive || t.m_GameObject.activeInHierarchy) foreach (Component c in t.m_GameObject.m_Components) if (c is T k) l.Add(k); }
        public T GetComponentInChildren<T>(bool inactive = false) { var l = new List<T>(); Collect(this, inactive, l, true); return l.Count > 0 ? l[0] : default; }
        public T[] GetComponentsInChildren<T>(bool inactive = false) { var l = new List<T>(); Collect(this, inactive, l, false); return l.ToArray(); }
        public void GetComponentsInChildren<T>(bool inactive, List<T> l) { l.Clear(); Collect(this, inactive, l, false); }
        private static void Collect<T>(GameObject g, bool inactive, List<T> l, bool first)
        {
            if (!inactive && !g.activeInHierarchy) return;
            foreach (Component c in g.m_Components) if (c is T t) { l.Add(t); if (first) return; }
            for (int i = 0; i < g.m_Transform.childCount; i++) { Collect(g.m_Transform.GetChild(i).m_GameObject, inactive, l, first); if (first && l.Count > 0) return; }
        }
        internal void Broadcast(Message m, object arg = null) { for (int i = 0; i < m_Components.Count; i++) if (m_Components[i] is MonoBehaviour b && b.m_Awake) b.m_Table.Call(b, m, arg); }
        internal bool Listens(Message m) { for (int i = 0; i < m_Components.Count; i++) if (m_Components[i] is MonoBehaviour b && b.m_Table != null && b.m_Table.Has(m)) return true; return false; }
        internal override void DestroyNow()
        {
            if (m_Destroyed) return;
            for (int i = m_Transform.childCount - 1; i >= 0; i--) m_Transform.GetChild(i).m_GameObject.DestroyNow();
            m_ActiveInHierarchy = false;
            Component[] all = m_Components.ToArray();
            foreach (Component c in all) c.OnActiveChanged(false);
            foreach (Component c in all) { c.OnDetached(); PlayerLoop.Unregister(c); c.m_Destroyed = true; }
            m_Transform.Detach(); m_Destroyed = true;
        }
        public static GameObject Find(string n) { foreach (Transform t in PlayerLoop.Roots) { if (t.name == n) return t.gameObject; } return null; }
        public static GameObject CreatePrimitive(PrimitiveType t) => throw new NotSupportedException();
        public void SendMessage(string n, SendMessageOptions o) { }
    }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public class Transform : Component, IEnumerable
    {
        internal Transform m_Parent;
        internal readonly List<Transform> m_Children = new List<Transform>();
        internal Vector3 m_LocalPosition, m_LocalScale = Vector3.one;
        internal Quaternion m_LocalRotation = Quaternion.identity;
        private Matrix4x4 m_L2W = Matrix4x4.identity;
        private bool m_Dirty = true;
        internal int m_Version;
        public bool hasChanged { get; set; } = true;
        internal void TakeOver(Transform o)
        {
            m_LocalPosition = o.m_LocalPosition; m_LocalRotation = o.m_LocalRotation; m_LocalScale = o.m_LocalScale; m_Parent = o.m_Parent;
            if (m_Parent != null) m_Parent.m_Children[m_Parent.m_Children.IndexOf(o)] = this; else PlayerLoop.ReplaceRoot(o, this);
            foreach (Transform c in o.m_Children) { c.m_Parent = this; m_Children.Add(c); }
            o.m_Children.Clear();
        }
        internal void Detach() { if (m_Parent != null) { Transform p = m_Parent; p.m_Children.Remove(this); m_Parent = null; if (!p.m_Destroyed && p.m_GameObject.activeInHierarchy) p.m_GameObject.Broadcast(Message.OnTransformChildrenChanged); } else PlayerLoop.RemoveRoot(this); }
        internal virtual void Changed() { MarkDirty(); }
        internal void MarkDirty()
        {
            hasChanged = true; m_Version++;
            if (m_Dirty) return; m_Dirty = true;
            for (int i = 0; i < m_Children.Count; i++) m_Children[i].MarkDirty();
        }
        internal virtual Vector3 LocalPosition => m_LocalPosition;
        public virtual Vector3 localPosition { get => LocalPosition; set { m_LocalPosition = value; Changed(); } }
        public Quaternion localRotation { get => m_LocalRotation; set { m_LocalRotation = value; Changed(); } }
        public Vector3 localEulerAngles { get => m_LocalRotation.eulerAngles; set => localRotation = Quaternion.Euler(value); }
        public Vector3 localScale { get => m_LocalScale; set { m_LocalScale = value; Changed(); } }
        public Matrix4x4 localToWorldMatrix
        {
            get
            {
                if (!m_Dirty) return m_L2W;
                Matrix4x4 l = Matrix4x4.TRS(LocalPosition, m_LocalRotation, m_LocalScale);
                m_L2W = m_Parent != null ? m_Parent.localToWorldMatrix * l : l; m_Dirty = false; return m_L2W;
            }
        }
        public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;
        public Vector3 position { get => localToWorldMatrix.GetColumn(3); set => localPosition = m_Parent != null ? m_Parent.InverseTransformPoint(value) : value; }
        public Quaternion rotation { get { Quaternion q = m_LocalRotation; for (Transform t = m_Parent; t != null; t = t.m_Parent) q = t.m_LocalRotation * q; return q; } set => localRotation = m_Parent != null ? Quaternion.Inverse(m_Parent.rotation) * value : value; }
        public Vector3 eulerAngles { get => rotation.eulerAngles; set => rotation = Quaternion.Euler(value); }
        public Vector3 lossyScale => localToWorldMatrix.lossyScale;
        public Vector3 forward { get => rotation * Vector3.forward; set => rotation = Quaternion.LookRotation(value); }
        public Vector3 up { get => rotation * Vector3.up; set => rotation = Quaternion.FromToRotation(Vector3.up, value); }
        public Vector3 right { get => rotation * Vector3.right; set => rotation = Quaternion.FromToRotation(Vector3.right, value); }
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { position = p; rotation = r; }
        public void SetLocalPositionAndRotation(Vector3 p, Quaternion r) { localPosition = p; localRotation = r; }
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p);
        public Vector3 TransformPoint(float x, float y, float z) => TransformPoint(new Vector3(x, y, z));
        public Vector3 InverseTransformPoint(Vector3 p) => worldToLocalMatrix.MultiplyPoint3x4(p);
        public Vector3 TransformDirection(Vector3 d) => rotation * d;
        public Vector3 InverseTransformDirection(Vector3 d) => Quaternion.Inverse(rotation) * d;
        public Vector3 TransformVector(Vector3 d) => localToWorldMatrix.MultiplyVector(d);
        public Vector3 InverseTransformVector(Vector3 d) => worldToLocalMatrix.MultiplyVector(d);
        public void Translate(Vector3 v) => position += rotation * v;
        public void Translate(Vector3 v, Space s) => position += s == Space.World ? v : rotation * v;
        public void Rotate(Vector3 e) => localRotation = m_LocalRotation * Quaternion.Euler(e);
        public void Rotate(float x, float y, float z) => Rotate(new Vector3(x, y, z));
        public void Rotate(Vector3 axis, float angle) => localRotation = m_LocalRotation * Quaternion.AngleAxis(angle, axis);
        public void LookAt(Vector3 p) => rotation = Quaternion.LookRotation(p - position);
        public void LookAt(Transform t) => LookAt(t.position);
        public Transform parent { get => m_Parent; set => SetParent(value, true); }
        public Transform root { get { Transform t = this; while (t.m_Parent != null) t = t.m_Parent; return t; } }
        public void SetParent(Transform p) => SetParent(p, true);
        public virtual void SetParent(Transform p, bool worldPositionStays)
        {
            if (ReferenceEquals(p, m_Parent)) return;
            Vector3 wp = position; Quaternion wr = rotation; Vector3 ws = lossyScale;
            m_GameObject.BroadcastDown(Message.OnBeforeTransformParentChanged);
            Transform old = m_Parent;
            if (old != null) old.m_Children.Remove(this); else PlayerLoop.RemoveRoot(this);
            m_Parent = p;
            if (p != null) p.m_Children.Add(this); else PlayerLoop.AddRoot(this);
            if (worldPositionStays && !(this is RectTransform))
            {
                position = wp; rotation = wr;
                if (p != null) { Vector3 s = p.lossyScale; m_LocalScale = new Vector3(s.x != 0 ? ws.x / s.x : 1, s.y != 0 ? ws.y / s.y : 1, s.z != 0 ? ws.z / s.z : 1); } else m_LocalScale = ws;
            }
            m_Dirty = false; MarkDirty(); ParentChanged();
            m_GameObject.UpdateActive();
            m_GameObject.BroadcastDown(Message.OnTransformParentChanged);
            if (old != null && !old.m_Destroyed) old.m_GameObject.Broadcast(Message.OnTransformChildrenChanged);
            if (p != null) p.m_GameObject.Broadcast(Message.OnTransformChildrenChanged);
        }
        internal virtual void ParentChanged() { }
        public int childCount => m_Children.Count;
        public Transform GetChild(int i) => m_Children[i];
        public int GetSiblingIndex() => m_Parent != null ? m_Parent.m_Children.IndexOf(this) : PlayerLoop.Roots.IndexOf(this);
        public void SetSiblingIndex(int i) { List<Transform> l = m_Parent != null ? m_Parent.m_Children : PlayerLoop.Roots; l.Remove(this); l.Insert(Mathf.Clamp(i, 0, l.Count), this); if (m_Parent != null) m_Parent.m_GameObject.Broadcast(Message.OnTransformChildrenChanged); }
        public void SetAsFirstSibling() => SetSiblingIndex(0);
        public void SetAsLastSibling() => SetSiblingIndex(int.MaxValue);
        public bool IsChildOf(Transform p) { for (Transform t = this; t != null; t = t.m_Parent) if (ReferenceEquals(t, p)) return true; return false; }
        public void DetachChildren() { while (m_Children.Count > 0) m_Children[0].SetParent(null, true); }
        public Transform Find(string path)
        {
            Transform t = this;
            foreach (string n in path.Split('/')) { Transform f = null; foreach (Transform c in t.m_Children) if (c.name == n) { f = c; break; } if (f == null) return null; t = f; }
            return t;
        }
        public IEnumerator GetEnumerator() => m_Children.ToArray().GetEnumerator();
    }

    internal static class HierarchyMessages
    {
        internal static void BroadcastDown(this GameObject g, Message m)
        {
            g.Broadcast(m); Transform t = g.transform;
            for (int i = 0; i < t.childCount; i++) t.GetChild(i).gameObject.BroadcastDown(m);
        }
    }

    [Flags] public enum DrivenTransformProperties { None = 0, All = -1, AnchoredPositionX = 2, AnchoredPositionY = 4, AnchoredPositionZ = 8, Rotation = 16, ScaleX = 32, ScaleY = 64, ScaleZ = 128, AnchorMinX = 256, AnchorMinY = 512, AnchorMaxX = 1024, AnchorMaxY = 2048, SizeDeltaX = 4096, SizeDeltaY = 8192, PivotX = 16384, PivotY = 32768, AnchoredPosition = 6, AnchoredPosition3D = 14, Scale = 224, AnchorMin = 768, AnchorMax = 3072, Anchors = 3840, SizeDelta = 12288, Pivot = 49152 }
    public struct DrivenRectTransformTracker { public void Add(Object d, RectTransform r, DrivenTransformProperties p) { } public void Clear() { } public void Clear(bool revert) { } }

    public sealed class RectTransform : Transform
    {
        public enum Edge { Left, Right, Top, Bottom }
        public enum Axis { Horizontal, Vertical }
        public delegate void ReapplyDrivenProperties(RectTransform t);
        public static event ReapplyDrivenProperties reapplyDrivenProperties;
        private Vector2 m_AnchorMin = new Vector2(0.5f, 0.5f), m_AnchorMax = new Vector2(0.5f, 0.5f), m_Anchored, m_SizeDelta = new Vector2(100, 100), m_Pivot = new Vector2(0.5f, 0.5f);
        private float m_Z;
        private Vector2 m_Size = new Vector2(100, 100);
        private Vector3 m_ComputedLocal;
        internal Canvas m_DrivenByCanvas;
        public Object drivenByObject => null;
        public bool sendChildDimensionsChange { get; set; }
        public void ForceUpdateRectTransforms() { }
        internal static void SendReapply(RectTransform t) => reapplyDrivenProperties?.Invoke(t);
        internal override Vector3 LocalPosition => m_ComputedLocal;
        internal override void OnAttached() { Recalculate(false); }
        private Vector2 ParentSize(out Vector2 min) { if (m_Parent is RectTransform p) { min = new Vector2(-p.m_Pivot.x * p.m_Size.x, -p.m_Pivot.y * p.m_Size.y); return p.m_Size; } min = default; return default; }
        internal void Recalculate(bool notify)
        {
            Vector2 ps = ParentSize(out Vector2 pmin), old = m_Size;
            m_Size = new Vector2(ps.x * (m_AnchorMax.x - m_AnchorMin.x) + m_SizeDelta.x, ps.y * (m_AnchorMax.y - m_AnchorMin.y) + m_SizeDelta.y);
            var local = new Vector3(
                pmin.x + ps.x * Mathf.LerpUnclamped(m_AnchorMin.x, m_AnchorMax.x, m_Pivot.x) + m_Anchored.x,
                pmin.y + ps.y * Mathf.LerpUnclamped(m_AnchorMin.y, m_AnchorMax.y, m_Pivot.y) + m_Anchored.y, m_Z);
            bool moved = !local.Equals(m_ComputedLocal), resized = !old.Equals(m_Size);
            if (moved) { m_ComputedLocal = local; m_LocalPosition = local; }
            if (moved || resized) MarkDirty();
            if (!resized) return;
            PropagateSize(notify);
        }
        internal void PropagateSize(bool notify)
        {
            for (int i = 0; i < m_Children.Count; i++) if (m_Children[i] is RectTransform r) r.Recalculate(notify);
            if (!notify || m_GameObject == null || !m_GameObject.activeInHierarchy) return;
            m_GameObject.Broadcast(Message.OnRectTransformDimensionsChange);
            if (m_Parent is RectTransform p && p.sendChildDimensionsChange) p.m_GameObject.Broadcast(Message.OnChildRectTransformDimensionsChange);
        }
        internal override void Changed() { MarkDirty(); }
        internal override void ParentChanged() { Recalculate(true); }
        internal void PivotChanged() { for (int i = 0; i < m_Children.Count; i++) if (m_Children[i] is RectTransform r) r.Recalculate(true); if (m_GameObject.activeInHierarchy) m_GameObject.Broadcast(Message.OnRectTransformDimensionsChange); }
        public Rect rect => new Rect(-m_Pivot.x * m_Size.x, -m_Pivot.y * m_Size.y, m_Size.x, m_Size.y);
        public Vector2 anchorMin { get => m_AnchorMin; set { if (m_AnchorMin.Equals(value)) return; m_AnchorMin = value; Recalculate(true); } }
        public Vector2 anchorMax { get => m_AnchorMax; set { if (m_AnchorMax.Equals(value)) return; m_AnchorMax = value; Recalculate(true); } }
        public Vector2 anchoredPosition { get => m_Anchored; set { if (m_Anchored.Equals(value)) return; m_Anchored = value; Recalculate(true); } }
        public Vector3 anchoredPosition3D { get => new Vector3(m_Anchored.x, m_Anchored.y, m_Z); set { m_Anchored = value; m_Z = value.z; Recalculate(true); } }
        public Vector2 sizeDelta { get => m_SizeDelta; set { if (m_SizeDelta.Equals(value)) return; m_SizeDelta = value; Recalculate(true); } }
        public Vector2 pivot { get => m_Pivot; set { if (m_Pivot.Equals(value)) return; m_Pivot = value; Recalculate(true); PivotChanged(); } }
        public Vector2 offsetMin { get => m_Anchored - Vector2.Scale(m_SizeDelta, m_Pivot); set { Vector2 d = value - offsetMin; m_SizeDelta -= d; m_Anchored += Vector2.Scale(d, Vector2.one - m_Pivot); Recalculate(true); } }
        public Vector2 offsetMax { get => m_Anchored + Vector2.Scale(m_SizeDelta, Vector2.one - m_Pivot); set { Vector2 d = value - offsetMax; m_SizeDelta += d; m_Anchored += Vector2.Scale(d, m_Pivot); Recalculate(true); } }
        public override Vector3 localPosition
        {
            get => m_ComputedLocal;
            set { Vector3 d = value - m_ComputedLocal; m_Anchored += new Vector2(d.x, d.y); m_Z = value.z; Recalculate(true); }
        }
        public void SetSizeWithCurrentAnchors(Axis axis, float size)
        {
            Vector2 ps = ParentSize(out _); Vector2 sd = m_SizeDelta; int i = (int)axis;
            sd[i] = size - ps[i] * (m_AnchorMax[i] - m_AnchorMin[i]); sizeDelta = sd;
        }
        public void SetInsetAndSizeFromParentEdge(Edge edge, float inset, float size)
        {
            int i = edge == Edge.Top || edge == Edge.Bottom ? 1 : 0; bool end = edge == Edge.Top || edge == Edge.Right; float v = end ? 1 : 0;
            Vector2 a = m_AnchorMin; a[i] = v; m_AnchorMin = a; a = m_AnchorMax; a[i] = v; m_AnchorMax = a;
            Vector2 s = m_SizeDelta; s[i] = size; m_SizeDelta = s;
            Vector2 p = m_Anchored; p[i] = end ? -inset - size * (1 - m_Pivot[i]) : inset + size * m_Pivot[i]; m_Anchored = p; Recalculate(true);
        }
        public void GetLocalCorners(Vector3[] c) { Rect r = rect; c[0] = new Vector3(r.x, r.y); c[1] = new Vector3(r.x, r.yMax); c[2] = new Vector3(r.xMax, r.yMax); c[3] = new Vector3(r.xMax, r.y); }
        public void GetWorldCorners(Vector3[] c) { GetLocalCorners(c); Matrix4x4 m = localToWorldMatrix; for (int i = 0; i < 4; i++) c[i] = m.MultiplyPoint3x4(c[i]); }
        internal void DriveByCanvas(Vector2 size, float scale)
        {
            m_AnchorMin = m_AnchorMax = Vector2.zero; m_Pivot = new Vector2(0.5f, 0.5f); m_SizeDelta = size; m_Anchored = size * scale * 0.5f; m_Z = 0f;
            var s = new Vector3(scale, scale, scale); if (!m_LocalScale.Equals(s)) { m_LocalScale = s; MarkDirty(); }
            Recalculate(true);
        }
    }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { public string name => "Main"; public bool isLoaded => true; public int buildIndex => 0; public bool IsValid() => true; public GameObject[] GetRootGameObjects() { var l = new List<GameObject>(); foreach (Transform t in PlayerLoop.Roots) l.Add(t.gameObject); return l.ToArray(); } }
    public enum LoadSceneMode { Single, Additive }
    public static class SceneManager
    {
        public static event UnityEngine.Events.UnityAction<Scene, LoadSceneMode> sceneLoaded;
        internal static void Raise() => sceneLoaded?.Invoke(default, LoadSceneMode.Single);
        public static Scene GetActiveScene() => default;
        public static void LoadScene(int i) => PlayerLoop.RequestReload();
        public static void LoadScene(string n) => PlayerLoop.RequestReload();
    }
}
