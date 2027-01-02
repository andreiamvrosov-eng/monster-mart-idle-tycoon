using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Имена счётчиков, по которым считаются задания, достижения и рекорды.</summary>
    public static class Metric
    {
        public const string Sold = "sold", Served = "served", Earned = "earned", Taps = "taps", BestCombo = "combo", ComboSteps = "combo_steps";
        public const string Turbo = "turbo", ShopLevel = "shop_level", ProfileLevel = "profile_level", ProductsOpen = "products", Hired = "hired";
        public const string GuestsMet = "guests", RareGuests = "rare_guests", LegendaryGuests = "legendary", MythicGuests = "mythic", SecretGuests = "secret";
        public const string WorldsOpen = "worlds", WorldsDone = "worlds_done", Events = "events", EventKinds = "event_kinds", Giants = "giants";
        public const string Litter = "litter", Repairs = "repairs", Restocks = "restocks", Deliveries = "deliveries", FiveStars = "five_stars";
        public const string Upgrades = "upgrades", ShelfUpgrades = "shelf_upgrades", ShopUpgrades = "shop_upgrades", MaxShelf = "max_shelf";
        public const string Quests = "quests", Eggs = "eggs", Looks = "looks", DecorPlaced = "decor", Prestiges = "prestiges", DailyGifts = "daily_gifts";
        public const string PlayHours = "play_hours", SpecialSold = "special_sold", FloorCoins = "floor_coins", Lucky = "lucky", Buses = "buses", Photos = "photos";
    }

    /// <summary>Счётчики для статистики, заданий, достижений и коллекции покупателей.</summary>
    public sealed class StatsTracker
    {
        public double PlaySeconds;
        /// <summary>Когда магазин открылся, секунды от 1970 года. От этого дня считается его юбилей.</summary>
        public double OpenedAt;
        public long CustomersServed;
        public long CustomersLost;
        public long ItemsSold;
        public long Taps;
        public int BestCombo;
        public int TurboCount;
        /// <summary>Сколько товаров игрок пробил сам после последней счастливой продажи.</summary>
        public int SinceLucky;
        /// <summary>Заработано за всё время.</summary>
        public BigNumber TotalEarned;
        /// <summary>Заработано с последнего перерождения.</summary>
        public BigNumber RunEarned;
        public BigNumber BestReceipt;
        public BigNumber BestProfit;

        private readonly Dictionary<string, long> _visits = new Dictionary<string, long>(StringComparer.Ordinal);
        private readonly Dictionary<string, double> _counters = new Dictionary<string, double>(StringComparer.Ordinal);
        private readonly Dictionary<string, long> _products = new Dictionary<string, long>(StringComparer.Ordinal);

        /// <summary>Счётчик вырос: имя и прибавка.</summary>
        public event Action<string, double> Counted;

        public double Value(string metric)
        {
            double v;
            return _counters.TryGetValue(metric, out v) ? v : 0d;
        }

        /// <summary>Прибавить к счётчику.</summary>
        public void Count(string metric, double amount)
        {
            if (!(amount > 0d) || double.IsInfinity(amount)) return;
            _counters[metric] = Value(metric) + amount;
            if (Counted != null) Counted(metric, amount);
        }

        /// <summary>Записать рекорд: счётчик меняется, только если значение больше прежнего.</summary>
        public void Best(string metric, double value)
        {
            double before = Value(metric);
            if (!(value > before) || double.IsInfinity(value)) return;
            _counters[metric] = value;
            if (Counted != null) Counted(metric, value - before);
        }

        /// <summary>Магазин начинается заново: общая статистика остаётся, счёт партии обнуляется.</summary>
        internal void ResetRun() { RunEarned = BigNumber.Zero; }

        public void AddEarned(BigNumber amount)
        {
            TotalEarned += amount;
            RunEarned += amount;
            Count(Metric.Earned, amount.ToDouble());
        }

        /// <summary>Сколько штук товара продано за всё время, даже если магазин переродился.</summary>
        public long ProductSold(string id)
        {
            long v;
            return _products.TryGetValue(id, out v) ? v : 0L;
        }

        internal void CountProduct(string id) { _products[id] = ProductSold(id) + 1; }

        public long Visits(string customerId)
        {
            long v;
            return _visits.TryGetValue(customerId, out v) ? v : 0L;
        }

        /// <summary>Засчитать визит. Возвращает true, если такой покупатель пришёл впервые.</summary>
        public bool AddVisit(string customerId)
        {
            long v = Visits(customerId);
            _visits[customerId] = v + 1;
            return v == 0;
        }

        public JsonNode Save()
        {
            JsonNode visits = JsonNode.Object(), counters = JsonNode.Object(), products = JsonNode.Object();
            foreach (KeyValuePair<string, long> p in _visits) visits.Set(p.Key, p.Value);
            foreach (KeyValuePair<string, double> p in _counters) counters.Set(p.Key, p.Value);
            foreach (KeyValuePair<string, long> p in _products) products.Set(p.Key, p.Value);
            return JsonNode.Object()
                .Set("playSeconds", PlaySeconds)
                .Set("openedAt", OpenedAt)
                .Set("served", CustomersServed)
                .Set("lost", CustomersLost)
                .Set("sold", ItemsSold)
                .Set("taps", Taps)
                .Set("bestCombo", BestCombo)
                .Set("turbo", TurboCount)
                .Set("sinceLucky", SinceLucky)
                .Set("earned", TotalEarned)
                .Set("runEarned", RunEarned)
                .Set("bestReceipt", BestReceipt)
                .Set("bestProfit", BestProfit)
                .Set("visits", visits)
                .Set("counters", counters)
                .Set("products", products);
        }

        public void Load(JsonNode n)
        {
            PlaySeconds = Math.Max(0d, n["playSeconds"].AsDouble());
            OpenedAt = Math.Max(0d, n["openedAt"].AsDouble());
            CustomersServed = Math.Max(0L, n["served"].AsLong());
            CustomersLost = Math.Max(0L, n["lost"].AsLong());
            ItemsSold = Math.Max(0L, n["sold"].AsLong());
            Taps = Math.Max(0L, n["taps"].AsLong());
            BestCombo = Math.Max(0, n["bestCombo"].AsInt());
            TurboCount = Math.Max(0, n["turbo"].AsInt());
            SinceLucky = Math.Max(0, n["sinceLucky"].AsInt());
            TotalEarned = n["earned"].AsBig();
            RunEarned = n.Has("runEarned") ? n["runEarned"].AsBig() : TotalEarned;
            BestReceipt = n["bestReceipt"].AsBig();
            BestProfit = n["bestProfit"].AsBig();
            _visits.Clear();
            JsonNode visits = n["visits"];
            foreach (string key in visits.Keys) _visits[key] = Math.Max(0L, visits[key].AsLong());
            _counters.Clear();
            JsonNode counters = n["counters"];
            foreach (string key in counters.Keys) _counters[key] = Math.Max(0d, counters[key].AsDouble());
            _products.Clear();
            JsonNode products = n["products"];
            foreach (string key in products.Keys) _products[key] = Math.Max(0L, products[key].AsLong());
            // Сохранения первой версии хранили только эти числа.
            Seed(Metric.Served, CustomersServed);
            Seed(Metric.Sold, ItemsSold);
            Seed(Metric.Taps, Taps);
            Seed(Metric.BestCombo, BestCombo);
            Seed(Metric.Turbo, TurboCount);
            Seed(Metric.Earned, TotalEarned.ToDouble());
        }

        private void Seed(string metric, double value)
        {
            if (value > 0d && !_counters.ContainsKey(metric)) _counters[metric] = value;
        }
    }
}
