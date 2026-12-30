using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Счётчики для статистики, коллекции покупателей и будущих достижений.</summary>
    public sealed class StatsTracker
    {
        public double PlaySeconds;
        public long CustomersServed;
        public long CustomersLost;
        public long ItemsSold;
        public long Taps;
        public int BestCombo;
        public int TurboCount;
        public BigNumber TotalEarned;
        public BigNumber BestReceipt;

        private readonly Dictionary<string, long> _visits = new Dictionary<string, long>(StringComparer.Ordinal);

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
            JsonNode visits = JsonNode.Object();
            foreach (KeyValuePair<string, long> p in _visits) visits.Set(p.Key, p.Value);
            return JsonNode.Object()
                .Set("playSeconds", PlaySeconds)
                .Set("served", CustomersServed)
                .Set("lost", CustomersLost)
                .Set("sold", ItemsSold)
                .Set("taps", Taps)
                .Set("bestCombo", BestCombo)
                .Set("turbo", TurboCount)
                .Set("earned", TotalEarned)
                .Set("bestReceipt", BestReceipt)
                .Set("visits", visits);
        }

        public void Load(JsonNode n)
        {
            PlaySeconds = Math.Max(0d, n["playSeconds"].AsDouble());
            CustomersServed = Math.Max(0L, n["served"].AsLong());
            CustomersLost = Math.Max(0L, n["lost"].AsLong());
            ItemsSold = Math.Max(0L, n["sold"].AsLong());
            Taps = Math.Max(0L, n["taps"].AsLong());
            BestCombo = Math.Max(0, n["bestCombo"].AsInt());
            TurboCount = Math.Max(0, n["turbo"].AsInt());
            TotalEarned = n["earned"].AsBig();
            BestReceipt = n["bestReceipt"].AsBig();
            _visits.Clear();
            JsonNode visits = n["visits"];
            foreach (string key in visits.Keys) _visits[key] = Math.Max(0L, visits[key].AsLong());
        }
    }
}
