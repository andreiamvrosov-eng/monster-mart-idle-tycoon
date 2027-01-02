using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Поток покупателей: кто, когда и за чем приходит.</summary>
    public sealed class CustomerManager
    {
        private readonly GameSimulation _game;
        private readonly List<CustomerAI> _active = new List<CustomerAI>();
        private readonly List<float> _weights = new List<float>();
        private readonly List<ProductStock> _onShelves = new List<ProductStock>();
        private float _spawnTimer = 1.5f;
        private float _hurry;
        private int _nextId = 1;

        public event Action<CustomerAI> Spawned;
        public event Action<CustomerAI> Entered;
        public event Action<CustomerAI> Leaving;
        public event Action<CustomerAI> Despawned;
        public event Action<CustomerAI, CustomerReaction> Reacted;
        public event Action<CustomerAI, ShelfState, ProductStock> Picked;
        /// <summary>Такого покупателя магазин видит впервые (второй параметр — подаренные кристаллы).</summary>
        public event Action<CustomerDefinition, int> Discovered;
        /// <summary>Покупатель поглотил остаток полки: полка, штук, сколько заплатил.</summary>
        public event Action<CustomerAI, ShelfState, int, BigNumber> Absorbed;

        public CustomerManager(GameSimulation game)
        {
            _game = game;
            WalkFactor = 1f;
            WaitFactor = 1f;
        }

        /// <summary>Обычный поток покупателей. Обучение временно его выключает.</summary>
        public bool AutoSpawn = true;

        public List<CustomerAI> Active { get { return _active; } }

        /// <summary>Ограничение для проверок производительности; 0 — по правилам игры.</summary>
        public int MaxOverride;

        public int MaxCustomers
        {
            get
            {
                if (MaxOverride > 0) return MaxOverride;
                CustomerFlowConfig cfg = _game.Config.customers;
                int byLevel = cfg.maxCustomersBase + cfg.maxCustomersPerShopLevel * (_game.Building.ShopLevel - 1);
                int extra = (int)_game.Upgrades.Effect(UpgradeEffect.ExtraCustomers);
                return Math.Min(Math.Min(byLevel, cfg.maxCustomersLimit) + extra, cfg.maxCustomersWithParking);
            }
        }

        /// <summary>Общее настроение: уют и вежливый администратор радуют, мусор огорчает.</summary>
        public float Mood { get; private set; }
        /// <summary>Скорость ходьбы покупателей.</summary>
        public float WalkFactor { get; private set; }
        /// <summary>Как быстро тает терпение: рядом со спокойным гостем — медленнее.</summary>
        public float WaitFactor { get; private set; }

        private void UpdateFactors()
        {
            Mood = (float)(_game.Upgrades.Effect(UpgradeEffect.Comfort) + _game.Decor.Comfort + _game.Employees.AdminBonus) - _game.Litter.Penalty;
            float walk = (float)_game.Upgrades.Effect(UpgradeEffect.WalkSpeed) * _game.Events.WalkFactor, wait = 1f, haste = 1f;
            if (Hurrying) walk *= _game.Config.clicker.bellWalk;
            for (int i = 0; i < _active.Count; i++)
            {
                CustomerAI c = _active[i];
                if (c.State == CustomerState.Approaching || c.State == CustomerState.Leaving) continue;
                if (c.Def.ability == CustomerAbility.CalmQueue) wait = Math.Min(wait, c.Def.abilityPower);
                if (c.Def.ability == CustomerAbility.Haste) haste = Math.Max(haste, c.Def.abilityPower);
            }
            WalkFactor = walk * haste;
            WaitFactor = wait;
        }

        public double FlowMultiplier
        {
            get
            {
                double level = 1d + _game.Config.customers.flowPerShopLevel * (_game.Building.ShopLevel - 1);
                return level * _game.Upgrades.Effect(UpgradeEffect.CustomerFlow) * _game.Events.FlowFactor;
            }
        }

        public float AverageInterval { get { return (float)(_game.Config.customers.spawnInterval / Math.Max(0.05, FlowMultiplier)); } }

        public bool AnyoneCarryingGoods
        {
            get
            {
                for (int i = 0; i < _active.Count; i++) if (_active[i].HasGoods) return true;
                return false;
            }
        }

        /// <summary>Сколько штук товара сейчас лежит в неоплаченных корзинах.</summary>
        public int UnpaidUnits(ProductStock product)
        {
            int n = 0;
            for (int i = 0; i < _active.Count; i++)
            {
                CustomerAI c = _active[i];
                if (!c.HasGoods) continue;
                for (int k = c.ItemsPaid; k < c.Basket.Count; k++) if (c.Basket[k].Product == product) n++;
            }
            return n;
        }

        // ---------- звонок ----------

        /// <summary>Звенит колокольчик у пустой кассы: покупатели заходят чаще и шагают быстрее.</summary>
        public bool Hurrying { get { return _hurry > 0f; } }

        internal void Hurry() { _hurry = _game.Config.clicker.bellSeconds; }

        // ---------- приглашённые гости ----------
        private readonly List<string> _invited = new List<string>();
        private float _inviteTimer;

        /// <summary>Гость, которого пообещала награда: он придёт в ближайшие секунды, даже если его уровень ещё не открыт.</summary>
        public void Invite(string customerId)
        {
            if (_game.Database.Customer(customerId) != null) _invited.Add(customerId);
        }

        private void TickInvited(float dt)
        {
            if (_invited.Count == 0 || !AutoSpawn) return;
            _inviteTimer -= dt;
            if (_inviteTimer > 0f) return;
            _inviteTimer = 4f;
            CustomerAI guest = Spawn(_game.Database.Customer(_invited[0]), false);
            guest.Special = true;
            _invited.RemoveAt(0);
        }

        internal void Tick(float dt)
        {
            UpdateFactors();
            TickInvited(dt);
            _hurry = Math.Max(0f, _hurry - dt);
            if (AutoSpawn)
            {
                _spawnTimer -= Hurrying ? dt * _game.Config.clicker.bellFlow : dt;
                if (_spawnTimer <= 0f)
                {
                    float jitter = _game.Config.customers.spawnJitter;
                    _spawnTimer = AverageInterval * _game.Random.Range(1f - jitter, 1f + jitter);
                    if (_active.Count < MaxCustomers) SpawnRandom();
                }
            }

            for (int i = 0; i < _active.Count; i++) _active[i].Tick(dt);
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i].State != CustomerState.Gone) continue;
                CustomerAI gone = _active[i];
                _active.RemoveAt(i);
                if (Despawned != null) Despawned(gone);
            }

            UpdateAvoidance(dt);
        }

        /// <summary>Случайный покупатель из открытых на текущем уровне магазина.</summary>
        public CustomerAI SpawnRandom()
        {
            CustomerDefinition def = RandomGuest();
            return def == null ? null : Spawn(def, false);
        }

        internal CustomerDefinition RandomGuest()
        {
            List<CustomerDefinition> all = _game.Database.customers;
            _weights.Clear();
            for (int i = 0; i < all.Count; i++)
            {
                bool open = all[i].requiredShopLevel <= _game.Building.ShopLevel;
                _weights.Add(open ? WeightOf(all[i]) : 0f);
            }

            int index = _game.Random.WeightedIndex(_weights);
            return index < 0 ? null : all[index];
        }

        private float WeightOf(CustomerDefinition def)
        {
            float weight = def.spawnWeight;
            // Ещё не встреченный покупатель приходит охотнее: коллекция пополняется без долгого ожидания.
            if (_game.Stats.Visits(def.id) == 0) weight *= 3f;
            if (def.rarity >= Rarity.Rare) weight *= (float)_game.Upgrades.Effect(UpgradeEffect.RareGuests) * _game.Events.RareFactor;
            if (def.world == _game.Worlds.Current) weight *= _game.Config.customers.homeWorldWeight;
            if (_game.Seasons.IsGuest(def.id)) weight *= 2.5f;
            return weight * _game.Events.WeightFactor(def);
        }

        /// <summary>Случайный открытый покупатель указанной редкости или null.</summary>
        public CustomerAI SpawnOf(Rarity rarity)
        {
            List<CustomerDefinition> all = _game.Database.customers;
            _weights.Clear();
            for (int i = 0; i < all.Count; i++)
                _weights.Add(all[i].rarity == rarity && all[i].requiredShopLevel <= _game.Building.ShopLevel ? all[i].spawnWeight : 0f);
            int index = _game.Random.WeightedIndex(_weights);
            return index < 0 ? null : Spawn(all[index], false);
        }

        public CustomerAI Spawn(CustomerDefinition def, bool scripted)
        {
            List<Vec2> points = _game.Building.Layout.SpawnPoints;
            int from = scripted ? 0 : _game.Random.Range(0, points.Count);
            int to = scripted ? points.Count - 1 : _game.Random.Range(0, points.Count);
            Vec2 spawn = points[from] + new Vec2(_game.Random.Range(-0.4f, 0.4f), 0f);
            // В обучении первый покупатель появляется ближе: всё должно случиться в первые секунды.
            if (scripted) spawn = new Vec2(spawn.x, _game.Building.Layout.DoorCenter + 5.2f);
            var customer = new CustomerAI(_game, _nextId++, def, spawn, points[to]) { Scripted = scripted };
            _active.Add(customer);
            if (Spawned != null) Spawned(customer);
            return customer;
        }

        /// <summary>Покупатель выходит из автобуса рядом со входом.</summary>
        internal CustomerAI SpawnFromBus(CustomerDefinition def, Vec2 door)
        {
            List<Vec2> points = _game.Building.Layout.SpawnPoints;
            var customer = new CustomerAI(_game, _nextId++, def, door, points[_game.Random.Range(0, points.Count)]);
            _active.Add(customer);
            if (Spawned != null) Spawned(customer);
            return customer;
        }

        /// <summary>Гость появляется прямо в зале — из портала.</summary>
        internal CustomerAI SpawnInside(CustomerDefinition def, Vec2 position)
        {
            List<Vec2> points = _game.Building.Layout.SpawnPoints;
            var customer = new CustomerAI(_game, _nextId++, def, position, points[_game.Random.Range(0, points.Count)]);
            _active.Add(customer);
            customer.EnterFromPortal();
            if (Spawned != null) Spawned(customer);
            NotifyEntered(customer);
            return customer;
        }

        /// <summary>Составить список покупок из товаров, которые есть на полках магазина.</summary>
        internal void BuildWishes(CustomerAI customer)
        {
            _onShelves.Clear();
            List<ShelfState> shelves = _game.Building.Shelves;
            for (int i = 0; i < shelves.Count; i++)
                if (shelves[i].Built && shelves[i].Product != null && !_onShelves.Contains(shelves[i].Product))
                    _onShelves.Add(shelves[i].Product);
            if (_onShelves.Count == 0) return;

            Rng random = _game.Random;
            int amount = random.Range(customer.Def.basketMin, customer.Def.basketMax + 1);
            double extra = _game.Upgrades.Effect(UpgradeEffect.ExtraItemChance);
            amount += (int)Math.Floor(extra);
            if (random.Chance((float)(extra - Math.Floor(extra)))) amount++;
            float basket = _game.Events.BasketFactor;
            if (customer.Def.ability == CustomerAbility.BigBasket) basket *= customer.Def.abilityPower;
            if (customer.Golden) basket *= 2f;
            amount = Math.Max(1, (int)Math.Round(amount * basket));

            for (int n = 0; n < amount; n++)
            {
                _weights.Clear();
                for (int i = 0; i < _onShelves.Count; i++)
                {
                    ProductDefinition def = _onShelves[i].Def;
                    float weight = def.popularity * (float)_game.Economy.DemandFactor(_onShelves[i].PriceFactor);
                    if (Array.IndexOf(def.lovedBy, customer.Def.id) >= 0) weight *= 2.5f;
                    _weights.Add(weight);
                }

                int pick = random.WeightedIndex(_weights);
                if (pick < 0) return;
                AddUnit(customer, _onShelves[pick]);
            }

            if (customer.Def.ability != CustomerAbility.DoubleFavorite) return;
            foreach (WishItem wish in customer.Wishes)
                if (Array.IndexOf(wish.Product.Def.lovedBy, customer.Def.id) >= 0)
                    wish.Quantity = (int)Math.Round(wish.Quantity * customer.Def.abilityPower);
        }

        private static void AddUnit(CustomerAI customer, ProductStock product)
        {
            foreach (WishItem w in customer.Wishes)
            {
                if (w.Product != product) continue;
                w.Quantity++;
                return;
            }

            customer.AddWish(product, 1);
        }

        /// <summary>Мягко раздвигает покупателей, чтобы они не сливались в одну фигуру.</summary>
        private void UpdateAvoidance(float dt)
        {
            const float radius = 0.62f;
            int count = _active.Count;
            float blend = Math.Min(1f, dt * 6f);
            for (int i = 0; i < count; i++)
            {
                CustomerAI a = _active[i];
                Vec2 push = Vec2.Zero;
                bool still = a.State == CustomerState.AtCheckout || a.State == CustomerState.Browsing ||
                             (a.State == CustomerState.InQueue && !a.IsMoving);
                if (!still && count <= 80)
                {
                    for (int k = 0; k < count; k++)
                    {
                        if (k == i) continue;
                        Vec2 d = a.Position - _active[k].Position;
                        float sq = d.LengthSquared;
                        if (sq >= radius * radius) continue;
                        float distance = (float)Math.Sqrt(sq);
                        // Совпавшие точки разводим в стороны по номеру покупателя.
                        Vec2 dir = distance > 0.01f ? d * (1f / distance) : new Vec2((a.Id & 1) == 0 ? 0.7f : -0.7f, 0.7f);
                        push += dir * ((radius - distance) * 0.6f);
                    }
                }

                if (push.Length > 0.34f) push = push.Normalized * 0.34f;
                if (!_game.Building.Grid.IsWalkable(a.Position + push)) push = Vec2.Zero;
                a.Avoidance = Vec2.Lerp(a.Avoidance, push, blend);
            }
        }

        internal void Clear()
        {
            _active.Clear();
            _invited.Clear();
        }

        /// <summary>Мебель переставили — все идут по новым маршрутам.</summary>
        internal void Replan()
        {
            for (int i = 0; i < _active.Count; i++) _active[i].Replan();
        }

        internal void NotifyEntered(CustomerAI c)
        {
            if (_game.Stats.AddVisit(c.Def.id))
            {
                int crystals = _game.Config.customers.firstVisitCrystals;
                if (_game.Rewards.TryRegister("customer_first_" + c.Def.id)) _game.Wallet.AddCrystals(crystals);
                else crystals = 0;
                _game.Stats.Count(Metric.GuestsMet, 1);
                if (Discovered != null) Discovered(c.Def, crystals);
            }

            int xp = RarityXp(c.Def.rarity);
            if (xp > 0) _game.Experience.Add(xp, "rare_customer");
            if (c.Def.rarity >= Rarity.Rare) _game.Stats.Count(Metric.RareGuests, 1);
            if (c.Def.rarity == Rarity.Legendary) _game.Stats.Count(Metric.LegendaryGuests, 1);
            if (c.Def.rarity == Rarity.Mythic) _game.Stats.Count(Metric.MythicGuests, 1);
            if (c.Def.rarity == Rarity.Secret) _game.Stats.Count(Metric.SecretGuests, 1);
            _game.Collections.OnVisit(c.Def);
            if (Entered != null) Entered(c);
            CustomerAbilities.OnEntered(_game, c);
        }

        private int RarityXp(Rarity rarity)
        {
            ProgressConfig cfg = _game.Config.progress;
            switch (rarity)
            {
                case Rarity.Rare:
                case Rarity.Epic: return cfg.xpRareCustomer;
                case Rarity.Legendary: return cfg.xpLegendaryCustomer;
                case Rarity.Mythic: return cfg.xpMythicCustomer;
                case Rarity.Secret: return cfg.xpSecretCustomer;
                default: return 0;
            }
        }

        internal void NotifyLeaving(CustomerAI c) { if (Leaving != null) Leaving(c); }
        internal void NotifyReaction(CustomerAI c, CustomerReaction r) { if (Reacted != null) Reacted(c, r); }
        internal void NotifyPicked(CustomerAI c, ShelfState s, ProductStock p) { if (Picked != null) Picked(c, s, p); }
        internal void NotifyAbsorbed(CustomerAI c, ShelfState s, int units, BigNumber paid) { if (Absorbed != null) Absorbed(c, s, units, paid); }
    }
}
