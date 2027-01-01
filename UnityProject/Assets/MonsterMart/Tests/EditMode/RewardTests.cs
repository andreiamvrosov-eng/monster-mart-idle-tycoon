using System;
using System.Collections.Generic;
using System.Linq;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    /// <summary>Задания, достижения, коллекции, дорога уровней, ежедневные подарки, офлайн-заработок, перерождение, сезоны и секреты.</summary>
    public class RewardTests
    {
        /// <summary>Часы, которыми управляет проверка.</summary>
        private sealed class Clock
        {
            public double Local = 1.8e9, Steady = 1000d;

            public Clock(GameSimulation g)
            {
                g.Clock.LocalSource = () => Local;
                g.Clock.SteadySource = () => Steady;
            }

            public void Pass(double seconds) { Local += seconds; Steady += seconds; }
        }

        // ---------- задания ----------

        [Test]
        public void Quests_CountPayOnceAndRefreshNextDay()
        {
            GameSimulation g = TestKit.BigShop(12, false);
            var clock = new Clock(g);
            TestKit.Run(g, 0.2f);
            Assert.AreEqual(3, g.Quests.Daily.Count);
            Assert.Greater(g.Quests.Weekly.Count, 0);
            ActiveQuest q = g.Quests.Daily[0];
            Assert.IsFalse(g.Quests.Claim(q), "Невыполненное задание не оплачивается");
            g.Stats.Count(q.Def.metric, q.Target);
            Assert.IsTrue(q.Done);
            long crystals = g.Wallet.Crystals;
            Assert.IsTrue(g.Quests.Claim(q));
            Assert.Greater(g.Wallet.Crystals, crystals);
            Assert.IsFalse(g.Quests.Claim(q), "Награда только один раз");
            Assert.IsTrue(SaveTests.Reload(g).Quests.Daily.Any(x => x.Claimed), "Загрузка не возвращает награду");
            string old = string.Join(",", g.Quests.Daily.Select(x => x.Key));
            clock.Pass(GameClock.SecondsPerDay);
            TestKit.Run(g, 2f);
            Assert.AreNotEqual(old, string.Join(",", g.Quests.Daily.Select(x => x.Key)), "Новый день — новые задания");
            Assert.IsTrue(g.Quests.Daily.All(x => !x.Claimed));
        }

        [Test]
        public void QuestChest_NeedsAllQuests()
        {
            GameSimulation g = TestKit.BigShop(12, false);
            new Clock(g);
            TestKit.Run(g, 0.2f);
            Assert.IsFalse(g.Quests.ClaimChest(QuestPeriod.Daily));
            foreach (ActiveQuest q in g.Quests.Daily.ToArray())
            {
                g.Stats.Count(q.Def.metric, q.Target);
                g.Quests.Claim(q);
            }
            Assert.IsTrue(g.Quests.ChestReady(QuestPeriod.Daily));
            Assert.IsTrue(g.Quests.ClaimChest(QuestPeriod.Daily));
            Assert.IsFalse(g.Quests.ClaimChest(QuestPeriod.Daily));
        }

        [Test]
        public void Quests_AreAlwaysPossible([Values(1, 5, 20, 60, 100)] int level)
        {
            GameSimulation g = TestKit.BigShop(level, false);
            var clock = new Clock(g);
            for (int day = 0; day < 40; day++)
            {
                TestKit.Run(g, 0.2f);
                Assert.AreEqual(3, g.Quests.Daily.Select(q => q.Def.metric).Distinct().Count(), "Три разных задания");
                foreach (ActiveQuest q in g.Quests.Daily.Concat(g.Quests.Weekly)) Assert.Greater(q.Target, 0d, q.Def.metric);
                clock.Pass(GameClock.SecondsPerDay);
                TestKit.Run(g, 1.2f);
            }
        }

        // ---------- достижения и коллекции ----------

        [Test]
        public void Achievements_AtLeastHundred_PaidOnce()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            Assert.GreaterOrEqual(g.Database.achievements.Count, 100);
            Assert.AreEqual(g.Database.achievements.Count, g.Database.achievements.Select(a => a.Id).Distinct().Count());
            AchievementDefinition first = g.Database.achievements.First(a => a.metric == Metric.Sold);
            Assert.IsFalse(g.Achievements.Claim(first));
            g.Stats.Count(Metric.Sold, first.target);
            Assert.IsTrue(g.Achievements.IsDone(first));
            long crystals = g.Wallet.Crystals;
            Assert.IsTrue(g.Achievements.Claim(first));
            Assert.AreEqual(crystals + first.crystals, g.Wallet.Crystals);
            Assert.IsFalse(g.Achievements.Claim(first));
            GameSimulation copy = SaveTests.Reload(g);
            Assert.IsTrue(copy.Achievements.IsDone(first));
            Assert.IsFalse(copy.Achievements.Claim(first), "После загрузки награда не выдаётся снова");
        }

        [Test]
        public void EveryAchievement_CanBeReached()
        {
            GameSimulation g = TestKit.BigShop(1, false);
            foreach (string metric in g.Achievements.Metrics.ToArray())
            {
                double top = g.Database.achievements.Where(a => a.metric == metric).Max(a => a.target);
                g.Stats.Count(metric, top);
                g.Stats.Best(metric, top);
            }
            Assert.AreEqual(g.Database.achievements.Count, g.Achievements.DoneCount);
            Assert.Greater(g.Achievements.ClaimAll(), 0);
            Assert.AreEqual(0, g.Achievements.Ready);
        }

        [Test]
        public void Collection_StarsGiveCrystals()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            CustomerDefinition zombie = g.Database.Customer("zombie");
            int stars = 0;
            long crystals = g.Wallet.Crystals;
            g.Collections.StarEarned += (c, s, n) => { if (c == zombie) stars = Math.Max(stars, s); };
            for (int i = 0; i < 1000; i++)
            {
                g.Stats.AddVisit("zombie");
                g.Collections.OnVisit(zombie);
            }
            Assert.AreEqual(5, stars);
            Assert.AreEqual(5, g.Collections.Stars(zombie));
            Assert.Greater(g.Wallet.Crystals, crystals);
        }

        [Test]
        public void NewCustomers_AppearInTheCollection()
        {
            GameSimulation g = TestKit.BigShop(30, true, 12);
            g.Events.Auto = true;
            var met = new HashSet<string>();
            g.Customers.Discovered += (c, n) => Assert.IsTrue(met.Add(c.id), "Знакомство с " + c.id + " только один раз");
            TestKit.Run(g, 900f, 0.1f, TestKit.KeepStocked);
            Assert.GreaterOrEqual(g.Collections.MetCount, 15);
            Assert.AreEqual(met.Count, g.Collections.MetCount);
        }

        // ---------- дорога уровней ----------

        [Test]
        public void LevelRoad_PaysEveryStepOnce()
        {
            GameSimulation g = TestKit.BigShop(5, false);
            Assert.AreEqual(500, g.Database.config.progress.maxProfileLevel);
            RewardStep step = g.Database.levelRoad.First(s => s.number == 5);
            Assert.IsNull(g.LevelRoad.Claim(step), "Пятый уровень ещё не достигнут");
            g.Experience.Add(1e6, "test");
            Assert.GreaterOrEqual(g.Experience.Level, 5);
            Assert.IsNotNull(g.LevelRoad.Claim(step));
            Assert.IsNull(g.LevelRoad.Claim(step));
            Assert.Greater(g.LevelRoad.Ready, 0);
            Assert.IsNotNull(g.LevelRoad.ClaimAll());
            Assert.AreEqual(0, g.LevelRoad.Ready);
        }

        [Test]
        public void PlayerLevel_StopsAt500_AndRanksGrow()
        {
            GameSimulation g = TestKit.BigShop(1, false);
            for (int i = 0; i < 4000 && g.Experience.Level < 500; i++) g.Experience.Add(1e12, "test");
            Assert.AreEqual(500, g.Experience.Level);
            g.Experience.Add(1e12, "test");
            Assert.AreEqual(500, g.Experience.Level);
            Assert.AreEqual(g.Database.ranks.Count, g.Database.ranks.Select(r => r.id).Distinct().Count());
        }

        // ---------- ежедневный подарок ----------

        [Test]
        public void DailyGift_NeedsInternetAndFullDay()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            var clock = new Clock(g);
            Assert.IsTrue(g.Daily.NeedsInternet);
            Assert.IsNull(g.Daily.Claim(), "Без интернета подарок не выдаётся");
            g.Clock.SetServerTime(1.7e9);
            Assert.IsTrue(g.Daily.CanClaim);
            Assert.IsNotNull(g.Daily.Claim());
            Assert.IsNull(g.Daily.Claim());
            Assert.AreEqual(2, g.Daily.Next);
            Assert.AreEqual(GameClock.SecondsPerDay, g.Daily.SecondsLeft, 1d);

            clock.Local += 10d * GameClock.SecondsPerDay;
            Assert.IsFalse(g.Daily.CanClaim, "Перевод часов телефона не помогает");
            clock.Steady += GameClock.SecondsPerDay - 5d;
            Assert.IsFalse(g.Daily.CanClaim, "Ещё пять секунд");
            clock.Steady += 6d;
            Assert.IsTrue(g.Daily.CanClaim);
            Assert.IsNotNull(g.Daily.Claim());
            Assert.AreEqual(3, g.Daily.Next);
        }

        [Test]
        public void DailyGift_MissedDaysAreForgiven_AndCycleRepeats()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            var clock = new Clock(g);
            g.Clock.SetServerTime(1.7e9);
            g.Daily.Claim();
            clock.Pass(9d * GameClock.SecondsPerDay);
            Assert.AreEqual(2, g.Daily.Next, "Пропущенные дни не сбрасывают календарь");
            Assert.IsNotNull(g.Daily.Claim());
            for (int i = 0; i < 28; i++)
            {
                clock.Pass(GameClock.SecondsPerDay + 1d);
                Assert.IsNotNull(g.Daily.Claim(), "День " + (i + 3));
            }
            Assert.AreEqual(1, g.Daily.Next, "После тридцатого дня начинается новый круг");
            Assert.IsTrue(g.Cosmetics.Owns("byte_legend"), "Главная награда тридцатого дня");
            GameSimulation copy = SaveTests.Reload(g);
            copy.Clock.SetServerTime(1.7e9);
            Assert.IsFalse(copy.Daily.CanClaim, "Переустановка часов сервера назад не даёт второй подарок");
        }

        // ---------- офлайн-заработок ----------

        private static GameSimulation Earning(out Clock clock)
        {
            GameSimulation g = TestKit.BigShop(12, true, 5);
            clock = new Clock(g);
            TestKit.Run(g, 300f, 0.05f, TestKit.KeepStocked);
            Assert.IsTrue(g.Offline.Rate > BigNumber.Zero, "Магазин зарабатывает сам");
            return g;
        }

        private static GameSimulation ReturnAfter(GameSimulation g, Clock clock, double seconds)
        {
            var storage = new MemoryStorage();
            var manager = new SaveManager(storage, "release", () => new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc));
            Assert.IsTrue(manager.TrySave(g));
            var copy = new GameSimulation(GameDatabase.CreateDefault(), 9);
            clock.Pass(seconds);
            copy.Clock.LocalSource = () => clock.Local;
            copy.Clock.SteadySource = () => clock.Steady;
            Assert.AreEqual(LoadOutcome.Loaded, manager.Load(copy));
            return copy;
        }

        [Test]
        public void OfflineIncome_IsQuarterOfProfit_ForSixHours()
        {
            Clock clock;
            GameSimulation g = Earning(out clock);
            OfflineReport hour = g.Offline.Compute(3600d), six = g.Offline.Compute(21600d), month = g.Offline.Compute(30d * 86400d);
            double expected = (g.Economy.AutomatedPerSecond * 3600d * 0.25d * g.Offline.PermanentMultiplier).ToDouble();
            Assert.AreEqual(expected, hour.Profit.ToDouble(), expected * 0.001 + 1d);
            Assert.AreEqual(six.Profit, month.Profit, "Платим не больше чем за шесть часов");
            Assert.AreEqual(21600d, month.PaidSeconds);
            Assert.AreEqual(30d * 86400d, month.AbsentSeconds);
        }

        [Test]
        public void OfflineIncome_IsPaidOnce()
        {
            Clock clock;
            GameSimulation g = ReturnAfter(Earning(out clock), clock, 7200d);
            OfflineReport report = g.Offline.Pending;
            Assert.IsNotNull(report);
            Assert.AreEqual(7200d, report.AbsentSeconds, 5d);
            BigNumber coins = g.Wallet.Coins;
            GameSimulation again = ReturnAfter(g, clock, 1d);
            Assert.IsNotNull(again.Offline.Pending, "Закрыли окно — прибыль не пропала");
            Assert.AreEqual(report.Profit, again.Offline.Pending.Profit);
            Assert.AreEqual(report.Profit, again.Offline.Claim(false));
            Assert.AreEqual((coins + report.Profit).ToDouble(), again.Wallet.Coins.ToDouble(), 1d + coins.ToDouble() * 1e-9);
            Assert.AreEqual(BigNumber.Zero, again.Offline.Claim(false));
            Assert.IsNull(ReturnAfter(again, clock, 1d).Offline.Pending, "Второй раз не платим");
        }

        [Test]
        public void OfflineIncome_MinimizedGameCountsAsAbsence()
        {
            Clock clock;
            GameSimulation g = Earning(out clock);
            g.Save();
            clock.Pass(30d);
            Assert.IsFalse(g.Offline.Return(), "Полминуты — ещё не отсутствие");
            g.Save();
            clock.Pass(7200d);
            Assert.IsTrue(g.Offline.Return());
            Assert.AreEqual(7200d, g.Offline.Pending.PaidSeconds, 1d);
            BigNumber first = g.Offline.Pending.Profit;
            Assert.IsFalse(g.Offline.Return(), "За одно и то же время второй раз не платим");
            Assert.AreEqual(first, g.Offline.Pending.Profit);
            g.Save();
            clock.Pass(30d * 86400d);
            g.Offline.Return();
            Assert.AreEqual(21600d, g.Offline.Pending.PaidSeconds, 1d, "Вместе с незабранным доходом — не больше шести часов");
            Assert.IsTrue(g.Offline.Claim(false).IsPositive);
            Assert.AreEqual(BigNumber.Zero, g.Offline.Claim(false));
        }

        [Test]
        public void DailyGift_ReminderTimeIsKnownWithoutInternet()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            var clock = new Clock(g);
            g.Clock.SetServerTime(clock.Local);
            Assert.IsNotNull(g.Daily.Claim());
            g.Clock.ForgetServerTime();
            clock.Pass(3600d);
            Assert.IsTrue(g.Daily.NeedsInternet);
            Assert.AreEqual(GameClock.SecondsPerDay - 3600d, g.Daily.SecondsToNext, 5d);
        }

        [Test]
        public void OfflineIncome_ClockTricksDoNotHelp()
        {
            Clock clock;
            GameSimulation g = Earning(out clock);
            Assert.IsNull(ReturnAfter(g, clock, -86400d).Offline.Pending, "Часы перевели назад — платить не за что");
        }

        [Test]
        public void OfflineIncome_VipAndDoubleMoneyGiveTriple()
        {
            Clock clock;
            GameSimulation g = Earning(out clock);
            BigNumber usual = g.Offline.Compute(3600d).Profit;
            double own = g.Offline.PermanentMultiplier;
            g.Purchases.Deliver(g.Database.store.First(s => s.id == "vip_permanent"), "t1");
            Assert.AreEqual(own * 1.5d, g.Offline.PermanentMultiplier, 1e-9);
            g.Purchases.Deliver(g.Database.store.First(s => s.id == "double_money_permanent"), "t2");
            Assert.AreEqual(own * 3d, g.Offline.PermanentMultiplier, 1e-9);
            Assert.AreEqual(usual.ToDouble() * 3d, g.Offline.Compute(3600d).Profit.ToDouble(), usual.ToDouble() * 0.01);
        }

        // ---------- перерождение ----------

        [Test]
        public void Prestige_KeepsWhatIsPromised()
        {
            GameSimulation g = TestKit.BigShop(30, true, 5);
            Assert.IsFalse(g.Prestige.CanPerform, "Без заработка ядер нет");
            g.Economy.Earn(new BigNumber(1, 40), BigNumber.Zero, false);
            Assert.IsTrue(g.Prestige.CanPerform);
            long cores = g.Prestige.PotentialCores;
            Assert.Greater(cores, 0);
            g.Wallet.AddCrystals(77);
            g.Cosmetics.Unlock("byte_galaxy");
            g.Purchases.Deliver(g.Database.store.First(s => s.id == "vip_permanent"), "t1");
            g.Experience.Add(5000, "test");
            int level = g.Experience.Level;
            long crystals = g.Wallet.Crystals, met = g.Collections.MetCount;
            Assert.IsTrue(g.Prestige.Perform());
            Assert.AreEqual(1, g.Building.ShopLevel, "Магазин начинается заново");
            Assert.AreEqual(0, g.Employees.HiredCount);
            Assert.AreEqual(level, g.Experience.Level);
            Assert.AreEqual(crystals, g.Wallet.Crystals);
            Assert.AreEqual(met, g.Collections.MetCount);
            Assert.IsTrue(g.Cosmetics.Owns("byte_galaxy"));
            Assert.IsTrue(g.Purchases.Has("vip"));
            Assert.AreEqual(cores, g.Wallet.PrestigeCores);
            Assert.AreEqual(1, g.Prestige.Count);

            PrestigeUpgradeDefinition profit = g.Database.prestige.First(u => u.id == "profit");
            double before = g.Multipliers.Total(BonusKind.Money);
            Assert.IsTrue(g.Prestige.Buy(profit));
            Assert.AreEqual(before * 1.15d, g.Multipliers.Total(BonusKind.Money), 1e-9);
            Assert.AreEqual(1, SaveTests.Reload(g).Prestige.Level("profit"));
            TestKit.Run(g, 120f, 0.05f, x => { TestKit.KeepStocked(x); x.Checkouts.Tap(); });
            Assert.Greater(g.Stats.CustomersServed, 0, "После перерождения магазин снова торгует");
        }

        [Test]
        public void Prestige_CannotBeRepeatedForFree()
        {
            GameSimulation g = TestKit.BigShop(30, false, 5);
            g.Economy.Earn(new BigNumber(1, 40), BigNumber.Zero, false);
            Assert.IsTrue(g.Prestige.Perform());
            Assert.IsFalse(g.Prestige.CanPerform);
            Assert.IsFalse(g.Prestige.Perform());
        }

        // ---------- сезоны ----------

        [Test]
        public void Season_ChangesByDate_AndKeepsRewards()
        {
            GameSimulation g = TestKit.BigShop(5, false);
            var clock = new Clock(g);
            var seen = new HashSet<string>();
            for (int day = 0; day < 365; day += 5)
            {
                TestKit.Run(g, 0.2f);
                Assert.IsNotNull(g.Seasons.Current);
                Assert.Greater(g.Seasons.DaysLeft, 0);
                seen.Add(g.Seasons.Current.id);
                clock.Pass(5d * GameClock.SecondsPerDay);
                TestKit.Run(g, 1.2f);
            }
            Assert.AreEqual(7, seen.Count, "За год проходят все семь сезонов");
        }

        [Test]
        public void SeasonRoad_OpensByPlaying()
        {
            GameSimulation g = TestKit.BigShop(5, false);
            new Clock(g);
            TestKit.Run(g, 0.2f);
            RewardStep first = g.Seasons.Current.road[0];
            Assert.IsNull(g.Seasons.Claim(first));
            TestKit.RunUntil(g, x => x.Seasons.StepsOpen >= 1, 900f, x => { TestKit.KeepStocked(x); x.Checkouts.Tap(); });
            Assert.GreaterOrEqual(g.Seasons.StepsOpen, 1, "Шаг открывается обычной игрой");
            Assert.IsNotNull(g.Seasons.Claim(first));
            Assert.IsNull(g.Seasons.Claim(first));
        }

        // ---------- пасхалки ----------

        [Test]
        public void TwentyEggs_GiveRewardOnce()
        {
            GameSimulation g = TestKit.BigShop(30, false);
            Assert.AreEqual(20, g.Database.eggs.Count);
            for (int i = 0; i < 60; i++) g.Eggs.TapByte();
            Assert.IsTrue(g.Cosmetics.Owns("byte_shades"));
            Assert.AreEqual(3, g.Eggs.FoundCount);
            for (int i = 0; i < 20; i++) g.Eggs.TapStorage();
            Assert.AreEqual(4, g.Eggs.FoundCount);
            Assert.IsFalse(g.Eggs.Trigger("storage_room"), "Секрет открывается один раз");
            foreach (EggDefinition e in g.Database.eggs) g.Eggs.Trigger(e.id);
            Assert.AreEqual(20, g.Eggs.FoundCount);
            Assert.AreEqual(20, SaveTests.Reload(g).Eggs.FoundCount);
        }

        [Test]
        public void ShelfEggs_WorkInRealShop()
        {
            GameSimulation g = TestKit.BigShop(30, false);
            foreach (ShelfState s in g.Building.Shelves) if (s.Built) g.Building.AssignProduct(s, g.Inventory.Get("batteries"));
            TestKit.Run(g, 3f);
            Assert.IsTrue(g.Eggs.IsFound(g.Database.eggs.First(e => e.id == "one_product")));
            Assert.IsTrue(g.Eggs.IsFound(g.Database.eggs.First(e => e.id == "battery_store")));
        }

        // ---------- облики ----------

        [Test]
        public void Looks_AreBoughtOnceAndSelected()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            Assert.GreaterOrEqual(g.Database.cosmetics.Count(c => c.kind == CosmeticKind.ByteLook), 20, "У Байта не меньше двадцати обликов");
            CosmeticDefinition look = g.Database.cosmetics.First(c => c.kind == CosmeticKind.ByteLook && c.crystals > 0);
            Assert.AreNotEqual(BuyResult.Ok, g.Cosmetics.Buy(look), "Кристаллов не хватает");
            g.Wallet.AddCrystals(look.crystals * 2);
            long before = g.Wallet.Crystals;
            Assert.AreEqual(BuyResult.Ok, g.Cosmetics.Buy(look));
            Assert.AreEqual(before - look.crystals, g.Wallet.Crystals);
            Assert.AreEqual(BuyResult.AlreadyDone, g.Cosmetics.Buy(look));
            Assert.IsTrue(g.Cosmetics.IsSelected(look), "Купленный облик сразу надет");
            Assert.AreEqual(look.id, SaveTests.Reload(g).Cosmetics.Selected(CosmeticKind.ByteLook).id);
            foreach (CosmeticKind kind in Enum.GetValues(typeof(CosmeticKind))) Assert.IsNotNull(g.Cosmetics.Selected(kind), kind.ToString());
        }

        [Test]
        public void DuplicateLook_TurnsIntoCrystals()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            var reward = new List<RewardItem> { RewardItem.Look("byte_galaxy") };
            Assert.IsNotNull(g.RewardBox.TryGrant("a", reward));
            long crystals = g.Wallet.Crystals;
            Assert.IsNull(g.RewardBox.TryGrant("a", reward), "Одна и та же награда дважды не выдаётся");
            List<GrantedReward> second = g.RewardBox.TryGrant("b", reward);
            Assert.IsTrue(second[0].Duplicate);
            Assert.Greater(g.Wallet.Crystals, crystals);
        }

        [Test]
        public void EveryReward_PointsToExistingItem()
        {
            GameDatabase db = GameDatabase.CreateDefault();
            var all = new List<RewardItem>();
            foreach (RewardStep s in db.levelRoad.Concat(db.dailyCalendar).Concat(db.seasons.SelectMany(x => x.road))) all.AddRange(s.rewards);
            foreach (EggDefinition e in db.eggs) all.AddRange(e.rewards);
            foreach (StoreItemDefinition s in db.store) all.AddRange(s.rewards);
            foreach (PackDefinition p in db.packs) all.AddRange(p.rewards);
            foreach (RewardItem r in all)
            {
                if (r.kind == RewardKind.Cosmetic) Assert.IsTrue(db.cosmetics.Any(c => c.id == r.id), r.id);
                if (r.kind == RewardKind.Decor) Assert.IsTrue(db.decor.Any(c => c.id == r.id), r.id);
                if (r.kind == RewardKind.Guest) Assert.IsNotNull(db.Customer(r.id), r.id);
            }
        }
    }
}
