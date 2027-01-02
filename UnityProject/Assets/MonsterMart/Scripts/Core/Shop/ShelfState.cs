using System;

namespace MonsterMart.Core
{
    /// <summary>
    /// Полка: какой товар лежит, сколько и кто сейчас у неё стоит. Уровень витрины принадлежит товару,
    /// а внешний вид полки не ухудшается, когда на неё ставят новый товар.
    /// </summary>
    public sealed class ShelfState
    {
        private readonly GameSimulation _game;
        private readonly CustomerAI[] _spots;

        public readonly int Index;
        public ShelfPlace Place;
        /// <summary>Полку переставил игрок: при перестройке зала она остаётся на своём месте.</summary>
        public bool Moved;
        /// <summary>Сколько штук сюда уже несут сотрудники.</summary>
        public int Incoming;

        public bool Built;
        public ProductStock Product;
        public int Stock;
        /// <summary>Лучшая визуальная ступень, которой достигала эта полка.</summary>
        public int BestTier;

        public ShelfState(GameSimulation game, int index, ShelfPlace place)
        {
            _game = game;
            Index = index;
            Place = place;
            _spots = new CustomerAI[place.Spots.Length];
        }

        public int Level { get { return Product != null ? Product.Level : 1; } }

        public int Capacity
        {
            get
            {
                int baseCapacity = Product != null ? Product.Def.shelfCapacity : 12;
                return baseCapacity + _game.Config.shelves.capacityPerLevel * (Level - 1);
            }
        }

        public int Missing { get { return Math.Max(0, Capacity - Stock); } }

        /// <summary>Сколько покупателей стоит у полки.</summary>
        public int Waiting
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _spots.Length; i++) if (_spots[i] != null) n++;
                return n;
            }
        }
        /// <summary>Визуальная ступень: 0 — старая деревянная, 1 — металлическая, 2 — неоновая, 3 — золотая.</summary>
        public int VisualTier { get { return Math.Max(BestTier, TierAt(Level)); } }

        public int TierAt(int level)
        {
            int tier = 0;
            int[] tiers = _game.Config.shelves.visualTiers;
            for (int i = 0; i < tiers.Length; i++) if (level >= tiers[i]) tier = i + 1;
            return tier;
        }

        public BigNumber Price
        {
            get { return Product == null ? BigNumber.Zero : _game.Economy.ShelfPrice(Product, Level); }
        }

        /// <summary>Занять свободное место у полки; -1, если все места заняты.</summary>
        public int ReserveSpot(CustomerAI customer)
        {
            int free = -1;
            for (int i = 0; i < _spots.Length; i++)
            {
                if (_spots[i] == customer) return i;
                if (_spots[i] == null && free < 0) free = i;
            }

            if (free >= 0) _spots[free] = customer;
            return free;
        }

        public void ReleaseSpot(CustomerAI customer)
        {
            for (int i = 0; i < _spots.Length; i++) if (_spots[i] == customer) _spots[i] = null;
        }

        public bool HasFreeSpot
        {
            get
            {
                for (int i = 0; i < _spots.Length; i++) if (_spots[i] == null) return true;
                return false;
            }
        }

        /// <summary>Есть ли у полки покупатель, который ждёт товар.</summary>
        public bool HasWaitingCustomer
        {
            get
            {
                for (int i = 0; i < _spots.Length; i++)
                    if (_spots[i] != null && _spots[i].State == CustomerState.Browsing && Stock == 0) return true;
                return false;
            }
        }
    }
}
