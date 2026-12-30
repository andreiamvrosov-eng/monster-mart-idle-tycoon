using System.Collections.Generic;
using System.Linq;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    /// <summary>События магазина, гигантский покупатель и миры.</summary>
    public class EventTests
    {
        private static readonly string[] AllEvents = GameDatabase.CreateDefault().events.Select(e => e.id).ToArray();

        [Test]
        public void EveryEvent_StartsAndEnds_WithoutHarm([ValueSource(nameof(AllEvents))] string id)
        {
            GameSimulation g = TestKit.BigShop(60, true, 11);
            TestKit.KeepStocked(g);
            int level = g.Building.ShopLevel;
            long crystals = g.Wallet.Crystals;
            var before = g.Inventory.Products.ToDictionary(p => p, p => p.SoldTotal);
            Assert.IsNotNull(g.Events.Start(id), id);
            Assert.IsTrue(g.Events.Is(id) || g.Events.Giant != null);
            var finished = new List<string>();
            g.Events.Ended += e => finished.Add(e.Id);
            Assert.IsTrue(TestKit.RunUntil(g, x => finished.Contains(id), 400f, x =>
            {
                TestKit.KeepStocked(x);
                x.Checkouts.Tap();
            }), id + " не закончилось");
            Assert.AreEqual(level, g.Building.ShopLevel, "События не отнимают прогресс");
            Assert.GreaterOrEqual(g.Wallet.Crystals, crystals);
            Assert.IsTrue(g.Building.Shelves.All(s => s.Built) || g.Building.ShopLevel < 100);
            Assert.AreEqual(0, g.Events.Pickups.Count, "После события ничего не осталось лежать");
            Assert.IsNull(g.Events.Giant);
            TestKit.Run(g, 30f, 0.05f, TestKit.KeepStocked);
            foreach (ProductStock p in g.Inventory.Products) Assert.GreaterOrEqual(p.SoldTotal, before[p]);
        }

        [Test]
        public void RandomEvents_ComeByThemselves()
        {
            GameSimulation g = TestKit.BigShop(20, true, 4);
            g.Events.Auto = true;
            var seen = new HashSet<string>();
            g.Events.Started += e => seen.Add(e.Id);
            TestKit.Run(g, 1500f, 0.1f, TestKit.KeepStocked);
            Assert.GreaterOrEqual(seen.Count, 3, "За двадцать пять минут случилось хотя бы три разных события");
        }

        [Test]
        public void Giant_BuysFromShelvesAndPaysWell()
        {
            GameSimulation g = TestKit.BigShop(12, false, 3);
            TestKit.KeepStocked(g);
            long units = g.Building.Shelves.Where(s => s.Built).Sum(s => (long)s.Stock);
            BigNumber price = g.Building.Shelves.Where(s => s.Built).Select(s => s.Price * s.Stock).Aggregate((a, b) => a + b);
            BigNumber coins = g.Wallet.Coins;
            GiantVisit visit = null;
            var grabs = new List<int>();
            var phases = new HashSet<GiantPhase>();
            g.Customers.AutoSpawn = false;
            g.Events.GiantGrabbed += (s, n) => grabs.Add(n);
            g.Events.GiantPaid += v => visit = v;
            Assert.IsNotNull(g.Events.StartGiant(null, false));
            TestKit.Run(g, 60f, 0.05f, x => { if (x.Events.Giant != null) phases.Add(x.Events.Giant.Phase); });
            Assert.IsNotNull(visit, "Гигант заплатил");
            Assert.AreEqual(5, phases.Count, "Гигант прошёл все сцены: пришёл, осмотрелся, взял, заплатил, ушёл");
            Assert.AreEqual(units, grabs.Sum(), "Гигант забрал всё с полок");
            Assert.IsTrue(visit.Payment >= price * 2d, "Плата выше обычной цены: " + visit.Payment + " за товар на " + price);
            Assert.IsNull(g.Events.Giant);
        }

        [Test]
        public void RobotRiot_IsStoppedByThePuzzle([Values(1UL, 2UL, 3UL, 4UL, 5UL, 6UL)] ulong seed)
        {
            GameSimulation g = TestKit.BigShop(30, true, seed);
            Assert.IsNotNull(g.Events.Start("robot_riot"));
            Assert.IsTrue(g.Events.RobotsStopped);
            WirePuzzle p = g.Events.Puzzle;
            Assert.IsNotNull(p);
            Assert.IsFalse(p.Solved, "Головоломка не решена заранее");
            Assert.IsTrue(Solve(g, p), "Головоломка решается поворотами");
            TestKit.Run(g, 1f);
            Assert.IsFalse(g.Events.RobotsStopped, "Роботы снова работают");
            Assert.IsNull(g.Events.Puzzle);
            Assert.Greater(g.Boosts.Left(RewardKind.StaffBoost), 0d, "Награда — быстрые сотрудники");
        }

        /// <summary>Перебор: каждую клетку поворачиваем так, чтобы ток шёл дальше.</summary>
        private static bool Solve(GameSimulation g, WirePuzzle p)
        {
            return Search(g, p, p.StartRow * p.Size, 8, new HashSet<int>());
        }

        private static bool Search(GameSimulation g, WirePuzzle p, int cell, int from, HashSet<int> path)
        {
            if (p.Solved) return true;
            if (!path.Add(cell)) return false;
            int row = cell / p.Size, col = cell % p.Size;
            for (int turn = 0; turn < 4; turn++)
            {
                if (p.Solved) return true;
                if ((p.Links(cell) & from) != 0)
                {
                    int[] bits = { 1, 2, 4, 8 };
                    int[] dr = { 1, 0, -1, 0 }, dc = { 0, 1, 0, -1 };
                    for (int d = 0; d < 4; d++)
                    {
                        if (bits[d] == from || (p.Links(cell) & bits[d]) == 0) continue;
                        int r = row + dr[d], c = col + dc[d];
                        if (r < 0 || c < 0 || r >= p.Size || c >= p.Size) continue;
                        if (Search(g, p, r * p.Size + c, bits[(d + 2) % 4], path)) return true;
                    }
                }
                g.Events.RotateWire(cell);
            }
            path.Remove(cell);
            return false;
        }

        [Test]
        public void CrystalRain_IsLimitedPerDay()
        {
            GameSimulation g = TestKit.BigShop(30, false, 6);
            g.Customers.AutoSpawn = false;
            long before = g.Wallet.Crystals;
            for (int i = 0; i < 12; i++)
            {
                if (g.Events.Start("crystal_rain") == null) break;
                TestKit.RunUntil(g, x => !x.Events.Is("crystal_rain"), 200f, x =>
                {
                    foreach (Pickup p in x.Events.Pickups.ToArray()) x.Events.Catch(p.Id);
                });
            }
            long won = g.Wallet.Crystals - before;
            Assert.Greater(won, 0);
            Assert.LessOrEqual(won, 70, "Кристальный дождь не превращается в бесконечные кристаллы");
            Assert.IsNull(g.Events.Start("crystal_rain"), "Сегодня дождя больше не будет");
        }

        [Test]
        public void FloatingGoods_AreCaughtOnce()
        {
            GameSimulation g = TestKit.BigShop(20, false, 6);
            TestKit.KeepStocked(g);
            Assert.IsNotNull(g.Events.Start("gravity_glitch"));
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Events.Pickups.Count > 0, 60f));
            int id = g.Events.Pickups[0].Id;
            Assert.IsTrue(g.Events.Catch(id));
            Assert.IsFalse(g.Events.Catch(id), "Второй раз тот же пузырь поймать нельзя");
        }

        // ---------- миры ----------

        [Test]
        public void Worlds_OpenByShopLevel_AndTravelBack()
        {
            GameSimulation g = TestKit.BigShop(6, false);
            Assert.AreEqual(1, g.Worlds.Current);
            Assert.IsFalse(g.Worlds.Travel(2), "Второй мир ещё закрыт");
            g.Building.UpgradeShop();
            Assert.IsTrue(g.Worlds.Travel(2));
            Assert.AreEqual("night_city", g.Worlds.Definition.id);
            Assert.IsTrue(g.Worlds.IsVisited(2));
            Assert.IsTrue(g.Worlds.Travel(1), "В гараж можно вернуться");
            Assert.AreEqual(1, SaveTests.Reload(g).Worlds.Current);
        }

        [Test]
        public void EveryWorld_CanBeFinished()
        {
            GameSimulation g = TestKit.BigShop(100, true, 7);
            TestKit.Run(g, 0.2f);
            foreach (WorldDefinition w in g.Database.worlds)
            {
                if (g.Worlds.Current != w.number) Assert.IsTrue(g.Worlds.Travel(w.number), w.id);
                Assert.IsFalse(g.Worlds.FinaleReady, w.id);
                Assert.GreaterOrEqual(g.Quests.WorldQuests.Count, 3, w.id);
                foreach (ActiveQuest q in g.Quests.WorldQuests.ToArray())
                {
                    g.Stats.Count(q.Def.metric, q.Target + 1);
                    Assert.IsTrue(q.Done, w.id + ": " + q.Def.metric);
                    if (!q.Claimed) Assert.IsTrue(g.Quests.Claim(q));
                }
                Assert.IsTrue(g.Worlds.FinaleReady, w.id + ": финальный гость готов прийти");
                Assert.IsTrue(g.Worlds.StartFinale());
                TestKit.KeepStocked(g);
                Assert.IsTrue(TestKit.RunUntil(g, x => x.Worlds.IsCompleted(w.number), 90f), w.id);
                Assert.IsTrue(TestKit.RunUntil(g, x => x.Events.Giant == null, 30f));
            }
            Assert.AreEqual(10, g.Worlds.CompletedCount);
        }
    }
}
