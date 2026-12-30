using System;
using System.Collections.Generic;

namespace MonsterMart.Core
{
    /// <summary>Способности покупателей, которые срабатывают при входе и после оплаты.</summary>
    internal static class CustomerAbilities
    {
        public static void OnEntered(GameSimulation game, CustomerAI c)
        {
            if (c.Def.ability != CustomerAbility.Friends || c.IsFriend || c.Scripted) return;
            int count = (int)Math.Round(c.Def.abilityPower);
            // Король слизней приводит слизней, остальные — случайных обычных друзей.
            CustomerDefinition friend = c.Def.id == "slime_king" ? game.Database.Customer("slime") : null;
            for (int i = 0; i < count && game.Customers.Active.Count < game.Customers.MaxCustomers + 4; i++)
            {
                CustomerAI f = friend != null ? game.Customers.Spawn(friend, false) : game.Customers.SpawnOf(Rarity.Common);
                if (f != null) f.IsFriend = true;
            }
        }

        /// <summary>Срабатывает после оплаты. Возвращает число подаренных кристаллов.</summary>
        public static int OnServed(GameSimulation game, CustomerAI c)
        {
            float power = c.Def.abilityPower;
            switch (c.Def.ability)
            {
                case CustomerAbility.CrystalSpark:
                    if (!game.Random.Chance(power)) return 0;
                    game.Wallet.AddCrystals(1);
                    return 1;
                case CustomerAbility.CrystalGift:
                    int gift = (int)Math.Round(power);
                    game.Wallet.AddCrystals(gift);
                    return gift;
                case CustomerAbility.TurboCharge:
                    game.Combo.AddCharge(power);
                    return 0;
                case CustomerAbility.ReputationGift:
                    game.Wallet.AddReputation((long)Math.Round(power));
                    return 0;
                case CustomerAbility.ExperienceGift:
                    game.Experience.Add(power, "guest");
                    return 0;
                case CustomerAbility.Sweeper:
                    game.Litter.CleanAll();
                    return 0;
                case CustomerAbility.CoinMagnet:
                    game.FloorCoins.CollectAll(1d + power);
                    return 0;
                case CustomerAbility.Refill:
                    Refill(game, (int)Math.Round(power));
                    return 0;
                case CustomerAbility.Absorb:
                    Absorb(game, c, power, int.MaxValue);
                    return 0;
                case CustomerAbility.EventCaller:
                    game.Events.StartRandomSoon();
                    return 0;
                default:
                    return 0;
            }
        }

        /// <summary>Подкладывает товар на самую пустую полку.</summary>
        private static void Refill(GameSimulation game, int units)
        {
            ShelfState target = null;
            foreach (ShelfState s in game.Building.Shelves)
                if (s.Built && s.Product != null && s.Missing > 0 && (target == null || s.Missing > target.Missing)) target = s;
            if (target == null) return;
            game.Building.PutOnShelf(target, Math.Min(units, target.Missing), false);
        }

        /// <summary>Забирает всё с самой полной полки и платит за это втридорога.</summary>
        internal static void Absorb(GameSimulation game, CustomerAI c, double factor, int limit)
        {
            ShelfState target = null;
            foreach (ShelfState s in game.Building.Shelves)
                if (s.Built && s.Product != null && s.Stock > 0 && (target == null || s.Price * s.Stock > target.Price * target.Stock)) target = s;
            if (target == null) return;
            int units = Math.Min(limit, target.Stock);
            BigNumber income = (target.Price * units * factor * game.Multipliers.Total(BonusKind.Money)).Round();
            BigNumber cost = BigNumber.FromDouble(target.Product.Def.purchasePrice) * units;
            target.Stock -= units;
            target.Product.SoldTotal += units;
            target.Product.RevenueTotal += income;
            game.Stats.ItemsSold += units;
            game.Stats.Count(Metric.Sold, units);
            game.Economy.Earn(income, income - cost, false);
            c.Paid += income;
            game.Customers.NotifyAbsorbed(c, target, units, income);
        }
    }
}
