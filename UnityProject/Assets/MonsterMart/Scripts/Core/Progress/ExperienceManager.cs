using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    public struct LevelReward
    {
        public int Level;
        public BigNumber Coins;
        public int Crystals;
        /// <summary>Новый ранг или null, если ранг не изменился.</summary>
        public RankDefinition NewRank;
    }

    /// <summary>Опыт и уровень профиля игрока. RequiredXP = round(80 × Level ^ 1.35).</summary>
    public sealed class ExperienceManager
    {
        private readonly GameSimulation _game;

        public event Action<double, string> Gained;
        public event Action<LevelReward> LevelUp;

        public ExperienceManager(GameSimulation game)
        {
            _game = game;
            Level = 1;
        }

        public int Level { get; private set; }
        /// <summary>Опыт, накопленный на текущем уровне.</summary>
        public double Xp { get; private set; }
        public bool IsMaxLevel { get { return Level >= _game.Config.progress.maxProfileLevel; } }
        public double Required { get { return RequiredXp(_game.Config.progress, Level); } }
        public float Progress01 { get { return IsMaxLevel ? 1f : (float)Math.Min(1d, Xp / Required); } }

        public static double RequiredXp(ProgressConfig cfg, int level)
        {
            return Math.Round(cfg.xpBase * Math.Pow(Math.Max(1, level), cfg.xpExponent), MidpointRounding.AwayFromZero);
        }

        public void Add(double amount, string reason)
        {
            if (amount <= 0d || double.IsNaN(amount) || double.IsInfinity(amount)) return;
            amount *= _game.Multipliers.Total(BonusKind.Experience);
            if (Gained != null) Gained(amount, reason);
            if (IsMaxLevel) return;

            Xp += amount;
            while (!IsMaxLevel && Xp >= Required)
            {
                Xp -= Required;
                Level++;
                _game.Stats.Best(Metric.ProfileLevel, Level);
                GrantLevelReward();
            }

            if (IsMaxLevel) Xp = 0d;
        }

        private void GrantLevelReward()
        {
            ProgressConfig cfg = _game.Config.progress;
            var reward = new LevelReward { Level = Level };
            if (_game.Rewards.TryRegister("profile_level_" + Level))
            {
                BigNumber byProfit = _game.Economy.ProfitPerSecond * cfg.levelRewardSeconds;
                reward.Coins = BigNumber.Max(byProfit, cfg.levelRewardMinimum * Level).Round();
                reward.Crystals = Level == 5 ? cfg.levelFiveCrystals : cfg.levelRewardCrystals;
                _game.Wallet.AddCoins(reward.Coins);
                _game.Wallet.AddCrystals(reward.Crystals);
            }

            RankDefinition rank = RankFor(_game.Database.ranks, Level);
            if (rank != null && rank.level == Level) reward.NewRank = rank;
            if (LevelUp != null) LevelUp(reward);
        }

        public RankDefinition Rank { get { return RankFor(_game.Database.ranks, Level); } }

        public static RankDefinition RankFor(List<RankDefinition> ranks, int level)
        {
            RankDefinition best = null;
            for (int i = 0; i < ranks.Count; i++)
                if (ranks[i].level <= level && (best == null || ranks[i].level > best.level)) best = ranks[i];
            return best;
        }

        public JsonNode Save()
        {
            return JsonNode.Object().Set("level", Level).Set("xp", Xp);
        }

        public void Load(JsonNode n)
        {
            Level = Math.Max(1, Math.Min(_game.Config.progress.maxProfileLevel, n["level"].AsInt(1)));
            Xp = Math.Max(0d, Math.Min(Required - 1d, n["xp"].AsDouble()));
        }
    }
}
