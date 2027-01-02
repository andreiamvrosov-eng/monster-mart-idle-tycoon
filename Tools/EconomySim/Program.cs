using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MonsterMart.Core;

/// <summary>
/// Бот-игрок. Раз в секунду смотрит на магазин и делает то же, что обычный человек:
/// пополняет полки, заказывает товар, нанимает сотрудников, покупает улучшения, копит на следующий уровень, забирает награды.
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
    public int ProfileLevel, ShopLevel, World, Staff, Events, Prestiges;
    public string ProfitAtEnd, Sources, CrystalSources;
    public long Served, Lost, Crystals;
    public int Purchases;
    public double LongestWait;
}

internal static class Program
{
    /// <summary>Насколько звонок ускоряет приход гостей; 0 — как в настройках игры.</summary>
    internal static float BellFlow;

    /// <summary>
    /// Аргументы: минуты игры, число партий, [дней], [высота и плавность роста цены уровня], [сила звонка]. С третьим аргументом бот играет
    /// «как в жизни»: несколько коротких заходов в день, между ними магазин работает без игрока. Последние нужны
    /// для подбора темпа, их смысл — в DefaultContent.UnitsFor.
    /// </summary>
    private static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args.Length == 3 && args[0] == "content") return ContentList.Write(args[1], args[2]);
        float minutes = args.Length > 0 ? float.Parse(args[0]) : 60f;
        int seeds = args.Length > 1 ? int.Parse(args[1]) : 8;
        int days = args.Length > 2 ? int.Parse(args[2]) : 0;
        if (args.Length > 4)
        {
            DefaultContent.UnitsHeight = double.Parse(args[3]);
            DefaultContent.UnitsLength = double.Parse(args[4]);
            if (args.Length > 5) BellFlow = float.Parse(args[5]);
        }
        var bots = new[]
        {
            new Bot { Name = "активный", TapsPerSecond = 5f, Attention = 1f },
            new Bot { Name = "обычный", TapsPerSecond = 3.5f, Attention = 0.6f },
            new Bot { Name = "ленивый", TapsPerSecond = 0f, Attention = 0.25f }
        };
        if (days > 0) return PlayDays(bots[1], minutes, seeds, days);

        var results = new RunResult[bots.Length, seeds];
        Parallel.For(0, bots.Length * seeds, i => results[i / seeds, i % seeds] = new Player(bots[i / seeds], (ulong)(1000 + i % seeds)).Play(minutes));

        for (int b = 0; b < bots.Length; b++)
        {
            RunResult[] r = Enumerable.Range(0, seeds).Select(s => results[b, s]).ToArray();
            Console.WriteLine("== Игрок: " + bots[b].Name + " (нажатий/с " + bots[b].TapsPerSecond + ", внимание " + bots[b].Attention + ")");
            Console.WriteLine("   первое улучшение " + Stat(r, x => x.FirstUpgradeAt) + " | кассир " + Stat(r, x => x.CashierAt) +
                              " | вторая полка " + Stat(r, x => x.SecondShelfAt) + " | третья полка " + Stat(r, x => x.ThirdShelfAt) +
                              " | первое TURBO " + Stat(r, x => x.FirstTurboAt));
            var line = new StringBuilder("   уровни магазина:");
            foreach (int level in new[] { 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 25, 30, 40, 50 })
            {
                int l = level;
                if (r.All(x => !x.ShopLevelAt.ContainsKey(l))) break;
                line.Append("  ").Append(l).Append(" — ").Append(Stat(r, x => x.ShopLevelAt.ContainsKey(l) ? x.ShopLevelAt[l] : -1));
            }
            Console.WriteLine(line);
            Console.WriteLine("   к концу: магазин " + r[0].ShopLevel + ", профиль " + string.Join("/", r.Select(x => x.ProfileLevel).Distinct().OrderBy(x => x)) +
                              ", мир " + r[0].World + ", сотрудников " + r[0].Staff + ", событий " + r[0].Events +
                              ", прибыль " + r[0].ProfitAtEnd + "/с, обслужено " + r[0].Served + ", ушло без покупки " + r[0].Lost +
                              ", кристаллов " + r[0].Crystals + ", покупок улучшений " + r[0].Purchases +
                              ", самое долгое ожидание покупки " + Clock(r.Max(x => x.LongestWait)));
            Console.WriteLine("   доход в минутах прибыли: " + r[0].Sources);
        }

        Console.WriteLine();
        Console.WriteLine("Хронология «обычного» игрока:");
        foreach (string s in results[1, 0].Timeline) Console.WriteLine("   " + s);
        return 0;
    }

    private static int PlayDays(Bot bot, float minutes, int seeds, int days)
    {
        Player.Dt = 0.1f;
        var lines = new string[seeds];
        Parallel.For(0, seeds, s =>
        {
            var text = new StringBuilder();
            var player = new Player(bot, (ulong)(2000 + s));
            for (int day = 1; day <= days; day++)
            {
                // Четыре захода в день: между ними 4 часа, ночью 12.
                for (int visit = 0; visit < 4; visit++)
                {
                    player.Play(minutes / 4f);
                    player.Away(visit == 3 ? 12 * 3600 : 4 * 3600);
                }
                RunResult r = player.Summary();
                if (day <= 5 || day % 5 == 0)
                    text.Append("   день ").Append(day).Append(": магазин ").Append(r.ShopLevel).Append(", профиль ").Append(r.ProfileLevel).Append(", мир ")
                        .Append(r.World).Append(", прибыль ").Append(r.ProfitAtEnd).Append("/с, кристаллов ").Append(r.Crystals)
                        .Append(", перерождений ").Append(r.Prestiges).AppendLine();
            }
            text.Append("      кристаллы: ").AppendLine(player.Summary().CrystalSources);
            foreach (string line in player.Summary().Timeline) if (line.Contains("перерождение")) text.Append("      ").AppendLine(line);
            lines[s] = text.ToString();
        });
        for (int s = 0; s < seeds; s++) Console.WriteLine("== Партия " + (s + 1) + ", по " + minutes + " мин в день\n" + lines[s]);
        return 0;
    }

    private static string Stat(IEnumerable<RunResult> r, Func<RunResult, double> f)
    {
        double[] v = r.Select(f).Where(x => x >= 0).OrderBy(x => x).ToArray();
        if (v.Length == 0) return "нет";
        string s = Clock(v[v.Length / 2]);
        return v.Length > 1 ? s + " (" + Clock(v[0]) + "–" + Clock(v[v.Length - 1]) + ")" : s;
    }

    internal static string Clock(double seconds) { return NumberFormatter.Time(seconds); }
}

