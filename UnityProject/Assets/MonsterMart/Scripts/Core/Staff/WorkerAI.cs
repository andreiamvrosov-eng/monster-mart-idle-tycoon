using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public enum WorkerState
    {
        /// <summary>Ждёт или прогуливается по залу.</summary>
        Idle,
        Walking,
        /// <summary>Берёт коробки на складе.</summary>
        Loading,
        /// <summary>Выкладывает, убирает, чинит, настраивает — делает свою работу на месте.</summary>
        Working,
        /// <summary>Бунт роботов или другая причина простоя.</summary>
        Stopped
    }

    public enum WorkerTask { None, FetchStock, Stock, Clean, Repair, Tune, CollectCoin, FetchOrder, BringOrder, Greet, Research, Teleport }

    /// <summary>
    /// Сотрудник, который ходит по магазину и делает настоящую работу: носит товар, убирает, чинит кассы,
    /// собирает монетки, встречает доставку. Задание выбирается заново каждый раз, когда прежнее закончено.
    /// </summary>
    public sealed class WorkerAI
    {
        private readonly GameSimulation Game;
        private readonly List<Vec2> _path = new List<Vec2>(16);
        private int _pathIndex;
        private Vec2 _target;
        private float _timer;
        private float _need;
        private float _rest;
        /// <summary>Сколько штук записано за этим сотрудником в ожидании полки.</summary>
        private int _reserved;

        public readonly EmployeeState Employee;
        public Vec2 Position;
        public Vec2 Facing = new Vec2(0f, -1f);
        public WorkerState State { get; private set; }
        public WorkerTask Task { get; private set; }
        public bool IsMoving { get; private set; }
        /// <summary>Что несёт сотрудник.</summary>
        public ProductStock Cargo { get; private set; }
        public int CargoUnits { get; private set; }
        /// <summary>Несёт коробку доставки (курьер): только для показа.</summary>
        public bool HasParcel { get; private set; }
        public ShelfState Shelf { get; private set; }
        public Litter Litter { get; private set; }
        public FloorCoin Coin { get; private set; }
        public CheckoutStation Station { get; private set; }
        /// <summary>Телепортатор переместился мгновенно: счётчик для показа вспышки.</summary>
        public int Blinks { get; private set; }

        /// <summary>Доля выполненной работы на месте, 0…1.</summary>
        public float Work01 { get { return _need <= 0f ? 0f : Math.Min(1f, _timer / _need); } }

        private WorkerAI(GameSimulation game, EmployeeState employee, Vec2 position)
        {
            Game = game;
            Employee = employee;
            Position = position;
            _rest = 0.3f;
        }

        internal static WorkerAI Create(GameSimulation game, EmployeeState e, Vec2 position)
        {
            return new WorkerAI(game, e, position);
        }

        private EmployeeRole Role { get { return Employee.Def.role; } }
        public bool Flies { get { return Role == EmployeeRole.Drone || Role == EmployeeRole.Scientist || Role == EmployeeRole.Teleporter; } }

        internal void Tick(float dt, float speed)
        {
            IsMoving = false;
            if (speed <= 0f || (Game.Events.RobotsStopped && IsRobot(Role)))
            {
                State = WorkerState.Stopped;
                return;
            }
            if (State == WorkerState.Stopped) Restart();

            switch (State)
            {
                case WorkerState.Idle:
                    _rest -= dt * speed;
                    if (_rest <= 0f) ChooseTask();
                    break;
                case WorkerState.Walking:
                    if (Walk(dt * Math.Max(0.8f, Employee.Def.speed) * (1f + Game.Config.staff.speedPerLevel * (Employee.Level - 1)) * speed)) Arrived();
                    break;
                case WorkerState.Loading:
                case WorkerState.Working:
                    _timer += dt * speed;
                    if (_timer >= _need) Done();
                    break;
            }
        }

        public static bool IsRobot(EmployeeRole role)
        {
            return role == EmployeeRole.RobotHelper || role == EmployeeRole.Drone || role == EmployeeRole.Teleporter;
        }

        private void Restart()
        {
            if (CargoUnits > 0)
            {
                GoTo(WorkerTask.Stock, StandPoint(Shelf));
                return;
            }
            Release();
            HasParcel = false;
            Rest(0.2f);
        }

        // ---------- выбор задания ----------

        private void ChooseTask()
        {
            Task = WorkerTask.None;
            switch (Role)
            {
                case EmployeeRole.Loader:
                    if (TryFetchStock()) return;
                    break;
                case EmployeeRole.Cleaner:
                    if (TryClean()) return;
                    break;
                case EmployeeRole.Mechanic:
                    if (TryRepair()) return;
                    break;
                case EmployeeRole.RobotHelper:
                    if (TryFetchStock() || TryClean() || TryCollectCoin()) return;
                    break;
                case EmployeeRole.Drone:
                    if (TryCollectCoin() || TryFetchOrder()) return;
                    break;
                case EmployeeRole.Courier:
                    if (TryFetchOrder()) return;
                    break;
                case EmployeeRole.Engineer:
                    if (TryRepair() || TryTune()) return;
                    break;
                case EmployeeRole.StoreAdmin:
                    if (TryGreet()) return;
                    break;
                case EmployeeRole.Scientist:
                    if (TryResearch()) return;
                    break;
                case EmployeeRole.Teleporter:
                    if (TryTeleport()) return;
                    break;
            }
            Wander();
        }

        private bool TryFetchStock()
        {
            ShelfState best = Neediest();
            if (best == null) return false;
            Shelf = best;
            // Записываем за собой сразу, чтобы двое не понесли одно и то же.
            _reserved = Math.Min(Employee.Carry, best.Missing - best.Incoming);
            best.Incoming += _reserved;
            GoTo(WorkerTask.FetchStock, Game.Building.Layout.Storage.Access);
            return true;
        }

        /// <summary>Полка, которой нужнее всего пополнение. Закреплённая за сотрудником — в первую очередь.</summary>
        private ShelfState Neediest()
        {
            ShelfState best = null;
            float bestScore = float.MaxValue;
            List<ShelfState> all = Game.Building.Shelves;
            for (int i = 0; i < all.Count; i++)
            {
                ShelfState s = all[i];
                if (!s.Built || s.Product == null || s.Product.Stored <= 0 || s.Incoming >= s.Missing) continue;
                float filled = (s.Stock + s.Incoming) / (float)s.Capacity;
                bool mine = Employee.Place == i;
                if (filled > (mine ? 0.95f : Game.Config.staff.restockBelow)) continue;
                float score = filled - (s.HasWaitingCustomer ? 1f : 0f) - (mine ? 2f : 0f);
                if (score >= bestScore) continue;
                bestScore = score;
                best = s;
            }
            return best;
        }

        private bool TryClean()
        {
            Litter best = null;
            float distance = float.MaxValue;
            foreach (Litter l in Game.Litter.All)
            {
                if (l.Claimed) continue;
                float d = Vec2.Distance(Position, l.Position);
                if (d >= distance) continue;
                distance = d;
                best = l;
            }
            if (best == null) return false;
            best.Claimed = true;
            Litter = best;
            GoTo(WorkerTask.Clean, best.Position);
            return true;
        }

        private bool TryRepair()
        {
            foreach (CheckoutStation s in Game.Checkouts.All)
            {
                if (!s.Built || !s.Broken) continue;
                Station = s;
                GoTo(WorkerTask.Repair, ServicePoint(s));
                return true;
            }
            return false;
        }

        private bool TryTune()
        {
            if (!Game.Random.Chance(0.55f)) return false;
            List<CheckoutStation> all = Game.Checkouts.All;
            int start = Game.Random.Range(0, all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                CheckoutStation s = all[(start + i) % all.Count];
                if (!s.Built) continue;
                Station = s;
                GoTo(WorkerTask.Tune, ServicePoint(s));
                return true;
            }
            return false;
        }

        private bool TryCollectCoin()
        {
            foreach (FloorCoin c in Game.FloorCoins.Coins)
            {
                if (c.Claimed) continue;
                c.Claimed = true;
                Coin = c;
                GoTo(WorkerTask.CollectCoin, c.Position);
                return true;
            }
            return false;
        }

        private bool TryFetchOrder()
        {
            if (Game.Inventory.Orders.Count == 0) return false;
            GoTo(WorkerTask.FetchOrder, Game.Building.Layout.DoorOutside + new Vec2(-0.2f, Employee.Def.hue > 0f ? 0.7f : -0.7f));
            return true;
        }

        private bool TryGreet()
        {
            if (!Game.Random.Chance(0.6f)) return false;
            GoTo(WorkerTask.Greet, Game.Building.Layout.EntryInside + new Vec2(0.7f, 0.9f));
            return true;
        }

        private bool TryResearch()
        {
            if (!Game.Random.Chance(0.7f)) return false;
            List<ShelfState> all = Game.Building.Shelves;
            int start = Game.Random.Range(0, all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                ShelfState s = all[(start + i) % all.Count];
                if (!s.Built) continue;
                Shelf = s;
                GoTo(WorkerTask.Research, StandPoint(s));
                return true;
            }
            return false;
        }

        /// <summary>Мгновенно переносит партию товара со склада на полку.</summary>
        private bool TryTeleport()
        {
            ShelfState s = Neediest();
            if (s == null) return false;
            int units = Game.Inventory.Take(s.Product, Math.Min(Employee.Carry, s.Missing - s.Incoming));
            if (units <= 0) return false;
            Shelf = s;
            Cargo = s.Product;
            CargoUnits = units;
            s.Incoming += units;
            _reserved = units;
            Position = StandPoint(s);
            Facing = s.Place.Facing * -1f;
            Blinks++;
            Begin(WorkerState.Working, WorkerTask.Teleport, 0.7f);
            return true;
        }

        private void Wander()
        {
            GoTo(WorkerTask.None, Game.Building.RandomFloorPoint());
        }

        // ---------- выполнение ----------

        private void Arrived()
        {
            StaffConfig cfg = Game.Config.staff;
            float hands = (float)Game.Upgrades.Effect(UpgradeEffect.Automation);
            switch (Task)
            {
                case WorkerTask.FetchStock:
                    Face(Game.Building.Layout.Storage.Center);
                    Begin(WorkerState.Loading, Task, cfg.loadSeconds / hands);
                    break;
                case WorkerTask.Stock:
                    if (Shelf != null) Facing = Shelf.Place.Facing * -1f;
                    Begin(WorkerState.Working, Task, cfg.stockSeconds / hands);
                    break;
                case WorkerTask.Clean:
                    Begin(WorkerState.Working, Task, 0.5f / Math.Max(0.1f, Employee.WorkRate));
                    break;
                case WorkerTask.Repair:
                    if (Station != null) Face(Station.Place.Center);
                    Begin(WorkerState.Working, Task, 0.25f);
                    break;
                case WorkerTask.Tune:
                    if (Station != null) Face(Station.Place.Center);
                    Begin(WorkerState.Working, Task, 2.5f);
                    break;
                case WorkerTask.CollectCoin:
                    Begin(WorkerState.Working, Task, 0.15f);
                    break;
                case WorkerTask.FetchOrder:
                    Begin(WorkerState.Loading, Task, 0.5f);
                    break;
                case WorkerTask.BringOrder:
                    HasParcel = false;
                    Rest(0.2f);
                    break;
                case WorkerTask.Greet:
                    Facing = new Vec2(-1f, 0f);
                    Begin(WorkerState.Working, Task, 6f);
                    break;
                case WorkerTask.Research:
                    if (Shelf != null) Facing = Shelf.Place.Facing * -1f;
                    Begin(WorkerState.Working, Task, 3f);
                    break;
                default:
                    Rest(Game.Random.Range(0.6f, 2f));
                    break;
            }
        }

        private void Done()
        {
            switch (Task)
            {
                case WorkerTask.FetchStock:
                    TakeStock();
                    return;
                case WorkerTask.Stock:
                case WorkerTask.Teleport:
                    PutStock();
                    return;
                case WorkerTask.Clean:
                    if (Litter != null) Game.Litter.CleanByStaff(Litter);
                    Litter = null;
                    break;
                case WorkerTask.Repair:
                    if (Station != null && Station.Broken)
                    {
                        Station.AddRepair(0.25f * Employee.WorkRate / Math.Max(0.1f, 0.3f * Game.Config.care.repairSeconds), false);
                        if (Station.Broken)
                        {
                            Begin(WorkerState.Working, Task, 0.25f);
                            return;
                        }
                    }
                    Station = null;
                    break;
                case WorkerTask.CollectCoin:
                    if (Coin != null) Game.FloorCoins.CollectByStaff(Coin);
                    Coin = null;
                    break;
                case WorkerTask.FetchOrder:
                    HasParcel = true;
                    GoTo(WorkerTask.BringOrder, Game.Building.Layout.Storage.Access);
                    return;
            }
            Rest(0.1f);
        }

        private void TakeStock()
        {
            ShelfState s = Shelf;
            if (s == null || !s.Built || s.Product == null)
            {
                Release();
                Rest(0.1f);
                return;
            }
            s.Incoming = Math.Max(0, s.Incoming - _reserved);
            _reserved = 0;
            int units = Game.Inventory.Take(s.Product, Math.Min(Employee.Carry, Math.Max(0, s.Missing - s.Incoming)));
            if (units == 0)
            {
                Shelf = null;
                Rest(0.3f);
                return;
            }
            Cargo = s.Product;
            CargoUnits = units;
            s.Incoming += units;
            _reserved = units;
            GoTo(WorkerTask.Stock, StandPoint(s));
        }

        private void PutStock()
        {
            ShelfState s = Shelf;
            if (s != null) s.Incoming = Math.Max(0, s.Incoming - _reserved);
            _reserved = 0;
            if (s != null && s.Built && s.Product == Cargo)
            {
                Game.Building.PutOnShelf(s, CargoUnits, false);
                Game.Stats.Count(Metric.Restocks, 1);
            }
            else
            {
                Game.Inventory.Put(Cargo, CargoUnits);
            }
            bool blink = Task == WorkerTask.Teleport;
            Cargo = null;
            CargoUnits = 0;
            Shelf = null;
            // Телепорт перезаряжается: одно перемещение на единицу скорости работы.
            Rest(blink ? 1f / Math.Max(0.05f, Employee.WorkRate) : 0.1f);
        }

        private void Release()
        {
            if (Shelf != null) Shelf.Incoming = Math.Max(0, Shelf.Incoming - _reserved);
            _reserved = 0;
            Shelf = null;
            if (Litter != null) Litter.Claimed = false;
            Litter = null;
            if (Coin != null) Coin.Claimed = false;
            Coin = null;
            Station = null;
        }

        private void Begin(WorkerState state, WorkerTask task, float seconds)
        {
            State = state;
            Task = task;
            _timer = 0f;
            _need = Math.Max(0.02f, seconds);
        }

        private void Rest(float seconds)
        {
            State = WorkerState.Idle;
            Task = WorkerTask.None;
            _rest = seconds;
        }

        // ---------- движение ----------

        /// <summary>Место у полки между покупателями.</summary>
        private static Vec2 StandPoint(ShelfState s) { return s == null ? Vec2.Zero : s.Place.Center + s.Place.Facing * 1f; }

        private static Vec2 ServicePoint(CheckoutStation s)
        {
            return s.Place.Center + Turns.Rotate(new Vec2(0.75f, 0.95f), s.Place.Turn);
        }

        private void GoTo(WorkerTask task, Vec2 target)
        {
            Task = task;
            State = WorkerState.Walking;
            _target = target;
            _pathIndex = 0;
            _path.Clear();
            if (Flies || !Game.Building.Paths.Find(Position, target, _path))
            {
                _path.Clear();
                _path.Add(target);
            }
        }

        internal void Replan()
        {
            if (!Flies && !Game.Building.Grid.IsWalkable(Position))
            {
                int cell = Game.Building.Grid.NearestWalkable(Position);
                if (cell >= 0) Position = Game.Building.Grid.CenterOf(cell);
            }
            if (State != WorkerState.Walking) return;
            switch (Task)
            {
                case WorkerTask.FetchStock:
                case WorkerTask.BringOrder: _target = Game.Building.Layout.Storage.Access; break;
                case WorkerTask.Stock:
                case WorkerTask.Research: _target = StandPoint(Shelf); break;
                case WorkerTask.Repair:
                case WorkerTask.Tune: if (Station != null) _target = ServicePoint(Station); break;
                case WorkerTask.None: _target = Game.Building.RandomFloorPoint(); break;
            }
            GoTo(Task, _target);
        }

        private void Face(Vec2 point)
        {
            Vec2 d = point - Position;
            if (d.LengthSquared > 1e-4f) Facing = d.Normalized;
        }

        private bool Walk(float step)
        {
            while (_pathIndex < _path.Count)
            {
                Vec2 delta = _path[_pathIndex] - Position;
                float distance = delta.Length;
                if (distance <= Math.Max(0.04f, step))
                {
                    Position = _path[_pathIndex++];
                    step -= distance;
                    if (step <= 0f && _pathIndex < _path.Count) break;
                    continue;
                }
                Vec2 dir = delta * (1f / distance);
                Position += dir * step;
                Facing = Vec2.Lerp(Facing, dir, 0.35f).Normalized;
                if (Facing.LengthSquared < 0.5f) Facing = dir;
                IsMoving = true;
                return false;
            }
            return _pathIndex >= _path.Count;
        }
    }
}
