using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Украшение, которое стоит в магазине.</summary>
    public sealed class PlacedDecor
    {
        public int Id;
        public DecorDefinition Def;
        public Vec2 Center;
        public int Turn;

        public FloorRect Body { get { return FloorRect.Around(Center, Def.width, Def.depth, Turn); } }
    }

    /// <summary>Украшения магазина: куплены, стоят в зале или ждут на складе. Чем уютнее, тем довольнее покупатели.</summary>
    public sealed class DecorManager
    {
        private readonly GameSimulation _game;
        private readonly Dictionary<string, int> _owned = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<PlacedDecor> _placed = new List<PlacedDecor>();
        private int _nextId = 1;

        public event Action<DecorDefinition> Unlocked;
        /// <summary>Изменился набор стоящих в зале украшений.</summary>
        public event Action Changed;

        public DecorManager(GameSimulation game)
        {
            _game = game;
        }

        public List<PlacedDecor> Placed { get { return _placed; } }

        public int Owned(DecorDefinition d)
        {
            int n;
            return _owned.TryGetValue(d.id, out n) ? n : 0;
        }

        public int PlacedCount(DecorDefinition d)
        {
            int n = 0;
            for (int i = 0; i < _placed.Count; i++) if (_placed[i].Def == d) n++;
            return n;
        }

        public int InStore(DecorDefinition d) { return Owned(d) - PlacedCount(d); }

        /// <summary>Прибавка к оценке покупателей от украшений.</summary>
        public float Comfort
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < _placed.Count; i++) sum += _placed[i].Def.comfort;
                return Math.Min(0.25f, sum);
            }
        }

        internal bool Unlock(string id)
        {
            DecorDefinition d = _game.Database.Decor(id);
            if (d == null || Owned(d) >= d.maxCount) return false;
            _owned[id] = Owned(d) + 1;
            if (Unlocked != null) Unlocked(d);
            return true;
        }

        public BigNumber CoinPrice(DecorDefinition d) { return CosmeticsManager.PriceInGoods(_game, d.units * (1d + Owned(d) * 0.5d)); }

        public BuyResult Buy(DecorDefinition d)
        {
            if (Owned(d) >= d.maxCount) return BuyResult.Maxed;
            if (d.requiredShopLevel > _game.Building.ShopLevel) return BuyResult.NeedShopLevel;
            if (d.crystals > 0)
            {
                if (!_game.Wallet.TrySpendCrystals(d.crystals)) return BuyResult.NoMoney;
            }
            else if (d.units <= 0d || !_game.Wallet.TrySpendCoins(CoinPrice(d))) return BuyResult.NoMoney;
            Unlock(d.id);
            return BuyResult.Ok;
        }

        /// <summary>Поставить украшение на свободное место. null — места нет или нечего ставить.</summary>
        public PlacedDecor Place(DecorDefinition d)
        {
            if (InStore(d) <= 0) return null;
            Vec2 center;
            int turn;
            if (!_game.Building.FindRoom(d.width, d.depth, out center, out turn)) return null;
            var p = new PlacedDecor { Id = _nextId++, Def = d, Center = center, Turn = turn };
            _placed.Add(p);
            if (!_game.Building.EverythingReachable())
            {
                _placed.Remove(p);
                return null;
            }
            _game.Stats.Count(Metric.DecorPlaced, 1);
            _game.Building.NotifyLayout();
            if (Changed != null) Changed();
            return p;
        }

        /// <summary>Убрать украшение на склад.</summary>
        public void Store(PlacedDecor p)
        {
            if (!_placed.Remove(p)) return;
            _game.Building.NotifyLayout();
            if (Changed != null) Changed();
        }

        internal void StoreAll()
        {
            if (_placed.Count == 0) return;
            _placed.Clear();
            if (Changed != null) Changed();
        }

        /// <summary>После перестройки зала убрать на склад то, что оказалось в стене или на проходе.</summary>
        internal void StoreMisplaced()
        {
            bool changed = false;
            for (int i = _placed.Count - 1; i >= 0; i--)
            {
                if (_game.Building.Check(_placed[i].Body, null, null, _placed[i]) == PlaceResult.Ok) continue;
                _placed.RemoveAt(i);
                changed = true;
            }
            if (changed && Changed != null) Changed();
        }

        public JsonNode Save()
        {
            JsonNode owned = JsonNode.Object(), placed = JsonNode.Array();
            foreach (DecorDefinition d in _game.Database.decor) if (Owned(d) > 0) owned.Set(d.id, Owned(d));
            foreach (PlacedDecor p in _placed)
                placed.Add(JsonNode.Object().Set("id", p.Def.id).Set("x", (double)p.Center.x).Set("z", (double)p.Center.z).Set("turn", p.Turn));
            return JsonNode.Object().Set("owned", owned).Set("placed", placed);
        }

        internal void Load(JsonNode n)
        {
            _owned.Clear();
            _placed.Clear();
            foreach (string id in n["owned"].Keys)
            {
                DecorDefinition d = _game.Database.Decor(id);
                if (d != null) _owned[id] = Math.Max(0, Math.Min(d.maxCount, n["owned"][id].AsInt()));
            }
            foreach (JsonNode item in n["placed"].Items)
            {
                DecorDefinition d = _game.Database.Decor(item["id"].AsString());
                if (d == null || InStore(d) <= 0) continue;
                _placed.Add(new PlacedDecor
                {
                    Id = _nextId++, Def = d, Center = new Vec2((float)item["x"].AsDouble(), (float)item["z"].AsDouble()), Turn = item["turn"].AsInt()
                });
            }
        }
    }
}
