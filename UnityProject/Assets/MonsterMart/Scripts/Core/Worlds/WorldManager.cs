using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Десять миров. Магазин переезжает через портал: меняются окрестности, гости, особые товары и небольшая прибавка.</summary>
    public sealed class WorldManager
    {
        private readonly GameSimulation _game;
        private readonly HashSet<int> _visited = new HashSet<int>();
        private readonly HashSet<int> _completed = new HashSet<int>();

        /// <summary>Магазин переехал: новый мир и первый ли это визит.</summary>
        public event Action<WorldDefinition, bool> Travelled;
        /// <summary>Мир пройден: мир и подаренные кристаллы.</summary>
        public event Action<WorldDefinition, int> Completed;

        public WorldManager(GameSimulation game)
        {
            _game = game;
            Current = 1;
            _visited.Add(1);
        }

        public int Current { get; private set; }
        public WorldDefinition Definition { get { return _game.Database.World(Current); } }
        public int CompletedCount { get { return _completed.Count; } }

        public bool IsOpen(WorldDefinition w) { return w.requiredShopLevel <= _game.Building.ShopLevel; }
        public bool IsVisited(int number) { return _visited.Contains(number); }
        public bool IsCompleted(int number) { return _completed.Contains(number); }

        public int OpenCount
        {
            get
            {
                int n = 0;
                foreach (WorldDefinition w in _game.Database.worlds) if (IsOpen(w)) n++;
                return n;
            }
        }

        /// <summary>Есть открытый мир, в котором магазин ещё не был.</summary>
        public WorldDefinition NextUnvisited
        {
            get
            {
                foreach (WorldDefinition w in _game.Database.worlds) if (IsOpen(w) && !IsVisited(w.number)) return w;
                return null;
            }
        }

        public bool Travel(int number)
        {
            WorldDefinition w = _game.Database.World(number);
            if (w == null || number == Current || !IsOpen(w) || _game.Tutorial.IsActive || _game.Events.Giant != null) return false;
            Go(w);
            return true;
        }

        private void Go(WorldDefinition w)
        {
            _game.Events.StopAll();
            Current = w.number;
            bool first = _visited.Add(w.number);
            _game.Upgrades.Invalidate();
            if (first && _game.Rewards.TryRegister("world_first_" + w.number))
                _game.Experience.Add(_game.Config.progress.xpNewWorld, "world");
            _game.Stats.Best(Metric.WorldsOpen, _visited.Count);
            if (Travelled != null) Travelled(w, first);
        }

        /// <summary>Все задания мира выполнены, и великан ещё не приходил.</summary>
        public bool FinaleReady { get { return !IsCompleted(Current) && _game.Quests.WorldDone(Current); } }

        /// <summary>Позвать великана — последнее испытание мира.</summary>
        public bool StartFinale()
        {
            if (!FinaleReady) return false;
            return _game.Events.StartGiant(_game.Database.Customer(Definition.finale), true) != null;
        }

        internal void FinishFinale()
        {
            if (!_completed.Add(Current)) return;
            int crystals = _game.Rewards.TryRegister("world_done_" + Current) ? _game.Config.worlds.finaleCrystals : 0;
            _game.Wallet.AddCrystals(crystals);
            ApplyBonus();
            _game.Stats.Best(Metric.WorldsDone, _completed.Count);
            if (Completed != null) Completed(Definition, crystals);
        }

        /// <summary>Каждый пройденный мир навсегда добавляет к прибыли.</summary>
        private void ApplyBonus()
        {
            _game.Multipliers.Set(BonusKind.Money, "worlds", 1d + _game.Config.worlds.completedProfit * _completed.Count);
        }

        internal void Reset()
        {
            Current = 1;
            _game.Upgrades.Invalidate();
        }

        public JsonNode Save()
        {
            JsonNode visited = JsonNode.Array(), done = JsonNode.Array();
            for (int i = 1; i <= _game.Database.worlds.Count; i++)
            {
                if (_visited.Contains(i)) visited.Add(JsonNode.Of(i));
                if (_completed.Contains(i)) done.Add(JsonNode.Of(i));
            }
            return JsonNode.Object().Set("current", Current).Set("visited", visited).Set("done", done);
        }

        internal void Load(JsonNode n)
        {
            _visited.Clear();
            _completed.Clear();
            _visited.Add(1);
            foreach (JsonNode v in n["visited"].Items) if (_game.Database.World(v.AsInt()) != null) _visited.Add(v.AsInt());
            foreach (JsonNode v in n["done"].Items) if (_game.Database.World(v.AsInt()) != null) _completed.Add(v.AsInt());
            WorldDefinition w = _game.Database.World(n["current"].AsInt(1));
            Current = w != null && IsOpen(w) ? w.number : 1;
            ApplyBonus();
            _game.Upgrades.Invalidate();
        }
    }
}
