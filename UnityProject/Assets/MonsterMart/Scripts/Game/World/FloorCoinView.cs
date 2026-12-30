using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Монеты, оброненные покупателями: вращаются на полу, собираются касанием.</summary>
    public sealed class FloorCoinView
    {
        private sealed class Item { public FloorCoin Coin; public ModelInstance Model; public float Time; }

        private readonly GameSimulation _game;
        private readonly ObjectPoolManager _pool;
        private readonly Transform _root;
        private readonly List<Item> _items = new List<Item>();

        public FloorCoinView(GameSimulation game, Transform parent, ObjectPoolManager pool)
        {
            _game = game;
            _pool = pool;
            _root = new GameObject("FloorCoins").transform;
            _root.SetParent(parent, false);
            game.FloorCoins.Dropped += Add;
            game.FloorCoins.Collected += Collected;
            foreach (FloorCoin coin in game.FloorCoins.Coins) Add(coin);
        }

        private void Add(FloorCoin coin)
        {
            _items.Add(new Item { Coin = coin, Model = _pool.TakeModel("coin", _root) });
        }

        private void Collected(FloorCoin coin, bool byPlayer)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i].Coin != coin) continue;
                _pool.Return(_items[i].Model);
                _items.RemoveAt(i);
                Vector3 at = WorldMath.At(coin.Position, _game.Building.Layout.HeightAt(coin.Position) + 0.35f);
                FxSystem.Coins(at, byPlayer ? 6 : 3);
                AudioManager.PlayVaried("coin", byPlayer ? 0.9f : 0.5f);
                return;
            }
        }

        /// <summary>Собрать монету под пальцем.</summary>
        public bool Touch(Ray ray)
        {
            foreach (Item item in _items)
            {
                if (WorldMath.Hit(ray, item.Model.Transform.position, new Vector3(0.34f, 0.34f, 0.34f)) < 0f) continue;
                return _game.FloorCoins.Collect(item.Coin.Id);
            }
            return false;
        }

        public void Tick(float dt, GroundMarks marks)
        {
            foreach (Item item in _items)
            {
                item.Time += dt;
                float drop = Mathf.Max(0f, 1f - item.Time * 3f);
                float floor = _game.Building.Layout.HeightAt(item.Coin.Position);
                Vector3 at = WorldMath.At(item.Coin.Position, floor + 0.24f + Mathf.Sin(item.Time * 3.4f) * 0.035f + drop * drop * 0.9f);
                Transform t = item.Model.Transform;
                t.localPosition = at;
                t.localRotation = Quaternion.Euler(0f, item.Time * 150f, 0f);
                // Перед исчезновением монета мигает.
                float blink = item.Coin.TimeLeft < 4f ? 0.75f + 0.25f * Mathf.Sin(item.Coin.TimeLeft * 12f) : 1f;
                t.localScale = Vector3.one * (0.30f * blink);
                marks.Shadow(at, 0.2f, at.y - floor - 0.1f, floor);
            }
        }
    }
}
