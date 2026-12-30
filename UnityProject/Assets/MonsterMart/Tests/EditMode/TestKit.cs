using System;
using System.Collections.Generic;
using MonsterMart.Core;

namespace MonsterMart.Tests
{
    /// <summary>Общие заготовки для тестов.</summary>
    internal static class TestKit
    {
        public static GameSimulation NewGame(bool tutorial = false, ulong seed = 12345)
        {
            var game = new GameSimulation(GameDatabase.CreateDefault(), seed);
            game.StartNew(tutorial);
            return game;
        }

        public static void Run(GameSimulation game, float seconds, float dt = 0.05f, Action<GameSimulation> each = null)
        {
            int steps = (int)Math.Round(seconds / dt);
            for (int i = 0; i < steps; i++)
            {
                game.Tick(dt);
                if (each != null) each(game);
            }
        }

        /// <summary>Выполнять симуляцию, пока условие не станет истинным. false — не дождались.</summary>
        public static bool RunUntil(GameSimulation game, Func<GameSimulation, bool> condition, float maxSeconds, Action<GameSimulation> each = null)
        {
            for (float t = 0f; t < maxSeconds; t += 0.05f)
            {
                if (condition(game)) return true;
                game.Tick(0.05f);
                if (each != null) each(game);
            }
            return condition(game);
        }

        /// <summary>Денег хватит на всё.</summary>
        public static readonly BigNumber Fortune = new BigNumber(1, 60);

        /// <summary>Магазин нужного уровня: все открытые полки и кассы построены, при желании наняты все сотрудники.</summary>
        public static GameSimulation BigShop(int level, bool staff, ulong seed = 5)
        {
            GameSimulation g = NewGame(false, seed);
            g.Events.Auto = false;
            g.Wallet.AddCoins(Fortune);
            while (g.Building.ShopLevel < level) g.Building.UpgradeShop();
            foreach (ShelfState s in g.Building.Shelves) if (!s.Built) g.Building.BuyShelf(s);
            foreach (CheckoutStation c in g.Checkouts.All) if (!c.Built) g.Checkouts.Buy(c);
            if (staff) foreach (EmployeeState e in g.Employees.All) g.Employees.Hire(e);
            return g;
        }

        /// <summary>Все штуки товара, которые сейчас есть в магазине: склад, полки, корзины, руки сотрудников и заказы в пути.</summary>
        public static long UnitsOf(GameSimulation g, ProductStock p)
        {
            long n = p.Stored + g.Inventory.IncomingOf(p) + g.Customers.UnpaidUnits(p) + g.Employees.CarriedUnits(p);
            foreach (ShelfState s in g.Building.Shelves) if (s.Built && s.Product == p) n += s.Stock;
            return n;
        }

        public static void KeepStocked(GameSimulation game)
        {
            foreach (ShelfState s in game.Building.Shelves)
                if (s.Built) s.Stock = s.Capacity;
        }
    }

    internal sealed class MemoryStorage : ISaveStorage
    {
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>();
        public bool FailWrites;
        public bool TruncateWrites;

        public bool Exists(string name) { return Files.ContainsKey(name); }
        public string Read(string name) { return Files[name]; }

        public void Write(string name, string text)
        {
            if (FailWrites) throw new System.IO.IOException("Нет места на диске");
            Files[name] = TruncateWrites ? text.Substring(0, text.Length / 2) : text;
        }

        public void Replace(string from, string to)
        {
            Files[to] = Files[from];
            Files.Remove(from);
        }

        public void Delete(string name) { Files.Remove(name); }
    }
}