internal sealed class Player
{
    /// <summary>Шаг времени: в долгих партиях крупнее, чтобы месяц игры считался за минуту.</summary>
    internal static float Dt = 0.05f;
    private readonly Bot _bot;
    private readonly Rng _rng;
    private readonly RunResult _r = new RunResult();
    private GameSimulation _g;
    private double _time, _lastPurchase, _lastLevel, _clock = 1.8e9;
    private long _cores;
    private float _tap, _think, _focus, _slow;
    private bool _looking = true;
    private string _source = "касса";

    /// <summary>Откуда пришли деньги, в секундах прибыли на момент получения: так видно, какая награда ломает темп.</summary>
    public readonly SortedDictionary<string, double> Sources = new SortedDictionary<string, double>(StringComparer.Ordinal);

    /// <summary>Сколько кристаллов дала каждая часть игры.</summary>
    public readonly SortedDictionary<string, double> Crystals = new SortedDictionary<string, double>(StringComparer.Ordinal);

    public Player(Bot bot, ulong seed)
    {
        _bot = bot;
        _rng = new Rng(seed * 31 + 7);
        _g = Create(seed);
        _g.StartNew(true);
    }

    private GameSimulation Create(ulong seed)
    {
        var g = new GameSimulation(GameDatabase.CreateDefault(), seed);
        if (Program.BellFlow > 0f) g.Config.clicker.bellFlow = Program.BellFlow;
        g.Clock.LocalSource = () => _clock;
        g.Clock.SteadySource = () => _clock;
        g.Clock.SetServerTime(_clock);
        g.Building.ShopLevelChanged += l =>
        {
            if (!_r.ShopLevelAt.ContainsKey(l)) _r.ShopLevelAt[l] = _time;
            _lastLevel = _time;
            Log("магазин " + l + ", прибыль " + NumberFormatter.PerSecond(_g.Economy.ProfitPerSecond));
        };
        g.Wallet.Changed += (type, delta) =>
        {
            if (type == CurrencyType.Crystals && delta.IsPositive)
            {
                double had;
                Crystals.TryGetValue(_source, out had);
                Crystals[_source] = had + delta.ToDouble();
            }
            if (type != CurrencyType.Coins || !delta.IsPositive || g.Tutorial.IsActive) return;
            double seconds = (delta / BigNumber.Max(1d, g.Economy.ProfitPerSecond)).ToDouble();
            double before;
            Sources.TryGetValue(_source, out before);
            Sources[_source] = before + seconds;
        };
        g.Combo.TurboStarted += () => { if (_r.FirstTurboAt < 0) { _r.FirstTurboAt = _time; Log("первое TURBO"); } };
        g.Employees.Hired += e => Log("нанят " + e.Def.id);
        g.Worlds.Travelled += (w, first) => Log("мир " + w.number + " " + w.id);
        g.Worlds.Completed += (w, crystals) => Log("мир пройден: " + w.id);
        g.Prestige.Performed += cores => Log("перерождение: ядер " + cores);
        return g;
    }

