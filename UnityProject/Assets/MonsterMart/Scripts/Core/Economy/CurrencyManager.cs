using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public enum CurrencyType { Coins, Crystals, Reputation, PrestigeCores }

    /// <summary>
    /// Четыре валюты игры. Баланс не может стать отрицательным или переполниться,
    /// а списание проходит только целиком. Купленные и бесплатные кристаллы хранятся раздельно.
    /// </summary>
    public sealed class CurrencyManager
    {
        public const long MaxCrystals = 999999999999L;

        private BigNumber _coins;
        private long _crystalsFree;
        private long _crystalsPaid;
        private long _reputation;
        private long _cores;

        /// <summary>Баланс изменился: валюта и изменение (со знаком).</summary>
        public event Action<CurrencyType, BigNumber> Changed;

        public BigNumber Coins { get { return _coins; } }
        public long Crystals { get { return _crystalsFree + _crystalsPaid; } }
        public long CrystalsPaid { get { return _crystalsPaid; } }
        public long Reputation { get { return _reputation; } }
        public long PrestigeCores { get { return _cores; } }

        public void AddCoins(BigNumber amount)
        {
            if (!amount.IsPositive) return;
            _coins += amount;
            Raise(CurrencyType.Coins, amount);
        }

        public bool CanAfford(BigNumber cost)
        {
            return !cost.IsNegative && _coins >= cost;
        }

        public bool TrySpendCoins(BigNumber cost)
        {
            if (!CanAfford(cost)) return false;
            if (cost.IsZero) return true;
            BigNumber rest = _coins - cost;
            _coins = rest.IsNegative ? BigNumber.Zero : rest;
            Raise(CurrencyType.Coins, -cost);
            return true;
        }

        public void AddCrystals(long amount, bool paid = false)
        {
            if (amount <= 0) return;
            long room = Math.Max(0L, MaxCrystals - Crystals);
            amount = Math.Min(amount, room);
            if (amount == 0) return;
            if (paid) _crystalsPaid += amount;
            else _crystalsFree += amount;
            Raise(CurrencyType.Crystals, amount);
        }

        /// <summary>Сначала тратятся бесплатные кристаллы, затем купленные.</summary>
        public bool TrySpendCrystals(long amount)
        {
            if (amount < 0 || Crystals < amount) return false;
            if (amount == 0) return true;
            long free = Math.Min(_crystalsFree, amount);
            _crystalsFree -= free;
            _crystalsPaid -= amount - free;
            Raise(CurrencyType.Crystals, -amount);
            return true;
        }

        public void AddReputation(long amount)
        {
            if (amount <= 0) return;
            _reputation = Math.Min(MaxCrystals, _reputation + amount);
            Raise(CurrencyType.Reputation, amount);
        }

        public void AddPrestigeCores(long amount)
        {
            if (amount <= 0) return;
            _cores = Math.Min(MaxCrystals, _cores + amount);
            Raise(CurrencyType.PrestigeCores, amount);
        }

        public bool TrySpendCores(long amount)
        {
            if (amount < 0 || _cores < amount) return false;
            _cores -= amount;
            Raise(CurrencyType.PrestigeCores, -amount);
            return true;
        }

        public JsonNode Save()
        {
            return JsonNode.Object()
                .Set("coins", _coins)
                .Set("crystalsFree", _crystalsFree)
                .Set("crystalsPaid", _crystalsPaid)
                .Set("reputation", _reputation)
                .Set("cores", _cores);
        }

        public void Load(JsonNode n)
        {
            BigNumber coins = n["coins"].AsBig();
            _coins = coins.IsNegative ? BigNumber.Zero : coins;
            _crystalsFree = Clamp(n["crystalsFree"].AsLong());
            _crystalsPaid = Clamp(n["crystalsPaid"].AsLong());
            _reputation = Clamp(n["reputation"].AsLong());
            _cores = Clamp(n["cores"].AsLong());
        }

        /// <summary>Начальные монеты новой игры (без события «получены монеты»).</summary>
        internal void SetStartingCoins(BigNumber coins)
        {
            _coins = coins.IsNegative ? BigNumber.Zero : coins;
        }

        private static long Clamp(long v)
        {
            return v < 0 ? 0 : v > MaxCrystals ? MaxCrystals : v;
        }

        private void Raise(CurrencyType type, BigNumber delta)
        {
            Action<CurrencyType, BigNumber> handler = Changed;
            if (handler != null) handler(type, delta);
        }
    }

    /// <summary>
    /// Журнал уже выданных наград. Каждая награда имеет уникальный идентификатор операции,
    /// поэтому её нельзя получить второй раз ни при повторном нажатии, ни при синхронизации.
    /// </summary>
    public sealed class RewardLedger
    {
        private readonly HashSet<string> _granted = new HashSet<string>(StringComparer.Ordinal);

        public bool Contains(string operationId) { return _granted.Contains(operationId); }

        /// <summary>true — награду можно выдать (и она сразу помечена как выданная).</summary>
        public bool TryRegister(string operationId)
        {
            return !string.IsNullOrEmpty(operationId) && _granted.Add(operationId);
        }

        public JsonNode Save()
        {
            JsonNode a = JsonNode.Array();
            var sorted = new List<string>(_granted);
            sorted.Sort(StringComparer.Ordinal);
            foreach (string id in sorted) a.Add(JsonNode.Of(id));
            return a;
        }

        public void Load(JsonNode n)
        {
            _granted.Clear();
            foreach (JsonNode item in n.Items) TryRegister(item.AsString());
        }
    }
}
