using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public sealed class EmployeeState
    {
        public readonly EmployeeDefinition Def;
        public bool Hired;
        public int Level = 1;

        public EmployeeState(EmployeeDefinition def)
        {
            Def = def;
        }

        public float WorkRateAt(int level)
        {
            return Def.workPerSecond * (1f + Def.workPerLevel * (level - 1));
        }

        public float WorkRate { get { return Hired ? WorkRateAt(Level) : 0f; } }
    }

    /// <summary>Сотрудники: найм, уровни, производительность.</summary>
    public sealed class EmployeeManager
    {
        private readonly GameSimulation _game;
        private readonly List<EmployeeState> _all = new List<EmployeeState>();

        public event Action<EmployeeState> Hired;
        public event Action<EmployeeState> Upgraded;

        public EmployeeManager(GameSimulation game)
        {
            _game = game;
            foreach (EmployeeDefinition def in game.Database.employees) _all.Add(new EmployeeState(def));
        }

        public List<EmployeeState> All { get { return _all; } }

        public EmployeeState Get(string id)
        {
            for (int i = 0; i < _all.Count; i++) if (_all[i].Def.id == id) return _all[i];
            return null;
        }

        public int HiredCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _all.Count; i++) if (_all[i].Hired) n++;
                return n;
            }
        }

        /// <summary>Суммарная скорость кассиров, товаров в секунду (0 — кассира нет).</summary>
        public float CashierRate
        {
            get
            {
                float rate = 0f;
                for (int i = 0; i < _all.Count; i++)
                    if (_all[i].Def.role == EmployeeRole.Cashier) rate += _all[i].WorkRate;
                return rate;
            }
        }

        public BuyResult CheckHire(EmployeeState e)
        {
            if (e.Hired) return BuyResult.AlreadyDone;
            if (_game.Building.ShopLevel < e.Def.requiredShopLevel) return BuyResult.NeedShopLevel;
            return _game.Wallet.CanAfford(e.Def.hireCost) ? BuyResult.Ok : BuyResult.NoMoney;
        }

        public BuyResult Hire(EmployeeState e)
        {
            BuyResult check = CheckHire(e);
            if (check != BuyResult.Ok) return check;
            if (!_game.Wallet.TrySpendCoins(e.Def.hireCost)) return BuyResult.NoMoney;
            e.Hired = true;
            e.Level = 1;
            _game.Experience.Add(_game.Config.progress.xpHire, "hire");
            if (Hired != null) Hired(e);
            return BuyResult.Ok;
        }

        public UpgradeQuote Quote(EmployeeState e, BuyMode mode)
        {
            return _game.Upgrades.Quote(e.Def.upgradeBaseCost, e.Level - 1, e.Def.maxLevel - 1, mode);
        }

        public bool Upgrade(EmployeeState e, BuyMode mode)
        {
            if (!e.Hired) return false;
            UpgradeQuote quote = Quote(e, mode);
            if (quote.Levels == 0 || !_game.Wallet.TrySpendCoins(quote.Cost)) return false;
            e.Level += quote.Levels;
            _game.Experience.Add(_game.Config.progress.xpUpgrade * quote.Levels, "employee");
            if (Upgraded != null) Upgraded(e);
            return true;
        }

        public JsonNode Save()
        {
            JsonNode n = JsonNode.Object();
            foreach (EmployeeState e in _all)
                if (e.Hired) n.Set(e.Def.id, JsonNode.Object().Set("level", e.Level));
            return n;
        }

        public void Load(JsonNode n)
        {
            foreach (EmployeeState e in _all)
            {
                e.Hired = n.Has(e.Def.id);
                e.Level = Math.Max(1, Math.Min(e.Def.maxLevel, n[e.Def.id]["level"].AsInt(1)));
            }
        }
    }
}
