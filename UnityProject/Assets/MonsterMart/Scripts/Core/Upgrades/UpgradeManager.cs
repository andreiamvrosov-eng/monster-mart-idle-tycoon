using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Режим покупки: x1, x10, x25 или на все деньги.</summary>
    public enum BuyMode { One, Ten, TwentyFive, Max }

    /// <summary>Расчёт покупки нескольких уровней сразу.</summary>
    public struct UpgradeQuote
    {
        /// <summary>Сколько уровней будет куплено (0 — улучшать уже некуда).</summary>
        public int Levels;
        public BigNumber Cost;
        public bool Affordable;
        public bool MaxedOut;
    }

    public sealed class UpgradeManager
    {
        private readonly GameSimulation _game;
        private readonly Dictionary<string, int> _levels = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly double[] _effects = new double[Enum.GetValues(typeof(UpgradeEffect)).Length];
        private bool _dirty = true;

        /// <summary>Куплено улучшение: определение и новый уровень.</summary>
        public event Action<UpgradeDefinition, int> Purchased;

        public UpgradeManager(GameSimulation game)
        {
            _game = game;
        }

        public int Level(string id)
        {
            int v;
            return _levels.TryGetValue(id, out v) ? v : 0;
        }

        public bool IsUnlocked(UpgradeDefinition def)
        {
            return def.requiredShopLevel <= _game.Building.ShopLevel;
        }

        /// <summary>Значение эффекта: купленные улучшения, прибавка мира и постоянные улучшения за ядра.</summary>
        public double Effect(UpgradeEffect effect)
        {
            if (_dirty) Recalculate();
            return _effects[(int)effect];
        }

        /// <summary>Пересчитать эффекты: куплено улучшение, сменился мир или постоянный бонус.</summary>
        internal void Invalidate() { _dirty = true; }

        private void Recalculate()
        {
            _dirty = false;
            List<UpgradeDefinition> list = _game.Database.upgrades;
            for (int e = 0; e < _effects.Length; e++)
            {
                double value = 0d;
                bool found = false;
                for (int i = 0; i < list.Count; i++)
                {
                    if ((int)list[i].effect != e) continue;
                    value += found ? list[i].effectPerLevel * Level(list[i].id) : list[i].EffectAt(Level(list[i].id));
                    found = true;
                }
                if (!found) value = NeutralValue((UpgradeEffect)e);
                _effects[e] = value * BonusFactor((UpgradeEffect)e);
            }
        }

        /// <summary>Постоянные множители из других частей игры: текущий мир и престиж.</summary>
        private double BonusFactor(UpgradeEffect effect)
        {
            double f = 1d;
            WorldDefinition world = _game.Worlds != null ? _game.Worlds.Definition : null;
            if (world != null && world.bonus == effect) f *= world.bonusFactor;
            if (_game.Prestige != null) f *= _game.Prestige.Factor(effect);
            return f;
        }

        public int VisualTier(string id)
        {
            UpgradeDefinition def = _game.Database.Upgrade(id);
            return def == null ? 0 : def.TierAt(Level(id));
        }

        /// <summary>Cost = BaseCost × 1.18 ^ Level, округлённая до целой монеты.</summary>
        public BigNumber CostAt(double baseCost, int level)
        {
            return (BigNumber.FromDouble(baseCost) * BigNumber.Pow(_game.Config.upgrades.costGrowth, level)).Round();
        }

        public UpgradeQuote Quote(double baseCost, int level, int maxLevel, BuyMode mode)
        {
            var quote = new UpgradeQuote();
            int room = maxLevel - level;
            if (room <= 0)
            {
                quote.MaxedOut = true;
                return quote;
            }

            BigNumber coins = _game.Wallet.Coins;
            if (mode == BuyMode.Max)
            {
                BigNumber sum = BigNumber.Zero;
                for (int i = 0; i < room; i++)
                {
                    BigNumber next = sum + CostAt(baseCost, level + i);
                    if (next > coins) break;
                    sum = next;
                    quote.Levels++;
                }

                if (quote.Levels > 0)
                {
                    quote.Cost = sum;
                    quote.Affordable = true;
                    return quote;
                }

                mode = BuyMode.One;
            }

            int wanted = mode == BuyMode.One ? 1 : mode == BuyMode.Ten ? 10 : 25;
            quote.Levels = Math.Min(room, wanted);
            for (int i = 0; i < quote.Levels; i++) quote.Cost += CostAt(baseCost, level + i);
            quote.Affordable = _game.Wallet.CanAfford(quote.Cost);
            return quote;
        }

        public UpgradeQuote Quote(UpgradeDefinition def, BuyMode mode)
        {
            return Quote(def.baseCost, Level(def.id), def.maxLevel, mode);
        }

        public bool TryPurchase(UpgradeDefinition def, BuyMode mode)
        {
            if (!IsUnlocked(def)) return false;
            UpgradeQuote quote = Quote(def, mode);
            if (quote.Levels == 0 || !_game.Wallet.TrySpendCoins(quote.Cost)) return false;
            int level = Level(def.id) + quote.Levels;
            _levels[def.id] = level;
            Invalidate();
            _game.Experience.Add(_game.Config.progress.xpUpgrade * quote.Levels, "upgrade");
            _game.Stats.Count(Metric.Upgrades, quote.Levels);
            if (Purchased != null) Purchased(def, level);
            return true;
        }

        private static double NeutralValue(UpgradeEffect effect)
        {
            switch (effect)
            {
                case UpgradeEffect.ExtraItemChance:
                case UpgradeEffect.ExtraCustomers:
                case UpgradeEffect.Comfort:
                case UpgradeEffect.SelfCheckout:
                case UpgradeEffect.BulkScan: return 0d;
                case UpgradeEffect.StorageCapacity: return 60d;
                case UpgradeEffect.TurboDuration: return 15d;
                default: return 1d;
            }
        }

        internal void Reset()
        {
            _levels.Clear();
            Invalidate();
        }

        internal void SetLevel(UpgradeDefinition def, int level)
        {
            _levels[def.id] = Math.Max(0, Math.Min(def.maxLevel, level));
            Invalidate();
        }

        public JsonNode Save()
        {
            JsonNode n = JsonNode.Object();
            foreach (KeyValuePair<string, int> p in _levels) n.Set(p.Key, p.Value);
            return n;
        }

        public void Load(JsonNode n)
        {
            Invalidate();
            _levels.Clear();
            foreach (string id in n.Keys)
            {
                UpgradeDefinition def = _game.Database.Upgrade(id);
                if (def != null) _levels[id] = Math.Max(0, Math.Min(def.maxLevel, n[id].AsInt()));
            }
        }
    }
}