    private void Log(string text) { _r.Timeline.Add(Program.Clock(_time) + "  " + text); }

    /// <summary>Игрок закрыл игру и вернулся через указанное время.</summary>
    public void Away(double seconds)
    {
        JsonNode save;
        if (!JsonNode.TryParse(_g.Save().ToString(), out save)) throw new InvalidOperationException("Сохранение не читается");
        _clock += seconds;
        _g = Create((ulong)(_clock % 100000));
        _g.Load(save);
        _g.Tutorial.ResumeAfterLoad();
        _source = "отсутствие";
        if (_g.Offline.Pending != null) _g.Offline.Claim(false);
        _source = "подарок дня";
        _g.Daily.Claim();
        _source = "касса";
    }

    public RunResult Summary()
    {
        _r.ProfileLevel = _g.Experience.Level;
        _r.ShopLevel = _g.Building.ShopLevel;
        _r.World = _g.Worlds.Current;
        _r.Staff = _g.Employees.HiredCount;
        _r.Events = (int)_g.Stats.Value(Metric.Events);
        _r.ProfitAtEnd = NumberFormatter.Short(_g.Economy.ProfitPerSecond);
        _r.Served = _g.Stats.CustomersServed;
        _r.Lost = _g.Stats.CustomersLost;
        _r.Crystals = _g.Wallet.Crystals;
        _r.Prestiges = _g.Prestige.Count;
        _r.Sources = string.Join(", ", Sources.OrderByDescending(x => x.Value).Select(x => x.Key + " " + Program.Clock(x.Value)));
        _r.CrystalSources = string.Join(", ", Crystals.OrderByDescending(x => x.Value).Take(8).Select(x => x.Key + " " + x.Value));
        return _r;
    }

    private void Bought()
    {
        _r.Purchases++;
        if (_time - _lastPurchase > _r.LongestWait) _r.LongestWait = _time - _lastPurchase;
        _lastPurchase = _time;
    }

