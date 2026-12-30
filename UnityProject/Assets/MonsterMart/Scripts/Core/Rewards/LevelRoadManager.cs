using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Дорожка уровней: за каждый уровень профиля — бесплатная награда, которую игрок забирает сам.</summary>
    public sealed class LevelRoadManager
    {
        private readonly GameSimulation _game;

        public event Action<RewardStep> Claimed;

        public LevelRoadManager(GameSimulation game)
        {
            _game = game;
        }

        private static string Key(RewardStep s) { return "road_" + s.number; }

        public bool IsClaimed(RewardStep s) { return _game.Rewards.Contains(Key(s)); }
        public bool CanClaim(RewardStep s) { return s.number <= _game.Experience.Level && !IsClaimed(s); }

        public int Ready
        {
            get
            {
                int n = 0;
                List<RewardStep> all = _game.Database.levelRoad;
                for (int i = 0; i < all.Count && all[i].number <= _game.Experience.Level; i++) if (!IsClaimed(all[i])) n++;
                return n;
            }
        }

        public List<GrantedReward> Claim(RewardStep s)
        {
            if (!CanClaim(s)) return null;
            List<GrantedReward> result = _game.RewardBox.TryGrant(Key(s), s.rewards);
            if (result != null && Claimed != null) Claimed(s);
            return result;
        }

        /// <summary>Забрать всё, что уже заработано.</summary>
        public List<GrantedReward> ClaimAll()
        {
            var result = new List<GrantedReward>();
            foreach (RewardStep s in _game.Database.levelRoad)
            {
                if (s.number > _game.Experience.Level) break;
                List<GrantedReward> step = Claim(s);
                if (step != null) result.AddRange(step);
            }
            return result;
        }
    }
}
