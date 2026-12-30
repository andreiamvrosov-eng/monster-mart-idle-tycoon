using System;

namespace MonsterMart.Core
{
    /// <summary>Временные усиления из наград: двойные монеты, двойной опыт, быстрые сотрудники, дешёвая доставка.</summary>
    public sealed class BoostManager
    {
        public const double StaffPower = 1.5;

        private static readonly RewardKind[] Kinds = { RewardKind.MoneyBoost, RewardKind.ExperienceBoost, RewardKind.StaffBoost, RewardKind.FreeDelivery };

        private readonly GameSimulation _game;
        private readonly double[] _left = new double[4];

        /// <summary>Усиление началось или закончилось.</summary>
        public event Action<RewardKind> Changed;

        public BoostManager(GameSimulation game)
        {
            _game = game;
        }

        private static int IndexOf(RewardKind kind) { return Array.IndexOf(Kinds, kind); }

        public double Left(RewardKind kind)
        {
            int i = IndexOf(kind);
            return i < 0 ? 0d : _left[i];
        }

        public bool IsActive(RewardKind kind) { return Left(kind) > 0d; }
        public double StaffFactor { get { return IsActive(RewardKind.StaffBoost) ? StaffPower : 1d; } }
        public bool CheapDelivery { get { return IsActive(RewardKind.FreeDelivery); } }

        /// <summary>Добавить время усиления. Повторное получение продлевает его, а не умножает.</summary>
        public void Add(RewardKind kind, double seconds)
        {
            int i = IndexOf(kind);
            if (i < 0 || !(seconds > 0d)) return;
            _left[i] = Math.Min(4d * 3600d, _left[i] + seconds);
            Apply();
            if (Changed != null) Changed(kind);
        }

        internal void Tick(float dt)
        {
            for (int i = 0; i < _left.Length; i++)
            {
                if (_left[i] <= 0d) continue;
                _left[i] -= dt;
                if (_left[i] > 0d) continue;
                _left[i] = 0d;
                Apply();
                if (Changed != null) Changed(Kinds[i]);
            }
        }

        private void Apply()
        {
            _game.Multipliers.Set(BonusKind.Money, "boost", IsActive(RewardKind.MoneyBoost) ? 2d : 1d);
            _game.Multipliers.Set(BonusKind.Experience, "boost", IsActive(RewardKind.ExperienceBoost) ? 2d : 1d);
        }

        public JsonNode Save()
        {
            JsonNode n = JsonNode.Object();
            for (int i = 0; i < Kinds.Length; i++) if (_left[i] > 0d) n.Set(Kinds[i].ToString(), Math.Round(_left[i], 1));
            return n;
        }

        internal void Load(JsonNode n)
        {
            for (int i = 0; i < Kinds.Length; i++) _left[i] = Math.Max(0d, Math.Min(4d * 3600d, n[Kinds[i].ToString()].AsDouble()));
            Apply();
        }
    }
}
