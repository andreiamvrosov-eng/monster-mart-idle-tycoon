using System;

namespace MonsterMart.Core
{
    /// <summary>
    /// VIP STATUS: одна покупка навсегда, без ежемесячной оплаты. Даёт x1.5 дохода и опыта и только украшения.
    /// Прав администратора не даёт.
    /// </summary>
    public sealed class VIPManager
    {
        public const string Right = "vip";
        public const double MoneyBonus = 1.5d;
        public const double ExperienceBonus = 1.5d;

        private readonly PurchaseManager _purchases;
        private readonly MultiplierManager _multipliers;

        public event Action Activated;
        public VIPManager(PurchaseManager purchases, MultiplierManager multipliers)
        {
            _purchases = purchases;
            _multipliers = multipliers;
        }
        public bool IsActive { get; private set; }

        /// <summary>Сверить статус с покупками. Бонус записан под своим именем, поэтому дважды не применится.</summary>
        internal void Apply()
        {
            bool before = IsActive;
            IsActive = _purchases.Has(Right);
            _multipliers.Set(BonusKind.Money, Right, IsActive ? MoneyBonus : 1d);
            _multipliers.Set(BonusKind.Experience, Right, IsActive ? ExperienceBonus : 1d);
            if (IsActive && !before && Activated != null) Activated();
        }
    }
}
