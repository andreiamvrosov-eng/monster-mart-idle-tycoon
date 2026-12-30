using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public enum CustomerState
    {
        /// <summary>Идёт по улице к двери.</summary>
        Approaching,
        /// <summary>Вошёл, составляет список покупок.</summary>
        Planning,
        WalkingToShelf,
        /// <summary>У полки занято, ждёт места.</summary>
        WaitingForSpot,
        /// <summary>Стоит у полки и берёт товар.</summary>
        Browsing,
        /// <summary>Очередь полна, ждёт рядом.</summary>
        WaitingForQueue,
        InQueue,
        AtCheckout,
        /// <summary>Радуется покупке.</summary>
        Celebrating,
        Leaving,
        Gone
    }

    public enum CustomerReaction
    {
        FoundFavorite, TooExpensive, EmptyShelf, LongQueue, Happy, Neutral, Angry, NothingToBuy
    }

    public sealed class WishItem
    {
        public ProductStock Product;
        public int Quantity;
        public int Taken;
        public bool Done;
    }

    /// <summary>Товар в корзине. Цена фиксируется в момент, когда его взяли с полки.</summary>
    public struct BasketItem
    {
        public ProductStock Product;
        public BigNumber Price;
        public BigNumber Cost;
    }

    /// <summary>
    /// Поведение покупателя: вход → список покупок → полки → очередь → оплата → оценка → выход.
    /// Место у полки и в очереди закрепляется за покупателем заранее, поэтому двое не займут одно и то же.
    /// </summary>
    public sealed class CustomerAI
    {
        private const float ArriveDistance = 0.04f;
        private const float StuckSeconds = 4f;

        private readonly GameSimulation _game;
        private readonly List<Vec2> _path = new List<Vec2>(16);
        private int _pathIndex;
        private ShelfState _shelf;
        private int _spot = -1;
        private float _timer;
        private float _emptyWait;
        private int _queueSlot = -1;
        private int _missed;
        private int _refused;
        private bool _gotFavorite;
        private float _priceSum;
        private Vec2 _streetEnd;
        private Vec2 _lastPosition;
        private float _stuckTime;

        public readonly int Id;
        public readonly CustomerDefinition Def;
        public readonly List<WishItem> Wishes = new List<WishItem>();
        public readonly List<BasketItem> Basket = new List<BasketItem>();

        public Vec2 Position;
        /// <summary>Направление взгляда (единичный вектор).</summary>
        public Vec2 Facing = new Vec2(1f, 0f);
        /// <summary>Небольшое смещение, чтобы покупатели не накладывались друг на друга. На путь не влияет.</summary>
        public Vec2 Avoidance;
        public CustomerState State { get; private set; }
        public float StateTime { get; private set; }
        public bool IsMoving { get; private set; }
        public float QueueWait { get; private set; }
        /// <summary>Покупатель из обучения: не теряет терпения и покупает заданное.</summary>
        public bool Scripted;
        public BigNumber Paid;
        public bool WasServed { get; private set; }
        public bool LeftAngry { get; private set; }
        /// <summary>Сколько раз пришлось принудительно вывести из застревания (в норме всегда 0).</summary>
        public int Rescues { get; private set; }

        public CustomerAI(GameSimulation game, int id, CustomerDefinition def, Vec2 spawn, Vec2 streetEnd)
        {
            _game = game;
            Id = id;
            Def = def;
            Position = spawn;
            _lastPosition = spawn;
            _streetEnd = streetEnd;
            State = CustomerState.Approaching;
            Navigate(game.Building.Layout.DoorOutside);
            Facing = (game.Building.Layout.DoorOutside - spawn).Normalized;
        }

        public ShelfState CurrentShelf { get { return _shelf; } }
        public bool HasGoods { get { return Basket.Count > 0 && !WasServed; } }
        public float Patience { get { return Def.patience * (float)_game.Upgrades.Effect(UpgradeEffect.Patience); } }

        /// <summary>Остаток терпения, 1 — спокоен, 0 — уходит.</summary>
        public float Patience01 { get { return Scripted ? 1f : Math.Max(0f, 1f - QueueWait / Patience); } }

        /// <summary>Довольство обслуживанием, 0…1.</summary>
        public float Satisfaction
        {
            get
            {
                float s = 1f - 0.5f * Math.Min(1f, QueueWait / Patience) - 0.2f * _missed - 0.12f * _refused;
                if (_gotFavorite) s += 0.1f;
                if (Basket.Count > 0 && _priceSum / Basket.Count < 0.9f) s += 0.05f;
                return Math.Max(0f, Math.Min(1f, s));
            }
        }

        public int Stars { get { return Math.Max(1, Math.Min(5, (int)Math.Ceiling(Satisfaction * 5f - 0.001f))); } }

        internal void AddWish(ProductStock product, int quantity)
        {
            Wishes.Add(new WishItem { Product = product, Quantity = Math.Max(1, quantity) });
        }

        internal void Tick(float dt)
        {
            StateTime += dt;
            IsMoving = false;
            switch (State)
            {
                case CustomerState.Approaching: TickApproaching(dt); break;
                case CustomerState.Planning:
                    if (StateTime >= 0.45f) StartShopping();
                    break;
                case CustomerState.WalkingToShelf:
                    if (Walk(dt)) BeginBrowsing();
                    break;
                case CustomerState.WaitingForSpot: TickWaitingForSpot(dt); break;
                case CustomerState.Browsing: TickBrowsing(dt); break;
                case CustomerState.WaitingForQueue: TickWaitingForQueue(dt); break;
                case CustomerState.InQueue: TickInQueue(dt); break;
                case CustomerState.AtCheckout: TickAtCheckout(dt); break;
                case CustomerState.Celebrating:
                    if (StateTime >= 0.85f) Leave();
                    break;
                case CustomerState.Leaving:
                    if (Walk(dt)) SetState(CustomerState.Gone);
                    break;
            }

            CheckStuck(dt);
        }

        // ---------- вход и список покупок ----------

        private void TickApproaching(float dt)
        {
            if (!Walk(dt)) return;
            if (_timer < 1f)
            {
                // Первая точка — снаружи у двери, вторая — внутри.
                _timer = 1f;
                Navigate(_game.Building.Layout.EntryInside);
                _game.Customers.NotifyEntered(this);
                return;
            }

            _timer = 0f;
            SetState(CustomerState.Planning);
        }

        private void StartShopping()
        {
            if (Wishes.Count == 0) _game.Customers.BuildWishes(this);
            if (Wishes.Count == 0)
            {
                React(CustomerReaction.NothingToBuy);
                _missed++;
                Leave();
                return;
            }

            NextWish();
        }

        private void NextWish()
        {
            ReleaseShelf();
            WishItem wish = CurrentWish;
            if (wish == null)
            {
                if (Basket.Count == 0)
                {
                    React(CustomerReaction.Angry);
                    Leave();
                }
                else
                {
                    GoToCheckout();
                }
                return;
            }

            ShelfState shelf = _game.Building.FindShelfFor(this, wish.Product);
            if (shelf == null)
            {
                // Полку убрали или сменили на ней товар, пока покупатель шёл.
                wish.Done = true;
                _missed++;
                NextWish();
                return;
            }

            _shelf = shelf;
            _spot = shelf.ReserveSpot(this);
            if (_spot < 0)
            {
                SetState(CustomerState.WaitingForSpot);
                _timer = 0f;
                Navigate(WaitingPointNear(shelf));
                return;
            }

            SetState(CustomerState.WalkingToShelf);
            Navigate(shelf.Place.Spots[_spot]);
        }

        public WishItem CurrentWish
        {
            get
            {
                for (int i = 0; i < Wishes.Count; i++) if (!Wishes[i].Done) return Wishes[i];
                return null;
            }
        }

        private Vec2 WaitingPointNear(ShelfState shelf)
        {
            Vec2 side = new Vec2(-shelf.Place.Facing.z, shelf.Place.Facing.x);
            float shift = (Id % 3 - 1) * 0.6f;
            return shelf.Place.Spots[Id % shelf.Place.Spots.Length] + shelf.Place.Facing * 0.8f + side * shift;
        }

        private void TickWaitingForSpot(float dt)
        {
            Walk(dt);
            _timer += dt;
            if (_timer < 0.4f) return;
            _timer = 0f;
            if (_shelf == null || !_shelf.Built || CurrentWish == null || _shelf.Product != CurrentWish.Product)
            {
                NextWish();
                return;
            }

            _spot = _shelf.ReserveSpot(this);
            if (_spot >= 0)
            {
                SetState(CustomerState.WalkingToShelf);
                Navigate(_shelf.Place.Spots[_spot]);
                return;
            }

            if (StateTime > 12f && !Scripted) SkipWish(CustomerReaction.LongQueue);
        }

        // ---------- у полки ----------

        private void BeginBrowsing()
        {
            SetState(CustomerState.Browsing);
            Facing = _shelf.Place.Facing * -1f;
            _timer = 0f;
            _emptyWait = 0f;
        }

        private void TickBrowsing(float dt)
        {
            WishItem wish = CurrentWish;
            if (wish == null || _shelf == null || !_shelf.Built || _shelf.Product != wish.Product)
            {
                NextWish();
                return;
            }

            _timer += dt;
            if (_timer < _game.Config.customers.pickInterval) return;

            if (wish.Taken == 0 && !Scripted && _emptyWait <= 0f &&
                !_game.Random.Chance((float)_game.Economy.AcceptChance(wish.Product.PriceFactor, Def.budget)))
            {
                _refused++;
                SkipWish(CustomerReaction.TooExpensive);
                return;
            }

            if (_shelf.Stock <= 0)
            {
                bool first = _emptyWait <= 0f;
                _emptyWait += dt;
                if (first && wish.Taken == 0) React(CustomerReaction.EmptyShelf);
                if (_emptyWait >= _game.Config.customers.emptyShelfWait && !Scripted)
                {
                    if (wish.Taken > 0)
                    {
                        // Взял меньше, чем хотел, но не с пустыми руками.
                        wish.Done = true;
                        NextWish();
                    }
                    else
                    {
                        _missed++;
                        SkipWish(CustomerReaction.NothingToBuy);
                    }
                }
                return;
            }

            _timer = 0f;
            _shelf.Stock--;
            wish.Taken++;
            _priceSum += (float)wish.Product.PriceFactor;
            Basket.Add(new BasketItem
            {
                Product = wish.Product,
                Price = _shelf.Price,
                Cost = BigNumber.FromDouble(wish.Product.Def.purchasePrice)
            });

            if (!_gotFavorite && Array.IndexOf(wish.Product.Def.lovedBy, Def.id) >= 0)
            {
                _gotFavorite = true;
                React(CustomerReaction.FoundFavorite);
            }

            _game.Customers.NotifyPicked(this, _shelf, wish.Product);
            if (wish.Taken < wish.Quantity) return;
            wish.Done = true;
            NextWish();
        }

        private void SkipWish(CustomerReaction reaction)
        {
            React(reaction);
            WishItem wish = CurrentWish;
            if (wish != null) wish.Done = true;
            NextWish();
        }

        private void ReleaseShelf()
        {
            if (_shelf != null) _shelf.ReleaseSpot(this);
            _shelf = null;
            _spot = -1;
        }

        // ---------- касса ----------

        private void GoToCheckout()
        {
            _queueSlot = -1;
            if (_game.Checkout.TryJoin(this))
            {
                SetState(CustomerState.InQueue);
                return;
            }

            SetState(CustomerState.WaitingForQueue);
            _timer = 0f;
            Vec2 tail = _game.Building.Layout.Queue[_game.Building.Layout.Queue.Count - 1];
            Navigate(tail + new Vec2(-0.7f - 0.35f * (Id % 3), 0.35f * (Id % 2)));
        }

        private void TickWaitingForQueue(float dt)
        {
            Walk(dt);
            QueueWait += dt;
            _timer += dt;
            if (_timer >= 0.4f)
            {
                _timer = 0f;
                if (_game.Checkout.TryJoin(this))
                {
                    SetState(CustomerState.InQueue);
                    return;
                }
            }

            CheckPatience(1f);
        }

        private void TickInQueue(float dt)
        {
            int slot = _game.Checkout.IndexOf(this);
            if (slot < 0)
            {
                GoToCheckout();
                return;
            }

            if (slot != _queueSlot)
            {
                _queueSlot = slot;
                Navigate(_game.Building.Layout.Queue[slot]);
            }

            QueueWait += dt;
            if (Walk(dt))
            {
                FaceQueueDirection(slot);
                if (slot == 0)
                {
                    SetState(CustomerState.AtCheckout);
                    _game.Checkout.Arrived(this);
                    return;
                }
            }

            CheckPatience(1f);
        }

        private void FaceQueueDirection(int slot)
        {
            List<Vec2> queue = _game.Building.Layout.Queue;
            Facing = slot == 0 ? new Vec2(0f, -1f) : (queue[slot - 1] - queue[slot]).Normalized;
        }

        private void TickAtCheckout(float dt)
        {
            // Пока покупателя обслуживают, он ждёт спокойнее.
            QueueWait += dt * 0.5f;
            CheckPatience(1.4f);
        }

        private void CheckPatience(float tolerance)
        {
            if (Scripted || QueueWait < Patience * tolerance) return;
            React(CustomerReaction.LongQueue);
            LeftAngry = true;
            // Всё, за что покупатель ещё не заплатил, возвращается на склад.
            int paid = State == CustomerState.AtCheckout ? _game.Checkout.ItemsScanned : 0;
            for (int i = paid; i < Basket.Count; i++) _game.Inventory.Put(Basket[i].Product, 1);
            _game.Checkout.Leave(this);
            Basket.Clear();
            Leave();
        }

        internal void OnServed()
        {
            WasServed = true;
            SetState(CustomerState.Celebrating);
            React(Satisfaction >= _game.Config.customers.happyThreshold ? CustomerReaction.Happy : CustomerReaction.Neutral);
        }

        private void Leave()
        {
            ReleaseShelf();
            if (!WasServed) _game.Stats.CustomersLost++;
            if (WasServed && Def.ability == CustomerAbility.StickyCoin && Paid.IsPositive)
                _game.FloorCoins.Drop(Position, Paid * Def.abilityPower);
            SetState(CustomerState.Leaving);

            // Маршрут на улицу: через дверь и дальше по тротуару.
            ShopLayout layout = _game.Building.Layout;
            Navigate(layout.ExitInside);
            _path.Add(new Vec2(-0.9f, layout.DoorCenter - 0.3f));
            _path.Add(new Vec2(-1.5f, layout.DoorCenter + (_streetEnd.z > layout.DoorCenter ? 0.6f : -0.9f)));
            _path.Add(_streetEnd);
            _game.Customers.NotifyLeaving(this);
        }

        // ---------- движение ----------

        private void Navigate(Vec2 target)
        {
            _pathIndex = 0;
            _stuckTime = 0f;
            if (!_game.Building.Paths.Find(Position, target, _path))
            {
                _path.Clear();
                _path.Add(target);
            }
        }

        /// <summary>Шаг по маршруту. Возвращает true, когда цель достигнута.</summary>
        private bool Walk(float dt)
        {
            float step = Def.speed * SpeedFactor * dt;
            while (_pathIndex < _path.Count)
            {
                Vec2 delta = _path[_pathIndex] - Position;
                float distance = delta.Length;
                if (distance <= Math.Max(ArriveDistance, step))
                {
                    Position = _path[_pathIndex];
                    step -= distance;
                    _pathIndex++;
                    if (step <= 0f && _pathIndex < _path.Count) break;
                    continue;
                }

                Vec2 dir = delta * (1f / distance);
                Position += dir * step;
                Facing = TurnTowards(Facing, dir, dt * 9f);
                IsMoving = true;
                return false;
            }

            return _pathIndex >= _path.Count;
        }

        private float SpeedFactor
        {
            get
            {
                if (State == CustomerState.Approaching) return 1.25f;
                if (State == CustomerState.Leaving) return LeftAngry ? 1.5f : 1.2f;
                return 1f;
            }
        }

        private static Vec2 TurnTowards(Vec2 current, Vec2 target, float amount)
        {
            Vec2 mixed = Vec2.Lerp(current, target, Math.Min(1f, amount));
            // При развороте ровно на 180° среднее вырождается — подталкиваем вбок.
            if (mixed.LengthSquared < 1e-4f) mixed = new Vec2(-target.z, target.x) * 0.1f + target * 0.01f;
            return mixed.Normalized;
        }

        /// <summary>Страховка от застревания: сначала строим путь заново, затем переносим к ближайшей точке маршрута.</summary>
        private void CheckStuck(float dt)
        {
            bool wantsToMove = _pathIndex < _path.Count &&
                               (State == CustomerState.Approaching || State == CustomerState.WalkingToShelf ||
                                State == CustomerState.Leaving || State == CustomerState.InQueue);
            if (!wantsToMove || Vec2.Distance(Position, _lastPosition) > 0.05f)
            {
                _lastPosition = Position;
                _stuckTime = 0f;
                return;
            }

            _stuckTime += dt;
            if (_stuckTime < StuckSeconds) return;
            _stuckTime = 0f;
            Rescues++;
            Position = _path[_pathIndex];
        }

        private void SetState(CustomerState state)
        {
            State = state;
            StateTime = 0f;
        }

        private void React(CustomerReaction reaction)
        {
            _game.Customers.NotifyReaction(this, reaction);
        }
    }
}
