using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Коллекция покупателей: звёзды за визиты и постоянная прибавка к прибыли за полный набор одной редкости.</summary>
    public sealed class CollectionManager
    {
        private readonly GameSimulation _game;

        /// <summary>Карточка покупателя получила звезду: номер звезды и кристаллы.</summary>
        public event Action<CustomerDefinition, int, int> StarEarned;
        /// <summary>Собран полный набор редкости.</summary>
        public event Action<Rarity> SetCompleted;

        public CollectionManager(GameSimulation game)
        {
            _game = game;
        }

        public int Stars(CustomerDefinition c) { return StarsFor(_game.Stats.Visits(c.id)); }

        private int StarsFor(long visits)
        {
            int[] need = _game.Config.collections.visitStars;
            int stars = 0;
            for (int i = 0; i < need.Length; i++) if (visits >= need[i]) stars = i + 1;
            return stars;
        }

        /// <summary>Сколько визитов нужно до следующей звезды; 0 — собраны все.</summary>
        public int NextGoal(CustomerDefinition c)
        {
            foreach (int need in _game.Config.collections.visitStars) if (_game.Stats.Visits(c.id) < need) return need;
            return 0;
        }

        public int MetCount
        {
            get
            {
                int n = 0;
                foreach (CustomerDefinition c in _game.Database.customers) if (_game.Stats.Visits(c.id) > 0) n++;
                return n;
            }
        }

        public bool IsSetComplete(Rarity rarity)
        {
            bool any = false;
            foreach (CustomerDefinition c in _game.Database.customers)
            {
                if (c.rarity != rarity) continue;
                any = true;
                if (_game.Stats.Visits(c.id) == 0) return false;
            }
            return any;
        }

        public int SetsComplete
        {
            get
            {
                int n = 0;
                for (Rarity r = Rarity.Common; r <= Rarity.Secret; r++) if (IsSetComplete(r)) n++;
                return n;
            }
        }

        internal void OnVisit(CustomerDefinition c)
        {
            long visits = _game.Stats.Visits(c.id);
            int star = StarsFor(visits);
            if (star == StarsFor(visits - 1)) return;
            int crystals = _game.Config.collections.visitCrystals[star - 1];
            if (_game.Rewards.TryRegister("visit_" + c.id + "_" + star)) _game.Wallet.AddCrystals(crystals);
            if (star > 1 && StarEarned != null) StarEarned(c, star, crystals);
            if (visits != 1) return;
            int before = _sets;
            Apply();
            if (_sets > before && SetCompleted != null) SetCompleted(c.rarity);
        }

        private int _sets;

        internal void Apply()
        {
            _sets = SetsComplete;
            _game.Multipliers.Set(BonusKind.Money, "collection", 1d + _game.Config.collections.setProfit * _sets);
        }
    }
}
