using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MonsterMart.Core;

/// <summary>
/// Составляет для владельца список всего, что есть в игре: dotnet EconomySim.dll content «тексты ru.txt» «куда записать.md».
/// Числа берутся из игры, поэтому список не расходится с ней.
/// </summary>
internal static class ContentList
{
    private static readonly StringBuilder s_Out = new StringBuilder();
    private static LocalizationManager s_Texts;

    public static int Write(string texts, string path)
    {
        s_Texts = new LocalizationManager();
        s_Texts.AddLanguage("ru", "Русский", File.ReadAllText(texts));
        s_Texts.SetLanguage("ru");
        GameDatabase db = GameDatabase.CreateDefault();

        s_Out.Append("# 8. Что есть в игре\n\nЭтот список собран из самой игры командой `dotnet EconomySim.dll content`, поэтому числа в нём настоящие. ")
             .Append("Названия на других языках лежат в `Tools/Texts`. Осторожно: ниже описаны и все секреты.\n");

        Table("Товары: " + db.products.Count, "№|Товар|Редкость|Закупка|Продажа|С уровня магазина|Мир");
        foreach (ProductDefinition p in db.products)
            Row(p.number, T(p.NameKey), Rare(p.rarity), Money(p.purchasePrice), Money(p.sellPrice), p.requiredShopLevel, World(db, p.world));

        Table("Покупатели: " + db.customers.Count, "№|Гость|Редкость|С уровня магазина|Мир|Способность");
        foreach (CustomerDefinition c in db.customers)
            Row(c.number, T(c.NameKey), Rare(c.rarity), c.requiredShopLevel, World(db, c.world), Plain(s_Texts.Get(c.AbilityKey, c.AbilityValue.ToString("0.##", CultureInfo.InvariantCulture))));

        Table("Работники: " + db.employees.Count, "Имя|Профессия|С уровня магазина|Сколько стоит нанять|О работнике");
        foreach (EmployeeDefinition e in db.employees.OrderBy(e => e.requiredShopLevel))
            Row(T(e.NameKey), T("ui.role." + e.role.ToString().ToLowerInvariant()), e.requiredShopLevel, Money(e.hireCost), T(e.DescriptionKey));

        Table("Улучшения: " + db.upgrades.Count, "Улучшение|С уровня магазина|Что меняет|Первая цена|Сколько уровней");
        foreach (UpgradeDefinition u in db.upgrades.OrderBy(u => u.requiredShopLevel))
            Row(T(u.NameKey), u.requiredShopLevel, T(u.DescriptionKey), Money(u.baseCost), u.maxLevel);

        Table("Миры: " + db.worlds.Count, "№|Мир|С уровня магазина|Бонус|Гость в финале");
        foreach (WorldDefinition w in db.worlds)
            Row(w.number, T(w.NameKey), w.requiredShopLevel, s_Texts.Get("ui.worlds.bonus." + w.bonus.ToString().ToLowerInvariant(), NumberFormatter.Percent(w.bonusFactor - 1d)),
                T(db.customers.First(c => c.id == w.finale).NameKey));

        Table("События: " + db.events.Count, "№|Событие|С уровня магазина|Длится, секунд|Что происходит");
        foreach (EventDefinition e in db.events) Row(e.number, T(e.NameKey), e.requiredShopLevel, e.duration, e.id == EventManager.Zombies ? s_Texts.Get(e.DescriptionKey, "8") : T(e.DescriptionKey));

        Table("Уровни магазина: " + db.shopLevels.Count, "Уровень|Цена|Уровень|Цена|Уровень|Цена|Уровень|Цена");
        ShopLevelDefinition[] levels = db.shopLevels.Where(l => l.level > 1 && (l.level <= 10 || l.level % 5 == 0)).ToArray();
        for (int i = 0; i < levels.Length; i += 4)
            s_Out.Append("| ").Append(string.Join(" | ", Enumerable.Range(i, 4).Select(k => k < levels.Length ? levels[k].level + " | " + Money(levels[k].cost) : " | "))).Append(" |\n");

        Table("Звания игрока: " + db.ranks.Count, "С уровня игрока|Звание");
        foreach (RankDefinition r in db.ranks) Row(r.level, T(r.NameKey));

        Table("Покупки за настоящие деньги: " + db.store.Count, "Покупка|Цена, крон|Что даёт");
        foreach (StoreItemDefinition i in db.store) Row(T(i.NameKey), i.priceCzk, T(i.DescriptionKey));
        s_Out.Append("\nЦены предварительные: настоящие задаются в Google Play. Пока вы не подключите оплату, купить ничего нельзя.\n");

        Table("Наборы за кристаллы: " + db.packs.Count, "Набор|Кристаллов|Когда продаётся");
        foreach (PackDefinition p in db.packs)
            Row(T(p.NameKey), p.crystals, p.season.Length > 0 ? "сезон: " + T("season." + p.season) : p.shopDays > 0 ? "когда магазину исполнится дней: " + p.shopDays : "всегда");

        Table("Секреты: " + db.eggs.Count, "№|Секрет|Подсказка в игре");
        foreach (EggDefinition e in db.eggs) Row(e.number, T(e.NameKey), T(e.HintKey));

        s_Out.Append("\n## Ещё в игре\n\n");
        Line("достижений", db.achievements.Count);
        foreach (IGrouping<CosmeticKind, CosmeticDefinition> g in db.cosmetics.GroupBy(c => c.kind)) Line(Kinds[g.Key], g.Count());
        Line("предметов обстановки", db.decor.Count);
        Line("подарков на дороге уровней", db.levelRoad.Count);
        Line("дней в календаре подарков", db.dailyCalendar.Count);
        Line("сезонов", db.seasons.Count);
        Line("улучшений после перерождения", db.prestige.Count);

        File.WriteAllText(path, s_Out.ToString(), new UTF8Encoding(false));
        Console.WriteLine("Записано: " + path);
        return 0;
    }

