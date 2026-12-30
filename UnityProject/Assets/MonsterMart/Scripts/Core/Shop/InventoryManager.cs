using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Состояние товара: остаток на складе, наценка игрока и статистика продаж.</summary>
    public sealed class ProductStock
    {
        public readonly ProductDefinition Def;
        public int Stored;
        /// <summary>Уровень витрины этого товара: повышает цену, вместимость и внешний вид полки, где он лежит.</summary>
        public int Level = 1;
        public double PriceFactor = 1d;
        public long SoldTotal;
        public BigNumber RevenueTotal;

        public ProductStock(ProductDefinition def)
        {
            Def = def;
        }
    }

    public sealed class DeliveryOrder
    {
        public ProductStock Product;
        public int Units;
        public float TimeLeft;
        public float TotalTime;
        /// <summary>Бесплатная помощь Байта, когда закончились и товар, и деньги.</summary>
        public bool Emergency;

        public float Progress01
        {
            get { return TotalTime <= 0f ? 1f : Math.Max(0f, Math.Min(1f, 1f - TimeLeft / TotalTime)); }
        }
    }

    public enum OrderResult { Ok, NotUnlocked, NoSpace, NoMoney }

    /// <summary>Склад: остатки, закупки с доставкой, наценки.</summary>
    public sealed class InventoryManager
    {
        private readonly GameSimulation _game;
        private readonly List<ProductStock> _products = new List<ProductStock>();
        private readonly List<DeliveryOrder> _orders = new List<DeliveryOrder>();
        private float _emergencyTimer;

        public event Action<DeliveryOrder> Ordered;
        public event Action<DeliveryOrder> Delivered;
        public event Action<ProductStock> Changed;

        public InventoryManager(GameSimulation game)
        {
            _game = game;
            foreach (ProductDefinition def in game.Database.products) _products.Add(new ProductStock(def));
        }

        public List<ProductStock> Products { get { return _products; } }
        public List<DeliveryOrder> Orders { get { return _orders; } }

        public ProductStock Get(string id)
        {
            for (int i = 0; i < _products.Count; i++) if (_products[i].Def.id == id) return _products[i];
            return null;
        }

        public bool IsUnlocked(ProductStock p)
        {
            return p != null && p.Def.requiredShopLevel <= _game.Building.ShopLevel;
        }

        public int Capacity { get { return (int)Math.Round(_game.Upgrades.Effect(UpgradeEffect.StorageCapacity)); } }

        public int StoredTotal
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < _products.Count; i++) sum += _products[i].Stored;
                return sum;
            }
        }

        public int IncomingTotal
        {
            get
            {
                int sum = 0;
                for (int i = 0; i < _orders.Count; i++) sum += _orders[i].Units;
                return sum;
            }
        }

        public int FreeSpace { get { return Math.Max(0, Capacity - StoredTotal - IncomingTotal); } }

        public int IncomingOf(ProductStock p)
        {
            int sum = 0;
            for (int i = 0; i < _orders.Count; i++) if (_orders[i].Product == p) sum += _orders[i].Units;
            return sum;
        }

        public BigNumber OrderCost(ProductStock p, int units)
        {
            return BigNumber.FromDouble(p.Def.purchasePrice) * units;
        }

        public float DeliveryTime(ProductStock p)
        {
            double speed = Math.Max(0.1, _game.Upgrades.Effect(UpgradeEffect.DeliverySpeed));
            return (float)(p.Def.deliverySeconds / speed);
        }

        /// <summary>Сколько штук реально можно заказать сейчас: ограничено желанием, местом и деньгами.</summary>
        public int AffordableUnits(ProductStock p, int wanted)
        {
            int units = Math.Min(wanted, FreeSpace);
            if (units <= 0) return 0;
            BigNumber perUnit = BigNumber.FromDouble(p.Def.purchasePrice);
            double max = (_game.Wallet.Coins / perUnit).ToDouble();
            return max >= units ? units : Math.Max(0, (int)Math.Floor(max + 1e-9));
        }

        public OrderResult CheckOrder(ProductStock p, int units)
        {
            if (!IsUnlocked(p)) return OrderResult.NotUnlocked;
            if (units <= 0 || units > FreeSpace) return OrderResult.NoSpace;
            return _game.Wallet.CanAfford(OrderCost(p, units)) ? OrderResult.Ok : OrderResult.NoMoney;
        }

        public OrderResult TryOrder(ProductStock p, int units)
        {
            OrderResult check = CheckOrder(p, units);
            if (check != OrderResult.Ok) return check;
            if (!_game.Wallet.TrySpendCoins(OrderCost(p, units))) return OrderResult.NoMoney;
            Enqueue(p, units, false);
            return OrderResult.Ok;
        }

        private void Enqueue(ProductStock p, int units, bool emergency)
        {
            float time = DeliveryTime(p);
            var order = new DeliveryOrder { Product = p, Units = units, TimeLeft = time, TotalTime = time, Emergency = emergency };
            _orders.Add(order);
            if (Ordered != null) Ordered(order);
        }

        /// <summary>Забрать со склада до <paramref name="max"/> штук; возвращает, сколько удалось.</summary>
        public int Take(ProductStock p, int max)
        {
            int n = Math.Max(0, Math.Min(max, p.Stored));
            if (n == 0) return 0;
            p.Stored -= n;
            if (Changed != null) Changed(p);
            return n;
        }

        /// <summary>Положить товар на склад. Возврат от покупателя принимается всегда, даже сверх вместимости.</summary>
        public void Put(ProductStock p, int units)
        {
            if (p == null || units <= 0) return;
            p.Stored += units;
            if (Changed != null) Changed(p);
        }

        public void SetPriceFactor(ProductStock p, double factor)
        {
            PricingConfig cfg = _game.Config.pricing;
            double steps = Math.Round(factor / cfg.priceStep);
            factor = Math.Round(steps * cfg.priceStep, 4);
            p.PriceFactor = Math.Max(cfg.minPrice, Math.Min(cfg.maxPrice, factor));
            if (Changed != null) Changed(p);
        }

        public void Tick(float dt)
        {
            for (int i = _orders.Count - 1; i >= 0; i--)
            {
                DeliveryOrder o = _orders[i];
                o.TimeLeft -= dt;
                if (o.TimeLeft > 0f) continue;
                _orders.RemoveAt(i);
                Put(o.Product, o.Units);
                if (Delivered != null) Delivered(o);
            }

            TickEmergency(dt);
        }

        /// <summary>Защита от тупика: нет ни товара, ни денег на закупку — Байт приносит бесплатную коробку.</summary>
        private void TickEmergency(float dt)
        {
            ProductStock first = _products[0];
            bool stuck = _orders.Count == 0 && StoredTotal == 0 && _game.Building.UnitsOnShelves == 0 &&
                         !_game.Wallet.CanAfford(OrderCost(first, _game.Config.storage.orderBatch)) &&
                         !_game.Customers.AnyoneCarryingGoods;
            if (!stuck)
            {
                _emergencyTimer = 0f;
                return;
            }

            _emergencyTimer += dt;
            if (_emergencyTimer < _game.Config.storage.emergencyDelay) return;
            _emergencyTimer = 0f;
            Enqueue(first, _game.Config.storage.emergencyUnits, true);
        }

        public JsonNode Save()
        {
            JsonNode products = JsonNode.Object();
            foreach (ProductStock p in _products)
            {
                products.Set(p.Def.id, JsonNode.Object()
                    .Set("stored", p.Stored)
                    .Set("level", p.Level)
                    .Set("price", p.PriceFactor)
                    .Set("sold", p.SoldTotal)
                    .Set("revenue", p.RevenueTotal));
            }

            JsonNode orders = JsonNode.Array();
            foreach (DeliveryOrder o in _orders)
            {
                orders.Add(JsonNode.Object()
                    .Set("product", o.Product.Def.id)
                    .Set("units", o.Units)
                    .Set("left", (double)o.TimeLeft)
                    .Set("total", (double)o.TotalTime)
                    .Set("emergency", o.Emergency));
            }

            return JsonNode.Object().Set("products", products).Set("orders", orders);
        }

        public void Load(JsonNode n)
        {
            foreach (ProductStock p in _products)
            {
                JsonNode s = n["products"][p.Def.id];
                p.Stored = Math.Max(0, s["stored"].AsInt());
                p.Level = Math.Max(1, Math.Min(_game.Config.shelves.maxLevel, s["level"].AsInt(1)));
                p.SoldTotal = Math.Max(0L, s["sold"].AsLong());
                p.RevenueTotal = s["revenue"].AsBig();
                SetPriceFactor(p, s["price"].AsDouble(1d));
            }

            _orders.Clear();
            foreach (JsonNode o in n["orders"].Items)
            {
                ProductStock p = Get(o["product"].AsString());
                int units = o["units"].AsInt();
                if (p == null || units <= 0) continue;
                float total = Math.Max(0.1f, (float)o["total"].AsDouble(1d));
                _orders.Add(new DeliveryOrder
                {
                    Product = p,
                    Units = units,
                    TotalTime = total,
                    TimeLeft = Math.Max(0f, Math.Min(total, (float)o["left"].AsDouble())),
                    Emergency = o["emergency"].AsBool()
                });
            }
        }
    }
}
