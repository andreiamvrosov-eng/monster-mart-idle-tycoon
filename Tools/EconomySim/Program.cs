using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MonsterMart.Core;

/// <summary>
/// Бот-игрок. Раз в секунду смотрит на магазин и делает то же, что обычный человек:
/// пополняет полки, заказывает товар, покупает доступные улучшения, копит на следующий уровень.
/// </summary>
internal sealed class Bot
{
    public string Name;
    /// <summary>Нажатий в секунду, пока у кассы есть покупатель.</summary>
    public float TapsPerSecond;
    /// <summary>Доля времени, когда игрок активно смотрит в экран.</summary>
    public float Attention;
}

internal sealed class RunResult
{
    public readonly SortedDictionary<int, double> ShopLevelAt = new SortedDictionary<int, double>();
    public double CashierAt = -1, FirstUpgradeAt = -1, SecondShelfAt = -1, ThirdShelfAt = -1, FirstTurboAt = -1;
    public readonly List<string> Timeline = new List<string>();
    public int ProfileLevel;
    public string ProfitAtEnd;
    public long Served, Lost, Crystals;
    public int Purchases;
    public double LongestWait;
}

internal static class Program
{
    private static int Main(string[] args)
    {
        float minutes = args.Length > 0 ? float.Parse(args[0], System.Globalization.CultureInfo.InvariantCulture) : 60f;
        int seeds = args.Length > 1 ? int.Parse(args[1]) : 8;
        var bots = new[]
        {
            new Bot { Name = "активный", TapsPerSecond = 5f, Attention = 1f },
            new Bot { Name = "обычный", TapsPerSecond = 3.5f, Attention = 0.6f },
            new Bot { Name = "ленивый", TapsPerSecond = 0f, Attention = 0.25f }
        };

        var results = new RunResult[bots.Length, seeds];
        Parallel.For(0, bots.Length * seeds, i => results[i / seeds, i % seeds] = Play(bots[i / seeds], (ulong)(1000 + i % seeds), minutes));

        for (int b = 0; b < bots.Length; b++)
        {
            RunResult[] r = Enumerable.Range(0, seeds).Select(s => results[b, s]).ToArray();
            Console.WriteLine("== Игрок: " + bots[b].Name + " (нажатий/с " + bots[b].TapsPerSecond + ", внимание " + bots[b].Attention + ")");
            Console.WriteLine("   первое улучшение " + Stat(r, x => x.FirstUpgradeAt) + " | кассир " + Stat(r, x => x.CashierAt) +
                              " | вторая полка " + Stat(r, x => x.SecondShelfAt) + " | третья полка " + Stat(r, x => x.ThirdShelfAt) +
                              " | первое TURBO " + Stat(r, x => x.FirstTurboAt));
            var line = new StringBuilder("   уровни магазина:");
            for (int level = 2; level <= 5; level++)
            {
                int l = level;
                line.Append("  ").Append(l).Append(" — ").Append(Stat(r, x => x.ShopLevelAt.ContainsKey(l) ? x.ShopLevelAt[l] : -1));
            }
            Console.WriteLine(line);
            Console.WriteLine("   к концу: профиль " + string.Join("/", r.Select(x => x.ProfileLevel).Distinct().OrderBy(x => x)) +
                              ", прибыль " + r[0].ProfitAtEnd + "/с, обслужено " + r[0].Served + ", ушло без покупки " + r[0].Lost +
                              ", кристаллов " + r[0].Crystals + ", покупок улучшений " + r[0].Purchases +
                              ", самое долгое ожидание покупки " + Clock(r.Max(x => x.LongestWait)));
        }

        Console.WriteLine();
        Console.WriteLine("Хронология «обычного» игрока:");
        foreach (string s in results[1, 0].Timeline) Console.WriteLine("   " + s);
        return 0;
    }

    private static string Stat(IEnumerable<RunResult> r, Func<RunResult, double> f)
    {
        double[] v = r.Select(f).Where(x => x >= 0).OrderBy(x => x).ToArray();
        if (v.Length == 0) return "нет";
        string s = Clock(v[v.Length / 2]);
        return v.Length > 1 ? s + " (" + Clock(v[0]) + "–" + Clock(v[v.Length - 1]) + ")" : s;
    }

