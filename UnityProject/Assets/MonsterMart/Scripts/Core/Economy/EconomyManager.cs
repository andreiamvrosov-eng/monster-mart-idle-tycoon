using System;

namespace MonsterMart.Core
{
    /// <summary>Цены, спрос, прибыль с продажи и расчёт прибыли в секунду.</summary>
    public sealed class EconomyManager
    {
        private const int WindowSeconds = 60;

        private readonly GameSimulation _game;
        private readonly RateMeter _profit = new RateMeter(WindowSeconds, 1d);
        // Прибыль кассиров без участия игрока: по ней считается доход за время отсутствия.
        private readonly RateMeter _automated = new RateMeter(WindowSeconds, 5d);
        private readonly RateMeter _automatedItems = new RateMeter(WindowSeconds, 5d);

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
            double factor = product.PriceFactor * ShelfQuality(shelfLevel) * _game.Upgrades.Effect(UpgradeEffect.ProductPrice) *
                            _game.Employees.ScienceBonus;
            // В родном гараже цены обычные: надбавка — это награда за переезд в новые миры.
            if (product.Def.world == _game.Worlds.Current && product.Def.world > 1) factor *= _game.Config.worlds.specialGoodsPrice;
            return BigNumber.FromDouble(product.Def.sellPrice) * factor;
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

        /// <summary>Полный денежный множитель для продажи: постоянные бонусы, событие, TURBO и (для ручных продаж) комбо.</summary>
        public double SaleMultiplier(bool manual)
        {
            double m = _game.Multipliers.Total(BonusKind.Money) * _game.Combo.TurboProfit * _game.Events.ProfitFactor;
            return manual ? m * _game.Combo.Multiplier : m;
        }

        /// <summary>Чистая прибыль в секунду, усреднённая за последнюю минуту.</summary>
        public BigNumber ProfitPerSecond { get { return _profit.PerSecond; } }

        /// <summary>Прибыль, которую магазин приносит сам, без множителей, комбо и TURBO.</summary>
        public BigNumber AutomatedPerSecond { get { return _automated.PerSecond; } }

        /// <summary>Сколько товаров в секунду продают кассиры.</summary>
        public double AutomatedItemsPerSecond { get { return _automatedItems.PerSecond.ToDouble(); } }

        /// <summary>Стоимость указанного числа секунд прибыли, но не меньше минимума.</summary>
        public BigNumber SecondsOfProfit(double seconds, double minimum)
        {
            return BigNumber.Max(ProfitPerSecond * seconds, BigNumber.FromDouble(minimum)).Round();
        }

        /// <summary>Доход: деньги игроку, статистика и расчёт прибыли в секунду.</summary>
        internal void Earn(BigNumber income, BigNumber net, bool automated)
        {
            if (!income.IsPositive) return;
            _game.Wallet.AddCoins(income);
            _game.Stats.AddEarned(income);
            _profit.Add(net);
        }

        /// <summary>Продажа кассиром в обычных условиях: чистая прибыль без множителей.</summary>
        internal void RegisterAutomated(BigNumber net)
        {
            _automated.Add(net);
            _automatedItems.Add(1d);
        }

        public void RegisterProfit(BigNumber netProfit) { _profit.Add(netProfit); }

        public void Tick(float dt)
        {
            _profit.Tick(dt);
            _automated.Tick(dt);
            _automatedItems.Tick(dt);
            BigNumber now = _profit.PerSecond;
            if (now > _game.Stats.BestProfit) _game.Stats.BestProfit = now;
        }

        internal void Reset()
        {
            _profit.Fill(BigNumber.Zero);
            _automated.Fill(BigNumber.Zero);
            _automatedItems.Fill(BigNumber.Zero);
        }

        /// <summary>Последняя измеренная прибыль нужна после загрузки, чтобы счётчик не начинался с нуля.</summary>
        public JsonNode Save()
        {
            return JsonNode.Object().Set("profitPerSecond", Rounded(ProfitPerSecond)).Set("automated", Rounded(AutomatedPerSecond))
                .Set("automatedItems", Math.Round(AutomatedItemsPerSecond, 6));
        }

        /// <summary>Девять знаков после запятой: иначе после загрузки последняя цифра среднего может отличаться.</summary>
        private static BigNumber Rounded(BigNumber v) { return new BigNumber(Math.Round(v.Mantissa, 9), v.Exponent); }

        public void Load(JsonNode n)
        {
            _profit.Fill(n["profitPerSecond"].AsBig());
            _automated.Fill(n["automated"].AsBig());
            _automatedItems.Fill(BigNumber.FromDouble(Math.Max(0d, n["automatedItems"].AsDouble())));
        }
    }

    /// <summary>Среднее значение в секунду за последние N отрезков времени.</summary>
    public sealed class RateMeter
    {
        private readonly BigNumber[] _buckets;
        private readonly double _length;
        private int _index;
        private double _time;
        private int _filled = 1;

        public RateMeter(int buckets, double secondsPerBucket)
        {
            _buckets = new BigNumber[buckets];
            _length = secondsPerBucket;
        }

        public void Add(BigNumber amount) { _buckets[_index] += amount; }

        public BigNumber PerSecond
        {
            get
            {
                BigNumber sum = BigNumber.Zero;
                for (int i = 0; i < _buckets.Length; i++) sum += _buckets[i];
                return sum.IsNegative ? BigNumber.Zero : sum / Math.Max(10d, _filled * _length);
            }
        }

        public void Tick(float dt)
        {
            _time += dt;
            while (_time >= _length)
            {
                _time -= _length;
                _index = (_index + 1) % _buckets.Length;
                _buckets[_index] = BigNumber.Zero;
                if (_filled < _buckets.Length) _filled++;
            }
        }

        public void Fill(BigNumber perSecond)
        {
            if (perSecond.IsNegative) perSecond = BigNumber.Zero;
            for (int i = 0; i < _buckets.Length; i++) _buckets[i] = perSecond * _length;
            _filled = _buckets.Length;
        }
    }
}