    private static readonly Dictionary<CosmeticKind, string> Kinds = new Dictionary<CosmeticKind, string>
    {
        { CosmeticKind.ByteLook, "обликов Байта" }, { CosmeticKind.Floor, "полов" }, { CosmeticKind.Wall, "стен" }, { CosmeticKind.Lighting, "видов освещения" },
        { CosmeticKind.Sign, "вывесок" }, { CosmeticKind.Checkout, "видов касс" }, { CosmeticKind.Furniture, "видов полок" }, { CosmeticKind.SaleEffect, "эффектов продажи" },
        { CosmeticKind.Title, "титулов" }, { CosmeticKind.Frame, "рамок профиля" }, { CosmeticKind.Cart, "тележек" }, { CosmeticKind.Sticker, "наклеек" }
    };

    private static string T(string key) { return Plain(s_Texts.Get(key)); }
    private static string Rare(Rarity r) { return T("rarity." + r.ToString().ToLowerInvariant()).ToLowerInvariant(); }
    private static string World(GameDatabase db, int number) { return number <= 1 ? "все" : T(db.worlds.First(w => w.number == number).NameKey); }
    private static string Money(double value) { return NumberFormatter.Short(value).Replace(',', '.').Replace(".", ","); }

    /// <summary>Убирает значки и цвет: в таблице нужен только текст.</summary>
    private static string Plain(string text) { return System.Text.RegularExpressions.Regex.Replace(text, "<[^>]*>", "").Replace("\n", " ").Replace("|", "/").Trim(); }

    private static void Table(string title, string columns)
    {
        string[] names = columns.Split('|');
        s_Out.Append("\n## ").Append(title).Append("\n\n| ").Append(string.Join(" | ", names)).Append(" |\n|").Append(string.Concat(names.Select(n => "---|"))).Append('\n');
    }

    private static void Row(params object[] cells)
    {
        s_Out.Append("| ").Append(string.Join(" | ", cells.Select(c => Convert.ToString(c, CultureInfo.InvariantCulture)))).Append(" |\n");
    }

    private static void Line(string name, int count) { s_Out.Append("- ").Append(name).Append(": ").Append(count).Append('\n'); }
}