    private static string Clock(double seconds) { return NumberFormatter.Time(seconds); }

    private static RunResult Play(Bot bot, ulong seed, float minutes)
    {
        var g = new GameSimulation(GameDatabase.CreateDefault(), seed);
        var r = new RunResult();
        var rng = new Rng(seed * 31 + 7);
        g.StartNew(true);
        double time = 0, lastPurchase = 0;
        g.Building.ShopLevelChanged += l => { r.ShopLevelAt[l] = time; r.Timeline.Add(Clock(time) + "  магазин " + l + ", прибыль " + NumberFormatter.PerSecond(g.Economy.ProfitPerSecond)); };
        g.Combo.TurboStarted += () => { if (r.FirstTurboAt < 0) { r.FirstTurboAt = time; r.Timeline.Add(Clock(time) + "  первое TURBO"); } };
        g.Experience.LevelUp += x => r.Timeline.Add(Clock(time) + "  профиль " + x.Level);

        Action<string> bought = what =>
        {
            r.Purchases++;
            if (time - lastPurchase > r.LongestWait) r.LongestWait = time - lastPurchase;
            lastPurchase = time;
        };

        float tap = 0f, think = 0f, focus = 0f;
        bool looking = true;
        const float dt = 0.05f;
        while (time < minutes * 60f)
        {
            time += dt;
            if (time > 5 && g.Tutorial.Step == TutorialStep.Intro) g.Tutorial.CompleteIntro();
            focus -= dt;
            if (focus <= 0f)
            {
                looking = g.Tutorial.IsActive || rng.Chance(bot.Attention);
                focus = rng.Range(6f, 14f);
            }

            if (looking)
            {
                tap += dt;
                float rate = g.Tutorial.IsActive ? 3f : bot.TapsPerSecond;
                if (rate > 0f && tap >= 1f / rate)
                {
                    tap = 0f;
                    if (g.Checkout.Current != null) g.Checkout.Tap();
                }

                think += dt;
                if (think >= 1f)
                {
                    think = 0f;
                    Think(g, r, time, bought);
                }
            }

            g.Tick(dt);
        }

        r.ProfileLevel = g.Experience.Level;
        r.ProfitAtEnd = NumberFormatter.Short(g.Economy.ProfitPerSecond);
        r.Served = g.Stats.CustomersServed;
        r.Lost = g.Stats.CustomersLost;
        r.Crystals = g.Wallet.Crystals;
        return r;
    }

    private static void FollowTutorial(GameSimulation g, RunResult r, double time, Action<string> bought)
    {
        ShelfState shelf = g.Building.Shelves[0];
        ProductStock p = shelf.Product;
        if (shelf.Stock == 0) g.Building.Restock(shelf);
        if (p.Stored < 6 && g.Inventory.Orders.Count == 0) g.Inventory.TryOrder(p, Math.Min(10, g.Inventory.AffordableUnits(p, 10)));
        if (g.Tutorial.Step == TutorialStep.UpgradeShelf && g.Building.UpgradeShelf(shelf, BuyMode.One)) { r.FirstUpgradeAt = time; bought("shelf"); }
        if (g.Tutorial.Step == TutorialStep.HireCashier && g.Employees.Hire(g.Employees.All[0]) == BuyResult.Ok) { r.CashierAt = time; bought("cashier"); }
    }

