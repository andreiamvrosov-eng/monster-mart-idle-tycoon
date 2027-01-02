using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public enum BuyResult { Ok, NoMoney, NeedShopLevel, AlreadyDone, Maxed, NoRoom }

    public enum PlaceResult { Ok, Outside, Overlap, BlocksPath }

    /// <summary>Здание магазина: уровень, полки, планировка, перестановка мебели и карта проходимости.</summary>
    public sealed class BuildingManager
    {
        /// <summary>Шаг, с которым игрок двигает мебель.</summary>
        public const float Step = 0.25f;

        private readonly GameSimulation _game;
        private readonly List<ShelfState> _shelves = new List<ShelfState>();

        public event Action<int> ShopLevelChanged;
        /// <summary>Изменились размеры зала или места мебели.</summary>
        public event Action LayoutChanged;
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
            for (int i = 0; i < game.Config.shelves.slots.Count; i++) _shelves.Add(new ShelfState(game, i, new ShelfPlace(0f, 0f, 0)));
            Layout = ShopLayout.Create(1);
            ApplyLayout();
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

        /// <summary>Место показывается, если полка куплена или уже доступна для покупки.</summary>
        public bool IsVisible(ShelfState shelf)
        {
            return shelf.Built || (shelf.Index < Layout.Shelves.Count && ShopLevel >= SlotOf(shelf).requiredShopLevel);
        }

        // ---------- планировка ----------

        /// <summary>Расставляет мебель по планировке. То, что игрок переставил сам, остаётся на месте, если это возможно.</summary>
        private void ApplyLayout()
        {
            for (int i = 0; i < _shelves.Count; i++)
            {
                ShelfState s = _shelves[i];
                if (i < Layout.Shelves.Count && !s.Moved) s.Place.Set(Layout.Shelves[i].Center, Layout.Shelves[i].Turn);
            }
            if (_game.Checkouts != null) _game.Checkouts.ApplyLayout(Layout);
            // Место, доставшееся новой полке, может быть занято мебелью игрока — тогда ищем свободное.
            for (int i = 0; i < _shelves.Count; i++)
            {
                ShelfState s = _shelves[i];
                if (s.Built || s.Moved || !IsVisible(s) || Check(s.Place.Body, s, null, null) == PlaceResult.Ok) continue;
                Vec2 center;
                int turn;
                if (FindRoom(ShelfPlace.Width, ShelfPlace.Depth, out center, out turn)) s.Place.Set(center, turn);
            }
            RebuildNavigation();
        }

        /// <summary>Карта проходимости: улица открыта, залы открыты внутри стен, мебель закрывает клетки.</summary>
        public void RebuildNavigation()
        {
            Grid = BuildGrid();
            Paths = new PathFinder(Grid);
        }

        private NavGrid BuildGrid()
        {
            const float body = 0.25f;
            FloorRect all = Layout.Bounds;
            float z0 = Math.Min(-16f, all.Z0 - 8f), z1 = Math.Max(20f, all.Z1 + 8f);
            var grid = new NavGrid(-4f, z0, all.X1 + 5f, z1 - z0, 0.5f);
            grid.Block(-0.3f, z0 - 1f, all.X1 + 10f, z1 + 1f, 0f);
            for (int i = 0; i < Layout.Zones.Count; i++) grid.Open(Layout.Zones[i].Floor, 0.3f);
            // Проём двери.
            grid.Open(new FloorRect(-0.6f, Layout.DoorFrom, 0.6f, Layout.DoorTo), 0f);
            foreach (ShopLink link in Layout.Links)
            {
                grid.Open(link.Area, 0f);
                // Перила лестницы: сойти с неё вбок нельзя.
                if (link.Stairs) grid.Block(link.Area.X1, link.Area.Z0 + 0.35f, link.Area.X1 + 0.5f, link.Area.Z1 - 0.1f, 0f);
            }
            for (int i = 0; i < _shelves.Count; i++) if (IsVisible(_shelves[i])) grid.Block(_shelves[i].Place.Body, body);
            if (_game.Checkouts != null)
            {
                foreach (CheckoutStation c in _game.Checkouts.All)
                    if (_game.Checkouts.IsVisible(c)) grid.Block(c.Place.Body, body);
            }
            else
            {
                grid.Block(Layout.Checkouts[0].Body, body);
            }
            if (_game.Decor != null) foreach (PlacedDecor p in _game.Decor.Placed) grid.Block(p.Body, 0.15f);
            grid.Block(Layout.Storage.Body, body);
            grid.BakePenalties();
            return grid;
        }

        /// <summary>
        /// Можно ли поставить мебель сюда. <paramref name="shelf"/>, <paramref name="checkout"/> и <paramref name="decor"/> —
        /// предмет, который двигают: он сам себе не мешает.
        /// </summary>
        public PlaceResult Check(FloorRect body, ShelfState shelf, CheckoutStation checkout, PlacedDecor decor)
        {
            bool inside = false;
            for (int i = 0; i < Layout.Zones.Count; i++) if (body.Inside(Layout.Zones[i].Floor, 0.1f)) inside = true;
            if (!inside) return PlaceResult.Outside;
            if (body.Overlaps(Layout.DoorArea, 0f)) return PlaceResult.BlocksPath;
            foreach (ShopLink link in Layout.Links)
            {
                FloorRect a = link.Area;
                var clear = new FloorRect(a.X0 - 0.3f, a.Z0 - 0.7f, a.X1 + 0.5f, a.Z1 + 0.7f);
                if (body.Overlaps(clear, 0f)) return PlaceResult.BlocksPath;
            }
            const float gap = -0.02f;
            for (int i = 0; i < _shelves.Count; i++)
                if (_shelves[i] != shelf && IsVisible(_shelves[i]) && body.Overlaps(_shelves[i].Place.Body, gap)) return PlaceResult.Overlap;
            if (body.Overlaps(Layout.Storage.Body, gap)) return PlaceResult.Overlap;
            if (_game.Checkouts != null)
                foreach (CheckoutStation c in _game.Checkouts.All)
                    if (c != checkout && _game.Checkouts.IsVisible(c) && body.Overlaps(c.Place.Body, gap)) return PlaceResult.Overlap;
            if (_game.Decor != null)
                foreach (PlacedDecor p in _game.Decor.Placed)
                    if (p != decor && body.Overlaps(p.Body, gap)) return PlaceResult.Overlap;
            return PlaceResult.Ok;
        }

        /// <summary>Доходят ли покупатели и сотрудники до всех полок, касс и склада.</summary>
        public bool EverythingReachable()
        {
            return EverythingReachable(BuildGrid());
        }

        private bool EverythingReachable(NavGrid grid)
        {
            bool[] seen = grid.Reachable(Layout.DoorOutside);
            for (int i = 0; i < _shelves.Count; i++)
            {
                if (!IsVisible(_shelves[i])) continue;
                Vec2[] spots = _shelves[i].Place.Spots;
                for (int k = 0; k < spots.Length; k++) if (!Reached(grid, seen, spots[k])) return false;
            }
            if (_game.Checkouts != null)
                foreach (CheckoutStation c in _game.Checkouts.All)
                {
                    if (!_game.Checkouts.IsVisible(c)) continue;
                    for (int k = 0; k < c.Place.Queue.Count; k++) if (!Reached(grid, seen, c.Place.Queue[k])) return false;
                }
            for (int i = 1; i < Layout.Zones.Count; i++) if (!Reached(grid, seen, Layout.Zones[i].Floor.Center)) return false;
            return Reached(grid, seen, Layout.Storage.Access);
        }

        private static bool Reached(NavGrid grid, bool[] seen, Vec2 p)
        {
            int cell = grid.NearestWalkable(p);
            return cell >= 0 && seen[cell] && Vec2.Distance(grid.CenterOf(cell), p) < 0.85f;
        }

        public PlaceResult TryMove(ShelfState shelf, Vec2 center, int turn)
        {
            Vec2 oldCenter = shelf.Place.Center;
            int oldTurn = shelf.Place.Turn;
            shelf.Place.Set(center, turn);
            PlaceResult result = Verify(shelf.Place.Body, shelf, null, null);
            if (result != PlaceResult.Ok) shelf.Place.Set(oldCenter, oldTurn);
            else shelf.Moved = true;
            return Finish(result);
        }

        public PlaceResult TryMove(CheckoutStation station, Vec2 center, int turn)
        {
            Vec2 oldCenter = station.Place.Center;
            int oldTurn = station.Place.Turn;
            station.Place.Set(center, turn);
            PlaceResult result = Verify(station.Place.Body, null, station, null);
            if (result != PlaceResult.Ok) station.Place.Set(oldCenter, oldTurn);
            else station.Moved = true;
            return Finish(result);
        }

        public PlaceResult TryMove(PlacedDecor decor, Vec2 center, int turn)
        {
            Vec2 oldCenter = decor.Center;
            int oldTurn = decor.Turn;
            decor.Center = center;
            decor.Turn = turn;
            PlaceResult result = Verify(decor.Body, null, null, decor);
            if (result != PlaceResult.Ok)
            {
                decor.Center = oldCenter;
                decor.Turn = oldTurn;
            }
            return Finish(result);
        }

        private PlaceResult Verify(FloorRect body, ShelfState shelf, CheckoutStation station, PlacedDecor decor)
        {
            PlaceResult result = Check(body, shelf, station, decor);
            return result != PlaceResult.Ok ? result : EverythingReachable() ? PlaceResult.Ok : PlaceResult.BlocksPath;
        }

        private PlaceResult Finish(PlaceResult result)
        {
            if (result == PlaceResult.Ok) NotifyLayout();
            return result;
        }

        /// <summary>Случайное проходимое место в главном зале — туда прогуливаются свободные сотрудники.</summary>
        internal Vec2 RandomFloorPoint()
        {
            ShopZone zone = Layout.Zones[_game.Random.Range(0, Layout.Zones.Count)];
            for (int i = 0; i < 12; i++)
            {
                var p = new Vec2(_game.Random.Range(zone.Floor.X0 + 0.6f, zone.Floor.X1 - 0.6f), _game.Random.Range(zone.Floor.Z0 + 0.6f, zone.Floor.Z1 - 0.6f));
                if (Grid.IsWalkable(p) && !OnQueue(p)) return p;
            }
            return Layout.Storage.Access;
        }

        private bool OnQueue(Vec2 p)
        {
            foreach (CheckoutStation c in _game.Checkouts.All)
            {
                if (!c.Built) continue;
                for (int k = 0; k < c.Place.Queue.Count; k++) if (Vec2.Distance(c.Place.Queue[k], p) < 0.7f) return true;
            }
            return false;
        }

        internal void NotifyLayout()
        {
            RebuildNavigation();
            _game.Litter.RemoveBlocked();
            _game.Customers.Replan();
            _game.Employees.Replan();
            if (LayoutChanged != null) LayoutChanged();
        }

        /// <summary>Вернуть всю мебель на места по умолчанию.</summary>
        public void ResetFurniture()
        {
            for (int i = 0; i < _shelves.Count; i++) _shelves[i].Moved = false;
            foreach (CheckoutStation c in _game.Checkouts.All) c.Moved = false;
            _game.Decor.StoreAll();
            ApplyLayout();
            NotifyLayout();
        }

        /// <summary>Свободное место, где предмет никому не мешает.</summary>
        public bool FindRoom(float width, float depth, out Vec2 center, out int turn)
        {
            foreach (ShopZone zone in Layout.Zones)
            {
                for (int t = 0; t < 2; t++)
                {
                    float hx = (t == 1 ? depth : width) * 0.5f + 0.15f, hz = (t == 1 ? width : depth) * 0.5f + 0.15f;
                    for (float z = zone.Floor.Z1 - hz; z >= zone.Floor.Z0 + hz; z -= 0.5f)
                    {
                        for (float x = zone.Floor.X0 + hx; x <= zone.Floor.X1 - hx; x += 0.5f)
                        {
                            center = new Vec2(x, z);
                            FloorRect body = FloorRect.Around(center, width, depth, t);
                            // Вокруг предмета оставляем проход, чтобы он не закрыл полки и кассы.
                            var wide = new FloorRect(body.X0 - 0.05f, body.Z0 - 0.05f, body.X1 + 0.05f, body.Z1 + 0.05f);
                            if (Check(body, null, null, null) != PlaceResult.Ok || BlocksSpots(wide)) continue;
                            turn = t;
                            return true;
                        }
                    }
                }
            }
            center = Vec2.Zero;
            turn = 0;
            return false;
        }

        private bool BlocksSpots(FloorRect r)
        {
            var wide = new FloorRect(r.X0 - 0.45f, r.Z0 - 0.45f, r.X1 + 0.45f, r.Z1 + 0.45f);
            for (int i = 0; i < _shelves.Count; i++)
                if (IsVisible(_shelves[i]) && (wide.Contains(_shelves[i].Place.Spots[0]) || wide.Contains(_shelves[i].Place.Spots[1]))) return true;
            if (_game.Checkouts != null)
                foreach (CheckoutStation c in _game.Checkouts.All)
                {
                    if (!_game.Checkouts.IsVisible(c)) continue;
                    for (int k = 0; k < c.Place.Queue.Count; k++) if (wide.Contains(c.Place.Queue[k])) return true;
                }
            return wide.Contains(Layout.Storage.Access) || wide.Contains(Layout.EntryInside);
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

        /// <summary>Пустая полка, которую можно сразу пополнить со склада. Первой идёт та, где уже ждут покупатели.</summary>
        public ShelfState EmptyShelf()
        {
            ShelfState best = null;
            for (int i = 0; i < _shelves.Count; i++)
            {
                ShelfState s = _shelves[i];
                if (!s.Built || s.Product == null || s.Stock > 0 || s.Incoming > 0 || s.Product.Stored <= 0) continue;
                if (best == null || s.Waiting > best.Waiting) best = s;
            }
            return best;
        }

        /// <summary>Пополнить полку со склада. Возвращает количество выложенных штук.</summary>
        public int Restock(ShelfState shelf)
        {
            if (!shelf.Built || shelf.Product == null) return 0;
            return PutOnShelf(shelf, _game.Inventory.Take(shelf.Product, shelf.Missing), true);
        }

        /// <summary>Выложить уже взятый со склада товар; лишнее возвращается на склад.</summary>
        internal int PutOnShelf(ShelfState shelf, int units, bool byPlayer)
        {
            if (units <= 0) return 0;
            int fit = Math.Min(units, shelf.Missing);
            if (units > fit) _game.Inventory.Put(shelf.Product, units - fit);
            if (fit == 0) return 0;
            shelf.Stock += fit;
            if (byPlayer) _game.Stats.Count(Metric.Restocks, 1);
            if (ShelfRestocked != null) ShelfRestocked(shelf, fit);
            return fit;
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
            _game.Stats.Count(Metric.Upgrades, 1);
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
            _game.Stats.Count(Metric.ShelfUpgrades, quote.Levels);
            _game.Stats.Count(Metric.Upgrades, quote.Levels);
            _game.Stats.Best(Metric.MaxShelf, shelf.Level);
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
            RaiseShopLevel(ShopLevel + 1);
            _game.Experience.Add(_game.Config.progress.xpUpgrade * 2, "shop");
            return BuyResult.Ok;
        }

        /// <summary>Меняет уровень магазина и перестраивает здание, если оно выросло.</summary>
        internal void RaiseShopLevel(int level)
        {
            int before = ShopLevel;
            ShopLevel = Math.Max(1, Math.Min(_game.Database.MaxShopLevel, level));
            if (ShopLevel > before) _game.Stats.Count(Metric.ShopUpgrades, ShopLevel - before);
            _game.Stats.Best(Metric.ShopLevel, ShopLevel);
            _game.Stats.Best(Metric.ProductsOpen, _game.Inventory.UnlockedCount);
            Rebuild(before);
            if (ShopLevelChanged != null) ShopLevelChanged(ShopLevel);
        }

        private void Rebuild(int levelBefore)
        {
            ShopLayout old = Layout;
            Layout = ShopLayout.Create(ShopLevel);
            // Стена отодвинулась — мебель, которая стояла у неё, едет вместе со стеной.
            float dx = Layout.Width - old.Width, dz = Layout.Depth - old.Depth;
            if (dx != 0f || dz != 0f)
            {
                foreach (ShelfState s in _shelves) if (s.Moved) s.Place.Set(Shift(s.Place.Center, old, dx, dz), s.Place.Turn);
                foreach (CheckoutStation c in _game.Checkouts.All) if (c.Moved) c.Place.Set(Shift(c.Place.Center, old, dx, dz), c.Place.Turn);
                foreach (PlacedDecor p in _game.Decor.Placed) p.Center = Shift(p.Center, old, dx, dz);
            }
            ApplyLayout();
            RepairPlacement();
            NotifyLayout();
        }

        private static Vec2 Shift(Vec2 p, ShopLayout old, float dx, float dz)
        {
            if (p.x > old.Width - 1.3f) p.x += dx;
            if (p.z > old.Depth - 1.3f) p.z += dz;
            return p;
        }

        /// <summary>Если после перестройки что-то оказалось не на месте, вещь возвращается туда, где не мешает.</summary>
        private void RepairPlacement()
        {
            bool changed = false;
            for (int i = 0; i < _shelves.Count; i++)
            {
                ShelfState s = _shelves[i];
                if (!s.Moved || Check(s.Place.Body, s, null, null) == PlaceResult.Ok) continue;
                s.Moved = false;
                changed = true;
            }
            foreach (CheckoutStation c in _game.Checkouts.All)
            {
                if (!c.Moved || Check(c.Place.Body, null, c, null) == PlaceResult.Ok) continue;
                c.Moved = false;
                changed = true;
            }
            _game.Decor.StoreMisplaced();
            if (changed) ApplyLayout();
            if (EverythingReachable()) return;
            // Проход всё-таки перекрыт — убираем украшения, а если и этого мало, расставляем всё заново.
            _game.Decor.StoreAll();
            if (!EverythingReachable())
            {
                for (int i = 0; i < _shelves.Count; i++) _shelves[i].Moved = false;
                foreach (CheckoutStation c in _game.Checkouts.All) c.Moved = false;
            }
            ApplyLayout();
        }

        // ---------- начало игры и сохранение ----------

        /// <summary>Новая игра или перерождение: гараж и одна полка с первым товаром.</summary>
        internal void StartNew()
        {
            ShopLevel = 1;
            Layout = ShopLayout.Create(1);
            for (int i = 0; i < _shelves.Count; i++)
            {
                _shelves[i].Built = i == 0;
                _shelves[i].Moved = false;
                _shelves[i].Incoming = 0;
                _shelves[i].BestTier = 0;
                _shelves[i].Stock = 0;
                _shelves[i].Product = i == 0 ? _game.Inventory.Products[0] : null;
            }
            ApplyLayout();
        }

        public JsonNode Save()
        {
            JsonNode shelves = JsonNode.Array();
            foreach (ShelfState s in _shelves)
            {
                JsonNode item = JsonNode.Object()
                    .Set("built", s.Built)
                    .Set("product", s.Product != null ? s.Product.Def.id : "")
                    .Set("look", s.VisualTier)
                    .Set("stock", s.Stock);
                if (s.Moved) item.Set("x", (double)s.Place.Center.x).Set("z", (double)s.Place.Center.z).Set("turn", s.Place.Turn);
                shelves.Add(item);
            }
            return JsonNode.Object().Set("shopLevel", ShopLevel).Set("shelves", shelves);
        }

        public void Load(JsonNode n)
        {
            ShopLevel = Math.Max(1, Math.Min(_game.Database.MaxShopLevel, n["shopLevel"].AsInt(1)));
            Layout = ShopLayout.Create(ShopLevel);
            IList<JsonNode> saved = n["shelves"].Items;
            for (int i = 0; i < _shelves.Count; i++)
            {
                ShelfState s = _shelves[i];
                JsonNode item = i < saved.Count ? saved[i] : JsonNode.Object();
                s.Built = i == 0 || (item["built"].AsBool() && i < Layout.Shelves.Count);
                s.Incoming = 0;
                s.BestTier = Math.Max(0, Math.Min(_game.Config.shelves.visualTiers.Length, item["look"].AsInt()));
                s.Product = s.Built ? _game.Inventory.Get(item["product"].AsString()) ?? _game.Inventory.Products[0] : null;
                s.Stock = s.Built ? Math.Max(0, Math.Min(s.Capacity, item["stock"].AsInt())) : 0;
                s.Moved = item.Has("x");
                if (s.Moved) s.Place.Set(new Vec2((float)item["x"].AsDouble(), (float)item["z"].AsDouble()), item["turn"].AsInt());
            }
        }

        /// <summary>Вызывается, когда загружены и полки, и кассы, и украшения.</summary>
        internal void FinishLoad()
        {
            ApplyLayout();
            RepairPlacement();
            RebuildNavigation();
        }
    }
}
