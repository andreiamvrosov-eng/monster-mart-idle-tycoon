using System.Collections.Generic;
using System.Linq;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    /// <summary>Зал на всех ста уровнях, расстановка мебели и украшения.</summary>
    public class LayoutTests
    {
        [Test]
        public void EveryShopLevel_HasFreePathsAndNoOverlaps()
        {
            GameSimulation g = TestKit.BigShop(1, false);
            for (int level = 1; level <= 100; level++)
            {
                if (level > 1) Assert.AreEqual(BuyResult.Ok, g.Building.UpgradeShop());
                foreach (ShelfState s in g.Building.Shelves) if (!s.Built) g.Building.BuyShelf(s);
                foreach (CheckoutStation c in g.Checkouts.All) if (!c.Built) g.Checkouts.Buy(c);
                Assert.IsTrue(g.Building.EverythingReachable(), "Уровень " + level + ": до чего-то нельзя дойти");

                var bodies = new List<FloorRect>();
                foreach (ShelfState s in g.Building.Shelves) if (g.Building.IsVisible(s)) bodies.Add(s.Place.Body);
                foreach (CheckoutStation c in g.Checkouts.All) if (g.Checkouts.IsVisible(c)) bodies.Add(c.Place.Body);
                bodies.Add(g.Building.Layout.Storage.Body);
                for (int i = 0; i < bodies.Count; i++)
                {
                    Assert.IsTrue(g.Building.Layout.Zones.Any(z => bodies[i].Inside(z.Floor, -0.01f)), "Уровень " + level + ": мебель вне зала");
                    for (int k = i + 1; k < bodies.Count; k++) Assert.IsFalse(bodies[i].Overlaps(bodies[k], -0.01f), "Уровень " + level + ": мебель пересекается");
                }
            }
            Assert.IsTrue(g.Building.Shelves.All(s => s.Built), "К сотому уровню построены все полки");
            Assert.IsTrue(g.Checkouts.All.All(c => c.Built), "К сотому уровню построены все кассы");
        }

        [Test]
        public void Furniture_CannotBlockTheShop()
        {
            GameSimulation g = TestKit.BigShop(8, false);
            ShelfState shelf = g.Building.Shelves[1];
            Vec2 home = shelf.Place.Center;
            int turn = shelf.Place.Turn;
            Assert.AreEqual(PlaceResult.Outside, g.Building.TryMove(shelf, new Vec2(-3f, 2f), 0));
            Assert.AreEqual(PlaceResult.Overlap, g.Building.TryMove(shelf, g.Building.Shelves[0].Place.Center, 0));
            Assert.AreNotEqual(PlaceResult.Ok, g.Building.TryMove(shelf, g.Building.Layout.EntryInside, 1), "Дверь нельзя загородить");
            Assert.AreEqual(home, shelf.Place.Center, "Неудачная попытка ничего не двигает");
            Assert.AreEqual(turn, shelf.Place.Turn);
            Assert.IsTrue(g.Building.EverythingReachable());
        }

        [Test]
        public void RandomFurnitureMoves_NeverTrapCustomers([Values(1UL, 2UL)] ulong seed)
        {
            GameSimulation g = TestKit.BigShop(24, true, seed);
            var rng = new Rng(seed + 100);
            int moved = 0;
            for (int round = 0; round < 60; round++)
            {
                ShelfState s = g.Building.Shelves[rng.Range(0, g.Building.Shelves.Count)];
                FloorRect floor = g.Building.Layout.Zones[0].Floor;
                var target = new Vec2(rng.Range(floor.X0, floor.X1), rng.Range(floor.Z0, floor.Z1));
                if (s.Built && g.Building.TryMove(s, target, rng.Range(0, 4)) == PlaceResult.Ok) moved++;
                Assert.IsTrue(g.Building.EverythingReachable());
                TestKit.Run(g, 2f);
            }
            Assert.Greater(moved, 5, "Мебель удаётся двигать");
            long served = g.Stats.CustomersServed;
            TestKit.Run(g, 60f);
            Assert.Greater(g.Stats.CustomersServed, served, "После перестановок магазин продолжает торговать");
            foreach (CustomerAI c in g.Customers.Active) Assert.IsTrue(g.Building.Grid.IsWalkable(c.Position) || c.State == CustomerState.Leaving || c.Position.x < 0.5f, c.Def.id + " стоит в мебели");
        }

        [Test]
        public void MovedFurniture_SurvivesReloadAndCanBeReset()
        {
            GameSimulation g = TestKit.BigShop(12, false);
            ShelfState shelf = g.Building.Shelves.First(s => s.Built);
            Vec2 home = shelf.Place.Center;
            Vec2 target = Vec2.Zero;
            bool ok = false;
            for (float x = 1.5f; x < 8f && !ok; x += 0.25f)
                for (float z = 1.5f; z < 8f && !ok; z += 0.25f)
                {
                    target = new Vec2(x, z);
                    ok = Vec2.Distance(target, home) > 0.6f && g.Building.TryMove(shelf, target, 1) == PlaceResult.Ok;
                }
            Assert.IsTrue(ok, "Нашлось другое место для полки");

            GameSimulation copy = SaveTests.Reload(g);
            Assert.AreEqual(target, copy.Building.Shelves[shelf.Index].Place.Center);
            Assert.AreEqual(1, copy.Building.Shelves[shelf.Index].Place.Turn);
            Assert.IsTrue(copy.Building.EverythingReachable());
            copy.Building.ResetFurniture();
            Assert.AreEqual(home, copy.Building.Shelves[shelf.Index].Place.Center);
        }

        [Test]
        public void ShopGrowth_KeepsMovedFurnitureUsable()
        {
            GameSimulation g = TestKit.BigShop(9, false);
            foreach (ShelfState s in g.Building.Shelves)
            {
                if (!s.Built) continue;
                for (float x = 1.2f; x < 7f; x += 0.75f) if (g.Building.TryMove(s, new Vec2(x, s.Place.Center.z), s.Place.Turn) == PlaceResult.Ok) break;
            }
            while (g.Building.ShopLevel < 100)
            {
                g.Building.UpgradeShop();
                Assert.IsTrue(g.Building.EverythingReachable(), "Уровень " + g.Building.ShopLevel);
            }
        }

        [Test]
        public void Decorations_AreBoughtPlacedAndStored()
        {
            GameSimulation g = TestKit.BigShop(12, false);
            DecorDefinition plant = g.Database.decor.First(d => d.id == "plant");
            Assert.AreEqual(BuyResult.Ok, g.Decor.Buy(plant));
            Assert.AreEqual(1, g.Decor.InStore(plant));
            PlacedDecor p = g.Decor.Place(plant);
            Assert.IsNotNull(p, "Для растения нашлось место");
            Assert.AreEqual(0, g.Decor.InStore(plant));
            Assert.Greater(g.Decor.Comfort, 0f, "Украшения делают магазин уютнее");
            Assert.IsTrue(g.Building.EverythingReachable());
            Assert.AreEqual(1, SaveTests.Reload(g).Decor.Placed.Count);
            g.Decor.Store(p);
            Assert.AreEqual(1, g.Decor.InStore(plant));
            Assert.AreEqual(0f, g.Decor.Comfort);
        }

        [Test]
        public void EveryDecoration_CanBePlaced()
        {
            GameSimulation g = TestKit.BigShop(40, false);
            foreach (DecorDefinition d in g.Database.decor)
            {
                g.Decor.Unlock(d.id);
                Assert.IsNotNull(g.Decor.Place(d), d.id);
                Assert.IsTrue(g.Building.EverythingReachable(), d.id);
            }
            TestKit.KeepStocked(g);
            Assert.IsTrue(TestKit.RunUntil(g, x => x.Customers.Active.Count > 3, 60f), "Покупатели приходят");
        }
    }
}
