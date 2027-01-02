using System;
using System.Collections.Generic;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    [Parallelizable(ParallelScope.Children)]
    public class ShopTests
    {
        [Test]
        public void Paths_ConnectAllImportantPlaces_WithoutCrossingObstacles()
        {
            GameSimulation g = TestKit.NewGame();
            ShopLayout l = g.Building.Layout;
            var points = new List<Vec2> { l.DoorOutside, l.EntryInside, l.ExitInside };
            foreach (CheckoutPlace c in l.Checkouts) points.AddRange(c.Queue);
            foreach (ShelfPlace s in l.Shelves) points.AddRange(s.Spots);
            points.AddRange(l.SpawnPoints);

            var path = new List<Vec2>();
            foreach (Vec2 a in points)
            {
                foreach (Vec2 b in points)
                {
                    Assert.IsTrue(g.Building.Paths.Find(a, b, path), a + " → " + b);
                    Vec2 previous = a;
                    foreach (Vec2 p in path)
                    {
                        Assert.IsTrue(g.Building.Grid.LineOfSight(previous, p), a + " → " + b + ": срезан угол на участке " + previous + " → " + p);
                        previous = p;
                    }
                    Assert.AreEqual(b, previous);
                }
            }
        }

        [Test]
        public void FullPurchaseCycle_PaysExactPrice()
        {
            GameSimulation g = TestKit.NewGame();
            g.Customers.AutoSpawn = false;
            Assert.AreEqual(12, g.Building.Restock(g.Building.Shelves[0]));
            CustomerAI c = g.Customers.Spawn(g.Database.Customer("zombie"), true);
            c.AddWish(g.Inventory.Products[0], 1);
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Checkout.Current == c, 30f));
            Assert.AreEqual(11, g.Building.Shelves[0].Stock);
            BigNumber coins = g.Wallet.Coins;
            var sales = new List<SaleInfo>();
            g.Checkouts.ItemSold += sales.Add;
            for (int i = 0; i < 3; i++) g.Checkouts.Tap();
            Assert.AreEqual(1, sales.Count);
            Assert.AreEqual(25, sales[0].Income.ToDouble(), 1e-9);
            Assert.IsTrue(sales[0].Manual);
            // Быстро обслуженный довольный покупатель оставляет 5% чаевых.
            Assert.AreEqual(26, (g.Wallet.Coins - coins).ToDouble(), 1e-9);
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Customers.Active.Count == 0, 40f), "Покупатель должен уйти");
            Assert.AreEqual(1, g.Stats.CustomersServed);
        }

        [Test]
        public void EmptyShelf_CustomerWaitsThenLeaves()
        {
            GameSimulation g = TestKit.NewGame();
            g.Customers.AutoSpawn = false;
            var reactions = new List<CustomerReaction>();
            g.Customers.Reacted += (c, r) => reactions.Add(r);
            g.Customers.Spawn(g.Database.Customer("skeleton"), false);
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Customers.Active.Count == 0, 90f));
            Assert.Contains(CustomerReaction.EmptyShelf, reactions);
            Assert.AreEqual(1, g.Stats.CustomersLost);
            Assert.AreEqual(10, g.Wallet.Coins.ToDouble());
        }

        [Test]
        public void ImpatientCustomer_ReturnsGoodsToStorage()
        {
            GameSimulation g = TestKit.NewGame();
            g.Customers.AutoSpawn = false;
            ShelfState shelf = g.Building.Shelves[0];
            g.Building.Restock(shelf);
            int total = shelf.Stock + shelf.Product.Stored;
            g.Customers.Spawn(g.Database.Customer("skeleton"), false);
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Customers.Active.Count == 0, 300f));
            Assert.AreEqual(total, shelf.Stock + shelf.Product.Stored, "Товар не должен пропадать");
        }

        [Test]
        public void BigButton_FindsEmptyShelfWithStoredGoods()
        {
            GameSimulation g = TestKit.BigShop(6, false);
            g.Customers.AutoSpawn = false;
            foreach (ShelfState s in g.Building.Shelves) g.Building.Restock(s);
            Assert.IsNull(g.Building.EmptyShelf(), "Полные полки пополнять не нужно");
            ShelfState first = null, second = null;
            foreach (ShelfState s in g.Building.Shelves)
            {
                if (!s.Built) continue;
                if (first == null) first = s;
                else if (second == null && s.Product != first.Product) second = s;
            }
            first.Stock = second.Stock = 0;
            g.Inventory.Put(first.Product, 50);
            g.Inventory.Put(second.Product, 50);
            CustomerAI guest = g.Customers.Spawn(g.Database.Customer("zombie"), true);
            guest.AddWish(second.Product, 1);
            Assert.IsTrue(TestKit.RunUntil(g, x => second.Waiting > 0, 40f), "Покупатель должен дойти до пустой полки");
            Assert.AreSame(second, g.Building.EmptyShelf(), "Первой идёт полка, где уже ждут");
            g.Building.Restock(second);
            Assert.AreSame(first, g.Building.EmptyShelf());
            g.Inventory.Take(first.Product, first.Product.Stored);
            Assert.IsNull(g.Building.EmptyShelf(), "Без товара на складе пополнять нечем");
        }

        [Test]
        public void Cashier_ServesWithoutPlayer()
        {
            GameSimulation g = TestKit.NewGame();
            g.Wallet.AddCoins(200);
            Assert.AreEqual(BuyResult.Ok, g.Employees.Hire(g.Employees.All[0]));
            Assert.AreEqual(BuyResult.AlreadyDone, g.Employees.Hire(g.Employees.All[0]));
            TestKit.Run(g, 240f, 0.05f, TestKit.KeepStocked);
            Assert.Greater(g.Stats.CustomersServed, 15);
            Assert.AreEqual(0, g.Stats.Taps);
            Assert.IsTrue(g.Economy.ProfitPerSecond.IsPositive);
        }

        [Test]
        public void TooExpensiveGoods_ArePostponed()
        {
            GameSimulation cheap = TestKit.NewGame(), dear = TestKit.NewGame();
            foreach (GameSimulation g in new[] { cheap, dear })
            {
                g.Wallet.AddCoins(150);
                g.Employees.Hire(g.Employees.All[0]);
            }
            dear.Inventory.SetPriceFactor(dear.Inventory.Products[0], 2);
            TestKit.Run(cheap, 300f, 0.05f, TestKit.KeepStocked);
            TestKit.Run(dear, 300f, 0.05f, TestKit.KeepStocked);
            Assert.Greater(cheap.Stats.ItemsSold, dear.Stats.ItemsSold * 5);
        }

        [Test]
        public void ShelfUpgrade_RaisesPriceCapacityAndLook()
        {
            GameSimulation g = TestKit.NewGame();
            g.Wallet.AddCoins(1000);
            ShelfState s = g.Building.Shelves[0];
            double price = s.Price.ToDouble();
            int capacity = s.Capacity;
            Assert.AreEqual(0, s.VisualTier);
            Assert.AreEqual(30, g.Building.QuoteShelf(s, BuyMode.One).Cost.ToDouble());
            Assert.IsTrue(g.Building.UpgradeShelf(s, BuyMode.One));
            Assert.AreEqual(1, s.VisualTier, "Первое улучшение превращает деревянную полку в металлическую");
            Assert.Greater(s.Price.ToDouble(), price);
            Assert.AreEqual(capacity + 1, s.Capacity);
        }

        [Test]
        public void ShopLevels_UnlockGoodsAndShelves()
        {
            GameSimulation g = TestKit.NewGame();
            Assert.AreEqual(BuyResult.NeedShopLevel, g.Building.BuyShelf(g.Building.Shelves[1]));
            Assert.AreEqual(BuyResult.NoMoney, g.Building.UpgradeShop());
            g.Wallet.AddCoins(1e9);
            for (int level = 2; level <= 5; level++)
            {
                Assert.AreEqual(BuyResult.Ok, g.Building.UpgradeShop());
                foreach (ProductStock p in g.Inventory.Products) Assert.AreEqual(p.Def.requiredShopLevel <= level, g.Inventory.IsUnlocked(p), p.Def.id);
            }
            Assert.AreEqual(BuyResult.Ok, g.Building.BuyShelf(g.Building.Shelves[1]));
            Assert.AreEqual(BuyResult.Ok, g.Building.BuyShelf(g.Building.Shelves[2]));
            Assert.AreEqual("batteries", g.Building.Shelves[1].Product.Def.id);
            Assert.AreEqual("moon_cookies", g.Building.Shelves[2].Product.Def.id);
        }

        [Test]
        public void HundredShopLevels_CanAllBeBought()
        {
            GameSimulation g = TestKit.NewGame();
            for (int level = 2; level <= 100; level++)
            {
                g.Wallet.AddCoins(BigNumber.FromDouble(g.Building.NextShopLevel.cost));
                Assert.AreEqual(BuyResult.Ok, g.Building.UpgradeShop(), "уровень " + level);
            }
            Assert.AreEqual(100, g.Building.ShopLevel);
            Assert.IsNull(g.Building.NextShopLevel);
            g.Wallet.AddCoins(new BigNumber(1, 60));
            Assert.AreEqual(BuyResult.Maxed, g.Building.UpgradeShop());
            Assert.AreEqual(50, g.Inventory.UnlockedCount, "К сотому уровню открыты все товары");
        }

        [Test]
        public void ChangingProduct_KeepsStock()
        {
            GameSimulation g = TestKit.NewGame();
            g.Wallet.AddCoins(1e6);
            g.Building.UpgradeShop();
            ShelfState s = g.Building.Shelves[0];
            g.Building.Restock(s);
            Assert.IsTrue(g.Building.AssignProduct(s, g.Inventory.Products[1]));
            Assert.AreEqual(20, g.Inventory.Products[0].Stored);
            Assert.AreEqual(0, s.Stock);
        }

        [Test]
        public void ShelfLevel_BelongsToProduct_ButLookIsKept()
        {
            GameSimulation g = TestKit.NewGame();
            g.Wallet.AddCoins(1e6);
            g.Building.UpgradeShop();
            ShelfState s = g.Building.Shelves[0];
            g.Building.UpgradeShelf(s, BuyMode.Ten);
            Assert.AreEqual(11, s.Level);
            Assert.AreEqual(2, s.VisualTier);

            g.Building.AssignProduct(s, g.Inventory.Products[1]);
            Assert.AreEqual(1, s.Level, "Новый товар начинает с первого уровня");
            Assert.AreEqual(2, s.VisualTier, "Внешний вид полки не ухудшается");
            Assert.AreEqual(66, g.Building.QuoteShelf(s, BuyMode.One).Cost.ToDouble(), "Дорогой товар — дороже витрина");

            g.Building.AssignProduct(s, g.Inventory.Products[0]);
            Assert.AreEqual(11, s.Level);
        }

        /// <summary>
        /// Долгая игра с большим наплывом: никто не застревает, очередь ограничена,
        /// а касса при постоянной очереди работает почти без простоев.
        /// </summary>
        [Test]
        public void StressRun_NobodyGetsStuck([Values(1UL, 2UL, 3UL)] ulong seed)
        {
            GameSimulation g = TestKit.NewGame(false, seed);
            g.Wallet.AddCoins(1e9);
            while (g.Building.UpgradeShop() == BuyResult.Ok) { }
            g.Building.BuyShelf(g.Building.Shelves[1]);
            g.Building.BuyShelf(g.Building.Shelves[2]);
            g.Employees.Hire(g.Employees.All[0]);
            g.Upgrades.TryPurchase(g.Database.Upgrade("signboard"), BuyMode.TwentyFive);
            g.Customers.MaxOverride = 60;
            float spawn = 0f;
            var oldest = new Dictionary<int, float>();
            int rescues = 0;

            TestKit.Run(g, 900f, 0.05f, x =>
            {
                spawn += 0.05f;
                if (spawn > 1.2f && x.Customers.Active.Count < 60) { spawn = 0f; x.Customers.SpawnRandom(); }
                if (x.Random.Chance(0.02f)) TestKit.KeepStocked(x);
                Assert.LessOrEqual(x.Checkout.Queue.Count, x.Checkout.QueueCapacity);
                foreach (CustomerAI c in x.Customers.Active)
                {
                    float age;
                    oldest.TryGetValue(c.Id, out age);
                    // Рядом со спокойными гостями терпение тает медленнее, а рядом с Повелителем времени не тает совсем,
                    // поэтому ожидание у кассы считаем по терпению, а не по часам.
                    bool waits = c.State == CustomerState.WaitingForQueue || c.State == CustomerState.InQueue || c.State == CustomerState.AtCheckout;
                    oldest[c.Id] = age + 0.05f * (waits ? x.Customers.WaitFactor : 1f);
                    Assert.Less(age, 400f, c.Def.id + " завис в состоянии " + c.State);
                    rescues += c.Rescues;
                }
            });

            Assert.AreEqual(0, rescues, "Страховка от застревания не должна срабатывать");
            double possible = g.Checkout.AutoRate * 900d;
            Assert.Greater(g.Stats.ItemsSold, possible * 0.75, "Касса простаивает, хотя магазин полон");
        }

        [Test]
        public void Money_IsConserved()
        {
            GameSimulation g = TestKit.NewGame();
            g.Wallet.AddCoins(500);
            BigNumber earned = 0, spent = 0, gifts = 0;
            BigNumber start = g.Wallet.Coins;
            g.Wallet.Changed += (type, delta) =>
            {
                if (type != CurrencyType.Coins) return;
                if (delta.IsPositive) earned += delta; else spent += delta;
            };
            g.Experience.LevelUp += r => gifts += r.Coins;
            g.Employees.Hire(g.Employees.All[0]);
            TestKit.Run(g, 600f, 0.05f, x =>
            {
                ShelfState s = x.Building.Shelves[0];
                if (s.Missing > 4) x.Building.Restock(s);
                if (s.Product.Stored == 0 && x.Inventory.Orders.Count == 0) x.Inventory.TryOrder(s.Product, 10);
            });
            Assert.AreEqual((start + earned + spent).ToDouble(), g.Wallet.Coins.ToDouble(), 0.01);
            Assert.AreEqual((g.Stats.TotalEarned + gifts).ToDouble(), earned.ToDouble(), 0.01);
        }

        [Test]
        public void FloorCoins_AreNeverLost()
        {
            GameSimulation g = TestKit.NewGame();
            g.Customers.AutoSpawn = false;
            TestKit.KeepStocked(g);
            CustomerAI c = g.Customers.Spawn(g.Database.Customer("slime"), true);
            c.AddWish(g.Inventory.Products[0], 2);
            Assert.IsTrue(TestKit.RunUntil(g, x => x.FloorCoins.Coins.Count > 0, 90f, x => x.Checkouts.Tap()));
            FloorCoin coin = g.FloorCoins.Coins[0];
            double expected = (c.Paid * c.Def.abilityPower).Round().ToDouble();
            Assert.Greater(expected, 0);
            Assert.AreEqual(expected, coin.Amount.ToDouble(), 1e-9);
            BigNumber before = g.Wallet.Coins;
            Assert.IsTrue(g.FloorCoins.Collect(coin.Id));
            Assert.IsFalse(g.FloorCoins.Collect(coin.Id));
            Assert.AreEqual(expected, (g.Wallet.Coins - before).ToDouble(), 1e-6);
        }
    }

    [Parallelizable(ParallelScope.Children)]
    public class TutorialTests
    {
        [Test]
        public void WholeTutorial_CanBeCompleted_WithoutGrinding()
        {
            GameSimulation g = TestKit.NewGame(true);
            var steps = new List<TutorialStep>();
            g.Tutorial.StepChanged += steps.Add;
            Assert.AreEqual(TutorialStep.Intro, g.Tutorial.Step);
            TestKit.Run(g, 5f);
            Assert.AreEqual(0, g.Customers.Active.Count, "Во время заставки покупателей нет");
            g.Tutorial.CompleteIntro();
            Assert.AreEqual(TutorialTarget.Shelf, g.Tutorial.Target);

            float started = (float)g.Stats.PlaySeconds;
            TestKit.Run(g, 3f);
            g.Building.Restock(g.Building.Shelves[0]);
            Assert.AreEqual(TutorialStep.ServeFirst, g.Tutorial.Step);
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Checkout.Current != null, 20f));
            Assert.Less(g.Stats.PlaySeconds - started, 20, "Первый покупатель должен дойти до кассы за 20 секунд");
            g.Checkouts.Tap();
            Assert.AreEqual(TutorialStep.UpgradeShelf, g.Tutorial.Step, "Первая продажа — одно нажатие");
            Assert.GreaterOrEqual(g.Wallet.Coins.ToDouble(), 35);
            Assert.IsTrue(g.Building.UpgradeShelf(g.Building.Shelves[0], BuyMode.One));
            Assert.AreEqual(TutorialStep.Combo, g.Tutorial.Step);

            float tap = 0f;
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Tutorial.Step == TutorialStep.HireCashier, 60f, x =>
            {
                tap += 0.05f;
                if (tap >= 0.25f) { tap = 0f; x.Checkouts.Tap(); }
            }));
            Assert.GreaterOrEqual(g.Stats.BestCombo, 5);
            Assert.GreaterOrEqual(g.Wallet.Coins.ToDouble(), g.Employees.All[0].Def.hireCost, "На кассира должно хватить без ожидания");
            Assert.AreEqual(BuyResult.Ok, g.Employees.Hire(g.Employees.All[0]));
            Assert.IsFalse(g.Tutorial.IsActive);
            Assert.IsTrue(g.Customers.AutoSpawn);
            Assert.GreaterOrEqual(g.Wallet.Crystals, 10);
            CollectionAssert.AreEqual(new[]
            {
                TutorialStep.StockShelf, TutorialStep.ServeFirst, TutorialStep.UpgradeShelf, TutorialStep.Combo,
                TutorialStep.HireCashier, TutorialStep.Finished
            }, steps);
        }

        /// <summary>Игрок делает не то, что просят: тратит все монеты на товар. Обучение всё равно проходимо.</summary>
        [Test]
        public void WastingAllCoins_DoesNotBlockTutorial()
        {
            GameSimulation g = TestKit.NewGame(true);
            g.Tutorial.CompleteIntro();
            Assert.IsTrue(TestKit.RunUntil(g, x => !x.Tutorial.IsActive, 600f, x =>
            {
                ProductStock p = x.Inventory.Products[0];
                if (x.Inventory.FreeSpace > 15) x.Inventory.TryOrder(p, x.Inventory.AffordableUnits(p, 1));
                PlayTutorial(x);
            }), "Застряли на шаге " + g.Tutorial.Step);
        }

        [Test]
        public void Skip_StartsNormalGame_AndGiftIsGivenOnce()
        {
            GameSimulation g = TestKit.NewGame(true);
            g.Tutorial.Skip();
            Assert.IsFalse(g.Tutorial.IsActive);
            Assert.AreEqual(10, g.Wallet.Crystals);
            g.Tutorial.Skip();
            Assert.AreEqual(10, g.Wallet.Crystals);
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Customers.Active.Count > 0, 15f));
        }

        [Test]
        public void Restart_InAnyStep_DoesNotBreakTutorial(
            [Values(TutorialStep.Intro, TutorialStep.StockShelf, TutorialStep.ServeFirst, TutorialStep.UpgradeShelf, TutorialStep.Combo, TutorialStep.HireCashier)]
            TutorialStep step)
        {
            GameSimulation g = TestKit.NewGame(true);
            JsonNode save = g.Save();
            save["tutorial"].Set("step", step.ToString());
            if (step == TutorialStep.ServeFirst || step == TutorialStep.Combo) save["building"]["shelves"].Items[0].Set("stock", 12);

            var loaded = new GameSimulation(GameDatabase.CreateDefault(), 5);
            loaded.Load(save);
            loaded.Tutorial.ResumeAfterLoad();
            Assert.IsTrue(loaded.Tutorial.IsActive);
            Assert.IsTrue(TestKit.RunUntil(loaded, x => !x.Tutorial.IsActive, 400f, PlayTutorial), "Застряли на шаге " + loaded.Tutorial.Step);
        }

        private static void PlayTutorial(GameSimulation g)
        {
            ShelfState s = g.Building.Shelves[0];
            if (s.Stock == 0)
            {
                g.Building.Restock(s);
                if (s.Product.Stored == 0 && g.Inventory.Orders.Count == 0) g.Inventory.TryOrder(s.Product, 10);
            }
            if (g.Tutorial.Step == TutorialStep.UpgradeShelf) g.Building.UpgradeShelf(s, BuyMode.One);
            if (g.Tutorial.Step == TutorialStep.HireCashier) g.Employees.Hire(g.Employees.All[0]);
            if (g.Random.Chance(0.2f)) g.Checkouts.Tap();
        }
    }
}
