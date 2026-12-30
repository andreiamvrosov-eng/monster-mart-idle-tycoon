using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Задание, которое сейчас выполняет игрок.</summary>
    public sealed class ActiveQuest
    {
        public QuestDefinition Def;
        public double Target;
        public double Progress;
        public bool Claimed;
        public string Key = "";

        public bool Done { get { return Progress >= Target; } }
        public float Progress01 { get { return Target <= 0d ? 1f : (float)Math.Min(1d, Progress / Target); } }
        public string TextKey { get { return "quest." + Def.metric; } }
    }

    /// <summary>Задания дня, недели и мира. Смена дня считается по UTC и никогда не откатывается назад.</summary>
    public sealed class QuestManager
    {
        private readonly GameSimulation _game;
        private readonly List<ActiveQuest> _daily = new List<ActiveQuest>();
        private readonly List<ActiveQuest> _weekly = new List<ActiveQuest>();
        private readonly List<ActiveQuest> _world = new List<ActiveQuest>();
        private long _day = -1;
        private long _week = -1;
        private bool _dailyChest;
        private bool _weeklyChest;

        public event Action<ActiveQuest> Completed;
        public event Action<ActiveQuest> Claimed;
        /// <summary>Появились новые задания: дня, недели или мира.</summary>
        public event Action<QuestPeriod> Refreshed;

        public QuestManager(GameSimulation game)
        {
            _game = game;
        }

        public List<ActiveQuest> Daily { get { return _daily; } }
        public List<ActiveQuest> Weekly { get { return _weekly; } }

        /// <summary>Задания текущего мира.</summary>
        public List<ActiveQuest> WorldQuests { get { return _current; } }
        private readonly List<ActiveQuest> _current = new List<ActiveQuest>();

        internal void Subscribe()
        {
            _game.Stats.Counted += OnCounted;
            _game.Worlds.Travelled += (w, first) => RefreshCurrent();
        }

        private void OnCounted(string metric, double amount)
        {
            if (_game.Tutorial.IsActive) return;
            Advance(_daily, metric, amount);
            Advance(_weekly, metric, amount);
            Advance(_current, metric, amount);
        }

        private void Advance(List<ActiveQuest> list, string metric, double amount)
        {
            for (int i = 0; i < list.Count; i++)
            {
                ActiveQuest q = list[i];
                if (q.Done || q.Def.metric != metric) continue;
                q.Progress = Math.Min(q.Target, q.Progress + amount);
                if (q.Done && Completed != null) Completed(q);
            }
        }

        internal void Tick()
        {
            if (_game.Tutorial.IsActive) return;
            long day = _game.Clock.Day, week = _game.Clock.Week;
            if (day > _day)
            {
                _day = day;
                _dailyChest = false;
                Fill(_daily, QuestPeriod.Daily, _game.Config.quests.dailyCount, day);
                if (Refreshed != null) Refreshed(QuestPeriod.Daily);
            }
            if (week > _week)
            {
                _week = week;
                _weeklyChest = false;
                Fill(_weekly, QuestPeriod.Weekly, _game.Config.quests.weeklyCount, week);
                if (Refreshed != null) Refreshed(QuestPeriod.Weekly);
            }
            if (_world.Count == 0) FillWorlds();
        }

        private void Fill(List<ActiveQuest> list, QuestPeriod period, int count, long number)
        {
            list.Clear();
            var pool = new List<QuestDefinition>();
            foreach (QuestDefinition q in _game.Database.quests)
                if (q.period == period && q.requiredShopLevel <= _game.Building.ShopLevel) pool.Add(q);
            // Набор заданий зависит только от номера дня: перезапуск его не меняет.
            var random = new Rng((ulong)(number * 7919 + (int)period + 1));
            while (list.Count < count && pool.Count > 0)
            {
                int i = random.Range(0, pool.Count);
                list.Add(Create(pool[i], (period == QuestPeriod.Daily ? "d" : "w") + number + "_" + pool[i].id));
                pool.RemoveAt(i);
            }
        }

        private ActiveQuest Create(QuestDefinition def, string key)
        {
            double target = def.target;
            if (def.inSecondsOfProfit) target = Math.Max(200d * _game.Building.ShopLevel, (_game.Economy.ProfitPerSecond * def.target).ToDouble());
            else target *= 1d + def.growth * (_game.Building.ShopLevel - 1);
            return new ActiveQuest { Def = def, Key = key, Target = RoundTarget(target) };
        }

        private static double RoundTarget(double v)
        {
            if (v < 20d) return Math.Round(v);
            if (v < 100d) return Math.Round(v / 5d) * 5d;
            return DefaultContent.Nice(v);
        }

        private void FillWorlds()
        {
            _world.Clear();
            foreach (QuestDefinition q in _game.Database.quests)
                if (q.period == QuestPeriod.World) _world.Add(new ActiveQuest { Def = q, Key = q.id, Target = q.target });
            RefreshCurrent();
        }

        private void RefreshCurrent()
        {
            _current.Clear();
            foreach (ActiveQuest q in _world) if (q.Def.world == _game.Worlds.Current) _current.Add(q);
            if (Refreshed != null) Refreshed(QuestPeriod.World);
        }

        /// <summary>Все задания мира выполнены и награды за них получены.</summary>
        public bool WorldDone(int world)
        {
            int n = 0;
            foreach (ActiveQuest q in _world)
            {
                if (q.Def.world != world) continue;
                if (!q.Claimed) return false;
                n++;
            }
            return n > 0;
        }

        /// <summary>Сколько наград ждёт игрока.</summary>
        public int Ready
        {
            get
            {
                int n = CountReady(_daily) + CountReady(_weekly) + CountReady(_current);
                if (ChestReady(QuestPeriod.Daily)) n++;
                if (ChestReady(QuestPeriod.Weekly)) n++;
                return n;
            }
        }

        private static int CountReady(List<ActiveQuest> list)
        {
            int n = 0;
            for (int i = 0; i < list.Count; i++) if (list[i].Done && !list[i].Claimed) n++;
            return n;
        }

        public BigNumber CoinsOf(ActiveQuest q) { return _game.Economy.SecondsOfProfit(q.Def.coinSeconds, 25d * _game.Building.ShopLevel); }

        public bool Claim(ActiveQuest q)
        {
            if (!q.Done || q.Claimed || !_game.Rewards.TryRegister("quest_" + q.Key)) return false;
            q.Claimed = true;
            _game.Wallet.AddCoins(CoinsOf(q));
            _game.Wallet.AddCrystals(q.Def.crystals);
            _game.Experience.Add(q.Def.xp, "quest");
            _game.Stats.Count(Metric.Quests, 1);
            if (Claimed != null) Claimed(q);
            return true;
        }

        // ---------- общий подарок за все задания ----------

        private List<ActiveQuest> ListOf(QuestPeriod p) { return p == QuestPeriod.Daily ? _daily : p == QuestPeriod.Weekly ? _weekly : _current; }
        public bool ChestClaimed(QuestPeriod p) { return p == QuestPeriod.Daily ? _dailyChest : _weeklyChest; }
        public int ChestCrystals(QuestPeriod p) { return p == QuestPeriod.Daily ? _game.Config.quests.allDailyCrystals : _game.Config.quests.allWeeklyCrystals; }

        public bool ChestReady(QuestPeriod p)
        {
            List<ActiveQuest> list = ListOf(p);
            if (p == QuestPeriod.World || list.Count == 0 || ChestClaimed(p)) return false;
            for (int i = 0; i < list.Count; i++) if (!list[i].Claimed) return false;
            return true;
        }

        public bool ClaimChest(QuestPeriod p)
        {
            if (!ChestReady(p) || !_game.Rewards.TryRegister("chest_" + p + "_" + (p == QuestPeriod.Daily ? _day : _week))) return false;
            if (p == QuestPeriod.Daily) _dailyChest = true;
            else _weeklyChest = true;
            _game.Wallet.AddCrystals(ChestCrystals(p));
            return true;
        }

        /// <summary>Сколько секунд до новых заданий.</summary>
        public double SecondsLeft(QuestPeriod p)
        {
            double now = _game.Clock.Now;
            double end = p == QuestPeriod.Daily ? (_day + 1) * GameClock.SecondsPerDay : ((_week + 1) * 7 - 3) * GameClock.SecondsPerDay;
            return Math.Max(0d, end - now);
        }

        // ---------- сохранение ----------

        public JsonNode Save()
        {
            return JsonNode.Object().Set("day", _day).Set("week", _week).Set("dailyChest", _dailyChest).Set("weeklyChest", _weeklyChest)
                .Set("daily", SaveList(_daily)).Set("weekly", SaveList(_weekly)).Set("world", SaveList(_world));
        }

        private static JsonNode SaveList(List<ActiveQuest> list)
        {
            JsonNode a = JsonNode.Array();
            foreach (ActiveQuest q in list)
            {
                if (q.Def.period == QuestPeriod.World && q.Progress <= 0d) continue;
                a.Add(JsonNode.Object().Set("id", q.Def.id).Set("key", q.Key).Set("target", q.Target).Set("progress", q.Progress).Set("claimed", q.Claimed));
            }
            return a;
        }

        internal void Load(JsonNode n)
        {
            _day = n.Has("day") ? n["day"].AsLong() : -1;
            _week = n.Has("week") ? n["week"].AsLong() : -1;
            _dailyChest = n["dailyChest"].AsBool();
            _weeklyChest = n["weeklyChest"].AsBool();
            LoadList(_daily, n["daily"]);
            LoadList(_weekly, n["weekly"]);
            FillWorlds();
            foreach (JsonNode item in n["world"].Items)
                foreach (ActiveQuest q in _world)
                    if (q.Def.id == item["id"].AsString()) Restore(q, item);
        }

        private void LoadList(List<ActiveQuest> list, JsonNode n)
        {
            list.Clear();
            foreach (JsonNode item in n.Items)
            {
                foreach (QuestDefinition def in _game.Database.quests)
                {
                    if (def.id != item["id"].AsString()) continue;
                    var q = new ActiveQuest { Def = def, Key = item["key"].AsString(""), Target = Math.Max(1d, item["target"].AsDouble(def.target)) };
                    Restore(q, item);
                    list.Add(q);
                }
            }
        }

        private void Restore(ActiveQuest q, JsonNode item)
        {
            q.Progress = Math.Max(0d, Math.Min(q.Target, item["progress"].AsDouble()));
            q.Claimed = item["claimed"].AsBool() || _game.Rewards.Contains("quest_" + q.Key);
            if (q.Claimed) q.Progress = q.Target;
        }
    }
}