    private static void Think(GameSimulation g, RunResult r, double time, Action<string> bought)
    {
        if (g.Tutorial.Step == TutorialStep.Intro) return;
        if (g.Tutorial.IsActive)
        {
            FollowTutorial(g, r, time, bought);
            return;
        }

        // 1. Полки и склад.
        BigNumber reserve = 0;
        foreach (ShelfState s in g.Building.Shelves)
        {
            if (!s.Built) continue;
            if (s.Missing > 0 && (s.Stock < s.Capacity / 2 || s.HasWaitingCustomer)) g.Building.Restock(s);
            int have = s.Product.Stored + g.Inventory.IncomingOf(s.Product);
            int want = s.Capacity * 2;
            if (have < want)
            {
                int units = Math.Min(want - have, g.Inventory.FreeSpace);
                units = g.Inventory.AffordableUnits(s.Product, units);
                if (units > 0) g.Inventory.TryOrder(s.Product, units);
            }
            reserve += g.Inventory.OrderCost(s.Product, 5);
        }

        // 2. Новый товар ставим, когда хватает денег сразу довести его витрину до выгодного уровня.
        List<ShelfState> built = g.Building.Shelves.Where(s => s.Built).ToList();
        foreach (ProductStock p in g.Inventory.Products)
        {
            if (!g.Inventory.IsUnlocked(p) || built.Any(s => s.Product == p)) continue;
            ShelfState worst = built.OrderBy(s => s.Price.ToDouble()).First();
            if (worst.Product.Def.sellPrice >= p.Def.sellPrice) continue;
            int target = p.Level;
            while (g.Economy.ShelfPrice(p, target).ToDouble() < worst.Price.ToDouble() * 1.05 && target < 100) target++;
            BigNumber cost = g.Inventory.OrderCost(p, 10);
            for (int l = p.Level; l < target; l++) cost += g.Upgrades.CostAt(g.Building.ShelfUpgradeBase(p), l - 1);
            if (g.Wallet.Coins < cost + reserve) continue;
            g.Building.AssignProduct(worst, p);
            while (p.Level < target && g.Building.UpgradeShelf(worst, BuyMode.One)) bought("shelf");
            r.Timeline.Add(Clock(time) + "  на полке новый товар: " + p.Def.id + " (витрина ур. " + p.Level + ")");
        }

        // 3. Покупки.
        EmployeeState cashier = g.Employees.All[0];
        if (g.Wallet.Coins <= reserve) return;
        if (g.Building.UpgradeShop() == BuyResult.Ok) { bought("shop"); return; }
        for (int i = 1; i < 3; i++)
        {
            if (g.Building.CheckShelfSlot(g.Building.Shelves[i]) != BuyResult.Ok) continue;
            if (g.Building.BuyShelf(g.Building.Shelves[i]) != BuyResult.Ok) continue;
            if (i == 1) r.SecondShelfAt = time; else r.ThirdShelfAt = time;
            bought("slot");
            return;
        }

        double goal = g.Building.NextShopLevel != null ? g.Building.NextShopLevel.cost : double.MaxValue;
        for (int n = 0; n < 4; n++)
        {
            BigNumber free = g.Wallet.Coins - reserve;
            // Близко к новому уровню — копим; иначе берём самое дешёвое.
            BigNumber limit = goal < double.MaxValue ? BigNumber.Min(free, goal * 0.12) : free * 0.35;
            if (goal < double.MaxValue && free > goal * 0.6) limit = goal * 0.02;

            BigNumber best = limit;
            Action buy = null;
            foreach (ShelfState s in built)
            {
                UpgradeQuote q = g.Building.QuoteShelf(s, BuyMode.One);
                ShelfState shelf = s;
                if (!q.MaxedOut && q.Cost < best) { best = q.Cost; buy = () => g.Building.UpgradeShelf(shelf, BuyMode.One); }
            }
            foreach (UpgradeDefinition u in g.Database.upgrades)
            {
                if (!g.Upgrades.IsUnlocked(u)) continue;
                UpgradeQuote q = g.Upgrades.Quote(u, BuyMode.One);
                UpgradeDefinition def = u;
                if (!q.MaxedOut && q.Cost < best) { best = q.Cost; buy = () => g.Upgrades.TryPurchase(def, BuyMode.One); }
            }
            UpgradeQuote e = g.Employees.Quote(cashier, BuyMode.One);
            if (!e.MaxedOut && e.Cost < best) { best = e.Cost; buy = () => g.Employees.Upgrade(cashier, BuyMode.One); }
            if (buy == null) break;
            buy();
            bought("upgrade");
        }
    }
}
