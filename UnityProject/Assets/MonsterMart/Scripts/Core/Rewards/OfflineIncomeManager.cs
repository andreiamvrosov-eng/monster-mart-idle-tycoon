using System;

namespace MonsterMart.Core
{
    /// <summary>Расчёт дохода за время отсутствия.</summary>
    public sealed class OfflineReport
    {
        public double AbsentSeconds;
        public double PaidSeconds;
        public long Customers;
        public long Goods;
        public BigNumber Profit;
        /// <summary>Постоянный денежный множитель, который учтён в сумме.</summary>
        public double Multiplier = 1d;
        /// <summary>Имя операции: по нему доход нельзя получить второй раз.</summary>
        public string Id = "";
    }

    /// <summary>
    /// Доход, пока игра закрыта: 25 % автоматической прибыли не больше чем за 6 часов.
    /// Комбо, нажатия, TURBO и события не считаются. Работает без интернета.
    /// </summary>
    public sealed class OfflineIncomeManager
    {
        private readonly GameSimulation _game;
        private double _exitTime;

        public OfflineIncomeManager(GameSimulation game)
        {
            _game = game;
        }

        /// <summary>Доход, который игрок ещё не забрал. Не теряется, даже если игру закрыли.</summary>
        public OfflineReport Pending { get; private set; }

        /// <summary>Запомнить время выхода: вызывается при сохранении.</summary>
        internal void MarkExit() { _exitTime = _game.Clock.Now; }

        /// <summary>
        /// Постоянные множители денег: VIP, Double Money, престиж, миры, коллекции. Временные усиления сюда не входят.
        /// </summary>
        public double PermanentMultiplier
        {
            get
            {
                double m = 1d;
                foreach (MultiplierManager.Entry e in _game.Multipliers.Entries)
                    if (e.Kind == BonusKind.Money && e.Id != "boost" && e.Id != "admin") m *= e.Value;
                return m;
            }
        }

        /// <summary>Сколько прибыли в секунду магазин приносит без игрока (уже с долей 25 %).</summary>
        public BigNumber Rate
        {
            get { return _game.Economy.AutomatedPerSecond * (_game.Config.offline.share * PermanentMultiplier); }
        }

        public OfflineReport Compute(double absentSeconds)
        {
            OfflineConfig cfg = _game.Config.offline;
            var r = new OfflineReport { AbsentSeconds = Math.Max(0d, absentSeconds), Multiplier = PermanentMultiplier };
            r.PaidSeconds = Math.Min(cfg.maxSeconds, r.AbsentSeconds);
            double goods = _game.Economy.AutomatedItemsPerSecond * r.PaidSeconds * cfg.share;
            double limit = StockLimit();
            double part = goods > limit ? limit / goods : 1d;
            r.Goods = (long)Math.Floor(goods * part);
            r.Customers = r.Goods == 0 ? 0 : Math.Max(1L, (long)Math.Round(r.Goods / Math.Max(1d, AverageBasket)));
            r.Profit = (_game.Economy.AutomatedPerSecond * (r.PaidSeconds * cfg.share * PermanentMultiplier * part)).Round();
            return r;
        }

        private double AverageBasket
        {
            get { return _game.Stats.CustomersServed > 0 ? _game.Stats.ItemsSold / (double)_game.Stats.CustomersServed : 2d; }
        }

        /// <summary>Без менеджера и грузчиков продать можно только то, что уже лежит в магазине.</summary>
        private double StockLimit()
        {
            bool loader = _game.Employees.HasRole(EmployeeRole.Loader) || _game.Employees.HasRole(EmployeeRole.RobotHelper) ||
                          _game.Employees.HasRole(EmployeeRole.Teleporter);
            if (loader && _game.Employees.HasRole(EmployeeRole.Manager)) return double.MaxValue;
            return _game.Building.UnitsOnShelves + (loader ? _game.Inventory.StoredTotal : 0);
        }

        /// <summary>Вызывается один раз после загрузки сохранения.</summary>
        internal void Begin()
        {
            if (_exitTime <= 0d || _game.Tutorial.IsResuming) return;
            double absent = _game.Clock.Now - _exitTime;
            string id = "offline_" + (long)_exitTime;
            _exitTime = _game.Clock.Now;
            // Часы перевели назад или прошло слишком мало времени — платить не за что.
            if (absent < _game.Config.offline.minSeconds || _game.Rewards.Contains(id)) return;
            OfflineReport r = Compute(absent);
            r.Id = id;
            if (Pending != null)
            {
                // Прежний доход так и не забрали: складываем, но не больше разрешённых шести часов.
                double room = Math.Max(0d, _game.Config.offline.maxSeconds - Pending.PaidSeconds);
                double part = r.PaidSeconds <= 0d ? 0d : Math.Min(1d, room / r.PaidSeconds);
                r.Profit = (r.Profit * part + Pending.Profit).Round();
                r.Goods = (long)(r.Goods * part) + Pending.Goods;
                r.Customers = (long)(r.Customers * part) + Pending.Customers;
                r.PaidSeconds = r.PaidSeconds * part + Pending.PaidSeconds;
                r.AbsentSeconds += Pending.AbsentSeconds;
            }
            if (r.Profit.IsPositive) Pending = r;
        }

        /// <summary>Игру свернули и снова открыли: это тоже отсутствие. Возвращает, появился ли доход.</summary>
        public bool Return()
        {
            OfflineReport before = Pending;
            Begin();
            return Pending != null && Pending != before;
        }

        /// <summary>Забрать доход. Удвоение — только после досмотренной рекламы.</summary>
        public BigNumber Claim(bool doubled)
        {
            OfflineReport r = Pending;
            if (r == null || !_game.Rewards.TryRegister(r.Id))
            {
                Pending = null;
                return BigNumber.Zero;
            }
            Pending = null;
            BigNumber sum = doubled ? r.Profit * 2d : r.Profit;
            _game.Wallet.AddCoins(sum);
            _game.Stats.AddEarned(sum);
            return sum;
        }

        public JsonNode Save()
        {
            JsonNode n = JsonNode.Object().Set("exit", _exitTime);
            if (Pending == null) return n;
            return n.Set("pending", JsonNode.Object().Set("id", Pending.Id).Set("absent", Pending.AbsentSeconds).Set("paid", Pending.PaidSeconds)
                .Set("customers", Pending.Customers).Set("goods", Pending.Goods).Set("profit", Pending.Profit).Set("multiplier", Pending.Multiplier));
        }

        internal void Load(JsonNode n)
        {
            _exitTime = Math.Max(0d, n["exit"].AsDouble());
            JsonNode p = n["pending"];
            Pending = null;
            if (p.IsNull || !p["profit"].AsBig().IsPositive || _game.Rewards.Contains(p["id"].AsString())) return;
            Pending = new OfflineReport
            {
                Id = p["id"].AsString(), AbsentSeconds = p["absent"].AsDouble(), PaidSeconds = p["paid"].AsDouble(), Customers = p["customers"].AsLong(),
                Goods = p["goods"].AsLong(), Profit = p["profit"].AsBig(), Multiplier = p["multiplier"].AsDouble(1d)
            };
        }
    }
}
