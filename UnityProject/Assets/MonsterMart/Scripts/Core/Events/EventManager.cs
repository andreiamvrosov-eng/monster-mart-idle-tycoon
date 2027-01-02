using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Идущее событие.</summary>
    public sealed class ShopEvent
    {
        public readonly EventDefinition Def;
        public readonly float Total;
        public float TimeLeft;
        /// <summary>Счёт события: обслуженные зомби, собранные кристаллы, гости портала…</summary>
        public int Score;
        /// <summary>Цель по счёту; 0 — цели нет.</summary>
        public int Goal;
        public bool Succeeded;
        /// <summary>Что игрок получил за событие.</summary>
        public BigNumber Coins;
        public int Crystals;

        public ShopEvent(EventDefinition def, float seconds)
        {
            Def = def;
            Total = seconds;
            TimeLeft = seconds;
        }

        public string Id { get { return Def.id; } }
        public float Elapsed { get { return Total - TimeLeft; } }
        public float Left01 { get { return Math.Max(0f, TimeLeft / Total); } }
    }

    public enum PickupKind { Crystal, Bubble }

    /// <summary>То, что можно поймать касанием во время события: кристалл или парящий товар.</summary>
    public sealed class Pickup
    {
        public int Id;
        public PickupKind Kind;
        public Vec2 Position;
        public ProductStock Product;
        public BigNumber Coins;
        public float TimeLeft;
        public float Age;
    }

    public enum GiantPhase { Arrive, Look, Take, Pay, Leave }

    /// <summary>Визит великана: приходит, снимает крышу, забирает товар рукой и щедро платит.</summary>
    public sealed class GiantVisit
    {
        public CustomerDefinition Guest;
        /// <summary>Великан — последнее задание мира.</summary>
        public bool Finale;
        /// <summary>Самая первая встреча: великан только заглядывает, ничего не берёт и обещает вернуться.</summary>
        public bool Teaser;
        public GiantPhase Phase;
        public float PhaseTime;
        public int Grab;
        public int Grabs = 3;
        /// <summary>Полка, к которой сейчас тянется рука.</summary>
        public ShelfState Target;
        public BigNumber Payment;
        public int Units;
        internal BigNumber Cost;
        internal bool Grabbed;

        public static float Length(GiantPhase phase)
        {
            switch (phase)
            {
                case GiantPhase.Arrive: return 4.2f;
                case GiantPhase.Look: return 2.2f;
                case GiantPhase.Take: return 2.6f;
                case GiantPhase.Pay: return 2.8f;
                default: return 2.6f;
            }
        }

        public float Phase01 { get { return Math.Min(1f, PhaseTime / Length(Phase)); } }
    }

    /// <summary>
    /// Случайные события. Каждое на время меняет правила магазина и ничего не портит навсегда.
    /// Родные события мира случаются в нём чаще.
    /// </summary>
    public sealed class EventManager
    {
        public const string Zombies = "zombie_invasion", GoldenMinute = "golden_minute", GiantId = "giant_customer", Gravity = "gravity_glitch";
        public const string PortalId = "portal", NightSale = "night_sale", Riot = "robot_riot", SpaceDelivery = "space_delivery";
        public const string GoldenGuest = "golden_customer", CrystalRain = "crystal_rain", DragonDay = "dragon_day", Reverse = "reverse_reality";
        public const string BlackHole = "black_hole", GiantsShop = "giants_shop", Festival = "monster_festival";

        private readonly GameSimulation _game;
        private readonly List<ShopEvent> _active = new List<ShopEvent>();
        private readonly List<Pickup> _pickups = new List<Pickup>();
        private readonly HashSet<string> _seen = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<float> _weights = new List<float>();
        private float _timer;
        private float _spawnTimer;
        private string _last = "";
        private int _nextPickup = 1;
        private long _rainDay;
        private int _rainToday;
        private bool _teased;
        private float _calm;
        public event Action<ShopEvent> Started;
        public event Action<ShopEvent> Ended;
        public event Action<Pickup> PickupSpawned;
        /// <summary>Предмет пойман (true) или исчез сам (false).</summary>
        public event Action<Pickup, bool> PickupGone;
        /// <summary>Рука великана забрала товар: полка и количество.</summary>
        public event Action<ShelfState, int> GiantGrabbed;
        public event Action<GiantVisit> GiantPaid;
        /// <summary>Великан впервые заглядывает в магазин: начало (true) и конец (false).</summary>
        public event Action<bool> Teased;
        /// <summary>Летающая тарелка сбросила груз: количество штук.</summary>
        public event Action<int> CargoDropped;

        public EventManager(GameSimulation game)
        {
            _game = game;
            _timer = game.Config.events.firstDelay;
        }

        private EventConfig Config { get { return _game.Config.events; } }

        /// <summary>События начинаются сами. Обучение и тесты могут это выключить.</summary>
        public bool Auto = true;

        public List<ShopEvent> Active { get { return _active; } }
        public List<Pickup> Pickups { get { return _pickups; } }
        public GiantVisit Giant { get; private set; }
        public WirePuzzle Puzzle { get; private set; }
        /// <summary>Где открылся портал.</summary>
        public Vec2 PortalPoint { get; private set; }
        public float NextIn { get { return _timer; } }
        public bool Seen(string id) { return _seen.Contains(id); }

        public ShopEvent Get(string id)
        {
            for (int i = 0; i < _active.Count; i++) if (_active[i].Def.id == id) return _active[i];
            return null;
        }

        public bool Is(string id) { return Get(id) != null; }

        // ---------- влияние на магазин ----------

        public double ProfitFactor
        {
            get { return (Is(GoldenMinute) ? Config.goldenMinuteProfit : 1d) * (Is(Reverse) ? Config.reverseProfit : 1d); }
        }

        public double FlowFactor
        {
            get { return (Is(Zombies) ? 3d : 1d) * (Is(NightSale) ? 2d : 1d) * (Is(Festival) ? 1.4d : 1d) * (Is(DragonDay) ? 0.7d : 1d); }
        }

        public float BasketFactor { get { return (Is(NightSale) ? 1.5f : 1f) * (Is(GiantsShop) ? 2f : 1f); } }
        public float WalkFactor { get { return Is(Gravity) ? 0.8f : 1f; } }
        public float RareFactor { get { return Is(Festival) ? 5f : 1f; } }
        public int ReputationFactor { get { return Is(Festival) ? 2 : 1; } }
        public double DeliveryFactor { get { return Is(SpaceDelivery) ? 4d : 1d; } }
        /// <summary>Пока проводка не починена, роботы бастуют, а остальные работают вполсилы.</summary>
        public float StaffFactor { get { return Is(Riot) ? 0.5f : 1f; } }
        public bool RobotsStopped { get { return Is(Riot); } }

        internal float WeightFactor(CustomerDefinition def)
        {
            if (Is(Zombies)) return def.id == "zombie" ? 1f : 0f;
            if (Is(DragonDay)) return def.id.IndexOf("dragon", StringComparison.Ordinal) >= 0 ? 1f : 0f;
            return 1f;
        }

        internal double PayFactor(CustomerAI c)
        {
            double f = 1d;
            if (c.Golden) f *= Config.goldenCustomerPay;
            if (c.Special) f *= Config.portalPay;
            if (Is(DragonDay) && c.Def.id.IndexOf("dragon", StringComparison.Ordinal) >= 0) f *= Config.dragonPay;
            return f;
        }

        // ---------- запуск ----------

        internal void Subscribe()
        {
            _game.Checkouts.CustomerServed += OnServed;
        }

        /// <summary>Следующее событие начнётся через несколько секунд.</summary>
        public void StartRandomSoon()
        {
            if (_active.Count == 0) _timer = Math.Min(_timer, 3f);
        }

        public bool CanStart(EventDefinition def)
        {
            if (def == null || Is(def.id) || Giant != null || _game.Tutorial.IsActive) return false;
            if (def.id == CrystalRain) return RainLeft > 0;
            if (def.id == GiantId) return _game.Building.UnitsOnShelves > 0;
            if (def.id == DragonDay) return _game.Building.ShopLevel >= _game.Database.Customer("dragon").requiredShopLevel;
            return true;
        }

        private void StartRandom()
        {
            // Самое первое событие — всегда приятное и понятное.
            if (_seen.Count == 0 && Start(GoldenMinute) != null) return;
            List<EventDefinition> all = _game.Database.events;
            _weights.Clear();
            for (int i = 0; i < all.Count; i++)
            {
                bool open = all[i].requiredShopLevel <= _game.Building.ShopLevel && all[i].id != _last && CanStart(all[i]);
                float weight = open ? all[i].weight : 0f;
                if (open && !Seen(all[i].id)) weight *= 2f;
                if (all[i].world == _game.Worlds.Current) weight *= Config.homeWeight;
                _weights.Add(weight);
            }
            int index = _game.Random.WeightedIndex(_weights);
            if (index >= 0) Start(all[index].id);
        }

        public ShopEvent Start(string id) { return Start(id, 0f); }

        /// <summary>Начать событие. Время 0 — обычная продолжительность.</summary>
        public ShopEvent Start(string id, float seconds)
        {
            EventDefinition def = _game.Database.Event(id);
            if (!CanStart(def)) return null;
            if (id == GiantId) return StartGiant(null, false);
            return Begin(new ShopEvent(def, seconds > 0f ? seconds : def.duration));
        }

        private ShopEvent Begin(ShopEvent e)
        {
            _active.Add(e);
            _last = e.Id;
            _spawnTimer = 1.2f;
            switch (e.Id)
            {
                case Zombies: e.Goal = 8; break;
                case CrystalRain: e.Goal = Math.Min(Config.crystalRainMax, RainLeft); break;
                case Riot: Puzzle = new WirePuzzle(_game.Random, 4); break;
                case PortalId: PortalPoint = ChoosePortalPoint(); break;
                case GoldenGuest: SpawnGolden(); break;
            }
            if (_seen.Add(e.Id)) _game.Stats.Best(Metric.EventKinds, _seen.Count);
            if (Started != null) Started(e);
            return e;
        }

        private void SpawnGolden()
        {
            CustomerAI guest = _game.Customers.SpawnOf(_game.Random.Chance(0.5f) ? Rarity.Uncommon : Rarity.Common) ?? _game.Customers.SpawnOf(Rarity.Common);
            if (guest != null) guest.Golden = true;
        }

        private Vec2 ChoosePortalPoint()
        {
            // Портал открывается ближе к середине зала, подальше от касс и полок.
            Vec2 best = _game.Building.Layout.EntryInside + new Vec2(1f, 1f);
            float bestScore = float.MinValue;
            for (int i = 0; i < 24; i++)
            {
                Vec2 p = _game.Building.RandomFloorPoint();
                if (_game.Building.Layout.ZoneAt(p) != _game.Building.Layout.Zones[0]) continue;
                float near = float.MaxValue;
                foreach (ShelfState s in _game.Building.Shelves)
                    if (_game.Building.IsVisible(s)) near = Math.Min(near, Vec2.Distance(p, s.Place.Center));
                float score = Math.Min(near, 2.5f);
                if (score <= bestScore) continue;
                bestScore = score;
                best = p;
            }
            return best;
        }

        // ---------- ход событий ----------

        internal void Tick(float dt)
        {
            bool calm = Auto && _active.Count == 0 && Giant == null && !_game.Tutorial.IsActive;
            _calm = calm && _game.Street.Phase == BusPhase.Away ? _calm + dt : 0f;
            if (calm && _game.Building.ShopLevel >= 2)
            {
                _timer -= dt;
                if (_timer <= 0f)
                {
                    _timer = _game.Random.Range(Config.intervalMin, Config.intervalMax);
                    StartRandom();
                }
            }

            TickPickups(dt);
            if (Giant != null && Giant.Teaser) TickTeaser(dt);
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                ShopEvent e = _active[i];
                if (e.Id == GiantId) TickGiant(e, dt);
                else
                {
                    e.TimeLeft -= dt;
                    TickEffects(e, dt);
                }
                if (e.TimeLeft <= 0f || (e.Succeeded && e.Id == Riot)) Finish(e);
            }
        }

        private void TickEffects(ShopEvent e, float dt)
        {
            _spawnTimer -= dt;
            if (_spawnTimer > 0f) return;
            switch (e.Id)
            {
                case CrystalRain:
                    _spawnTimer = e.Total * 0.7f / Math.Max(1, Config.crystalRainMax);
                    if (e.Goal > 0 && e.Score + PickupsOf(PickupKind.Crystal) < e.Goal && e.TimeLeft > 3f)
                        AddPickup(PickupKind.Crystal, _game.Building.RandomFloorPoint(), null, BigNumber.Zero, 8f);
                    break;
                case Gravity:
                    _spawnTimer = 2.2f;
                    if (PickupsOf(PickupKind.Bubble) < 7 && e.TimeLeft > 3f) SpawnBubble();
                    break;
                case PortalId:
                    _spawnTimer = 7f;
                    if (e.TimeLeft > 6f) SpawnPortalGuest(e);
                    break;
                case SpaceDelivery:
                    _spawnTimer = 1000f;
                    DropCargo(e);
                    break;
                default:
                    _spawnTimer = 5f;
                    break;
            }
        }

        private void SpawnPortalGuest(ShopEvent e)
        {
            List<CustomerDefinition> all = _game.Database.customers;
            _weights.Clear();
            // Портал приводит гостей, до которых магазин ещё не дорос.
            int reach = _game.Building.ShopLevel + 15;
            for (int i = 0; i < all.Count; i++)
                _weights.Add(all[i].rarity >= Rarity.Uncommon && all[i].requiredShopLevel <= reach ? 1f / (1 + (int)all[i].rarity) : 0f);
            int index = _game.Random.WeightedIndex(_weights);
            if (index < 0) return;
            _game.Customers.SpawnInside(all[index], PortalPoint).Special = true;
            e.Score++;
        }

        private void DropCargo(ShopEvent e)
        {
            int total = 0;
            foreach (ShelfState s in _game.Building.Shelves)
            {
                if (!s.Built || s.Product == null) continue;
                int units = Math.Min(_game.Inventory.FreeSpace, Math.Max(5, s.Capacity / 2));
                if (units <= 0) break;
                _game.Inventory.Put(s.Product, units);
                total += units;
            }
            e.Score = total;
            if (CargoDropped != null) CargoDropped(total);
        }

        private void OnServed(SaleReceipt receipt)
        {
            if (receipt.Customer.Golden)
            {
                ShopEvent golden = Get(GoldenGuest);
                if (golden != null)
                {
                    golden.Score++;
                    golden.Succeeded = true;
                    golden.Coins += receipt.Total;
                    golden.TimeLeft = Math.Min(golden.TimeLeft, 2f);
                }
            }
            ShopEvent zombies = Get(Zombies);
            if (zombies != null && receipt.Customer.Def.id == "zombie") zombies.Score++;
            if (Is(BlackHole) && !receipt.Customer.Scripted)
                CustomerAbilities.Absorb(_game, receipt.Customer, Config.blackHolePay, 6);
        }

        /// <summary>Закончить событие досрочно.</summary>
        public void Stop(string id)
        {
            ShopEvent e = Get(id);
            if (e != null) Finish(e);
        }

        public void StopAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Finish(_active[i]);
        }

        private void Finish(ShopEvent e)
        {
            if (!_active.Remove(e)) return;
            if (e.Goal > 0 && e.Score >= e.Goal) e.Succeeded = true;
            if (e.Id == GiantId) Giant = null;
            if (e.Id == Riot) Puzzle = null;
            if (e.Id == CrystalRain || e.Id == Gravity) ClearPickups();

            double seconds = e.Id == GiantId ? 0d : e.Succeeded ? 30d : 10d;
            if (seconds > 0d)
            {
                BigNumber coins = _game.Economy.SecondsOfProfit(seconds, 10d * _game.Building.ShopLevel);
                e.Coins += coins;
                _game.Economy.Earn(coins, BigNumber.Zero, false);
            }
            if (e.Id == Riot && e.Succeeded) _game.Boosts.Add(RewardKind.StaffBoost, 60d);
            _game.Wallet.AddReputation(e.Succeeded ? 5 : 3);
            _game.Experience.Add(e.Succeeded ? 80 : 40, "event");
            _game.Stats.Count(Metric.Events, 1);
            if (Ended != null) Ended(e);
        }

        /// <summary>Повернуть клетку проводки во время бунта роботов.</summary>
        public bool RotateWire(int cell)
        {
            ShopEvent e = Get(Riot);
            if (e == null || Puzzle == null || e.Succeeded) return false;
            if (Puzzle.Rotate(cell)) e.Succeeded = true;
            return true;
        }

        // ---------- предметы ----------

        private int RainLeft
        {
            get
            {
                if (_game.Clock.Day > _rainDay) return Config.crystalRainPerDay;
                return Math.Max(0, Config.crystalRainPerDay - _rainToday);
            }
        }

        private int PickupsOf(PickupKind kind)
        {
            int n = 0;
            for (int i = 0; i < _pickups.Count; i++) if (_pickups[i].Kind == kind) n++;
            return n;
        }

        private void SpawnBubble()
        {
            List<ShelfState> all = _game.Building.Shelves;
            int start = _game.Random.Range(0, all.Count);
            for (int i = 0; i < all.Count; i++)
            {
                ShelfState s = all[(start + i) % all.Count];
                if (!s.Built || s.Product == null) continue;
                Vec2 p = s.Place.Center + s.Place.Facing * _game.Random.Range(0.9f, 2f);
                AddPickup(PickupKind.Bubble, p, s.Product, (s.Price * 2d * _game.Multipliers.Total(BonusKind.Money)).Round(), 7f);
                return;
            }
        }

        private void AddPickup(PickupKind kind, Vec2 position, ProductStock product, BigNumber coins, float seconds)
        {
            var p = new Pickup { Id = _nextPickup++, Kind = kind, Position = position, Product = product, Coins = coins, TimeLeft = seconds };
            _pickups.Add(p);
            if (PickupSpawned != null) PickupSpawned(p);
        }

        private void TickPickups(float dt)
        {
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                Pickup p = _pickups[i];
                p.TimeLeft -= dt;
                p.Age += dt;
                if (p.TimeLeft > 0f) continue;
                _pickups.RemoveAt(i);
                if (PickupGone != null) PickupGone(p, false);
            }
        }

        private void ClearPickups()
        {
            for (int i = _pickups.Count - 1; i >= 0; i--)
            {
                Pickup p = _pickups[i];
                _pickups.RemoveAt(i);
                if (PickupGone != null) PickupGone(p, false);
            }
        }

        /// <summary>Игрок поймал предмет касанием.</summary>
        public bool Catch(int id)
        {
            for (int i = 0; i < _pickups.Count; i++)
            {
                Pickup p = _pickups[i];
                if (p.Id != id) continue;
                _pickups.RemoveAt(i);
                ShopEvent e = Get(p.Kind == PickupKind.Crystal ? CrystalRain : Gravity);
                if (p.Kind == PickupKind.Crystal)
                {
                    if (_game.Clock.Day > _rainDay)
                    {
                        _rainDay = _game.Clock.Day;
                        _rainToday = 0;
                    }
                    _rainToday++;
                    _game.Wallet.AddCrystals(1);
                    if (e != null) e.Crystals++;
                }
                else
                {
                    _game.Economy.Earn(p.Coins, p.Coins, false);
                    if (e != null) e.Coins += p.Coins;
                }
                if (e != null) e.Score++;
                if (PickupGone != null) PickupGone(p, true);
                return true;
            }
            return false;
        }

        // ---------- великан ----------

        /// <summary>Позвать великана. Гость null — случайный из открытых покупателей.</summary>
        public ShopEvent StartGiant(CustomerDefinition guest, bool finale)
        {
            if (Giant != null) return null;
            if (guest == null) guest = RandomGiant();
            int built = _game.Building.BuiltShelves;
            Giant = new GiantVisit { Guest = guest, Finale = finale, Grabs = Math.Max(1, Math.Min(finale ? 4 : 3, built)) };
            float total = GiantVisit.Length(GiantPhase.Arrive) + GiantVisit.Length(GiantPhase.Look) + Giant.Grabs * GiantVisit.Length(GiantPhase.Take) +
                          GiantVisit.Length(GiantPhase.Pay) + GiantVisit.Length(GiantPhase.Leave);
            return Begin(new ShopEvent(_game.Database.Event(GiantId), total));
        }

        /// <summary>Игрок освоился, вокруг спокойно, а настоящего великана ещё не было: пора ему впервые заглянуть.</summary>
        public bool TeaserReady
        {
            get
            {
                return !_teased && !Seen(GiantId) && _calm >= Config.teaserDelay && _game.Building.ShopLevel < _game.Database.Event(GiantId).requiredShopLevel;
            }
        }

        /// <summary>Показать первую встречу с великаном. Случается один раз за игру, магазин при этом работает как обычно.</summary>
        public bool StartTeaser()
        {
            if (!TeaserReady) return false;
            _teased = true;
            Giant = new GiantVisit { Guest = _game.Database.Customer("zombie") ?? _game.Database.customers[0], Teaser = true, Grabs = 0 };
            if (Teased != null) Teased(true);
            return true;
        }

        private void TickTeaser(float dt)
        {
            GiantVisit g = Giant;
            g.PhaseTime += dt;
            if (g.PhaseTime < GiantVisit.Length(g.Phase)) return;
            g.PhaseTime = 0f;
            if (g.Phase == GiantPhase.Arrive) g.Phase = GiantPhase.Look;
            else if (g.Phase == GiantPhase.Look) g.Phase = GiantPhase.Leave;
            else
            {
                Giant = null;
                if (Teased != null) Teased(false);
            }
        }

        private CustomerDefinition RandomGiant()
        {
            List<CustomerDefinition> all = _game.Database.customers;
            _weights.Clear();
            for (int i = 0; i < all.Count; i++) _weights.Add(all[i].requiredShopLevel <= _game.Building.ShopLevel ? 1f + (int)all[i].rarity : 0f);
            return all[Math.Max(0, _game.Random.WeightedIndex(_weights))];
        }

        private void TickGiant(ShopEvent e, float dt)
        {
            GiantVisit g = Giant;
            e.TimeLeft = Math.Max(0.05f, e.TimeLeft - dt);
            g.PhaseTime += dt;
            if (g.Phase == GiantPhase.Take)
            {
                if (g.Target == null) g.Target = Fullest();
                if (!g.Grabbed && g.Phase01 >= 0.5f)
                {
                    g.Grabbed = true;
                    bool last = g.Grab == g.Grabs - 1;
                    if (g.Target != null) GrabFrom(g, g.Target);
                    // Последним движением великан сметает всё, что осталось.
                    if (last) foreach (ShelfState s in _game.Building.Shelves) GrabFrom(g, s);
                }
            }
            if (g.PhaseTime < GiantVisit.Length(g.Phase)) return;
            g.PhaseTime = 0f;
            switch (g.Phase)
            {
                case GiantPhase.Arrive: g.Phase = GiantPhase.Look; break;
                case GiantPhase.Look: g.Phase = GiantPhase.Take; break;
                case GiantPhase.Take:
                    g.Grab++;
                    g.Target = null;
                    g.Grabbed = false;
                    if (g.Grab < g.Grabs) break;
                    g.Phase = GiantPhase.Pay;
                    PayGiant(e, g);
                    break;
                case GiantPhase.Pay: g.Phase = GiantPhase.Leave; break;
                default:
                    e.Succeeded = true;
                    e.TimeLeft = 0f;
                    break;
            }
        }

        private ShelfState Fullest()
        {
            ShelfState best = null;
            foreach (ShelfState s in _game.Building.Shelves)
                if (s.Built && s.Product != null && (best == null || s.Stock > best.Stock)) best = s;
            return best;
        }

        private void GrabFrom(GiantVisit g, ShelfState s)
        {
            if (!s.Built || s.Product == null || s.Stock <= 0) return;
            int units = s.Stock;
            s.Stock = 0;
            g.Units += units;
            g.Payment += s.Price * units;
            g.Cost += BigNumber.FromDouble(s.Product.Def.purchasePrice) * units;
            s.Product.SoldTotal += units;
            _game.Stats.ItemsSold += units;
            _game.Stats.Count(Metric.Sold, units);
            if (GiantGrabbed != null) GiantGrabbed(s, units);
        }

        private void PayGiant(ShopEvent e, GiantVisit g)
        {
            BigNumber bonus = _game.Economy.SecondsOfProfit(g.Finale ? Config.giantFinaleSeconds : Config.giantSeconds, 100d * _game.Building.ShopLevel);
            g.Payment = (g.Payment * 2d * _game.Multipliers.Total(BonusKind.Money) + bonus).Round();
            _game.Economy.Earn(g.Payment, BigNumber.Zero, false);
            e.Coins = g.Payment;
            _game.Stats.Count(Metric.Giants, 1);
            if (g.Payment > _game.Stats.BestReceipt) _game.Stats.BestReceipt = g.Payment;
            if (g.Finale) _game.Worlds.FinishFinale();
            if (GiantPaid != null) GiantPaid(g);
        }

        // ---------- сохранение ----------

        internal void Reset()
        {
            _active.Clear();
            _pickups.Clear();
            Giant = null;
            Puzzle = null;
            _calm = 0f;
            _timer = Config.firstDelay;
        }

        public JsonNode Save()
        {
            JsonNode seen = JsonNode.Array();
            foreach (EventDefinition d in _game.Database.events) if (_seen.Contains(d.id)) seen.Add(JsonNode.Of(d.id));
            return JsonNode.Object().Set("next", (double)_timer).Set("seen", seen).Set("rainDay", _rainDay).Set("rainToday", _rainToday).Set("teased", _teased);
        }

        internal void Load(JsonNode n)
        {
            Reset();
            _timer = Math.Max(20f, Math.Min(Config.intervalMax, (float)n["next"].AsDouble(Config.firstDelay)));
            _seen.Clear();
            foreach (JsonNode id in n["seen"].Items) if (_game.Database.Event(id.AsString()) != null) _seen.Add(id.AsString());
            _rainDay = n["rainDay"].AsLong();
            _rainToday = Math.Max(0, n["rainToday"].AsInt());
            _teased = n["teased"].AsBool();
        }
    }
}
