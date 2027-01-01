using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Мусор на полу: убирается касанием или уборщиком.</summary>
    public sealed class LitterView
    {
        private sealed class Item { public Litter Litter; public ModelInstance Model; public float Time; }

        private readonly GameSimulation _game;
        private readonly ObjectPoolManager _pool;
        private readonly Transform _root;
        private readonly List<Item> _items = new List<Item>();

        public LitterView(GameSimulation game, Transform parent, ObjectPoolManager pool)
        {
            _game = game;
            _pool = pool;
            _root = new GameObject("Litter").transform;
            _root.SetParent(parent, false);
            game.Litter.Dropped += Add;
            game.Litter.Cleaned += Cleaned;
            foreach (Litter l in game.Litter.All) Add(l);
        }

        private Vector3 At(Litter l) { return WorldMath.At(l.Position, _game.Building.Layout.HeightAt(l.Position)); }

        private void Add(Litter litter)
        {
            ModelInstance model = _pool.TakeModel("litter_" + Mathf.Clamp(litter.Kind, 0, 3), _root);
            model.Transform.localPosition = At(litter);
            model.Transform.localRotation = Quaternion.Euler(0f, litter.Id * 77f, 0f);
            _items.Add(new Item { Litter = litter, Model = model });
        }

        private void Cleaned(Litter litter, BigNumber coins)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Litter != litter) continue;
                _pool.Return(_items[i].Model);
                _items.RemoveAt(i);
                Vector3 at = At(litter) + Vector3.up * 0.15f;
                FxSystem.Dust(at, 5, 0.25f);
                FxSystem.Sparkle(at, new Color32(190, 255, 245, 255), 7, 0.3f);
                AudioManager.PlayVaried("sweep", coins.IsPositive ? 0.9f : 0.35f, 0.1f);
                return;
            }
        }

        public bool Touch(Ray ray)
        {
            foreach (Item item in _items)
            {
                if (WorldMath.Hit(ray, At(item.Litter) + Vector3.up * 0.1f, new Vector3(0.36f, 0.22f, 0.36f)) < 0f) continue;
                return _game.Litter.Clean(item.Litter.Id);
            }
            return false;
        }

        public void Relocate()
        {
            foreach (Item item in _items) item.Model.Transform.localPosition = At(item.Litter);
        }

        public void Tick(float dt)
        {
            foreach (Item item in _items)
            {
                if (item.Time > 1f) continue;
                item.Time += dt * 3.5f;
                float k = Mathf.Min(1f, item.Time);
                item.Model.Transform.localScale = Vector3.one * Tween.Evaluate(Ease.OutBack, k);
            }
        }
    }
}