    public RunResult Play(float minutes)
    {
        double end = _time + minutes * 60f;
        while (_time < end)
        {
            GameSimulation g = _g;
            _time += Dt;
            _clock += Dt;
            if (_time > 5 && g.Tutorial.Step == TutorialStep.Intro) g.Tutorial.CompleteIntro();
            _focus -= Dt;
            if (_focus <= 0f)
            {
                _looking = g.Tutorial.IsActive || _rng.Chance(_bot.Attention);
                _focus = _rng.Range(6f, 14f);
            }

            if (_looking)
            {
                _tap += Dt;
                float rate = g.Tutorial.IsActive ? 3f : _bot.TapsPerSecond;
                if (rate > 0f && _tap >= 1f / rate)
                {
                    _tap = 0f;
                    // У пустой кассы то же нажатие звонит в колокольчик: активный игрок звонит всегда, обычный — через раз.
                    if (g.Checkouts.HasWork || _rng.Chance(_bot.Attention * _bot.Attention)) g.Checkouts.Tap();
                }

                _think += Dt;
                if (_think >= 1f)
                {
                    _think = 0f;
                    Think();
                    _slow += 1f;
                    if (_slow >= 15f)
                    {
                        _slow = 0f;
                        CollectRewards();
                    }
                }
            }
            _source = g.Events.Active.Count > 0 ? "событие " + g.Events.Active[0].Id : "касса";
            g.Tick(Dt);
            _source = "касса";
        }
        return Summary();
    }

    private void FollowTutorial()
    {
        GameSimulation g = _g;
        ShelfState shelf = g.Building.Shelves[0];
        ProductStock p = shelf.Product;
        if (shelf.Stock == 0) g.Building.Restock(shelf);
        if (p.Stored < 6 && g.Inventory.Orders.Count == 0) g.Inventory.TryOrder(p, Math.Min(10, g.Inventory.AffordableUnits(p, 10)));
        if (g.Tutorial.Step == TutorialStep.UpgradeShelf && g.Building.UpgradeShelf(shelf, BuyMode.One)) { _r.FirstUpgradeAt = _time; Bought(); }
        if (g.Tutorial.Step == TutorialStep.HireCashier && g.Employees.Hire(g.Employees.All[0]) == BuyResult.Ok) { _r.CashierAt = _time; Bought(); }
    }

    private void CollectRewards()
    {
        GameSimulation g = _g;
        if (g.Tutorial.IsActive) return;
        _source = "дорога уровней";
        g.LevelRoad.ClaimAll();
        _source = "достижения";
        g.Achievements.ClaimAll();
        _source = "задания";
        foreach (ActiveQuest q in g.Quests.Daily) g.Quests.Claim(q);
        foreach (ActiveQuest q in g.Quests.Weekly) g.Quests.Claim(q);
        foreach (ActiveQuest q in g.Quests.WorldQuests.ToArray()) g.Quests.Claim(q);
        g.Quests.ClaimChest(QuestPeriod.Daily);
        g.Quests.ClaimChest(QuestPeriod.Weekly);
        _source = "сезон";
        if (g.Seasons.Current != null) foreach (RewardStep s in g.Seasons.Current.road) g.Seasons.Claim(s);
        _source = "касса";
        if (g.Worlds.FinaleReady) g.Worlds.StartFinale();
        // Перерождаемся, когда ядер будет хотя бы вдвое больше, чем уже получено, а новый уровень приходится долго ждать.
        if (g.Prestige.CanPerform && g.Prestige.PotentialCores >= Math.Max(40, _cores) && _time - _lastLevel > 1200)
        {
            _cores += g.Prestige.PotentialCores;
            g.Prestige.Perform();
            _lastLevel = _time;
            PrestigeUpgradeDefinition profit = g.Database.prestige[0], customers = g.Database.prestige[3];
            while (g.Prestige.Buy(g.Prestige.Level(profit.id) <= 2 * g.Prestige.Level(customers.id) ? profit : customers)) { }
            return;
        }
        WorldDefinition next = g.Worlds.NextUnvisited;
        // Переезжаем, когда мир пройден или открылся следующий за следующим.
        if (next != null && g.Events.Giant == null && (g.Worlds.IsCompleted(g.Worlds.Current) || g.Worlds.OpenCount > next.number)) g.Worlds.Travel(next.number);
    }

