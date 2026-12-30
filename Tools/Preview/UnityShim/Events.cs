using System;
using System.Collections.Generic;

namespace UnityEngine.Events
{
    public delegate void UnityAction();
    public delegate void UnityAction<T0>(T0 a);
    public delegate void UnityAction<T0, T1>(T0 a, T1 b);
    public delegate void UnityAction<T0, T1, T2>(T0 a, T1 b, T2 c);
    public enum UnityEventCallState { Off, EditorAndRuntime, RuntimeOnly }

    [Serializable]
    public abstract class UnityEventBase
    {
        internal readonly List<Delegate> calls = new List<Delegate>();
        public void RemoveAllListeners() { calls.Clear(); }
        public int GetPersistentEventCount() => 0;
        protected void Add(Delegate d) { calls.Add(d); }
        protected void Remove(Delegate d) { calls.Remove(d); }
        protected Delegate[] Snapshot() => calls.ToArray();
    }

    [Serializable]
    public class UnityEvent : UnityEventBase
    {
        public void AddListener(UnityAction c) { Add(c); }
        public void RemoveListener(UnityAction c) { Remove(c); }
        public void Invoke() { if (calls.Count == 0) return; foreach (Delegate d in Snapshot()) ((UnityAction)d)(); }
    }
    [Serializable]
    public class UnityEvent<T0> : UnityEventBase
    {
        public void AddListener(UnityAction<T0> c) { Add(c); }
        public void RemoveListener(UnityAction<T0> c) { Remove(c); }
        public void Invoke(T0 a) { if (calls.Count == 0) return; foreach (Delegate d in Snapshot()) ((UnityAction<T0>)d)(a); }
    }
    [Serializable]
    public class UnityEvent<T0, T1> : UnityEventBase
    {
        public void AddListener(UnityAction<T0, T1> c) { Add(c); }
        public void RemoveListener(UnityAction<T0, T1> c) { Remove(c); }
        public void Invoke(T0 a, T1 b) { if (calls.Count == 0) return; foreach (Delegate d in Snapshot()) ((UnityAction<T0, T1>)d)(a, b); }
    }
}
