using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public enum BusPhase { Away, Coming, Unloading, Leaving }

    /// <summary>
    /// Улица у магазина. Время от времени к остановке подъезжает автобус и привозит сразу несколько покупателей,
    /// а водители проезжающих машин оставляют чаевые, если им посигналить.
    /// </summary>
    public sealed class StreetManager
    {
        /// <summary>Куда спрыгивают пассажиры: тротуар у остановки, рядом со входом.</summary>
        public static readonly Vec2 BusDoor = new Vec2(-2.75f, -0.6f);

        private readonly GameSimulation _game;
        private readonly List<CustomerDefinition> _riders = new List<CustomerDefinition>();
        private float _timer, _step, _tip;
        private int _out;
        /// <summary>Автобус выехал к магазину; внутри столько покупателей.</summary>
        public event Action<int> BusComing;
        /// <summary>Из автобуса вышел покупатель.</summary>
        public event Action<CustomerAI> SteppedOut;
        /// <summary>Водитель бросил монетку на тротуар.</summary>
        public event Action<Vec2> Tipped;

        public StreetManager(GameSimulation game)
        {
            _game = game;
            _timer = game.Config.street.firstBus;
        }

        private StreetConfig Config { get { return _game.Config.street; } }

        public BusPhase Phase { get; private set; }
        public float PhaseTime { get; private set; }
        /// <summary>Кто приехал в автобусе: в этом порядке они и выходят.</summary>
        public IList<CustomerDefinition> Riders { get { return _riders; } }
        /// <summary>Сколько покупателей ещё в автобусе.</summary>
        public int Aboard { get { return _riders.Count - _out; } }
        public float NextBusIn { get { return _timer; } }

        /// <summary>Сколько покупателей привозит автобус: больше магазин — больше гостей.</summary>
        public int Seats { get { return Math.Min(Config.seatsMax, Config.seats + _game.Building.ShopLevel / Config.levelsPerSeat); } }

        /// <summary>Автобус не приезжает во время обучения, визита великана и когда зал уже полон.</summary>
        public bool CanCome
        {
            get { return Phase == BusPhase.Away && !_game.Tutorial.IsActive && _game.Events.Giant == null && _game.Customers.Active.Count < _game.Customers.MaxCustomers; }
        }

        /// <summary>Вызвать автобус прямо сейчас.</summary>
        public bool Call()
        {
            if (!CanCome) return false;
            _riders.Clear();
            _out = 0;
            for (int i = Seats; i > 0; i--)
            {
                CustomerDefinition def = _game.Customers.RandomGuest();
                if (def != null) _riders.Add(def);
            }
            if (_riders.Count == 0) return false;
            _game.Stats.Count(Metric.Buses, 1);
            _timer = _game.Random.Range(Config.busMin, Config.busMax);
            Enter(BusPhase.Coming);
            if (BusComing != null) BusComing(Aboard);
            return true;
        }

        /// <summary>Водителю посигналили. Чаевые бывают не чаще раза в несколько секунд; false — в этот раз без монетки.</summary>
        public bool Honk(float z)
        {
            if (_tip > 0f || _game.Tutorial.IsActive) return false;
            _tip = Config.tipPause;
            Vec2 at = new Vec2(-1.9f, Math.Max(-7f, Math.Min(8f, z)));
            _game.FloorCoins.Drop(at, _game.Economy.SecondsOfProfit(Config.tipSeconds, 4d * _game.Building.ShopLevel));
            if (Tipped != null) Tipped(at);
            return true;
        }

        private void Enter(BusPhase phase)
        {
            Phase = phase;
            PhaseTime = 0f;
            _step = 0.5f;
        }

        internal void Tick(float dt)
        {
            _tip = Math.Max(0f, _tip - dt);
            PhaseTime += dt;
            switch (Phase)
            {
                case BusPhase.Away:
                    if (_game.Tutorial.IsActive || !_game.Customers.AutoSpawn) break;
                    _timer -= dt;
                    if (_timer <= 0f && !Call()) _timer = 4f;
                    break;
                case BusPhase.Coming:
                    if (PhaseTime >= Config.busArrive) Enter(BusPhase.Unloading);
                    break;
                case BusPhase.Unloading:
                    _step -= dt;
                    if (_step > 0f) break;
                    _step = Config.stepOut;
                    if (Aboard <= 0) { Enter(BusPhase.Leaving); break; }
                    // Пассажиры спрыгивают не в одну точку, чтобы не мешать друг другу.
                    Vec2 at = new Vec2(BusDoor.x, BusDoor.z + (_out % 3 - 1) * 0.8f);
                    CustomerAI guest = _game.Customers.SpawnFromBus(_riders[_out++], at);
                    if (SteppedOut != null) SteppedOut(guest);
                    break;
                default:
                    if (PhaseTime >= Config.busLeave) Enter(BusPhase.Away);
                    break;
            }
        }

        internal void Reset()
        {
            _riders.Clear();
            _out = 0;
            _tip = 0f;
            _timer = Config.firstBus;
            Enter(BusPhase.Away);
        }

        public JsonNode Save() { return JsonNode.Object().Set("bus", (double)_timer); }

        internal void Load(JsonNode n)
        {
            Reset();
            _timer = Math.Max(15f, Math.Min(Config.busMax, (float)n["bus"].AsDouble(Config.firstBus)));
        }
    }
}
