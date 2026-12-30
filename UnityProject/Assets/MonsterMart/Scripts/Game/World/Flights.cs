using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Предметы, летящие по дуге: коробка со склада на полку, товар в корзину, покупка в пакет.</summary>
    public sealed class Flights
    {
        private sealed class Item
        {
            public ModelInstance Model;
            public Vector3 From, To;
            public Transform Target;
            public Vector3 TargetOffset;
            public float Time, Length, Height, Spin, ScaleFrom, ScaleTo;
            public Action Done;
        }

        private readonly List<Item> _items = new List<Item>();
        private readonly Stack<Item> _free = new Stack<Item>();
        private readonly ObjectPoolManager _pool;
        private readonly Transform _root;

        public Flights(Transform parent, ObjectPoolManager pool)
        {
            _pool = pool;
            _root = new GameObject("Flights").transform;
            _root.SetParent(parent, false);
        }

        public void Launch(string model, Vector3 from, Vector3 to, float seconds, float height, float scaleFrom, float scaleTo, Action done)
        {
            Launch(model, from, to, null, Vector3.zero, seconds, height, scaleFrom, scaleTo, done);
        }

        /// <summary>Полёт к движущейся цели, например к корзине покупателя.</summary>
        public void LaunchTo(string model, Vector3 from, Transform target, Vector3 offset, float seconds, float height, float scaleFrom, float scaleTo, Action done)
        {
            Launch(model, from, target.position + offset, target, offset, seconds, height, scaleFrom, scaleTo, done);
        }

        private void Launch(string model, Vector3 from, Vector3 to, Transform target, Vector3 offset, float seconds, float height, float scaleFrom, float scaleTo, Action done)
        {
            Item item = _free.Count > 0 ? _free.Pop() : new Item();
            item.Model = _pool.TakeModel(model, _root);
            item.From = from;
            item.To = to;
            item.Target = target;
            item.TargetOffset = offset;
            item.Time = 0f;
            item.Length = Mathf.Max(0.05f, seconds);
            item.Height = height;
            item.Spin = UnityEngine.Random.Range(-140f, 140f);
            item.ScaleFrom = scaleFrom;
            item.ScaleTo = scaleTo;
            item.Done = done;
            _items.Add(item);
            Apply(item);
        }

        public void Tick(float dt)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                Item item = _items[i];
                item.Time += dt;
                if (item.Target != null) item.To = item.Target.position + item.TargetOffset;
                if (item.Time < item.Length) { Apply(item); continue; }
                _items.RemoveAt(i);
                _pool.Return(item.Model);
                Action done = item.Done;
                item.Done = null;
                item.Model = null;
                item.Target = null;
                _free.Push(item);
                if (done != null) done();
            }
        }

        private static void Apply(Item item)
        {
            float k = item.Time / item.Length, s = k * k * (3f - 2f * k);
            Transform t = item.Model.Transform;
            t.position = Vector3.Lerp(item.From, item.To, s) + Vector3.up * (item.Height * 4f * k * (1f - k));
            t.rotation = Quaternion.Euler(0f, item.Spin * k, 0f);
            t.localScale = Vector3.one * Mathf.Lerp(item.ScaleFrom, item.ScaleTo, s);
        }
    }
}
