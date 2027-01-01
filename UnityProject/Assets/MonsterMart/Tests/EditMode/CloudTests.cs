using System;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    /// <summary>Облачная копия: новый прогресс не затирается старым, спорные случаи решает игрок.</summary>
    public class CloudTests
    {
        private sealed class FakeCloud : ICloudBackend
        {
            public string Text;
            public bool Online = true;
            public int Writes;
            public bool Ready { get { return true; } }
            public void Read(Action<bool, string> done) { done(Online, Online ? Text : null); }
            public void Write(string text, Action<bool> done)
            {
                if (Online) { Text = text; Writes++; }
                done(Online);
            }
        }

        /// <summary>Одно устройство: свои файлы, своя игра, общее облако.</summary>
        private sealed class Device
        {
            public readonly MemoryStorage Files = new MemoryStorage();
            public readonly SaveManager Saves;
            public readonly CloudSyncManager Cloud;
            public GameSimulation Game;
            public int Reloads;

            public Device(ICloudBackend cloud, GameSimulation game, string edition = "release")
            {
                Game = game;
                Saves = new SaveManager(Files, edition, () => new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc));
                Assert.IsTrue(Saves.TrySave(game));
                Cloud = new CloudSyncManager(Files, Saves, () => Game) { Backend = cloud };
                Cloud.Replaced += () =>
                {
                    Reloads++;
                    Game = new GameSimulation(GameDatabase.CreateDefault(), 3);
                    Assert.AreEqual(LoadOutcome.Loaded, Saves.Load(Game), Saves.LastError);
                };
            }

            public void Play(float seconds) { TestKit.Run(Game, seconds, 0.1f); }
        }

        private static GameSimulation Shop(int level, ulong seed = 11)
        {
            GameSimulation g = TestKit.BigShop(level, false, seed);
            TestKit.Run(g, 5f);
            return g;
        }

        [Test]
        public void FirstSync_StoresTheGame_AndRepeatsOnlyAfterPlaying()
        {
            var cloud = new FakeCloud();
            var phone = new Device(cloud, Shop(4));
            phone.Cloud.Sync();
            Assert.AreEqual(CloudState.Synced, phone.Cloud.State);
            Assert.AreEqual(1, cloud.Writes);
            phone.Cloud.Sync();
            Assert.AreEqual(1, cloud.Writes, "ничего не изменилось — писать нечего");
            phone.Play(10f);
            phone.Cloud.Sync();
            Assert.AreEqual(2, cloud.Writes);
            Assert.AreEqual(0, phone.Reloads);
        }

        [Test]
        public void NewPhone_TakesTheGameFromTheCloud()
        {
            var cloud = new FakeCloud();
            var old = new Device(cloud, Shop(7));
            old.Cloud.Sync();
            var phone = new Device(cloud, TestKit.NewGame(true));
            phone.Play(20f);
            phone.Cloud.Sync();
            Assert.AreEqual(CloudState.Synced, phone.Cloud.State);
            Assert.AreEqual(1, phone.Reloads);
            Assert.AreEqual(7, phone.Game.Building.ShopLevel);
            Assert.IsTrue(phone.Files.Exists(CloudSyncManager.KeptLocal), "прежняя игра осталась рядом");
        }

        [Test]
        public void TwoDevices_TakingTurns_NeverLoseProgress()
        {
            var cloud = new FakeCloud();
            var a = new Device(cloud, Shop(5));
            a.Cloud.Sync();
            var b = new Device(cloud, TestKit.NewGame(true));
            b.Cloud.Sync();
            b.Play(30f);
            b.Game.Wallet.AddCrystals(70, false);
            b.Cloud.Sync();
            long crystals = b.Game.Wallet.Crystals;
            a.Cloud.Sync();
            Assert.AreEqual(1, a.Reloads, "на первом устройстве не играли — берётся более новая копия");
            Assert.AreEqual(crystals, a.Game.Wallet.Crystals);
            Assert.AreEqual(CloudState.Synced, a.Cloud.State);
        }

        private static void Quarrel(out FakeCloud cloud, out Device a, out Device b)
        {
            cloud = new FakeCloud();
            a = new Device(cloud, Shop(5));
            a.Cloud.Sync();
            b = new Device(cloud, TestKit.NewGame(true));
            b.Cloud.Sync();
            b.Play(30f);
            b.Game.Building.UpgradeShop();
            b.Cloud.Sync();
            a.Play(40f);
            a.Cloud.Sync();
        }

        [Test]
        public void BothPlayed_PlayerChooses_NothingIsOverwrittenBefore()
        {
            FakeCloud cloud;
            Device a, b;
            Quarrel(out cloud, out a, out b);
            string before = cloud.Text;
            Assert.AreEqual(CloudState.Conflict, a.Cloud.State);
            Assert.AreEqual(5, a.Cloud.Local.Shop);
            Assert.AreEqual(6, a.Cloud.Remote.Shop);
            a.Cloud.Tick(10000d, true);
            Assert.AreEqual(before, cloud.Text, "пока игрок не выбрал, облако не меняется");
            Assert.AreEqual(5, a.Game.Building.ShopLevel);

            a.Cloud.Resolve(true);
            Assert.AreEqual(CloudState.Synced, a.Cloud.State);
            Assert.AreNotEqual(before, cloud.Text);
            Assert.AreEqual(before, a.Files.Read(CloudSyncManager.KeptCloud), "отвергнутая копия не пропадает");
            Assert.AreEqual(5, a.Game.Building.ShopLevel);
        }

        [Test]
        public void BothPlayed_PlayerTakesTheCloud()
        {
            FakeCloud cloud;
            Device a, b;
            Quarrel(out cloud, out a, out b);
            a.Cloud.Resolve(false);
            Assert.AreEqual(6, a.Game.Building.ShopLevel);
            Assert.AreEqual(1, a.Reloads);
            Assert.IsTrue(a.Files.Exists(CloudSyncManager.KeptLocal));
        }

        [Test]
        public void Rewards_AreNotGivenTwice_AfterSync()
        {
            var cloud = new FakeCloud();
            var a = new Device(cloud, Shop(3));
            Assert.IsNotNull(a.Game.RewardBox.TryGrant("gift_1", new[] { RewardItem.Crystals(25) }));
            a.Cloud.Sync();
            var b = new Device(cloud, TestKit.NewGame(true));
            b.Cloud.Sync();
            long crystals = b.Game.Wallet.Crystals;
            Assert.IsNull(b.Game.RewardBox.TryGrant("gift_1", new[] { RewardItem.Crystals(25) }));
            Assert.AreEqual(crystals, b.Game.Wallet.Crystals);
        }

        [Test]
        public void NewerOrForeignCopies_AreNotTouched_BrokenOnesAreKeptAside()
        {
            var cloud = new FakeCloud();
            var phone = new Device(cloud, Shop(3));
            string newer = phone.Saves.Encode(phone.Game.Save()).Replace("\"version\":1", "\"version\":99");
            Assert.IsTrue(newer.Contains("99"));
            cloud.Text = newer;
            phone.Cloud.Sync();
            Assert.AreEqual(CloudState.Failed, phone.Cloud.State);
            Assert.AreEqual(newer, cloud.Text);

            var developer = new Device(cloud, Shop(9), "developer");
            string foreign = developer.Saves.Encode(developer.Game.Save());
            cloud.Text = foreign;
            phone.Cloud.Sync();
            Assert.AreEqual(CloudState.Failed, phone.Cloud.State, "прогресс версии разработчика в обычную игру не попадает");
            Assert.AreEqual(foreign, cloud.Text);

            cloud.Text = "мусор";
            phone.Cloud.Sync();
            Assert.AreEqual(CloudState.Synced, phone.Cloud.State);
            Assert.AreEqual("мусор", phone.Files.Read(CloudSyncManager.KeptCloud));
        }

        [Test]
        public void WithoutCloud_OrInternet_NothingHappens()
        {
            var phone = new Device(new NoCloud(), Shop(3));
            phone.Cloud.Tick(1000d, true);
            Assert.AreEqual(CloudState.Idle, phone.Cloud.State);
            var cloud = new FakeCloud { Online = false };
            phone.Cloud.Backend = cloud;
            phone.Cloud.Tick(1000d, false);
            Assert.AreEqual(CloudState.Idle, phone.Cloud.State);
            phone.Cloud.Tick(1000d, true);
            Assert.AreEqual(CloudState.Failed, phone.Cloud.State);
            cloud.Online = true;
            phone.Cloud.SetEnabled(false);
            phone.Cloud.Tick(1000d, true);
            Assert.AreEqual(0, cloud.Writes, "выключено игроком");
            var again = new CloudSyncManager(phone.Files, phone.Saves, () => phone.Game);
            Assert.IsFalse(again.Enabled, "выбор игрока запоминается");
        }
    }
}
