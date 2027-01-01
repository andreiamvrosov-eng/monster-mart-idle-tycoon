using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Облики Байта и оформление магазина: что открыто и что выбрано. На прибыль не влияет.</summary>
    public sealed class CosmeticsManager
    {
        private readonly GameSimulation _game;
        private readonly HashSet<string> _owned = new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<CosmeticKind, string> _selected = new Dictionary<CosmeticKind, string>();

        public event Action<CosmeticDefinition> Unlocked;
        public event Action<CosmeticKind> Changed;

        public CosmeticsManager(GameSimulation game)
        {
            _game = game;
            Reset();
        }

        private void Reset()
        {
            _owned.Clear();
            _selected.Clear();
            // Первый облик каждого вида — обычный, он есть у всех.
            foreach (CosmeticDefinition c in _game.Database.cosmetics)
            {
                if (_selected.ContainsKey(c.kind)) continue;
                _selected[c.kind] = c.id;
                _owned.Add(c.id);
            }
        }

        public bool Owns(string id) { return _owned.Contains(id); }
        public int OwnedCount { get { return _owned.Count; } }

        /// <summary>Что сейчас надето; во время примерки — примеряемая вещь.</summary>
        public CosmeticDefinition Selected(CosmeticKind kind)
        {
            string id;
            return _tried.TryGetValue(kind, out id) || _selected.TryGetValue(kind, out id) ? _game.Database.Cosmetic(id) : null;
        }

        // Примерка: вещь видна в магазине, но не становится своей и не попадает в сохранение.
        private readonly Dictionary<CosmeticKind, string> _tried = new Dictionary<CosmeticKind, string>();
        public bool Trying { get { return _tried.Count > 0; } }

        public void TryOn(IList<CosmeticDefinition> items)
        {
            StopTrying();
            for (int i = 0; i < items.Count; i++) _tried[items[i].kind] = items[i].id;
            for (int i = 0; i < items.Count; i++) if (Changed != null && _tried[items[i].kind] == items[i].id) Changed(items[i].kind);
        }

        public void StopTrying()
        {
            if (_tried.Count == 0) return;
            var kinds = new List<CosmeticKind>(_tried.Keys);
            _tried.Clear();
            for (int i = 0; i < kinds.Count; i++) if (Changed != null) Changed(kinds[i]);
        }
        public bool IsSelected(CosmeticDefinition c) { return _selected.ContainsKey(c.kind) && _selected[c.kind] == c.id; }
        /// <summary>Выбран обычный вид: магазин выглядит по своему уровню.</summary>
        public bool IsStandard(CosmeticKind kind)
        {
            CosmeticDefinition s = Selected(kind);
            foreach (CosmeticDefinition c in _game.Database.cosmetics) if (c.kind == kind) return s == null || c.id == s.id;
            return true;
        }

        /// <summary>Открыть облик. false — он уже был.</summary>
        internal bool Unlock(string id)
        {
            CosmeticDefinition c = _game.Database.Cosmetic(id);
            if (c == null || !_owned.Add(id)) return false;
            _game.Stats.Count(Metric.Looks, 1);
            if (Unlocked != null) Unlocked(c);
            return true;
        }

        public bool Select(string id)
        {
            CosmeticDefinition c = _game.Database.Cosmetic(id);
            if (c == null || !Owns(id) || IsSelected(c)) return false;
            _selected[c.kind] = id;
            if (Changed != null) Changed(c.kind);
            return true;
        }

        public BigNumber CoinPrice(CosmeticDefinition c) { return PriceInGoods(_game, c.units); }

        internal static BigNumber PriceInGoods(GameSimulation game, double units)
        {
            double best = 0d;
            foreach (ProductStock p in game.Inventory.Products) if (game.Inventory.IsUnlocked(p)) best = Math.Max(best, p.Def.sellPrice);
            return BigNumber.FromDouble(DefaultContent.Nice(best * units));
        }

        public BuyResult Buy(CosmeticDefinition c)
        {
            if (Owns(c.id)) return BuyResult.AlreadyDone;
            if (c.requiredShopLevel > _game.Building.ShopLevel) return BuyResult.NeedShopLevel;
            if (c.crystals > 0)
            {
                if (!_game.Wallet.TrySpendCrystals(c.crystals)) return BuyResult.NoMoney;
            }
            else if (c.units <= 0d || !_game.Wallet.TrySpendCoins(CoinPrice(c))) return BuyResult.NoMoney;
            Unlock(c.id);
            Select(c.id);
            return BuyResult.Ok;
        }

        public JsonNode Save()
        {
            JsonNode owned = JsonNode.Array(), selected = JsonNode.Array();
            foreach (CosmeticDefinition c in _game.Database.cosmetics)
            {
                if (Owns(c.id)) owned.Add(JsonNode.Of(c.id));
                if (IsSelected(c)) selected.Add(JsonNode.Of(c.id));
            }
            return JsonNode.Object().Set("owned", owned).Set("selected", selected);
        }

        internal void Load(JsonNode n)
        {
            Reset();
            foreach (JsonNode id in n["owned"].Items) if (_game.Database.Cosmetic(id.AsString()) != null) _owned.Add(id.AsString());
            foreach (JsonNode id in n["selected"].Items)
            {
                CosmeticDefinition c = _game.Database.Cosmetic(id.AsString());
                if (c != null && Owns(c.id)) _selected[c.kind] = c.id;
            }
        }
    }
}
