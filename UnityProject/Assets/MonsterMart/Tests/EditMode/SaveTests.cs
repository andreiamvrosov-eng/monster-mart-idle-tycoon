using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    public class SaveTests
    {
        private static readonly DateTime Now = new DateTime(2027, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        private static SaveManager Manager(MemoryStorage s, string env = "release")
        {
            return new SaveManager(s, env, () => Now);
        }

        private static GameSimulation Progressed()
        {
            GameSimulation g = TestKit.NewGame(false, 77);
            g.Wallet.AddCoins(1e7);
            g.Wallet.AddCrystals(40, true);
            g.Building.UpgradeShop();
            g.Building.UpgradeShop();
            g.Building.BuyShelf(g.Building.Shelves[1]);
            g.Building.UpgradeShelf(g.Building.Shelves[0], BuyMode.Ten);
            g.Employees.Hire(g.Employees.All[0]);
            g.Employees.Upgrade(g.Employees.All[0], BuyMode.One);
            g.Upgrades.TryPurchase(g.Database.Upgrade("lighting"), BuyMode.Ten);
            g.Inventory.SetPriceFactor(g.Inventory.Products[1], 1.25);
            g.Inventory.TryOrder(g.Inventory.Products[1], 15);
            TestKit.Run(g, 60f, 0.05f, x => x.Building.Restock(x.Building.Shelves[0]));
            return g;
        }

        [Test]
        public void SaveAndLoad_RestoresEverything()
        {
            var storage = new MemoryStorage();
            GameSimulation a = Progressed();
            Assert.IsTrue(Manager(storage).TrySave(a), "сохранение");
            var b = new GameSimulation(GameDatabase.CreateDefault(), 1);
            SaveManager m = Manager(storage);
            Assert.AreEqual(LoadOutcome.Loaded, m.Load(b), m.LastError);
            Assert.AreEqual(Now, m.LastSavedUtc);

            Assert.AreEqual((a.Wallet.Coins + a.FloorCoins.PendingTotal).ToString(), b.Wallet.Coins.ToString());
            Assert.AreEqual(a.Wallet.Crystals, b.Wallet.Crystals);
            Assert.AreEqual(40, b.Wallet.CrystalsPaid);
            Assert.AreEqual(a.Building.ShopLevel, b.Building.ShopLevel);
            Assert.AreEqual(a.Experience.Level, b.Experience.Level);
            Assert.AreEqual(a.Experience.Xp, b.Experience.Xp);
            Assert.AreEqual(10, b.Upgrades.Level("lighting"));
            Assert.AreEqual(11, b.Building.Shelves[0].Level);
            Assert.IsTrue(b.Building.Shelves[1].Built);
            Assert.IsFalse(b.Building.Shelves[2].Built);
            Assert.IsTrue(b.Employees.All[0].Hired);
            Assert.AreEqual(2, b.Employees.All[0].Level);
            Assert.AreEqual(1.25, b.Inventory.Products[1].PriceFactor);
            Assert.AreEqual(a.Stats.CustomersServed, b.Stats.CustomersServed);

            foreach (ProductStock p in a.Inventory.Products)
            {
                int before = p.Stored + a.Inventory.IncomingOf(p) + a.Customers.UnpaidUnits(p) + a.Building.Shelves.Where(s => s.Product == p).Sum(s => s.Stock);
                ProductStock q = b.Inventory.Get(p.Def.id);
                int after = q.Stored + b.Inventory.IncomingOf(q) + b.Building.Shelves.Where(s => s.Product == q).Sum(s => s.Stock);
                Assert.AreEqual(before, after, p.Def.id);
            }

            // Второе сохранение загруженной игры идентично первому: ничего не «плывёт» при перезапусках.
            double stopped = b.Clock.Now;
            b.Clock.LocalSource = () => stopped;
            Assert.AreEqual(b.Save().ToString(), Reload(b).Save().ToString());
        }

        internal static GameSimulation Reload(GameSimulation g)
        {
            var storage = new MemoryStorage();
            Assert.IsTrue(Manager(storage).TrySave(g));
            var copy = new GameSimulation(GameDatabase.CreateDefault(), 9);
            copy.Clock.LocalSource = g.Clock.LocalSource;
            Assert.AreEqual(LoadOutcome.Loaded, Manager(storage).Load(copy));
            return copy;
        }

        [Test]
        public void DamagedFile_IsRestoredFromBackup()
        {
            var storage = new MemoryStorage();
            GameSimulation g = Progressed();
            SaveManager m = Manager(storage);
            m.TrySave(g);
            g.Wallet.AddCoins(1);
            m.TrySave(g);
            Assert.IsTrue(storage.Exists(SaveManager.BackupFile));

            string good = storage.Files[SaveManager.MainFile];
            foreach (string broken in new[] { "", "мусор", good.Substring(0, good.Length / 2), good.Replace("\"shopLevel\":3", "\"shopLevel\":9") })
            {
                storage.Files[SaveManager.MainFile] = broken;
                var loaded = new GameSimulation(GameDatabase.CreateDefault(), 1);
                Assert.AreEqual(LoadOutcome.RestoredFromBackup, Manager(storage).Load(loaded));
                Assert.AreEqual(3, loaded.Building.ShopLevel);
            }
        }

        [Test]
        public void EverythingDamaged_KeepsFilesForInvestigation()
        {
            var storage = new MemoryStorage();
            storage.Files[SaveManager.MainFile] = "{}";
            storage.Files[SaveManager.BackupFile] = "???";
            Assert.AreEqual(LoadOutcome.Corrupted, Manager(storage).Load(TestKit.NewGame()));
            Assert.IsFalse(storage.Exists(SaveManager.MainFile));
            Assert.AreEqual(2, storage.Files.Count);
        }

        [Test]
        public void FailedWrite_DoesNotDamagePreviousSave()
        {
            var storage = new MemoryStorage();
            GameSimulation g = Progressed();
            SaveManager m = Manager(storage);
            Assert.IsTrue(m.TrySave(g));
            string before = storage.Files[SaveManager.MainFile];
            storage.FailWrites = true;
            Assert.IsFalse(m.TrySave(g));
            storage.FailWrites = false;
            storage.TruncateWrites = true;
            Assert.IsFalse(m.TrySave(g));
            Assert.AreEqual(before, storage.Files[SaveManager.MainFile]);
        }

        [Test]
        public void DeveloperSave_CannotBeLoadedByRelease()
        {
            var storage = new MemoryStorage();
            GameSimulation g = Progressed();
            g.Wallet.AddCoins(1e30);
            Manager(storage, "developer").TrySave(g);
            var release = TestKit.NewGame();
            Assert.AreEqual(LoadOutcome.Corrupted, Manager(storage, "release").Load(release));
            Assert.AreEqual(10, release.Wallet.Coins.ToDouble());
        }

        [Test]
        public void NewerVersion_IsNotLoaded()
        {
            var storage = new MemoryStorage();
            Manager(storage).TrySave(Progressed());
            storage.Files[SaveManager.MainFile] = storage.Files[SaveManager.MainFile].Replace("\"version\":1", "\"version\":99");
            Assert.AreEqual(LoadOutcome.Corrupted, Manager(storage).Load(TestKit.NewGame()));
        }

        [Test]
        public void NoFiles_MeansNewGame()
        {
            Assert.AreEqual(LoadOutcome.NewGame, Manager(new MemoryStorage()).Load(TestKit.NewGame()));
        }
    }

    public class LocalizationTests
    {
        [TestCase("ru", 1, "one")]
        [TestCase("ru", 2, "few")]
        [TestCase("ru", 5, "many")]
        [TestCase("ru", 11, "many")]
        [TestCase("ru", 21, "one")]
        [TestCase("ru", 112, "many")]
        [TestCase("cs", 1, "one")]
        [TestCase("cs", 3, "few")]
        [TestCase("cs", 22, "many")]
        [TestCase("en", 1, "one")]
        [TestCase("en", 0, "many")]
        public void Plurals(string language, long n, string form)
        {
            Assert.AreEqual(form, LocalizationManager.PluralForm(language, n));
        }

        [Test]
        public void MissingKey_FallsBackToEnglish_ThenToKey()
        {
            var l = new LocalizationManager();
            l.AddLanguage("en", "English", "# комментарий\na = Hello {0}\nb=Only English");
            l.AddLanguage("ru", "Русский", "a = Привет, {0}\\nбосс");
            Assert.IsTrue(l.SetLanguage("ru"));
            Assert.AreEqual("Привет, Байт\nбосс", l.Get("a", "Байт"));
            Assert.AreEqual("Only English", l.Get("b"));
            Assert.AreEqual("нет.такого", l.Get("нет.такого"));
            Assert.IsFalse(l.SetLanguage("xx"));
        }
    }
}
