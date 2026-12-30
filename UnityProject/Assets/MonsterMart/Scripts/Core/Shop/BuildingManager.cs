using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public enum BuyResult { Ok, NoMoney, NeedShopLevel, AlreadyDone, Maxed }

    /// <summary>Здание магазина: уровень, полки, планировка и карта проходимости.</summary>
    public sealed class BuildingManager
    {
        private readonly GameSimulation _game;
        private readonly List<ShelfState> _shelves = new List<ShelfState>();

        public event Action<int> ShopLevelChanged;
        public event Action<ShelfState> ShelfBuilt;
        /// <summary>Полка улучшена: полка и её прежний уровень.</summary>
        public event Action<ShelfState, int> ShelfUpgraded;
        /// <summary>На полку выложен товар: полка и количество.</summary>
        public event Action<ShelfState, int> ShelfRestocked;
        public event Action<ShelfState> ShelfProductChanged;

        public BuildingManager(GameSimulation game)
        {
            _game = game;
            ShopLevel = 1;
            Layout = ShopLayout.CreateGarage();
            int slots = Math.Min(Layout.Shelves.Count, game.Config.shelves.slots.Count);
            for (int i = 0; i < slots; i++) _shelves.Add(new ShelfState(game, i, Layout.Shelves[i]));
            RebuildNavigation();
        }

        public ShopLayout Layout { get; private set; }
        public NavGrid Grid { get; private set; }
        public PathFinder Paths { get; private set; }
        public int ShopLevel { get; private set; }
        public List<ShelfState> Shelves { get { return _shelves; } }

        public int BuiltShelves
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _shelves.Count; i++) if (_shelves[i].Built) n++;
                return n;
            }
        }

        public int UnitsOnShelves
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _shelves.Count; i++) if (_shelves[i].Built) n += _shelves[i].Stock;
                return n;
            }
        }

        /// <summary>Карта проходимости: стены, прилавок, склад и места под полки (даже ещё не купленные).</summary>
        public void RebuildNavigation()
        {
            var grid = new NavGrid(-4f, -16f, 12f, 36f, 0.5f);
            const float body = 0.25f;
            float w = Layout.Width, d = Layout.Depth;

            // Стена со входом (x = 0): открыт только проём двери.
            grid.Block(-0.3f, -0.2f, 0.3f, Layout.DoorFrom, 0f);
            grid.Block(-0.3f, Layout.DoorTo, 0.3f, d + 0.6f, 0f);
            // Всё, что за пределами пола справа от тротуара.
            grid.Block(-0.3f, -40f, 40f, 0.3f, 0f);
            grid.Block(-0.3f, d - 0.3f, 40f, 60f, 0f);
            grid.Block(w - 0.3f, -40f, 40f, 60f, 0f);

            foreach (ShelfPlace p in Layout.Shelves)
            {
                bool alongX = Math.Abs(p.Facing.z) > 0.5f;
                float hx = (alongX ? p.Width : p.Depth) * 0.5f, hz = (alongX ? p.Depth : p.Width) * 0.5f;
                grid.Block(p.Center.x - hx, p.Center.z - hz, p.Center.x + hx, p.Center.z + hz, body);
            }

            grid.Block(Layout.CounterCenter.x - Layout.CounterWidth * 0.5f, 0f,
                Layout.Width, Layout.CounterCenter.z + Layout.CounterDepth * 0.5f, body);
            float s = Layout.StorageSize * 0.5f;
            grid.Block(Layout.StorageCenter.x - s, Layout.StorageCenter.z - s, Layout.StorageCenter.x + s, Layout.StorageCenter.z + s, body);
            grid.BakePenalties();
            Grid = grid;
            Paths = new PathFinder(grid);
        }

        // ---------- полки ----------

        /// <summary>
        /// Лучшая полка с нужным товаром: сначала те, где товар есть и свободно место, затем ближайшая.
        /// </summary>
        public ShelfState FindShelfFor(CustomerAI customer, ProductStock product)
        {
            ShelfState best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < _shelves.Count; i++)
            {
                ShelfState s = _shelves[i];
                if (!s.Built || s.Product != product) continue;
                float score = Vec2.Distance(customer.Position, s.Place.Center);
                if (s.Stock <= 0) score += 100f;
                if (!s.HasFreeSpot) score += 40f;
                if (score >= bestScore) continue;
                bestScore = score;
                best = s;
            }

            return best;
        }

        /// <summary>Пополнить полку со склада. Возвращает количество выложенных штук.</summary>
        public int Restock(ShelfState shelf)
        {
            if (!shelf.Built || shelf.Product == null) return 0;
            int units = _game.Inventory.Take(shelf.Product, shelf.Missing);
            if (units == 0) return 0;
            shelf.Stock += units;
            if (ShelfRestocked != null) ShelfRestocked(shelf, units);
            return units;
        }

        public ShelfSlotDefinition SlotOf(ShelfState shelf) { return _game.Config.shelves.slots[shelf.Index]; }

        public BuyResult CheckShelfSlot(ShelfState shelf)
        {
            if (shelf.Built) return BuyResult.AlreadyDone;
            ShelfSlotDefinition slot = SlotOf(shelf);
            if (ShopLevel < slot.requiredShopLevel) return BuyResult.NeedShopLevel;
            return _game.Wallet.CanAfford(slot.cost) ? BuyResult.Ok : BuyResult.NoMoney;
        }

        public BuyResult BuyShelf(ShelfState shelf)
        {
            BuyResult check = CheckShelfSlot(shelf);
            if (check != BuyResult.Ok) return check;
            if (!_game.Wallet.TrySpendCoins(SlotOf(shelf).cost)) return BuyResult.NoMoney;
            shelf.Built = true;
            shelf.Stock = 0;
            shelf.Product = SuggestProduct();
            _game.Experience.Add(_game.Config.progress.xpUpgrade, "shelf");
            if (ShelfBuilt != null) ShelfBuilt(shelf);
            return BuyResult.Ok;
        }

        /// <summary>Самый новый открытый товар, которого ещё нет на полках.</summary>
        private ProductStock SuggestProduct()
        {
            ProductStock best = null;
            foreach (ProductStock p in _game.Inventory.Products)
            {
                if (!_game.Inventory.IsUnlocked(p)) continue;
                bool used = false;
                foreach (ShelfState s in _shelves) if (s.Built && s.Product == p) used = true;
                if (!used || best == null) best = p;
            }

            return best;
        }

        /// <summary>Сменить товар на полке. Остаток возвращается на склад.</summary>
        public bool AssignProduct(ShelfState shelf, ProductStock product)
        {
            if (!shelf.Built || product == null || !_game.Inventory.IsUnlocked(product) || shelf.Product == product) return false;
            if (shelf.Product != null) _game.Inventory.Put(shelf.Product, shelf.Stock);
            shelf.Stock = 0;
            shelf.Product = product;
            RememberLook();
            if (ShelfProductChanged != null) ShelfProductChanged(shelf);
            return true;
        }

        /// <summary>Базовая цена улучшения витрины зависит от товара: дорогой товар — дороже и витрина.</summary>
        public double ShelfUpgradeBase(ProductStock product)
        {
            return Math.Max(1d, product.Def.purchasePrice * _game.Config.shelves.upgradeCostByPurchasePrice);
        }

        public UpgradeQuote QuoteShelf(ShelfState shelf, BuyMode mode)
        {
            if (shelf.Product == null) return default(UpgradeQuote);
            return _game.Upgrades.Quote(ShelfUpgradeBase(shelf.Product), shelf.Level - 1, _game.Config.shelves.maxLevel - 1, mode);
        }

        public bool UpgradeShelf(ShelfState shelf, BuyMode mode)
        {
            if (!shelf.Built || shelf.Product == null) return false;
            UpgradeQuote quote = QuoteShelf(shelf, mode);
            if (quote.Levels == 0 || !_game.Wallet.TrySpendCoins(quote.Cost)) return false;
            int before = shelf.Level;
            shelf.Product.Level += quote.Levels;
            RememberLook();
            _game.Experience.Add(_game.Config.progress.xpUpgrade * quote.Levels, "shelf");
            if (ShelfUpgraded != null) ShelfUpgraded(shelf, before);
            return true;
        }

        private void RememberLook()
        {
            for (int i = 0; i < _shelves.Count; i++)
                if (_shelves[i].Built) _shelves[i].BestTier = _shelves[i].VisualTier;
        }

        // ---------- уровень магазина ----------

        public ShopLevelDefinition NextShopLevel { get { return _game.Database.ShopLevel(ShopLevel + 1); } }

        public BuyResult CheckShopUpgrade()
        {
            ShopLevelDefinition next = NextShopLevel;
            if (next == null) return BuyResult.Maxed;
            return _game.Wallet.CanAfford(next.cost) ? BuyResult.Ok : BuyResult.NoMoney;
        }

        public BuyResult UpgradeShop()
        {
            BuyResult check = CheckShopUpgrade();
            if (check != BuyResult.Ok) return check;
            if (!_game.Wallet.TrySpendCoins(NextShopLevel.cost)) return BuyResult.NoMoney;
            ShopLevel++;
            _game.Experience.Add(_game.Config.progress.xpUpgrade * 2, "shop");
            if (ShopLevelChanged != null) ShopLevelChanged(ShopLevel);
            return BuyResult.Ok;
        }

        // ---------- начало игры и сохранение ----------

        internal void StartNew()
        {
            ShopLevel = 1;
            for (int i = 0; i < _shelves.Count; i++)
            {
                _shelves[i].Built = i == 0;
                _shelves[i].BestTier = 0;
                _shelves[i].Stock = 0;
                _shelves[i].Product = i == 0 ? _game.Inventory.Products[0] : null;
            }
        }

        public JsonNode Save()
        {
            JsonNode shelves = JsonNode.Array();
            foreach (ShelfState s in _shelves)
            {
                shelves.Add(JsonNode.Object()
                    .Set("built", s.Built)
                    .Set("product", s.Product != null ? s.Product.Def.id : "")
                    .Set("look", s.VisualTier)
                    .Set("stock", s.Stock));
            }

            return JsonNode.Object().Set("shopLevel", ShopLevel).Set("shelves", shelves);
        }

        public void Load(JsonNode n)
        {
            ShopLevel = Math.Max(1, Math.Min(_game.Database.MaxShopLevel, n["shopLevel"].AsInt(1)));
            IList<JsonNode> saved = n["shelves"].Items;
            for (int i = 0; i < _shelves.Count; i++)
            {
                ShelfState s = _shelves[i];
                JsonNode item = i < saved.Count ? saved[i] : JsonNode.Object();
                s.Built = i == 0 || item["built"].AsBool();
                s.BestTier = Math.Max(0, Math.Min(_game.Config.shelves.visualTiers.Length, item["look"].AsInt()));
                s.Product = s.Built ? _game.Inventory.Get(item["product"].AsString()) ?? _game.Inventory.Products[0] : null;
                s.Stock = s.Built ? Math.Max(0, Math.Min(s.Capacity, item["stock"].AsInt())) : 0;
            }
        }
    }
}