    private void Think()
    {
        GameSimulation g = _g;
        if (g.Tutorial.Step == TutorialStep.Intro) return;
        if (g.Tutorial.IsActive)
        {
            FollowTutorial();
            return;
        }

        // События.
        if (g.Events.Puzzle != null && _rng.Chance(0.05f)) SolvePuzzle(g);
        for (int i = g.Events.Pickups.Count - 1; i >= 0; i--) if (_rng.Chance(0.35f)) g.Events.Catch(g.Events.Pickups[i].Id);

        // 1. Полки и склад.
        BigNumber reserve = 0;
        foreach (ShelfState s in g.Building.Shelves)
        {
            if (!s.Built) continue;
            if (s.Missing > 0 && (s.Stock < s.Capacity / 2 || s.HasWaitingCustomer)) g.Building.Restock(s);
            int have = s.Product.Stored + g.Inventory.IncomingOf(s.Product);
            int want = Math.Min(s.Capacity * 2, Math.Max(10, g.Inventory.Capacity / Math.Max(1, g.Building.BuiltShelves)));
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
            while (p.Level < target && g.Building.UpgradeShelf(worst, BuyMode.One)) Bought();
            Log("на полке новый товар: " + p.Def.id + " (витрина ур. " + p.Level + ")");
        }

        // 3. Покупки.
        if (g.Wallet.Coins <= reserve) return;
        if (g.Building.UpgradeShop() == BuyResult.Ok) { Bought(); return; }
        for (int i = 1; i < g.Building.Shelves.Count; i++)
        {
            if (g.Building.CheckShelfSlot(g.Building.Shelves[i]) != BuyResult.Ok) continue;
            if (g.Building.BuyShelf(g.Building.Shelves[i]) != BuyResult.Ok) continue;
            if (i == 1) _r.SecondShelfAt = _time;
            if (i == 2) _r.ThirdShelfAt = _time;
            Bought();
            return;
        }
        foreach (CheckoutStation c in g.Checkouts.All) if (g.Checkouts.Buy(c) == BuyResult.Ok) { Bought(); Log("касса " + (c.Index + 1)); return; }

        double goal = g.Building.NextShopLevel != null ? g.Building.NextShopLevel.cost : double.MaxValue;
        foreach (EmployeeState e in g.Employees.All)
        {
            if (e.Hired || g.Employees.CheckHire(e) != BuyResult.Ok) continue;
            if (goal < double.MaxValue && e.Def.hireCost > goal * 0.35) continue;
            if (g.Employees.Hire(e) == BuyResult.Ok) { Bought(); return; }
        }

        // Одно нажатие в секунду: по одному уровню или сразу по десять, если они недорогие.
        for (int n = 0; n < 1; n++)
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
                if (!q.MaxedOut && q.Cost < best) { best = q.Cost; buy = () => g.Building.UpgradeShelf(shelf, g.Building.QuoteShelf(shelf, BuyMode.Ten).Cost < limit ? BuyMode.Ten : BuyMode.One); }
            }
            foreach (UpgradeDefinition u in g.Database.upgrades)
            {
                if (!g.Upgrades.IsUnlocked(u)) continue;
                UpgradeQuote q = g.Upgrades.Quote(u, BuyMode.One);
                UpgradeDefinition def = u;
                if (!q.MaxedOut && q.Cost < best) { best = q.Cost; buy = () => g.Upgrades.TryPurchase(def, g.Upgrades.Quote(def, BuyMode.Ten).Cost < limit ? BuyMode.Ten : BuyMode.One); }
            }
            foreach (EmployeeState e in g.Employees.All)
            {
                if (!e.Hired) continue;
                UpgradeQuote q = g.Employees.Quote(e, BuyMode.One);
                EmployeeState worker = e;
                if (!q.MaxedOut && q.Cost < best) { best = q.Cost; buy = () => g.Employees.Upgrade(worker, g.Employees.Quote(worker, BuyMode.Ten).Cost < limit ? BuyMode.Ten : BuyMode.One); }
            }
            if (buy == null) break;
            buy();
            Bought();
        }
    }

    /// <summary>Простое решение перебором: поворачивает клетки, пока цепь не замкнётся.</summary>
    private static void SolvePuzzle(GameSimulation g)
    {
        for (int i = 0; i < 4000 && g.Events.Puzzle != null && !g.Events.Puzzle.Solved; i++)
            g.Events.RotateWire(g.Random.Range(0, g.Events.Puzzle.Size * g.Events.Puzzle.Size));
    }
}
