using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public sealed class Litter
    {
        public int Id;
        public Vec2 Position;
        /// <summary>Что именно обронили: номер вида, 0…3.</summary>
        public int Kind;
        /// <summary>К соринке уже идёт сотрудник.</summary>
        public bool Claimed;
    }

    /// <summary>Чистота: покупатели иногда роняют мусор, он немного портит настроение. Убирает игрок касанием или уборщик.</summary>
    public sealed class LitterManager
    {
        private readonly GameSimulation _game;
        private readonly List<Litter> _all = new List<Litter>();
        private int _nextId = 1;

        public event Action<Litter> Dropped;
        /// <summary>Убрано: соринка, монеты игроку (0 — убрал сотрудник).</summary>
        public event Action<Litter, BigNumber> Cleaned;

        public LitterManager(GameSimulation game)
        {
            _game = game;
        }

        public List<Litter> All { get { return _all; } }

        /// <summary>Насколько грязь снижает оценку покупателей.</summary>
        public float Penalty { get { return Math.Min(0.25f, _all.Count * _game.Config.care.litterPenalty); } }

        internal void MaybeDrop(Vec2 position)
        {
            CareConfig cfg = _game.Config.care;
            if (_game.Tutorial.IsActive || _game.Building.ShopLevel < cfg.litterFromLevel || _all.Count >= cfg.maxLitter) return;
            if (!_game.Random.Chance(cfg.litterChance)) return;
            position += new Vec2(_game.Random.Range(-0.35f, 0.35f), _game.Random.Range(-0.35f, 0.35f));
            if (!_game.Building.Grid.IsWalkable(position)) return;
            var litter = new Litter { Id = _nextId++, Position = position, Kind = _game.Random.Range(0, 4) };
            _all.Add(litter);
            if (Dropped != null) Dropped(litter);
        }

        /// <summary>Игрок убрал соринку касанием.</summary>
        public bool Clean(int id)
        {
            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i].Id != id) continue;
                BigNumber coins = _game.Economy.SecondsOfProfit(_game.Config.care.litterCoinSeconds, 2d * _game.Building.ShopLevel);
                _game.Economy.Earn(coins, coins, false);
                Remove(i, coins);
                return true;
            }
            return false;
        }

        internal void CleanByStaff(Litter litter)
        {
            int index = _all.IndexOf(litter);
            if (index >= 0) Remove(index, BigNumber.Zero);
        }

        internal void CleanAll()
        {
            for (int i = _all.Count - 1; i >= 0; i--) Remove(i, BigNumber.Zero);
        }

        private void Remove(int index, BigNumber coins)
        {
            Litter litter = _all[index];
            _all.RemoveAt(index);
            _game.Stats.Count(Metric.Litter, 1);
            if (Cleaned != null) Cleaned(litter, coins);
        }

        internal void Clear() { _all.Clear(); }

        /// <summary>Мебель поставили прямо на соринку — считаем её убранной.</summary>
        internal void RemoveBlocked()
        {
            for (int i = _all.Count - 1; i >= 0; i--)
                if (!_game.Building.Grid.IsWalkable(_all[i].Position)) Remove(i, BigNumber.Zero);
        }
    }
}
