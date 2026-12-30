using System;
using System.Collections.Generic;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    public class EconomyTests
    {
        [Test]
        public void Database_IsValid()
        {
            Assert.IsEmpty(GameDatabase.CreateDefault().Validate());
        }

        [Test]
        public void StageOne_HasRequiredContent()
        {
            GameDatabase db = GameDatabase.CreateDefault();
            Assert.GreaterOrEqual(db.products.Count, 5);
            Assert.GreaterOrEqual(db.customers.Count, 5);
            Assert.GreaterOrEqual(db.config.shelves.slots.Count, 3);
            Assert.GreaterOrEqual(db.employees.Count, 1);
            Assert.AreEqual(10, db.config.start.coins);
        }

        [Test]
        public void Wallet_NeverGoesNegative_AndSpendsAtomically()
        {
            var w = new CurrencyManager();
            w.AddCoins(100);
            Assert.IsFalse(w.TrySpendCoins(101));
            Assert.AreEqual(100, w.Coins.ToDouble());
            Assert.IsFalse(w.TrySpendCoins(-5));
            w.AddCoins(-50);
            w.AddCoins(double.NaN);
            Assert.AreEqual(100, w.Coins.ToDouble());
            Assert.IsTrue(w.TrySpendCoins(100));
            Assert.IsTrue(w.Coins.IsZero);
        }

        [Test]
        public void Crystals_FreeAreSpentBeforePaid_AndCannotOverflow()
        {
            var w = new CurrencyManager();
            w.AddCrystals(10);
            w.AddCrystals(100, true);
            Assert.IsTrue(w.TrySpendCrystals(30));
            Assert.AreEqual(80, w.CrystalsPaid);
            Assert.AreEqual(80, w.Crystals);
            Assert.IsFalse(w.TrySpendCrystals(81));
            w.AddCrystals(long.MaxValue);
            w.AddCrystals(long.MaxValue);
            Assert.AreEqual(CurrencyManager.MaxCrystals, w.Crystals);
        }

        [Test]
        public void Multipliers_StackExactlyAsDesigned()
        {
            var m = new MultiplierManager();
            m.Set(BonusKind.Money, "vip", 1.5);
            m.Set(BonusKind.Experience, "vip", 1.5);
            Assert.AreEqual(1.5, m.Total(BonusKind.Money));
            m.Set(BonusKind.Money, "double_money", 2);
            m.Set(BonusKind.Money, "double_money", 2);
            Assert.AreEqual(3, m.Total(BonusKind.Money));
            Assert.AreEqual(1.5, m.Total(BonusKind.Experience));
            m.Set(BonusKind.Experience, "double_xp", 2);
            Assert.AreEqual(3, m.Total(BonusKind.Experience));
            m.Set(BonusKind.Money, "ad", 2);
            Assert.AreEqual(6, m.Total(BonusKind.Money));
            m.Remove(BonusKind.Money, "ad");
            Assert.AreEqual(3, m.Total(BonusKind.Money));
        }

        [Test]
        public void UpgradeCost_FollowsFormula()
        {
            GameSimulation g = TestKit.NewGame();
            for (int level = 0; level < 40; level++)
                Assert.AreEqual(Math.Round(50 * Math.Pow(1.18, level), MidpointRounding.AwayFromZero), g.Upgrades.CostAt(50, level).ToDouble(), 1e-6);
        }

        [Test]
        public void BulkPurchase_CostsTheSameAsOneByOne()
        {
            GameSimulation a = TestKit.NewGame(), b = TestKit.NewGame();
            a.Wallet.AddCoins(1e6);
            b.Wallet.AddCoins(1e6);
            UpgradeDefinition def = a.Database.Upgrade("checkout");
            Assert.IsTrue(a.Upgrades.TryPurchase(def, BuyMode.Ten));
            for (int i = 0; i < 10; i++) Assert.IsTrue(b.Upgrades.TryPurchase(b.Database.Upgrade("checkout"), BuyMode.One));
            Assert.AreEqual(b.Wallet.Coins.ToDouble(), a.Wallet.Coins.ToDouble(), 1e-6);
            Assert.AreEqual(10, a.Upgrades.Level("checkout"));
        }

        [Test]
        public void MaxPurchase_SpendsAsMuchAsPossible_ButNotMore()
        {
            GameSimulation g = TestKit.NewGame();
            g.Wallet.AddCoins(5000);
            UpgradeDefinition def = g.Database.Upgrade("tap_power");
            Assert.IsTrue(g.Upgrades.TryPurchase(def, BuyMode.Max));
            Assert.IsFalse(g.Wallet.Coins.IsNegative);
            Assert.IsFalse(g.Upgrades.Quote(def, BuyMode.One).Affordable);
        }

        [Test]
        public void Upgrades_StopAtMaxLevel()
        {
            GameSimulation g = TestKit.NewGame();
            g.Wallet.AddCoins(1e30);
            UpgradeDefinition def = g.Database.Upgrade("checkout");
            g.Upgrades.TryPurchase(def, BuyMode.Max);
            Assert.AreEqual(def.maxLevel, g.Upgrades.Level("checkout"));
            Assert.IsTrue(g.Upgrades.Quote(def, BuyMode.One).MaxedOut);
            Assert.IsFalse(g.Upgrades.TryPurchase(def, BuyMode.One));
        }

        [Test]
        public void Demand_FallsWithPrice()
        {
            GameSimulation g = TestKit.NewGame();
            double previous = double.MaxValue;
            for (double p = 0.5; p <= 2.001; p += 0.1)
            {
                double d = g.Economy.DemandFactor(p);
                Assert.Less(d, previous);
                previous = d;
            }
            Assert.AreEqual(1, g.Economy.DemandFactor(1), 1e-9);
        }

        [Test]
        public void PriceFactor_IsClampedAndSnapped()
        {
            GameSimulation g = TestKit.NewGame();
            ProductStock p = g.Inventory.Products[0];
            g.Inventory.SetPriceFactor(p, 99);
            Assert.AreEqual(2, p.PriceFactor);
            g.Inventory.SetPriceFactor(p, 0);
            Assert.AreEqual(0.5, p.PriceFactor);
            g.Inventory.SetPriceFactor(p, 1.07);
            Assert.AreEqual(1.05, p.PriceFactor, 1e-9);
        }

        [Test]
        public void Orders_RespectMoneySpaceAndUnlocks()
        {
            GameSimulation g = TestKit.NewGame();
            ProductStock brains = g.Inventory.Products[0], soda = g.Inventory.Products[1];
            Assert.AreEqual(OrderResult.NoMoney, g.Inventory.TryOrder(brains, 10));
            Assert.AreEqual(OrderResult.NotUnlocked, g.Inventory.TryOrder(soda, 1));
            g.Wallet.AddCoins(1e6);
            Assert.AreEqual(OrderResult.NoSpace, g.Inventory.TryOrder(brains, 41));
            BigNumber before = g.Wallet.Coins;
            Assert.AreEqual(OrderResult.Ok, g.Inventory.TryOrder(brains, 40));
            Assert.AreEqual(400, (before - g.Wallet.Coins).ToDouble(), 1e-6);
            Assert.AreEqual(20, brains.Stored);
            g.Customers.AutoSpawn = false;
            TestKit.Run(g, 5f);
            Assert.AreEqual(60, brains.Stored);
            Assert.AreEqual(0, g.Inventory.FreeSpace);
        }

        [Test]
        public void Bankruptcy_IsImpossible()
        {
            GameSimulation g = TestKit.NewGame();
            g.Inventory.Products[0].Stored = 0;
            g.Wallet.TrySpendCoins(g.Wallet.Coins);
            bool emergency = false;
            g.Inventory.Ordered += o => emergency |= o.Emergency;
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Inventory.Products[0].Stored > 0, 60f), "Байт должен принести бесплатную коробку");
            Assert.IsTrue(emergency);
            Assert.IsTrue(g.Wallet.Coins.IsZero);
        }

        [Test]
        public void ExperienceFormula_And_LevelUps()
        {
            var cfg = new ProgressConfig();
            Assert.AreEqual(80, ExperienceManager.RequiredXp(cfg, 1));
            Assert.AreEqual(Math.Round(80 * Math.Pow(10, 1.35), MidpointRounding.AwayFromZero), ExperienceManager.RequiredXp(cfg, 10));

            GameSimulation g = TestKit.NewGame();
            var levels = new List<int>();
            g.Experience.LevelUp += r => levels.Add(r.Level);
            g.Experience.Add(79, "test");
            Assert.AreEqual(1, g.Experience.Level);
            g.Experience.Add(1, "test");
            Assert.AreEqual(2, g.Experience.Level);
            g.Experience.Add(1e12, "test");
            Assert.AreEqual(500, g.Experience.Level);
            Assert.AreEqual(499, levels.Count);
            g.Experience.Add(1e12, "test");
            Assert.AreEqual(500, g.Experience.Level);
        }

        [Test]
        public void LevelRewards_AreGrantedOnce()
        {
            GameSimulation g = TestKit.NewGame();
            g.Experience.Add(80, "test");
            long crystals = g.Wallet.Crystals;
            Assert.Greater(crystals, 0);
            // Загрузка старого уровня при сохранённом журнале наград не даёт получить их второй раз.
            g.Experience.Load(JsonNode.Object().Set("level", 1).Set("xp", 0));
            g.Experience.Add(80, "test");
            Assert.AreEqual(2, g.Experience.Level);
            Assert.AreEqual(crystals, g.Wallet.Crystals);
        }

        [Test]
        public void Ranks_ChangeOnSchedule()
        {
            List<RankDefinition> ranks = GameDatabase.CreateDefault().ranks;
            Assert.AreEqual("novice", ExperienceManager.RankFor(ranks, 1).id);
            Assert.AreEqual("novice", ExperienceManager.RankFor(ranks, 4).id);
            Assert.AreEqual("seller", ExperienceManager.RankFor(ranks, 5).id);
            Assert.AreEqual("nova_god", ExperienceManager.RankFor(ranks, 500).id);
        }
    }

    public class ComboTests
    {
        private static GameSimulation Serving()
        {
            GameSimulation g = TestKit.NewGame();
            g.Customers.AutoSpawn = false;
            TestKit.KeepStocked(g);
            CustomerAI c = g.Customers.Spawn(g.Database.Customer("zombie"), true);
            c.AddWish(g.Inventory.Products[0], 1);
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Checkout.Current != null, 40f));
            // Огромная корзина, чтобы касса не опустела во время проверки комбо.
            for (int i = 0; i < 500; i++) c.Basket.Add(new BasketItem { Product = g.Inventory.Products[0], Price = 25, Cost = 10 });
            return g;
        }

        [Test]
        public void Steps_MatchDesign()
        {
            GameSimulation g = Serving();
            var expected = new Dictionary<int, double> { { 4, 1 }, { 5, 1.2 }, { 10, 1.5 }, { 20, 2 }, { 30, 3 }, { 50, 5 }, { 99, 5 } };
            for (int i = 1; i <= 99; i++)
            {
                Assert.IsTrue(g.Checkouts.Tap());
                double m;
                if (expected.TryGetValue(i, out m)) Assert.AreEqual(m, g.Combo.Multiplier, 1e-9, "действий: " + i);
            }
            Assert.IsFalse(g.Combo.TurboActive);
            g.Checkouts.Tap();
            Assert.IsTrue(g.Combo.TurboActive);
            Assert.AreEqual(15f, g.Combo.TurboLeft, 1e-3);
            Assert.AreEqual(1, g.Stats.TurboCount);
        }

        [Test]
        public void Turbo_LastsFifteenSeconds_AndBoostsProfit()
        {
            GameSimulation g = Serving();
            g.Combo.StartTurbo();
            Assert.AreEqual(2, g.Economy.SaleMultiplier(false), 1e-9);
            TestKit.Run(g, 14.5f);
            Assert.IsTrue(g.Combo.TurboActive);
            TestKit.Run(g, 1f);
            Assert.IsFalse(g.Combo.TurboActive);
            Assert.AreEqual(1, g.Economy.SaleMultiplier(false), 1e-9);
        }

        [Test]
        public void Combo_FallsStepByStep_WhenPlayerStops()
        {
            GameSimulation g = Serving();
            var drops = new List<int>();
            g.Combo.ComboDropped += drops.Add;
            for (int i = 0; i < 37; i++) g.Checkouts.Tap();
            TestKit.Run(g, 12f);
            CollectionAssert.AreEqual(new[] { 30, 20, 10, 5, 0 }, drops);
            Assert.AreEqual(1, g.Combo.Multiplier);
        }

        [Test]
        public void Combo_IsKeptLonger_WhenQueueIsEmpty()
        {
            GameSimulation g = Serving();
            for (int i = 0; i < 6; i++) g.Checkouts.Tap();
            g.Checkout.Current.Basket.RemoveRange(g.Checkout.ItemsScanned + 1, g.Checkout.Current.Basket.Count - g.Checkout.ItemsScanned - 1);
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Checkout.Current == null, 5f, x => x.Checkouts.Tap()));
            int kept = g.Combo.Actions;
            Assert.Greater(kept, 5);
            TestKit.Run(g, 3.5f);
            Assert.AreEqual(kept, g.Combo.Actions, "Пустая очередь не должна сразу отнимать комбо");
        }

        [Test]
        public void TurboCharge_SurvivesComboDrop_ButLeaksWhenIdle()
        {
            GameSimulation g = Serving();
            for (int i = 0; i < 60; i++) g.Checkouts.Tap();
            TestKit.Run(g, 14f);
            Assert.AreEqual(0, g.Combo.Actions);
            float charge = g.Combo.Charge;
            Assert.Less(charge, 60f);
            Assert.Greater(charge, 50f);
            int needed = (int)System.Math.Ceiling(100 - charge);
            for (int i = 0; i < needed - 1; i++) g.Checkouts.Tap();
            Assert.IsFalse(g.Combo.TurboActive);
            g.Checkouts.Tap();
            Assert.IsTrue(g.Combo.TurboActive);
            Assert.AreEqual(0f, g.Combo.Charge);
        }

        [Test]
        public void TapWithoutCustomer_DoesNothing()
        {
            GameSimulation g = TestKit.NewGame();
            Assert.IsFalse(g.Checkouts.Tap());
            Assert.AreEqual(0, g.Combo.Actions);
            Assert.AreEqual(10, g.Wallet.Coins.ToDouble());
        }
    }
}
