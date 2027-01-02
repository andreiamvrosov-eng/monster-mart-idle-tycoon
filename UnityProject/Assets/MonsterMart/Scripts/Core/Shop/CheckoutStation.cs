using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Продан один товар.</summary>
    public struct SaleInfo
    {
        public CheckoutStation Station;
        public CustomerAI Customer;
        public ProductStock Product;
        public BigNumber Income;
        public double Multiplier;
        /// <summary>true — продажу завершило нажатие игрока, false — кассир.</summary>
        public bool Manual;
        /// <summary>Счастливая продажа: товар ушёл в несколько раз дороже.</summary>
        public bool Lucky;
        public int ItemsLeft;
    }

    /// <summary>Покупатель полностью обслужен.</summary>
    public struct SaleReceipt
    {
        public CheckoutStation Station;
        public CustomerAI Customer;
        public BigNumber Total;
        public BigNumber Tip;
        public int Stars;
        public int Items;
        public int BonusCrystals;
    }

    /// <summary>Одна касса: очередь с закреплёнными местами, сканирование товаров, приём оплаты, поломки.</summary>
    public sealed class CheckoutStation
    {
        private readonly GameSimulation _game;
        private readonly CheckoutManager _owner;
        private readonly List<CustomerAI> _queue = new List<CustomerAI>();
        private float _pause;
        private float _untilBreakdown;

        public readonly int Index;
        public CheckoutPlace Place;
        public bool Built;
        /// <summary>Кассу переставил игрок.</summary>
        public bool Moved;

        internal CheckoutStation(GameSimulation game, CheckoutManager owner, int index)
        {
            _game = game;
            _owner = owner;
            Index = index;
            Place = new CheckoutPlace(4.7f, 1f, 0);
        }

        public List<CustomerAI> Queue { get { return _queue; } }
        public int QueueCapacity { get { return Place.Queue.Count; } }
        public bool HasRoom { get { return Built && _queue.Count < QueueCapacity; } }
        /// <summary>Готовность текущего товара, 0…1.</summary>
        public float Progress { get; private set; }
        public int ItemsScanned { get; private set; }

        /// <summary>Кассир, назначенный на эту кассу, или null.</summary>
        public EmployeeState Cashier { get { return _game.Employees.CashierOf(Index); } }

        public bool Broken { get; private set; }
        /// <summary>Насколько касса починена, 0…1.</summary>
        public float Repair01 { get; private set; }

        /// <summary>Покупатель, который уже стоит у кассы и ждёт сканирования.</summary>
        public CustomerAI Current
        {
            get { return _queue.Count > 0 && _queue[0].State == CustomerState.AtCheckout ? _queue[0] : null; }
        }

        public bool TryJoin(CustomerAI customer)
        {
            if (!HasRoom || _queue.Contains(customer)) return false;
            _queue.Add(customer);
            return true;
        }

        public int IndexOf(CustomerAI customer) { return _queue.IndexOf(customer); }

        internal void Leave(CustomerAI customer)
        {
            int index = _queue.IndexOf(customer);
            if (index < 0) return;
            _queue.RemoveAt(index);
            if (index == 0) ResetProgress();
        }

        internal void Arrived(CustomerAI customer)
        {
            ResetProgress();
            _pause = _game.Config.clicker.serveCooldown;
            _owner.RaiseServiceStarted(customer);
        }

        private void ResetProgress()
        {
            Progress = 0f;
            ItemsScanned = 0;
        }

        /// <summary>Скорость автоматической работы кассы, товаров в секунду.</summary>
        public float AutoRate
        {
            get
            {
                if (!Built) return 0f;
                EmployeeState cashier = Cashier;
                float rate = cashier == null ? 0f : cashier.WorkRate * (float)_game.Employees.Speed;
                rate += (float)_game.Upgrades.Effect(UpgradeEffect.SelfCheckout);
                if (rate <= 0f) return 0f;
                if (Broken) rate *= _game.Config.care.brokenSpeed;
                return rate * (float)(_game.Upgrades.Effect(UpgradeEffect.CheckoutSpeed) * _game.Employees.EngineerBonus *
                                      _game.Events.StaffFactor) * _game.Combo.SpeedMultiplier;
            }
        }

        public float TapWork
        {
            get
            {
                if (_game.Tutorial.Step == TutorialStep.ServeFirst) return 1f;
                float work = _game.Config.clicker.tapWork * (float)_game.Upgrades.Effect(UpgradeEffect.TapPower) * _game.Combo.SpeedMultiplier;
                double bulk = _game.Upgrades.Effect(UpgradeEffect.BulkScan);
                return bulk > 0d && _game.Random.Chance((float)bulk) ? work * 2f : work;
            }
        }

        internal bool Tap()
        {
            if (Broken)
            {
                AddRepair(1f / _game.Config.care.repairTaps, true);
                return true;
            }
            if (Current == null) return false;
            _game.Stats.Taps++;
            _game.Stats.Count(Metric.Taps, 1);
            _game.Combo.RegisterAction();
            AddWork(TapWork, true);
            return true;
        }

        internal void Tick(float dt)
        {
            if (!Built || Current == null) return;
            if (_pause > 0f)
            {
                _pause -= dt;
                return;
            }
            float rate = AutoRate;
            if (rate <= 0f) return;
            TickWear(dt);
            AddWork(rate * dt, false);
        }

        // ---------- поломки ----------

        private void TickWear(float dt)
        {
            CareConfig care = _game.Config.care;
            if (Broken || _game.Tutorial.IsActive || _game.Building.ShopLevel < care.breakdownFromLevel) return;
            if (_untilBreakdown <= 0f) _untilBreakdown = care.breakdownSeconds * _game.Random.Range(0.6f, 1.5f);
            _untilBreakdown -= dt / (float)_game.Employees.EngineerBonus;
            if (_untilBreakdown > 0f) return;
            Break();
        }

        internal void Break()
        {
            if (Broken) return;
            Broken = true;
            Repair01 = 0f;
            _untilBreakdown = 0f;
            _owner.RaiseBroken(this);
        }

        internal void AddRepair(float part, bool byPlayer)
        {
            if (!Broken) return;
            Repair01 = Math.Min(1f, Repair01 + part);
            if (Repair01 < 1f) return;
            Broken = false;
            Repair01 = 0f;
            _game.Stats.Count(Metric.Repairs, 1);
            _owner.RaiseRepaired(this, byPlayer);
        }

        // ---------- продажа ----------

        private void AddWork(float work, bool manual)
        {
            CustomerAI customer = Current;
            if (customer == null) return;
            if (customer.Def.ability == CustomerAbility.SelfScan) work *= Math.Max(1f, customer.Def.abilityPower);
            while (work > 0f && ItemsScanned < customer.Basket.Count)
            {
                float need = 1f - Progress;
                if (work < need)
                {
                    Progress += work;
                    return;
                }
                work -= need;
                Progress = 0f;
                SellItem(customer, manual);
            }
            if (ItemsScanned >= customer.Basket.Count) Finish(customer);
        }

        private void SellItem(CustomerAI customer, bool manual)
        {
            BasketItem item = customer.Basket[ItemsScanned++];
            bool lucky = manual && _owner.RollLucky();
            double multiplier = _game.Economy.SaleMultiplier(manual) * customer.PayFactor * (lucky ? _game.Config.clicker.luckyProfit : 1d);
            BigNumber income = (item.Price * multiplier).Round();
            _game.Economy.Earn(income, income - item.Cost, !manual);
            if (!manual) _game.Economy.RegisterAutomated(item.Price * customer.Def.payFactor - item.Cost);
            _game.Stats.ItemsSold++;
            _game.Stats.Count(Metric.Sold, 1);
            if (item.Product.Def.world == _game.Worlds.Current) _game.Stats.Count(Metric.SpecialSold, 1);
            _game.Stats.CountProduct(item.Product.Def.id);
            item.Product.SoldTotal++;
            item.Product.RevenueTotal += income;
            customer.Paid += income;
            _game.Experience.Add(_game.Config.progress.xpSale, "sale");
            _owner.RaiseSold(new SaleInfo
            {
                Station = this, Customer = customer, Product = item.Product, Income = income, Multiplier = multiplier,
                Manual = manual, Lucky = lucky, ItemsLeft = customer.Basket.Count - ItemsScanned
            });
        }

        private void Finish(CustomerAI customer)
        {
            var receipt = new SaleReceipt
            {
                Station = this, Customer = customer, Total = customer.Paid, Items = customer.Basket.Count, Stars = customer.Stars
            };
            CustomerFlowConfig cfg = _game.Config.customers;
            if (customer.Satisfaction >= cfg.happyThreshold)
            {
                double tip = cfg.happyTip * (1d + _game.Employees.AdminBonus);
                if (customer.Def.ability == CustomerAbility.SpeedTipper && customer.QueueWait < 10f)
                    tip += customer.Def.abilityPower;
                receipt.Tip = (customer.Paid * tip).Round();
                _game.Economy.Earn(receipt.Tip, receipt.Tip, false);
                _game.Wallet.AddReputation(_game.Events.ReputationFactor);
            }
            if (receipt.Stars >= 5) _game.Stats.Count(Metric.FiveStars, 1);
            receipt.BonusCrystals = CustomerAbilities.OnServed(_game, customer);
            _game.Stats.CustomersServed++;
            _game.Stats.Count(Metric.Served, 1);
            if (receipt.Total > _game.Stats.BestReceipt) _game.Stats.BestReceipt = receipt.Total;
            _queue.RemoveAt(0);
            ResetProgress();
            customer.OnServed();
            _owner.RaiseServed(receipt);
        }

        internal void Clear()
        {
            _queue.Clear();
            ResetProgress();
        }

        internal void ResetCondition()
        {
            Broken = false;
            Repair01 = 0f;
            _untilBreakdown = 0f;
        }
    }

    /// <summary>Все кассы магазина. Первая есть всегда, остальные покупаются с ростом магазина.</summary>
    public sealed class CheckoutManager
    {
        private readonly GameSimulation _game;
        private readonly List<CheckoutStation> _all = new List<CheckoutStation>();

        public event Action<CustomerAI> ServiceStarted;
        public event Action<SaleInfo> ItemSold;
        public event Action<SaleReceipt> CustomerServed;
        /// <summary>Нажатие: касса и было ли кого обслуживать.</summary>
        public event Action<CheckoutStation, bool> Tapped;
        /// <summary>У касс никого, и игрок позвонил в колокольчик: покупатели торопятся.</summary>
        public event Action<CheckoutStation> Rang;
        public event Action<CheckoutStation> StationBuilt;
        public event Action<CheckoutStation> StationBroken;
        /// <summary>Касса починена; true — игроком, false — механиком.</summary>
        public event Action<CheckoutStation, bool> StationRepaired;

        public CheckoutManager(GameSimulation game)
        {
            _game = game;
            int count = Math.Max(1, game.Config.shelves.checkouts.Count);
            for (int i = 0; i < count; i++) _all.Add(new CheckoutStation(game, this, i));
            _all[0].Built = true;
        }

        public List<CheckoutStation> All { get { return _all; } }

        public int BuiltCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _all.Count; i++) if (_all[i].Built) n++;
                return n;
            }
        }

        public CheckoutSlotDefinition SlotOf(CheckoutStation s) { return _game.Config.shelves.checkouts[s.Index]; }

        public bool IsVisible(CheckoutStation s)
        {
            return s.Built || (s.Index < _game.Building.Layout.Checkouts.Count && _game.Building.ShopLevel >= SlotOf(s).requiredShopLevel);
        }

        internal void ApplyLayout(ShopLayout layout)
        {
            for (int i = 0; i < _all.Count && i < layout.Checkouts.Count; i++)
                if (!_all[i].Moved) _all[i].Place.Set(layout.Checkouts[i].Center, layout.Checkouts[i].Turn);
        }

        public BuyResult CheckBuy(CheckoutStation s)
        {
            if (s.Built) return BuyResult.AlreadyDone;
            if (_game.Building.ShopLevel < SlotOf(s).requiredShopLevel) return BuyResult.NeedShopLevel;
            return _game.Wallet.CanAfford(SlotOf(s).cost) ? BuyResult.Ok : BuyResult.NoMoney;
        }

        public BuyResult Buy(CheckoutStation s)
        {
            BuyResult check = CheckBuy(s);
            if (check != BuyResult.Ok) return check;
            if (!_game.Wallet.TrySpendCoins(SlotOf(s).cost)) return BuyResult.NoMoney;
            s.Built = true;
            _game.Experience.Add(_game.Config.progress.xpUpgrade * 2, "checkout");
            _game.Stats.Count(Metric.Upgrades, 1);
            _game.Building.RebuildNavigation();
            _game.Employees.AssignFreeCashiers();
            if (StationBuilt != null) StationBuilt(s);
            return BuyResult.Ok;
        }

        /// <summary>Есть ли у какой-нибудь кассы покупатель, которого можно обслужить.</summary>
        public bool HasWork
        {
            get
            {
                for (int i = 0; i < _all.Count; i++) if (_all[i].Current != null) return true;
                return false;
            }
        }

        public int Waiting
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _all.Count; i++) n += _all[i].Queue.Count;
                return n;
            }
        }

        /// <summary>Касса, которой сейчас нужнее всего помощь игрока: без кассира или с самой длинной очередью.</summary>
        public CheckoutStation Focus
        {
            get
            {
                CheckoutStation best = _all[0];
                float bestScore = -1f;
                for (int i = 0; i < _all.Count; i++)
                {
                    CheckoutStation s = _all[i];
                    if (!s.Built || s.Current == null) continue;
                    float score = s.Queue.Count + (s.Cashier == null ? 10f : 0f) + (s.Broken ? 3f : 0f);
                    if (score <= bestScore) continue;
                    bestScore = score;
                    best = s;
                }
                return best;
            }
        }

        public bool Tap() { return Tap(Focus); }

        public bool Tap(CheckoutStation station)
        {
            bool success = station.Built && station.Tap();
            if (Tapped != null) Tapped(station, success);
            if (success || !station.Built || HasWork) return success;
            _game.Customers.Hurry();
            if (Rang != null) Rang(station);
            return false;
        }

        /// <summary>
        /// Повезёт ли этой продаже. Только для товаров, которые игрок пробил сам: первая удача приходит быстро,
        /// а дальше — с постоянным шансом и не реже указанного числа продаж. Купить удачу нельзя.
        /// </summary>
        internal bool RollLucky()
        {
            if (_game.Tutorial.IsActive) return false;
            ClickerConfig cfg = _game.Config.clicker;
            StatsTracker stats = _game.Stats;
            stats.SinceLucky++;
            bool due = stats.SinceLucky >= (stats.Value(Metric.Lucky) > 0d ? cfg.luckyPity : cfg.luckyFirst);
            if (!due && !_game.Random.Chance(cfg.luckyChance)) return false;
            stats.SinceLucky = 0;
            stats.Count(Metric.Lucky, 1);
            return true;
        }
        /// <summary>Касса, у которой ждать меньше всего. null — все очереди заполнены.</summary>
        public CheckoutStation Choose(CustomerAI customer)
        {
            CheckoutStation best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < _all.Count; i++)
            {
                CheckoutStation s = _all[i];
                if (!s.HasRoom) continue;
                int items = 0;
                for (int k = 0; k < s.Queue.Count; k++) items += s.Queue[k].Basket.Count;
                float wait = (items + s.Queue.Count) / Math.Max(0.5f, s.AutoRate);
                float score = Math.Min(60f, wait) + s.Queue.Count * 1.5f + Vec2.Distance(customer.Position, s.Place.Queue[0]) * 0.35f;
                if (s.AutoRate <= 0f) score += 4f;
                if (score >= bestScore) continue;
                bestScore = score;
                best = s;
            }
            return best;
        }

        internal void Tick(float dt)
        {
            for (int i = 0; i < _all.Count; i++) _all[i].Tick(dt);
        }

        internal void Clear()
        {
            for (int i = 0; i < _all.Count; i++) _all[i].Clear();
        }

        internal void StartNew()
        {
            for (int i = 0; i < _all.Count; i++)
            {
                _all[i].Built = i == 0;
                _all[i].Moved = false;
                _all[i].Clear();
                _all[i].ResetCondition();
            }
        }

        internal void RaiseServiceStarted(CustomerAI c) { if (ServiceStarted != null) ServiceStarted(c); }
        internal void RaiseSold(SaleInfo info) { if (ItemSold != null) ItemSold(info); }
        internal void RaiseServed(SaleReceipt receipt) { if (CustomerServed != null) CustomerServed(receipt); }
        internal void RaiseBroken(CheckoutStation s) { if (StationBroken != null) StationBroken(s); }
        internal void RaiseRepaired(CheckoutStation s, bool byPlayer) { if (StationRepaired != null) StationRepaired(s, byPlayer); }

        public JsonNode Save()
        {
            JsonNode a = JsonNode.Array();
            foreach (CheckoutStation s in _all)
            {
                JsonNode item = JsonNode.Object().Set("built", s.Built);
                if (s.Moved) item.Set("x", (double)s.Place.Center.x).Set("z", (double)s.Place.Center.z).Set("turn", s.Place.Turn);
                a.Add(item);
            }
            return a;
        }

        internal void Load(JsonNode n)
        {
            IList<JsonNode> saved = n.Items;
            for (int i = 0; i < _all.Count; i++)
            {
                JsonNode item = i < saved.Count ? saved[i] : JsonNode.Object();
                CheckoutStation s = _all[i];
                s.Clear();
                s.ResetCondition();
                s.Built = i == 0 || (item["built"].AsBool() && i < _game.Building.Layout.Checkouts.Count);
                s.Moved = item.Has("x");
                if (s.Moved) s.Place.Set(new Vec2((float)item["x"].AsDouble(), (float)item["z"].AsDouble()), item["turn"].AsInt());
            }
        }
    }
}
