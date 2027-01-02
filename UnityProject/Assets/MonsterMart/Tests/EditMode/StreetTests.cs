using System.Collections.Generic;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    /// <summary>То, что оживляет первые минуты: звонок у кассы, счастливая продажа, автобус, чаевые водителей и первый визит великана.</summary>
    public sealed class StreetTests
    {
        // ---------- звонок ----------

        [Test]
        public void Bell_HurriesCustomers_OnlyWhenNobodyIsAtTheRegister()
        {
            GameSimulation g = TestKit.NewGame();
            TestKit.KeepStocked(g);
            int rang = 0;
            g.Checkouts.Rang += s => rang++;
            Assert.IsFalse(g.Checkouts.Tap(), "Покупателей ещё нет");
            Assert.AreEqual(1, rang);
            Assert.IsTrue(g.Customers.Hurrying);
            TestKit.Run(g, g.Config.clicker.bellSeconds + 0.1f);
            Assert.IsFalse(g.Customers.Hurrying, "Без новых звонков спешка проходит");

            Assert.IsTrue(TestKit.RunUntil(g, x => x.Checkouts.HasWork, 60f));
            rang = 0;
            Assert.IsTrue(g.Checkouts.Tap());
            Assert.AreEqual(0, rang, "Когда покупатель у кассы, нажатие пробивает товар, а не звонит");
        }

        [Test]
        public void Bell_BringsMoreCustomers_ButNotMoreThanTheShopHolds()
        {
            int quiet = 0, ringing = 0;
            for (ulong seed = 1; seed <= 4; seed++)
            {
                quiet += Arrivals(seed, false);
                ringing += Arrivals(seed, true);
            }
            Assert.Greater(ringing, quiet * 1.5, "Звонок должен заметно ускорять приход");
        }

        private static int Arrivals(ulong seed, bool ring)
        {
            GameSimulation g = TestKit.NewGame(false, seed);
            g.Events.Auto = false;
            int n = 0;
            g.Customers.Spawned += c => n++;
            TestKit.Run(g, 30f, 0.05f, x =>
            {
                if (ring) x.Customers.Hurry();
                Assert.LessOrEqual(x.Customers.Active.Count, x.Customers.MaxCustomers);
            });
            return n;
        }

        // ---------- счастливая продажа ----------

        private static List<SaleInfo> SellByHand(GameSimulation g, int count)
        {
            var sales = new List<SaleInfo>();
            g.Checkouts.ItemSold += s => { if (s.Manual) sales.Add(s); };
            TestKit.RunUntil(g, x => sales.Count >= count, 3000f, x =>
            {
                TestKit.KeepStocked(x);
                if (x.Checkouts.HasWork) x.Checkouts.Tap();
            });
            Assert.GreaterOrEqual(sales.Count, count);
            return sales;
        }

        [Test]
        public void LuckySale_FirstComesSoon_AndPaysTenTimesMore([Values(1UL, 2UL, 3UL)] ulong seed)
        {
            GameSimulation g = TestKit.NewGame(false, seed);
            g.Events.Auto = false;
            ClickerConfig cfg = g.Config.clicker;
            g.Checkouts.ItemSold += s =>
                Assert.AreEqual(g.Economy.SaleMultiplier(s.Manual) * s.Customer.PayFactor * (s.Lucky ? cfg.luckyProfit : 1d), s.Multiplier, 1e-9);
            List<SaleInfo> sales = SellByHand(g, cfg.luckyFirst);
            Assert.GreaterOrEqual(sales.FindIndex(s => s.Lucky), 0, "Первая счастливая продажа случается не позже " + cfg.luckyFirst + "-й");
            Assert.Greater(g.Stats.Value(Metric.Lucky), 0d);
        }

        [Test]
        public void LuckySale_IsNeitherConstantNorForgotten()
        {
            GameSimulation g = TestKit.NewGame(false, 9);
            g.Events.Auto = false;
            List<SaleInfo> sales = SellByHand(g, 1200);
            int lucky = 0, gap = 0, longest = 0;
            foreach (SaleInfo s in sales)
            {
                gap++;
                if (gap > longest) longest = gap;
                if (!s.Lucky) continue;
                lucky++;
                gap = 0;
            }
            Assert.LessOrEqual(longest, g.Config.clicker.luckyPity);
            Assert.Greater(lucky, sales.Count * 0.02);
            Assert.Less(lucky, sales.Count * 0.06);
        }

        [Test]
        public void LuckySale_NeverForCashiersOrTutorial()
        {
            GameSimulation g = TestKit.NewGame(true);
            g.Tutorial.CompleteIntro();
            for (int i = 0; i < 200; i++) Assert.IsFalse(g.Checkouts.RollLucky());
            g = TestKit.BigShop(3, true);
            g.Checkouts.ItemSold += s => Assert.IsFalse(s.Lucky, "Кассиры продают по обычной цене");
            TestKit.Run(g, 120f, 0.05f, TestKit.KeepStocked);
            Assert.Greater(g.Stats.ItemsSold, 10);
        }

        // ---------- автобус ----------

        [Test]
        public void Bus_BringsExactlyItsSeats_AndEverybodyEntersTheShop()
        {
            GameSimulation g = TestKit.NewGame(false, 4);
            g.Events.Auto = false;
            g.Customers.AutoSpawn = false;
            int promised = 0;
            var guests = new List<CustomerAI>();
            g.Street.BusComing += n => promised = n;
            g.Street.SteppedOut += guests.Add;
            Assert.IsTrue(g.Street.Call());
            Assert.IsFalse(g.Street.Call(), "Второй автобус ждёт, пока уедет первый");
            Assert.AreEqual(BusPhase.Coming, g.Street.Phase);
            TestKit.KeepStocked(g);
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Street.Phase == BusPhase.Away, 40f, TestKit.KeepStocked));
            Assert.AreEqual(g.Street.Seats, promised);
            Assert.AreEqual(promised, guests.Count);
            TestKit.Run(g, 6f, 0.05f, TestKit.KeepStocked);
            foreach (CustomerAI c in guests) Assert.AreNotEqual(CustomerState.Approaching, c.State, c.Def.id + " не дошёл до магазина");
            Assert.AreEqual(0, guests.FindAll(c => c.Rescues > 0).Count);
        }

        [Test]
        public void Bus_ComesByItself_ButNotDuringTutorialOrGiant()
        {
            GameSimulation g = TestKit.NewGame(true);
            TestKit.Run(g, g.Config.street.busMax + 5f);
            Assert.AreEqual(BusPhase.Away, g.Street.Phase, "Во время обучения автобуса нет");
            g.Tutorial.Skip();
            int buses = 0;
            g.Street.BusComing += n => buses++;
            g.Events.Auto = false;
            TestKit.Run(g, g.Config.street.firstBus + 30f);
            Assert.AreEqual(1, buses);

            g.Events.StartGiant(g.Database.Customer("zombie"), false);
            Assert.IsFalse(g.Street.CanCome);
        }

        [Test]
        public void Bus_BigShopGetsMoreGuests()
        {
            Assert.Greater(TestKit.BigShop(40, false).Street.Seats, TestKit.NewGame().Street.Seats);
            Assert.AreEqual(new StreetConfig().seatsMax, TestKit.BigShop(100, false).Street.Seats);
        }

        [Test]
        public void DriverTip_FallsOnTheStreet_AndHasAPause()
        {
            GameSimulation g = TestKit.NewGame();
            Assert.IsTrue(g.Street.Honk(1f));
            Assert.AreEqual(1, g.FloorCoins.Coins.Count);
            Assert.IsFalse(g.Street.Honk(1f), "Сигналить без остановки бесполезно");
            TestKit.Run(g, g.Config.street.tipPause + 0.2f);
            Assert.IsTrue(g.Street.Honk(-100f));
            Assert.GreaterOrEqual(g.FloorCoins.Coins[g.FloorCoins.Coins.Count - 1].Position.z, -7f, "Монетка падает там, где её видно");
        }

        // ---------- первый визит великана ----------

        [Test]
        public void GiantTeaser_ComesOnce_TakesNothing_AndIsRemembered()
        {
            GameSimulation g = TestKit.NewGame(false, 6);
            TestKit.KeepStocked(g);
            Assert.IsFalse(g.Events.StartTeaser(), "Сразу после открытия ещё рано");
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Events.TeaserReady, 60f));
            var told = new List<bool>();
            g.Events.Teased += told.Add;
            BigNumber earned = g.Stats.TotalEarned;
            g.Customers.AutoSpawn = false;
            Assert.IsTrue(g.Events.StartTeaser());
            Assert.IsNotNull(g.Events.Giant);
            Assert.AreEqual(0, g.Events.Active.Count, "Это ещё не событие");
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Events.Giant == null, 20f));
            CollectionAssert.AreEqual(new[] { true, false }, told);
            Assert.AreEqual(0d, g.Stats.Value(Metric.Giants));
            Assert.IsFalse(g.Events.Seen(EventManager.GiantId), "Настоящий визит ещё впереди");

            JsonNode save;
            Assert.IsTrue(JsonNode.TryParse(g.Save().ToString(), out save));
            GameSimulation again = TestKit.NewGame(false, 7);
            again.Load(save);
            TestKit.Run(again, 90f);
            Assert.IsFalse(again.Events.TeaserReady, "Второй раз великан не заглядывает просто так");
        }

        [Test]
        public void GiantTeaser_IsNotForBigShops()
        {
            GameSimulation g = TestKit.BigShop(4, false);
            g.Events.Auto = true;
            bool ready = false;
            TestKit.Run(g, 60f, 0.05f, x => ready |= x.Events.TeaserReady);
            Assert.IsFalse(ready, "С четвёртого уровня приходит настоящий великан");
        }

        [Test]
        public void FirstEvent_IsAlwaysTheGoldenMinute([Values(1UL, 2UL, 3UL, 4UL)] ulong seed)
        {
            GameSimulation g = TestKit.NewGame(false, seed);
            g.Wallet.AddCoins(1e7);
            g.Building.UpgradeShop();
            string first = null;
            g.Events.Started += e => first = first ?? e.Id;
            TestKit.Run(g, g.Config.events.firstDelay + 40f, 0.05f, TestKit.KeepStocked);
            Assert.AreEqual(EventManager.GoldenMinute, first);
        }
    }
}
