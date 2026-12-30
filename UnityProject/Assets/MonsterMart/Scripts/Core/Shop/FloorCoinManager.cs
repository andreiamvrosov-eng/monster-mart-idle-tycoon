using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public sealed class FloorCoin
    {
        public int Id;
        public Vec2 Position;
        public BigNumber Amount;
        public float TimeLeft;
        /// <summary>За монеткой уже летит дрон.</summary>
        public bool Claimed;
    }

    /// <summary>Монетки на полу. Игрок собирает их касанием; забытые через время подбирает Байт — ничего не теряется.</summary>
    public sealed class FloorCoinManager
    {
        private readonly GameSimulation _game;
        private readonly List<FloorCoin> _coins = new List<FloorCoin>();
        private int _nextId = 1;

        public event Action<FloorCoin> Dropped;
        /// <summary>Монетка подобрана; true — игроком, false — Байтом.</summary>
        public event Action<FloorCoin, bool> Collected;

        public FloorCoinManager(GameSimulation game)
        {
            _game = game;
        }

        public List<FloorCoin> Coins { get { return _coins; } }

        public BigNumber PendingTotal
        {
            get
            {
                BigNumber sum = BigNumber.Zero;
                for (int i = 0; i < _coins.Count; i++) sum += _coins[i].Amount;
                return sum;
            }
        }

        internal void Drop(Vec2 position, BigNumber amount)
        {
            amount = amount.Round();
            if (!amount.IsPositive) return;
            var coin = new FloorCoin
            {
                Id = _nextId++, Position = position, Amount = amount,
                TimeLeft = _game.Config.customers.floorCoinLifetime
            };
            _coins.Add(coin);
            if (Dropped != null) Dropped(coin);
        }

        public bool Collect(int id)
        {
            for (int i = 0; i < _coins.Count; i++)
            {
                if (_coins[i].Id != id) continue;
                Take(i, true);
                return true;
            }

            return false;
        }

        /// <summary>Подобрать всё сразу (дрон или покупатель-магнит); прибавка — доля сверх суммы.</summary>
        internal void CollectAll(double factor)
        {
            for (int i = _coins.Count - 1; i >= 0; i--)
            {
                _coins[i].Amount = (_coins[i].Amount * factor).Round();
                Take(i, false);
            }
        }

        /// <summary>Подобрать одну монетку сотрудником.</summary>
        internal void CollectByStaff(FloorCoin coin)
        {
            int index = _coins.IndexOf(coin);
            if (index >= 0) Take(index, false);
        }

        private void Take(int index, bool byPlayer)
        {
            FloorCoin coin = _coins[index];
            _coins.RemoveAt(index);
            _game.Economy.Earn(coin.Amount, coin.Amount, false);
            if (byPlayer) _game.Stats.Count(Metric.FloorCoins, 1);
            if (Collected != null) Collected(coin, byPlayer);
        }

        internal void Clear() { _coins.Clear(); }

        internal void Tick(float dt)
        {
            for (int i = _coins.Count - 1; i >= 0; i--)
            {
                _coins[i].TimeLeft -= dt;
                if (_coins[i].TimeLeft <= 0f) Take(i, false);
            }
        }
    }
}
