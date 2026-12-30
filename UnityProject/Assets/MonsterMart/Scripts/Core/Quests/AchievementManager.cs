using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Достижения. Условие — счётчик дошёл до цели; награду игрок забирает сам, и только один раз.</summary>
    public sealed class AchievementManager
    {
        private readonly GameSimulation _game;
        private readonly Dictionary<string, List<AchievementDefinition>> _byMetric = new Dictionary<string, List<AchievementDefinition>>(StringComparer.Ordinal);
        private readonly HashSet<string> _done = new HashSet<string>(StringComparer.Ordinal);

        public event Action<AchievementDefinition> Unlocked;

        public AchievementManager(GameSimulation game)
        {
            _game = game;
            foreach (AchievementDefinition a in game.Database.achievements)
            {
                List<AchievementDefinition> list;
                if (!_byMetric.TryGetValue(a.metric, out list)) _byMetric[a.metric] = list = new List<AchievementDefinition>();
                list.Add(a);
            }
        }

        internal void Subscribe() { _game.Stats.Counted += (metric, amount) => Check(metric, true); }

        private void Check(string metric, bool announce)
        {
            List<AchievementDefinition> list;
            if (!_byMetric.TryGetValue(metric, out list)) return;
            double value = _game.Stats.Value(metric);
            for (int i = 0; i < list.Count; i++)
                if (value >= list[i].target && _done.Add(list[i].Id) && announce && Unlocked != null) Unlocked(list[i]);
        }

        public bool IsDone(AchievementDefinition a) { return _done.Contains(a.Id); }
        public bool IsClaimed(AchievementDefinition a) { return _game.Rewards.Contains("achievement_" + a.Id); }
        public double Progress(AchievementDefinition a) { return Math.Min(a.target, _game.Stats.Value(a.metric)); }
        public int DoneCount { get { return _done.Count; } }

        public int Ready
        {
            get
            {
                int n = 0;
                foreach (AchievementDefinition a in _game.Database.achievements) if (IsDone(a) && !IsClaimed(a)) n++;
                return n;
            }
        }

        /// <summary>Достижение, которое игрок сейчас выполняет в этой цепочке: первое, за которое не получена награда.</summary>
        public AchievementDefinition Next(string metric)
        {
            List<AchievementDefinition> list = _byMetric[metric];
            for (int i = 0; i < list.Count; i++) if (!IsClaimed(list[i])) return list[i];
            return list[list.Count - 1];
        }

        public Dictionary<string, List<AchievementDefinition>>.KeyCollection Metrics { get { return _byMetric.Keys; } }
        public int Tiers(string metric) { return _byMetric[metric].Count; }

        public bool Claim(AchievementDefinition a)
        {
            if (!IsDone(a) || !_game.Rewards.TryRegister("achievement_" + a.Id)) return false;
            _game.Wallet.AddCrystals(a.crystals);
            _game.Experience.Add(20 * a.tier, "achievement");
            return true;
        }

        /// <summary>Забрать все готовые награды. Возвращает число кристаллов.</summary>
        public int ClaimAll()
        {
            int crystals = 0;
            foreach (AchievementDefinition a in _game.Database.achievements) if (Claim(a)) crystals += a.crystals;
            return crystals;
        }

        /// <summary>После загрузки пересчитываем всё по счётчикам: отдельно хранить выполненное не нужно.</summary>
        internal void Rebuild()
        {
            _done.Clear();
            foreach (string metric in _byMetric.Keys) Check(metric, false);
        }
    }
}
