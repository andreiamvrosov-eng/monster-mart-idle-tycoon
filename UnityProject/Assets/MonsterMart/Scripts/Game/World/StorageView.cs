using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Склад и дроны доставки: дрон прилетает к концу доставки и опускает коробку.</summary>
    public sealed class StorageView
    {
        private const float FlyIn = 1.7f, FlyOut = 1.3f;

        private sealed class Courier
        {
            public ModelInstance Drone, Box;
            public DeliveryOrder Order;
            public float Time;
            public bool Leaving;
            public Vector3 Side;
        }

        private readonly GameSimulation _game;
        private readonly Prop _prop;
        private readonly ObjectPoolManager _pool;
        private readonly Transform _root;
        private readonly List<Courier> _couriers = new List<Courier>();
        private float _time;

        public Vector3 Position { get; private set; }
        public StorageView(GameSimulation game, Transform parent, ObjectPoolManager pool)
        {
            _game = game;
            _pool = pool;
            _root = parent;
            Position = WorldMath.At(game.Building.Layout.Storage.Center);
            _prop = new Prop("Storage", parent, Position, 0);
            Refresh(false);
        }

        /// <summary>Здание выросло: склад переезжает в новый угол.</summary>
        public void Relocate()
        {
            Position = WorldMath.At(_game.Building.Layout.Storage.Center);
            _prop.Place(Position, 0);
        }

        public float Height { get { return _prop.Model.Asset.Bounds.max.y; } }
        public Vector3 Top { get { return Position + Vector3.up * Height; } }
        public Vector3 HalfSize { get { return new Vector3(0.72f, Height * 0.5f, 0.72f); } }

        public void Refresh(bool animate)
        {
            string model = "storage_" + _game.Upgrades.VisualTier("storage");
            if (model == _prop.Name) return;
            if (animate) _prop.Swap(model, 0.9f); else _prop.Show(model);
        }

        public void Bump()
        {
            Transform t = _prop.Model.Transform;
            Tween.Run(t, 1, 0.35f, Ease.Linear, k =>
            {
                float w = Mathf.Sin(k * Mathf.PI * 2.5f) * (1f - k) * 0.07f;
                t.localScale = new Vector3(1f + w * 0.5f, 1f - w, 1f + w * 0.5f);
            });
        }

        /// <summary>Коробка с товаром достигла склада.</summary>
        public void OnDelivered(DeliveryOrder order)
        {
            Bump();
            FxSystem.Dust(Top, 6, 0.35f);
            AudioManager.Play("box", 0.8f);
            foreach (Courier c in _couriers)
            {
                if (c.Order != order || c.Leaving) continue;
                c.Leaving = true;
                c.Time = 0f;
                if (c.Box != null) { _pool.Return(c.Box); c.Box = null; }
                return;
            }
        }

        public void Tick(float dt)
        {
            _time += dt;
            foreach (DeliveryOrder order in _game.Inventory.Orders)
            {
                if (order.TimeLeft > FlyIn || _couriers.Count >= 4 || HasCourier(order)) continue;
                var c = new Courier
                {
                    Order = order, Drone = _pool.TakeModel("drone", _root), Box = _pool.TakeModel("box", _root),
                    Side = new Vector3(Random.Range(1.5f, 4f), 0f, Random.Range(1.5f, 4f))
                };
                _couriers.Add(c);
                AudioManager.PlayRare("drone", 0.8f, 0.5f);
            }
            for (int i = _couriers.Count - 1; i >= 0; i--)
            {
                Courier c = _couriers[i];
                float k;
                if (!c.Leaving) k = 1f - Mathf.Clamp01(c.Order.TimeLeft / FlyIn);
                else
                {
                    c.Time += dt;
                    k = 1f - Mathf.Clamp01(c.Time / FlyOut);
                    if (c.Time >= FlyOut)
                    {
                        _pool.Return(c.Drone);
                        if (c.Box != null) _pool.Return(c.Box);
                        _couriers.RemoveAt(i);
                        continue;
                    }
                }
                float s = 1f - (1f - k) * (1f - k);
                Vector3 hover = Top + Vector3.up * 0.95f, far = hover + new Vector3(0f, 5.5f, 0f) + c.Side;
                Vector3 p = Vector3.Lerp(far, hover, s) + Vector3.up * (Mathf.Sin(_time * 5f + i) * 0.03f);
                Transform t = c.Drone.Transform;
                t.position = p;
                t.rotation = Quaternion.Euler(Mathf.Sin(_time * 4f) * 4f + (1f - s) * 14f, 225f, Mathf.Cos(_time * 3.3f) * 4f);
                for (int r = 0; r < 4; r++)
                {
                    Transform rotor = c.Drone.Bone("r" + r);
                    rotor.localRotation = Quaternion.Euler(0f, _time * 1900f + r * 45f, 0f);
                }
                if (c.Box != null)
                {
                    c.Box.Transform.position = c.Drone.Socket("cargo") - Vector3.up * 0.10f;
                    c.Box.Transform.rotation = Quaternion.Euler(0f, 225f, 0f);
                    c.Box.Transform.localScale = Vector3.one * 0.78f;
                }
            }
        }

        private bool HasCourier(DeliveryOrder order)
        {
            foreach (Courier c in _couriers) if (c.Order == order && !c.Leaving) return true;
            return false;
        }
    }
}
