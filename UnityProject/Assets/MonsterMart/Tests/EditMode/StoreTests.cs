using System;
using System.Collections.Generic;
using System.Linq;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    /// <summary>Премиальный магазин, наборы, промокоды и реклама.</summary>
    public class StoreTests
    {
        /// <summary>Пробный магазин: ответ приходит, когда этого захочет проверка.</summary>
        private sealed class FakeStore : IStoreBackend
        {
            public PurchaseResult Answer = PurchaseResult.Success;
            public string Operation = "op1";
            public readonly List<KeyValuePair<string, string>> Owned = new List<KeyValuePair<string, string>>();
            public bool Ready { get { return true; } }
            public bool IsTest { get { return true; } }
            public string PriceOf(string productId) { return null; }
            public void Buy(string productId, Action<PurchaseResult, string> done) { done(Answer, Answer == PurchaseResult.Success ? Operation : null); }

            public void Restore(Action<string, string> owned, Action<PurchaseResult> done)
            {
                foreach (KeyValuePair<string, string> p in Owned) owned(p.Key, p.Value);
                done(PurchaseResult.Success);
            }
        }

        private static StoreItemDefinition Item(GameSimulation g, string id) { return g.Database.store.First(s => s.id == id); }

        [Test]
        public void StoreIsClosed_ByDefault()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            PurchaseResult result = PurchaseResult.Success;
            g.Purchases.Failed += (i, r) => result = r;
            g.Purchases.Buy(Item(g, "vip_permanent"));
            Assert.AreEqual(PurchaseResult.NotReady, result, "Пока владелец не включил магазин, купить ничего нельзя");
            Assert.IsFalse(g.Purchases.Has("vip"));
            Assert.IsFalse(g.Ads.Backend.Ready, "Настоящая реклама выключена");
        }

        [Test]
        public void Purchase_IsDeliveredOnce()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            var store = new FakeStore();
            g.Purchases.Backend = store;
            long crystals = g.Wallet.Crystals;
            g.Purchases.Buy(Item(g, "crystals_100"));
            Assert.AreEqual(crystals + 100, g.Wallet.Crystals);
            g.Purchases.Buy(Item(g, "crystals_100"));
            Assert.AreEqual(crystals + 100, g.Wallet.Crystals, "Та же операция второй раз не начисляется");
            store.Operation = "op2";
            g.Purchases.Buy(Item(g, "crystals_100"));
            Assert.AreEqual(crystals + 200, g.Wallet.Crystals);
            GameSimulation copy = SaveTests.Reload(g);
            copy.Purchases.Backend = store;
            copy.Purchases.Buy(Item(copy, "crystals_100"));
            Assert.AreEqual(crystals + 200, copy.Wallet.Crystals, "После загрузки повтор тоже не проходит");
        }

        [Test]
        public void CancelledPurchase_GivesNothing()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            g.Purchases.Backend = new FakeStore { Answer = PurchaseResult.Cancelled };
            g.Purchases.Buy(Item(g, "double_money_permanent"));
            Assert.IsFalse(g.Purchases.Has("double_money"));
            Assert.IsFalse(g.Purchases.Busy);
        }

        [Test]
        public void Multipliers_CombineAsPromised()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            g.Purchases.Deliver(Item(g, "vip_permanent"), "a");
            Assert.AreEqual(1.5d, g.Multipliers.Total(BonusKind.Money), 1e-9);
            Assert.AreEqual(1.5d, g.Multipliers.Total(BonusKind.Experience), 1e-9);
            g.Purchases.Deliver(Item(g, "double_money_permanent"), "b");
            g.Purchases.Deliver(Item(g, "double_xp_permanent"), "c");
            Assert.AreEqual(3d, g.Multipliers.Total(BonusKind.Money), 1e-9, "VIP и двойные деньги — втрое");
            Assert.AreEqual(3d, g.Multipliers.Total(BonusKind.Experience), 1e-9);
            g.Purchases.Deliver(Item(g, "nova_ultimate_bundle"), "d");
            Assert.AreEqual(3d, g.Multipliers.Total(BonusKind.Money), 1e-9, "Один бонус дважды не действует");
            g.Boosts.Add(RewardKind.MoneyBoost, 300);
            Assert.AreEqual(6d, g.Multipliers.Total(BonusKind.Money), 1e-9, "Реклама удваивает — всего вшестеро");
            TestKit.Run(g, 301f, 0.1f);
            Assert.AreEqual(3d, g.Multipliers.Total(BonusKind.Money), 1e-9, "Временный бонус закончился");
            Assert.AreEqual(3d, SaveTests.Reload(g).Multipliers.Total(BonusKind.Money), 1e-9);
        }

        [Test]
        public void Bundle_WarnsAboutOwnedParts()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            StoreItemDefinition bundle = Item(g, "nova_ultimate_bundle");
            Assert.IsFalse(g.Purchases.PartlyOwned(bundle));
            g.Purchases.Deliver(Item(g, "vip_permanent"), "a");
            Assert.IsTrue(g.Purchases.PartlyOwned(bundle));
            g.Purchases.Deliver(bundle, "b");
            Assert.IsTrue(g.Purchases.Owns(Item(g, "double_xp_permanent")), "Всё из набора считается купленным");
        }

        [Test]
        public void Restore_ReturnsPermanentPurchases()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            var store = new FakeStore();
            store.Owned.Add(new KeyValuePair<string, string>("vip_permanent", "old-1"));
            g.Purchases.Backend = store;
            PurchaseResult result = PurchaseResult.Failed;
            g.Purchases.Restore(r => result = r);
            Assert.AreEqual(PurchaseResult.Success, result);
            Assert.IsTrue(g.Purchases.Has("vip"));
            Assert.IsTrue(g.Cosmetics.Owns("byte_vip"));
        }

        [Test]
        public void CrystalPacks_ShowRealTerms()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            PackDefinition neon = g.Database.packs.First(p => p.id == "neon");
            Assert.AreEqual(BuyResult.NoMoney, g.LimitedShop.Buy(neon));
            g.Wallet.AddCrystals(neon.crystals);
            Assert.AreEqual(BuyResult.Ok, g.LimitedShop.Buy(neon));
            Assert.IsTrue(g.LimitedShop.Owns(neon));
            Assert.AreEqual(BuyResult.AlreadyDone, g.LimitedShop.Buy(neon));
            foreach (RewardItem r in neon.rewards) Assert.IsTrue(g.Cosmetics.Owns(r.id), r.id);
        }

        // ---------- промокоды ----------

        private static PromoResult Enter(GameSimulation g, string code)
        {
            PromoResult result = PromoResult.NoInternet;
            g.PromoCodes.Activate(code, (r, rewards) => result = r);
            return result;
        }

        [Test]
        public void PromoCodes_WorkOnce_IgnoringCaseAndSpaces()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            long crystals = g.Wallet.Crystals;
            BigNumber coins = g.Wallet.Coins;
            Assert.AreEqual(PromoResult.Success, Enter(g, "  nova 2027 "));
            Assert.AreEqual(crystals + 50, g.Wallet.Crystals);
            Assert.IsTrue(g.Wallet.Coins >= coins);
            Assert.IsTrue(g.Cosmetics.Owns("sticker_nova"));
            Assert.AreEqual(PromoResult.AlreadyUsed, Enter(g, "NOVA2027"));
            Assert.AreEqual(PromoResult.Success, Enter(g, "Monster100"));
            Assert.AreEqual(crystals + 150, g.Wallet.Crystals);
            Assert.IsTrue(g.Cosmetics.Owns("checkout_golden"));
            Assert.AreEqual(PromoResult.NotFound, Enter(g, "WRONG"));
            Assert.AreEqual(PromoResult.NotFound, Enter(g, ""));
            Assert.AreEqual(PromoResult.AlreadyUsed, Enter(SaveTests.Reload(g), "nova2027"));
        }

        [Test]
        public void PromoCode_GivesExactCoins()
        {
            var g = new GameSimulation(GameDatabase.CreateDefault(), 1);
            g.StartNew(false);
            double before = g.Wallet.Coins.ToDouble();
            Enter(g, "NOVA2027");
            Assert.AreEqual(before + 5000d, g.Wallet.Coins.ToDouble(), 1e-6);
            Enter(g, "MONSTER100");
            Assert.AreEqual(before + 15000d, g.Wallet.Coins.ToDouble(), 1e-6);
        }

        [Test]
        public void SecondGoldenCheckout_BecomesCrystals()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            g.Cosmetics.Unlock("checkout_golden");
            long crystals = g.Wallet.Crystals;
            Enter(g, "MONSTER100");
            Assert.Greater(g.Wallet.Crystals, crystals + 100, "За повтор — компенсация");
        }

        // ---------- реклама ----------

        private sealed class FakeAds : IAdsBackend
        {
            public bool Finish = true;
            public bool Ready { get { return true; } }
            public void Show(Action<bool> done) { done(Finish); done(Finish); }
        }

        [Test]
        public void RewardedAd_PaysOnlyWhenWatched_AndOnce()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            var ads = new FakeAds { Finish = false };
            Assert.IsFalse(g.Ads.CanShow(AdOffer.Crystals), "Без рекламы кнопка неактивна");
            g.Ads.Backend = ads;
            long crystals = g.Wallet.Crystals;
            g.Ads.Show(AdOffer.Crystals, ok => Assert.IsFalse(ok));
            Assert.AreEqual(crystals, g.Wallet.Crystals, "Не досмотрел — награды нет");
            ads.Finish = true;
            g.Ads.Show(AdOffer.Crystals, null);
            Assert.AreEqual(crystals + 5, g.Wallet.Crystals, "Двойной ответ рекламы не даёт двойную награду");
            for (int i = 0; i < 20; i++) g.Ads.Show(AdOffer.Crystals, null);
            Assert.AreEqual(crystals + 5 * RewardedAdsManager.PerDay, g.Wallet.Crystals, "Дневной предел");
        }

        [Test]
        public void HouseAds_WorkOffline_FivePerDay()
        {
            GameSimulation g = TestKit.BigShop(3, false);
            double now = 1.8e9;
            g.Clock.LocalSource = () => now;
            var cards = new List<int>();
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(g.HouseAds.CanShow, "Карточка " + (i + 1));
                cards.Add(g.HouseAds.NextCard);
                Assert.IsNotNull(g.HouseAds.Finish(g.HouseAds.NextCard));
                Assert.IsFalse(g.HouseAds.CanShow, "Между карточками — десять минут");
                Assert.IsNull(g.HouseAds.Finish(g.HouseAds.NextCard));
                now += HouseAdsManager.Pause + 1d;
            }
            Assert.AreEqual(5, cards.Distinct().Count(), "Пять разных карточек");
            Assert.IsFalse(g.HouseAds.CanShow, "Больше пяти в день нельзя");
            now += GameClock.SecondsPerDay;
            Assert.IsTrue(g.HouseAds.CanShow, "На следующий день снова можно");
        }

        // ---------- сеть ----------

        [Test]
        public void Network_RecoversByItself()
        {
            var n = new NetworkManager();
            int checks = 0, restored = 0;
            n.CheckRequested += () => checks++;
            n.Restored += () => restored++;
            n.Tick(0.1f, false);
            Assert.AreEqual(ConnectionState.Offline, n.State);
            n.Tick(1f, true);
            Assert.AreEqual(ConnectionState.Connecting, n.State);
            Assert.AreEqual(1, checks);
            n.ReportFailure();
            Assert.AreEqual(ConnectionState.ServerUnavailable, n.State);
            for (int i = 0; i < 600 && checks < 2; i++) n.Tick(1f, true);
            Assert.AreEqual(2, checks, "Проверка повторяется сама");
            n.ReportSuccess(0.2f);
            Assert.AreEqual(ConnectionState.Online, n.State);
            Assert.AreEqual(1, restored);
            n.ReportSuccess(6f);
            Assert.AreEqual(ConnectionState.Limited, n.State);
            n.Tick(0.1f, false);
            Assert.AreEqual(ConnectionState.Offline, n.State);
        }

        [Test]
        public void Network_SilenceMeansNoInternet()
        {
            var n = new NetworkManager();
            n.Tick(1f, true);
            n.ReportFailure(true);
            Assert.AreEqual(ConnectionState.Offline, n.State, "Ответа нет совсем: интернета нет");
            n.ReportSuccess(0.1f);
            n.ReportFailure(true);
            Assert.AreEqual(ConnectionState.Limited, n.State, "Один сбой ещё не обрыв");
            n.ReportFailure(true);
            Assert.AreEqual(ConnectionState.Offline, n.State);
            n.ReportFailure();
            Assert.AreEqual(ConnectionState.ServerUnavailable, n.State, "Сервер ответил ошибкой");
        }

        [Test]
        public void JubileePack_AppearsAfterAWeek_AndStays()
        {
            GameSimulation g = TestKit.BigShop(26, false);
            PackDefinition pack = g.Database.packs.First(p => p.id == "jubilee");
            double start = g.Clock.Now, now = start;
            g.Clock.LocalSource = () => now;
            g.Wallet.AddCrystals(1000, false);
            Assert.IsFalse(g.LimitedShop.IsAvailable(pack));
            Assert.AreNotEqual(BuyResult.Ok, g.LimitedShop.Buy(pack));
            now = start + 7.1d * GameClock.SecondsPerDay;
            Assert.AreEqual(7, g.ShopDays);
            Assert.IsTrue(g.LimitedShop.IsAvailable(pack));
            g.Economy.Earn(new BigNumber(1, 40), BigNumber.Zero, false);
            Assert.IsTrue(g.Prestige.Perform());
            Assert.AreEqual(7, g.ShopDays, "перерождение не отменяет день рождения магазина");
            GameSimulation again = SaveTests.Reload(g);
            again.Clock.LocalSource = () => now;
            Assert.AreEqual(7, again.ShopDays);
            Assert.AreEqual(BuyResult.Ok, again.LimitedShop.Buy(pack));
            Assert.IsTrue(again.Cosmetics.Owns("sale_confetti"));
        }

        [Test]
        public void Vip_IsOneStatus_WithOneBonus()
        {
            GameSimulation g = TestKit.NewGame();
            int times = 0;
            g.Vip.Activated += () => times++;
            Assert.IsFalse(g.Vip.IsActive);
            double money = g.Multipliers.Total(BonusKind.Money), xp = g.Multipliers.Total(BonusKind.Experience);
            g.Purchases.Deliver(g.Database.StoreItem("vip_permanent"), "a");
            g.Purchases.Deliver(g.Database.StoreItem("nova_ultimate_bundle"), "b");
            Assert.IsTrue(g.Vip.IsActive);
            Assert.AreEqual(1, times);
            Assert.AreEqual(money * 1.5d * 2d, g.Multipliers.Total(BonusKind.Money), 1e-9, "VIP и Double Money вместе — x3");
            Assert.AreEqual(xp * 1.5d * 2d, g.Multipliers.Total(BonusKind.Experience), 1e-9);
            Assert.IsTrue(SaveTests.Reload(g).Vip.IsActive);
        }
    }
}
