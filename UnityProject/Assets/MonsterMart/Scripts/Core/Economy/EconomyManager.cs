using System;

namespace MonsterMart.Core
{
    /// <summary>Цены, спрос, прибыль с продажи и расчёт прибыли в секунду.</summary>
    public sealed class EconomyManager
    {
        private const int WindowSeconds = 60;

        private readonly GameSimulation _game;
        private readonly BigNumber[] _buckets = new BigNumber[WindowSeconds];
        private int _bucket;
        private double _bucketTime;
        private int _filled = 1;

        public EconomyManager(GameSimulation game)
        {
            _game = game;
        }

        private PricingConfig Pricing { get { return _game.Config.pricing; } }

        /// <summary>Множитель цены от уровня полки: +10% за уровень и удвоения на рубежах.</summary>
        public double ShelfQuality(int level)
        {
            ShelfConfig cfg = _game.Config.shelves;
            double q = 1d + cfg.qualityPerLevel * Math.Max(0, level - 1);
            for (int i = 0; i < cfg.milestones.Count; i++)
                if (level >= cfg.milestones[i].level) q *= cfg.milestones[i].multiplier;
            return q;
        }

        /// <summary>Цена одной штуки на полке с учётом наценки игрока и уровня полки.</summary>
        public BigNumber ShelfPrice(ProductStock product, int shelfLevel)
        {
            return BigNumber.FromDouble(product.Def.sellPrice) * product.PriceFactor * ShelfQuality(shelfLevel);
        }

        /// <summary>Спрос относительно обычной цены: 1 — обычный, меньше 1 — дорого, больше — выгодно.</summary>
        public double DemandFactor(double priceFactor)
        {
            double lure = Math.Pow(Math.Max(0.05, priceFactor), -Pricing.demandExponent);
            return lure * AcceptChance(priceFactor, 1f) / AcceptChance(1d, 1f);
        }

        /// <summary>Вероятность, что покупатель с данным бюджетом согласится на цену.</summary>
        public double AcceptChance(double priceFactor, float budget)
        {
            double relative = priceFactor / Math.Max(0.1f, budget);
            return 1d / (1d + Math.Exp(Pricing.toleranceSteepness * (relative - Pricing.toleranceMiddle)));
        }

        /// <summary>Полный денежный множитель для продажи: постоянные бонусы, TURBO и (для ручных продаж) комбо.</summary>
        public double SaleMultiplier(bool manual)
        {
            double m = _game.Multipliers.Total(BonusKind.Money) * _game.Combo.TurboProfit;
            return manual ? m * _game.Combo.Multiplier : m;
        }

        /// <summary>Чистая прибыль в секунду, усреднённая за последнюю минуту.</summary>
        public BigNumber ProfitPerSecond
        {
            get
            {
                BigNumber sum = BigNumber.Zero;
                for (int i = 0; i < WindowSeconds; i++) sum += _buckets[i];
                return sum.IsNegative ? BigNumber.Zero : sum / Math.Max(10, _filled);
            }
        }

        public void RegisterProfit(BigNumber netProfit)
        {
            _buckets[_bucket] += netProfit;
        }

        public void Tick(float dt)
        {
            _bucketTime += dt;
            while (_bucketTime >= 1d)
            {
                _bucketTime -= 1d;
                _bucket = (_bucket + 1) % WindowSeconds;
                _buckets[_bucket] = BigNumber.Zero;
                if (_filled < WindowSeconds) _filled++;
            }
        }

        /// <summary>Последняя измеренная прибыль нужна после загрузки, чтобы счётчик не начинался с нуля.</summary>
        public JsonNode Save()
        {
            return JsonNode.Object().Set("profitPerSecond", ProfitPerSecond);
        }

        public void Load(JsonNode n)
        {
            BigNumber pps = n["profitPerSecond"].AsBig();
            if (pps.IsNegative) pps = BigNumber.Zero;
            for (int i = 0; i < WindowSeconds; i++) _buckets[i] = pps;
            _filled = WindowSeconds;
        }
    }
}
