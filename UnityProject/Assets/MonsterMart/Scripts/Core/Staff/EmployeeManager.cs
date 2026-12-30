using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public sealed class EmployeeState
    {
        public readonly EmployeeDefinition Def;
        public bool Hired;
        public int Level = 1;
        /// <summary>Назначенное место: номер кассы для кассира, номер полки для грузчика; −1 — сам выбирает работу.</summary>
        public int Place = -1;
        /// <summary>Сотрудник в зале; null — не нанят или работает сидя (кассир, менеджер).</summary>
        public WorkerAI Worker;

        public EmployeeState(EmployeeDefinition def)
        {
            Def = def;
        }

        public float WorkRateAt(int level)
        {
            return Def.workPerSecond * (1f + Def.workPerLevel * (level - 1));
        }

        public float WorkRate { get { return Hired ? WorkRateAt(Level) : 0f; } }
        public float BonusAt(int level) { return Def.bonus + Def.bonusPerLevel * (level - 1); }
        public float Bonus { get { return Hired ? BonusAt(Level) : 0f; } }
        public int CarryAt(int level) { return Def.carry + Def.carryPerLevel * (level - 1); }
        public int Carry { get { return CarryAt(Level); } }
        /// <summary>Ходит ли сотрудник по магазину.</summary>
        public bool Walks { get { return Def.role != EmployeeRole.Cashier && Def.role != EmployeeRole.Manager; } }
    }

    /// <summary>Сотрудники: найм, уровни, рабочие места и постоянные бонусы профессий.</summary>
    public sealed class EmployeeManager
    {
        private readonly GameSimulation _game;
        private readonly List<EmployeeState> _all = new List<EmployeeState>();
        private readonly float[] _orderTimers;

        public event Action<EmployeeState> Hired;
        public event Action<EmployeeState> Upgraded;
        /// <summary>Сотруднику назначили другое рабочее место.</summary>
        public event Action<EmployeeState> Assigned;

        public EmployeeManager(GameSimulation game)
        {
            _game = game;
            foreach (EmployeeDefinition def in game.Database.employees) _all.Add(new EmployeeState(def));
            _orderTimers = new float[_all.Count];
        }

        public List<EmployeeState> All { get { return _all; } }

        public EmployeeState Get(string id)
        {
            for (int i = 0; i < _all.Count; i++) if (_all[i].Def.id == id) return _all[i];
            return null;
        }

        public int HiredCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _all.Count; i++) if (_all[i].Hired) n++;
                return n;
            }
        }

        public bool HasRole(EmployeeRole role)
        {
            for (int i = 0; i < _all.Count; i++) if (_all[i].Hired && _all[i].Def.role == role) return true;
            return false;
        }

        // ---------- бонусы профессий ----------

        /// <summary>Общая скорость сотрудников: обучение, награды, события.</summary>
        public double Speed
        {
            get { return _game.Upgrades.Effect(UpgradeEffect.StaffSpeed) * _game.Boosts.StaffFactor * _game.Events.StaffFactor; }
        }

        private double BonusOf(EmployeeRole role)
        {
            double sum = 0d;
            for (int i = 0; i < _all.Count; i++) if (_all[i].Def.role == role) sum += _all[i].Bonus;
            return sum;
        }

        /// <summary>Инженер настраивает кассы: они быстрее и реже ломаются.</summary>
        public double EngineerBonus { get { return 1d + BonusOf(EmployeeRole.Engineer); } }
        /// <summary>Учёный улучшает рецепты: товары дороже.</summary>
        public double ScienceBonus { get { return 1d + BonusOf(EmployeeRole.Scientist); } }
        /// <summary>Администратор магазина встречает гостей: оценки выше, чаевые щедрее.</summary>
        public double AdminBonus { get { return BonusOf(EmployeeRole.StoreAdmin); } }
        /// <summary>Курьеры и дроны ускоряют доставку.</summary>
        public double DeliveryBonus { get { return 1d + BonusOf(EmployeeRole.Courier) + BonusOf(EmployeeRole.Drone); } }

        // ---------- кассиры и рабочие места ----------

        public EmployeeState CashierOf(int checkout)
        {
            for (int i = 0; i < _all.Count; i++)
                if (_all[i].Hired && _all[i].Def.role == EmployeeRole.Cashier && _all[i].Place == checkout) return _all[i];
            return null;
        }

        /// <summary>Кассиры без кассы занимают свободные кассы.</summary>
        internal void AssignFreeCashiers()
        {
            for (int i = 0; i < _all.Count; i++)
            {
                EmployeeState e = _all[i];
                if (!e.Hired || e.Def.role != EmployeeRole.Cashier) continue;
                bool valid = e.Place >= 0 && e.Place < _game.Checkouts.All.Count && _game.Checkouts.All[e.Place].Built;
                if (valid) continue;
                e.Place = -1;
                foreach (CheckoutStation s in _game.Checkouts.All)
                {
                    if (!s.Built || CashierOf(s.Index) != null) continue;
                    e.Place = s.Index;
                    if (Assigned != null) Assigned(e);
                    break;
                }
            }
        }

        /// <summary>
        /// Назначить место. Кассира — за кассу (если там уже кто-то есть, они меняются), грузчика — к полке, −1 — без закрепления.
        /// </summary>
        public bool Assign(EmployeeState e, int place)
        {
            if (!e.Hired || place == e.Place) return false;
            if (e.Def.role == EmployeeRole.Cashier)
            {
                if (place < 0 || place >= _game.Checkouts.All.Count || !_game.Checkouts.All[place].Built) return false;
                EmployeeState other = CashierOf(place);
                if (other != null)
                {
                    other.Place = e.Place;
                    if (Assigned != null) Assigned(other);
                }
            }
            else if (CanChooseShelf(e))
            {
                if (place >= _game.Building.Shelves.Count || (place >= 0 && !_game.Building.Shelves[place].Built)) return false;
            }
            else
            {
                return false;
            }
            e.Place = place;
            if (Assigned != null) Assigned(e);
            return true;
        }

        public static bool CanChooseShelf(EmployeeState e)
        {
            return e.Def.role == EmployeeRole.Loader || e.Def.role == EmployeeRole.Teleporter;
        }

        // ---------- найм и обучение ----------

        /// <summary>Суммарная скорость кассиров, товаров в секунду (0 — кассира нет).</summary>
        public float CashierRate
        {
            get
            {
                float rate = 0f;
                for (int i = 0; i < _all.Count; i++)
                    if (_all[i].Def.role == EmployeeRole.Cashier) rate += _all[i].WorkRate;
                return rate;
            }
        }

        public BuyResult CheckHire(EmployeeState e)
        {
            if (e.Hired) return BuyResult.AlreadyDone;
            if (_game.Building.ShopLevel < e.Def.requiredShopLevel) return BuyResult.NeedShopLevel;
            return _game.Wallet.CanAfford(e.Def.hireCost) ? BuyResult.Ok : BuyResult.NoMoney;
        }

        public BuyResult Hire(EmployeeState e)
        {
            BuyResult check = CheckHire(e);
            if (check != BuyResult.Ok) return check;
            if (!_game.Wallet.TrySpendCoins(e.Def.hireCost)) return BuyResult.NoMoney;
            e.Hired = true;
            e.Level = 1;
            e.Place = -1;
            AssignFreeCashiers();
            SpawnWorker(e, _game.Building.Layout.DoorOutside);
            _game.Experience.Add(_game.Config.progress.xpHire, "hire");
            _game.Stats.Best(Metric.Hired, HiredCount);
            if (Hired != null) Hired(e);
            return BuyResult.Ok;
        }

        public UpgradeQuote Quote(EmployeeState e, BuyMode mode)
        {
            return _game.Upgrades.Quote(e.Def.upgradeBaseCost, e.Level - 1, e.Def.maxLevel - 1, mode);
        }

        public bool Upgrade(EmployeeState e, BuyMode mode)
        {
            if (!e.Hired) return false;
            UpgradeQuote quote = Quote(e, mode);
            if (quote.Levels == 0 || !_game.Wallet.TrySpendCoins(quote.Cost)) return false;
            e.Level += quote.Levels;
            _game.Experience.Add(_game.Config.progress.xpUpgrade * quote.Levels, "employee");
            _game.Stats.Count(Metric.Upgrades, quote.Levels);
            if (Upgraded != null) Upgraded(e);
            return true;
        }

        // ---------- работа ----------

        private void SpawnWorker(EmployeeState e, Vec2 position)
        {
            e.Worker = e.Hired && e.Walks ? WorkerAI.Create(_game, e, position) : null;
        }

        internal void Tick(float dt)
        {
            float speed = (float)Speed;
            for (int i = 0; i < _all.Count; i++)
            {
                EmployeeState e = _all[i];
                if (!e.Hired) continue;
                if (e.Worker != null) e.Worker.Tick(dt, speed);
                else if (e.Def.role == EmployeeRole.Manager) TickManager(i, dt * speed);
            }
        }

        /// <summary>Менеджер следит за складом и сам заказывает то, что заканчивается.</summary>
        private void TickManager(int index, float work)
        {
            EmployeeState e = _all[index];
            _orderTimers[index] += work * e.WorkRate * (float)_game.Upgrades.Effect(UpgradeEffect.Automation);
            if (_orderTimers[index] < 1f) return;
            _orderTimers[index] = Math.Min(1f, _orderTimers[index] - 1f);
            if (!_game.Tutorial.IsActive) OrderSomething();
        }

        /// <summary>Сколько штук товара менеджер старается держать на складе.</summary>
        public int TargetStock(ProductStock p)
        {
            int shelves = 0, same = 0, kinds = 0;
            List<ShelfState> all = _game.Building.Shelves;
            for (int i = 0; i < all.Count; i++)
            {
                if (!all[i].Built || all[i].Product == null) continue;
                kinds++;
                if (all[i].Product != p) continue;
                shelves += all[i].Capacity;
                same++;
            }
            if (shelves == 0) return 0;
            // Склад делится поровну между всеми полками, чтобы один товар не занял его целиком.
            int fair = _game.Inventory.Capacity * same / kinds;
            int wanted = (int)Math.Ceiling(shelves * _game.Config.staff.managerTarget);
            return Math.Max(_game.Config.storage.orderBatch, Math.Min(wanted, fair));
        }

        private void OrderSomething()
        {
            ProductStock best = null;
            float lowest = 0.75f;
            foreach (ProductStock p in _game.Inventory.Products)
            {
                if (!_game.Inventory.IsUnlocked(p)) continue;
                int target = TargetStock(p);
                if (target == 0) continue;
                float share = (p.Stored + _game.Inventory.IncomingOf(p)) / (float)target;
                if (share >= lowest) continue;
                lowest = share;
                best = p;
            }
            if (best == null) return;
            int units = TargetStock(best) - best.Stored - _game.Inventory.IncomingOf(best);
            units = Math.Min(units, _game.Inventory.RoomFor(best));
            BigNumber budget = _game.Wallet.Coins * (1d - _game.Config.staff.managerReserve);
            BigNumber one = _game.Inventory.OrderCost(best, 1);
            double max = (budget / one).ToDouble();
            if (max < units) units = (int)Math.Floor(max);
            if (units > 0) _game.Inventory.TryOrder(best, units);
        }

        /// <summary>Товар в руках у сотрудников: при сохранении он возвращается на склад.</summary>
        public int CarriedUnits(ProductStock p)
        {
            int n = 0;
            for (int i = 0; i < _all.Count; i++)
                if (_all[i].Worker != null && _all[i].Worker.Cargo == p) n += _all[i].Worker.CargoUnits;
            return n;
        }

        /// <summary>Мебель переставили — маршруты строятся заново.</summary>
        internal void Replan()
        {
            for (int i = 0; i < _all.Count; i++) if (_all[i].Worker != null) _all[i].Worker.Replan();
        }

        internal void Reset()
        {
            foreach (EmployeeState e in _all)
            {
                e.Hired = false;
                e.Level = 1;
                e.Place = -1;
                e.Worker = null;
            }
        }

        public JsonNode Save()
        {
            JsonNode n = JsonNode.Object();
            foreach (EmployeeState e in _all)
                if (e.Hired) n.Set(e.Def.id, JsonNode.Object().Set("level", e.Level).Set("place", e.Place));
            return n;
        }

        public void Load(JsonNode n)
        {
            foreach (EmployeeState e in _all)
            {
                JsonNode s = n[e.Def.id];
                e.Hired = n.Has(e.Def.id);
                e.Level = Math.Max(1, Math.Min(e.Def.maxLevel, s["level"].AsInt(1)));
                e.Place = s["place"].AsInt(-1);
                e.Worker = null;
            }
            for (int i = 0; i < _all.Count; i++)
            {
                EmployeeState e = _all[i];
                if (e.Def.role == EmployeeRole.Cashier && e.Hired && e.Place >= 0)
                    for (int k = 0; k < i; k++)
                        if (_all[k].Hired && _all[k].Def.role == EmployeeRole.Cashier && _all[k].Place == e.Place) e.Place = -1;
                if (e.Def.role != EmployeeRole.Cashier && (e.Place >= _game.Building.Shelves.Count || (e.Place >= 0 && !_game.Building.Shelves[e.Place].Built))) e.Place = -1;
            }
            AssignFreeCashiers();
        }

        /// <summary>После загрузки сотрудники уже стоят в зале.</summary>
        internal void SpawnAll()
        {
            foreach (EmployeeState e in _all) SpawnWorker(e, _game.Building.RandomFloorPoint());
        }
    }
}
