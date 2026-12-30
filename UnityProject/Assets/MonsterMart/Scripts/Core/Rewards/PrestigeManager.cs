using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>
    /// Перерождение: магазин начинается с гаража, зато игрок получает ядра и постоянные улучшения.
    /// Профиль, кристаллы, покупки, коллекции, облики, достижения и пройденные миры остаются.
    /// </summary>
    public sealed class PrestigeManager
    {
        private readonly GameSimulation _game;
        private readonly Dictionary<string, int> _levels = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Перерождение случилось: сколько ядер получено.</summary>
        public event Action<long> Performed;
        public event Action<PrestigeUpgradeDefinition> Upgraded;

        public PrestigeManager(GameSimulation game)
        {
            _game = game;
        }

        public int Count { get; private set; }

        public int Level(string id)
        {
            int v;
            return _levels.TryGetValue(id, out v) ? v : 0;
        }

        /// <summary>Сколько ядер принесёт перерождение сейчас.</summary>
        public long PotentialCores
        {
            get
            {
                PrestigeConfig cfg = _game.Config.prestige;
                BigNumber earned = _game.Stats.RunEarned;
                if (!earned.IsPositive) return 0L;
                double power = earned.Log10() - cfg.coresFrom;
                return power <= 0d ? 0L : (long)Math.Floor(cfg.coresScale * Math.Pow(power, cfg.coresPower));
            }
        }

        public bool IsOpen { get { return _game.Building.ShopLevel >= _game.Config.prestige.requiredShopLevel; } }
        public bool CanPerform { get { return IsOpen && PotentialCores > 0 && !_game.Tutorial.IsActive; } }

        /// <summary>Переродиться. Вызывается только после явного подтверждения игрока.</summary>
        public bool Perform()
        {
            if (!CanPerform) return false;
            long cores = PotentialCores;
            _game.ResetRun();
            _game.Wallet.AddPrestigeCores(cores);
            Count++;
            _game.Stats.Count(Metric.Prestiges, 1);
            ApplyMoney();
            if (Performed != null) Performed(cores);
            return true;
        }

        // ---------- постоянные улучшения ----------

        public int CostOf(PrestigeUpgradeDefinition d) { return Level(d.id) + 1; }

        public bool Buy(PrestigeUpgradeDefinition d)
        {
            if (Level(d.id) >= d.maxLevel || !_game.Wallet.TrySpendCores(CostOf(d))) return false;
            _levels[d.id] = Level(d.id) + 1;
            ApplyMoney();
            _game.Upgrades.Invalidate();
            if (Upgraded != null) Upgraded(d);
            return true;
        }

        public double FactorAt(string id, int level)
        {
            foreach (PrestigeUpgradeDefinition d in _game.Database.prestige) if (d.id == id) return 1d + d.perLevel * level;
            return 1d;
        }

        internal double Factor(UpgradeEffect effect)
        {
            switch (effect)
            {
                case UpgradeEffect.StaffSpeed: return FactorAt("staff", Level("staff"));
                case UpgradeEffect.StorageCapacity: return FactorAt("storage", Level("storage"));
                case UpgradeEffect.CustomerFlow: return FactorAt("customers", Level("customers"));
                case UpgradeEffect.Automation: return FactorAt("automation", Level("automation"));
                default: return 1d;
            }
        }

        private void ApplyMoney()
        {
            _game.Multipliers.Set(BonusKind.Money, "prestige", FactorAt("profit", Level("profit")));
        }

        public JsonNode Save()
        {
            JsonNode levels = JsonNode.Object();
            foreach (PrestigeUpgradeDefinition d in _game.Database.prestige) if (Level(d.id) > 0) levels.Set(d.id, Level(d.id));
            return JsonNode.Object().Set("count", Count).Set("levels", levels);
        }

        internal void Load(JsonNode n)
        {
            Count = Math.Max(0, n["count"].AsInt());
            _levels.Clear();
            foreach (PrestigeUpgradeDefinition d in _game.Database.prestige)
            {
                int level = Math.Max(0, Math.Min(d.maxLevel, n["levels"][d.id].AsInt()));
                if (level > 0) _levels[d.id] = level;
            }
            ApplyMoney();
            _game.Upgrades.Invalidate();
        }
    }
}
