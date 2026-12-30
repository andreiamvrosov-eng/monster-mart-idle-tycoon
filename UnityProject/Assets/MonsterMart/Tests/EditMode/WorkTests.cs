using System.Collections.Generic;
using System.Linq;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    /// <summary>Сотрудники, мусор, поломки, несколько касс и сохранность товара.</summary>
    public class WorkTests
    {
        private static void Hire(GameSimulation g, params string[] ids)
        {
            foreach (string id in ids) Assert.AreEqual(BuyResult.Ok, g.Employees.Hire(g.Employees.Get(id)), id);
        }

        [Test]
        public void Loader_FillsShelvesWithoutPlayer()
        {
            GameSimulation g = TestKit.BigShop(2, false);
            g.Customers.AutoSpawn = false;
            Hire(g, "bobo");
            ShelfState s = g.Building.Shelves[0];
            s.Stock = 0;
            s.Product.Stored = 30;
            Assert.IsTrue(TestKit.RunUntil(g, x => s.Stock >= s.Capacity * 0.7f, 90f), "Полка пополнена: " + s.Stock);
            Assert.AreEqual(30, s.Stock + s.Product.Stored + g.Employees.CarriedUnits(s.Product), "Товар не потерялся");
        }

        [Test]
        public void AssignedLoader_ServesHisShelfFirst()
        {
            GameSimulation g = TestKit.BigShop(6, false);
            g.Customers.AutoSpawn = false;
            Hire(g, "bobo");
            foreach (ShelfState s in g.Building.Shelves)
                if (s.Built) { s.Stock = 0; s.Product.Stored = 10; }
            EmployeeState bobo = g.Employees.Get("bobo");
            Assert.IsTrue(g.Employees.Assign(bobo, 2));
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Building.Shelves.Any(s => s.Stock > 0), 60f));
            Assert.Greater(g.Building.Shelves[2].Stock, 0, "Первой заполняется закреплённая полка");
            Assert.IsTrue(g.Employees.Assign(bobo, -1), "Закрепление можно снять");
        }

        [Test]
        public void Manager_OrdersWhatIsRunningOut()
        {
            GameSimulation g = TestKit.BigShop(4, false);
            g.Customers.AutoSpawn = false;
            Hire(g, "owlbert");
            foreach (ProductStock p in g.Inventory.Products) p.Stored = 0;
            TestKit.Run(g, 60f);
            foreach (ShelfState s in g.Building.Shelves)
                if (s.Built) Assert.Greater(s.Product.Stored, 0, s.Product.Def.id + ": менеджер заказал товар");
            Assert.LessOrEqual(g.Inventory.StoredTotal + g.Inventory.IncomingTotal, g.Inventory.Capacity, "Склад не переполнен");
        }

        [Test]
        public void StorageFullOfUnusedGoods_DoesNotStopTheShop()
        {
            GameSimulation g = TestKit.BigShop(12, true);
            ProductStock old = g.Inventory.Get("jelly_brains"), fresh = g.Building.Shelves[0].Product;
            foreach (ShelfState s in g.Building.Shelves) if (s.Built && s.Product == old) g.Building.AssignProduct(s, g.Inventory.Get("fog_can"));
            foreach (ProductStock p in g.Inventory.Products) p.Stored = 0;
            old.Stored = g.Inventory.Capacity;
            fresh = g.Building.Shelves.First(s => s.Built).Product;
            Assert.AreEqual(0, g.Inventory.FreeSpace);
            Assert.AreEqual(OrderResult.Ok, g.Inventory.CheckOrder(fresh, 10), "Старый товар уступает место новому");
            BigNumber coins = g.Wallet.Coins;
            Assert.AreEqual(OrderResult.Ok, g.Inventory.TryOrder(fresh, 10));
            Assert.AreEqual(g.Inventory.Capacity - 10, old.Stored, "Поставщик забрал ровно столько, сколько нужно");
            Assert.LessOrEqual(g.Inventory.StoredTotal + g.Inventory.IncomingTotal, g.Inventory.Capacity);
            long sold = g.Stats.ItemsSold;
            TestKit.Run(g, 180f);
            Assert.Greater(g.Stats.ItemsSold, sold + 20, "Магазин торгует дальше");
        }

        [Test]
        public void ReturningGoods_IsNeverProfitable()
        {
            GameSimulation g = TestKit.BigShop(5, false);
            foreach (ProductStock p in g.Inventory.Products) Assert.IsTrue(g.Inventory.ReturnPrice(p) <= g.Inventory.OrderCost(p, 1), p.Def.id);
            g.Boosts.Add(RewardKind.FreeDelivery, 60);
            foreach (ProductStock p in g.Inventory.Products) Assert.IsTrue(g.Inventory.ReturnPrice(p) <= g.Inventory.OrderCost(p, 1), p.Def.id + " со скидкой");
        }

        [Test]
        public void Cleaner_RemovesLitter_PlayerIsPaidForIt()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            g.Customers.AutoSpawn = false;
            for (int i = 0; i < 200 && g.Litter.All.Count < 3; i++) g.Litter.MaybeDrop(new Vec2(2f + i % 3, 3.5f));
            Assert.AreEqual(3, g.Litter.All.Count, "Мусор появился");
            BigNumber coins = g.Wallet.Coins;
            Assert.IsTrue(g.Litter.Clean(g.Litter.All[0].Id));
            Assert.IsTrue(g.Litter.Penalty > 0f);
            Hire(g, "bubble");
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Litter.All.Count == 0, 60f), "Уборщик всё убрал");
            Assert.AreEqual(0f, g.Litter.Penalty);
            Assert.AreEqual(3, g.Stats.Value(Metric.Litter));
        }

        [Test]
        public void BrokenCheckout_IsRepairedByTapsOrMechanic()
        {
            GameSimulation g = TestKit.BigShop(8, false);
            CheckoutStation c = g.Checkouts.All[0];
            c.Break();
            Assert.IsTrue(c.Broken);
            Assert.AreEqual(0f, c.AutoRate, "Сломанная касса не работает сама");
            for (int i = 0; i < 200 && c.Broken; i++) g.Checkouts.Tap(c);
            Assert.IsFalse(c.Broken, "Игрок чинит кассу нажатиями");
            c.Break();
            Hire(g, "gaechka");
            Assert.IsTrue(TestKit.RunUntil(g, x => !c.Broken, 90f), "Механик починил кассу");
            Assert.AreEqual(2, g.Stats.Value(Metric.Repairs));
        }

        [Test]
        public void BrokenCheckout_StillSellsSlowly()
        {
            GameSimulation g = TestKit.BigShop(8, false);
            Hire(g, "octavia");
            CheckoutStation c = g.Checkouts.All[0];
            float healthy = c.AutoRate;
            c.Break();
            Assert.Greater(c.AutoRate, 0f, "Кассир работает и на сломанной кассе");
            Assert.Less(c.AutoRate, healthy * 0.6f, "Но заметно медленнее");
            long sold = g.Stats.ItemsSold;
            TestKit.Run(g, 90f, 0.05f, TestKit.KeepStocked);
            Assert.Greater(g.Stats.ItemsSold, sold + 5, "Без игрока и механика магазин не останавливается");
        }

        [Test]
        public void Cashiers_SwapPlaces()
        {
            GameSimulation g = TestKit.BigShop(20, false);
            Assert.AreEqual(3, g.Checkouts.BuiltCount);
            Hire(g, "octavia", "oscar", "ophelia");
            Assert.AreEqual(3, g.Employees.All.Where(e => e.Hired && e.Def.role == EmployeeRole.Cashier).Select(e => e.Place).Distinct().Count());
            EmployeeState a = g.Employees.Get("octavia"), b = g.Employees.Get("oscar");
            int pa = a.Place, pb = b.Place;
            Assert.IsTrue(g.Employees.Assign(a, pb));
            Assert.AreEqual(pb, a.Place);
            Assert.AreEqual(pa, b.Place);
            Assert.IsFalse(g.Employees.Assign(a, 99));
        }

        [Test]
        public void SeveralCheckouts_ShareTheQueue()
        {
            GameSimulation g = TestKit.BigShop(20, true, 9);
            var used = new HashSet<int>();
            g.Checkouts.CustomerServed += r => used.Add(r.Station.Index);
            TestKit.Run(g, 240f, 0.05f, TestKit.KeepStocked);
            Assert.AreEqual(3, used.Count, "Работают все три кассы");
        }

        [Test]
        public void GoodsAreConserved_InBusyShop([Values(3UL, 4UL)] ulong seed)
        {
            GameSimulation g = TestKit.BigShop(30, true, seed);
            g.Database.Customer("living_fridge").spawnWeight = 0f; // дарит товар, поэтому в счёт не идёт
            var start = g.Inventory.Products.ToDictionary(p => p, p => TestKit.UnitsOf(g, p) + p.SoldTotal);
            var ordered = g.Inventory.Products.ToDictionary(p => p, p => 0L);
            g.Inventory.Ordered += o => ordered[o.Product] += o.Units;
            g.Inventory.Returned += (p, units, coins) => ordered[p] -= units;
            var rng = new Rng(seed);
            TestKit.Run(g, 400f, 0.05f, x =>
            {
                if (rng.Chance(0.01f)) x.Building.Restock(x.Building.Shelves[rng.Range(0, x.Building.Shelves.Count)]);
                if (!rng.Chance(0.002f)) return;
                ShelfState s = x.Building.Shelves[rng.Range(0, x.Building.Shelves.Count)];
                ProductStock p = x.Inventory.Products[rng.Range(0, 20)];
                if (s.Built && x.Inventory.IsUnlocked(p)) x.Building.AssignProduct(s, p);
            });
            Assert.Greater(g.Stats.ItemsSold, 200);
            foreach (ProductStock p in g.Inventory.Products)
                Assert.AreEqual(start[p] + ordered[p], TestKit.UnitsOf(g, p) + p.SoldTotal, p.Def.id);
        }

        [Test]
        public void EveryWorker_DoesHisJob()
        {
            GameSimulation g = TestKit.BigShop(60, true, 8);
            g.Events.Auto = true;
            var tasks = new Dictionary<string, HashSet<WorkerTask>>();
            TestKit.Run(g, 420f, 0.05f, x =>
            {
                foreach (EmployeeState e in x.Employees.All)
                {
                    if (e.Worker == null || e.Worker.Task == WorkerTask.None) continue;
                    HashSet<WorkerTask> set;
                    if (!tasks.TryGetValue(e.Def.id, out set)) tasks[e.Def.id] = set = new HashSet<WorkerTask>();
                    set.Add(e.Worker.Task);
                }
            });
            foreach (EmployeeState e in g.Employees.All)
                if (e.Walks && e.Def.role != EmployeeRole.Mechanic) Assert.IsTrue(tasks.ContainsKey(e.Def.id), e.Def.id + " ничего не делал");
            foreach (ShelfState s in g.Building.Shelves) Assert.LessOrEqual(s.Incoming, s.Capacity + 60, "Полка " + s.Index + ": записи о пополнении копятся");
            Assert.Greater(g.Stats.Value(Metric.Restocks), 20);
        }

        [Test]
        public void HugeShop_NobodyGetsStuck()
        {
            GameSimulation g = TestKit.BigShop(100, true, 21);
            g.Events.Auto = true;
            g.Upgrades.TryPurchase(g.Database.Upgrade("checkout"), BuyMode.TwentyFive);
            foreach (EmployeeState e in g.Employees.All) g.Employees.Upgrade(e, BuyMode.TwentyFive);
            var age = new Dictionary<CustomerAI, float>();
            float worst = 0f;
            string who = "";
            TestKit.Run(g, 600f, 0.05f, x =>
            {
                foreach (CustomerAI c in x.Customers.Active)
                {
                    float a;
                    age.TryGetValue(c, out a);
                    age[c] = a + 0.05f;
                    if (a <= worst) continue;
                    worst = a;
                    who = c.Def.id + " " + c.State;
                }
            });
            TestContext.WriteLine("Обслужено " + g.Stats.CustomersServed + ", ушли без покупок " + g.Stats.CustomersLost + ", дольше всех " + worst + " c: " + who);
            Assert.Less(worst, 420f, "Кто-то застрял: " + who);
            Assert.Greater(g.Stats.CustomersServed, 120);
            Assert.Greater(g.Stats.CustomersServed, g.Stats.CustomersLost * 3, "Большинство уходит с покупками");
        }
    }
}
