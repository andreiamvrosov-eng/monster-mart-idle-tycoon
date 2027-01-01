using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using MonsterMart.Core;
using NUnit.Framework;

namespace MonsterMart.Tests
{
    /// <summary>Каждая подпись, которую показывает игра, должна быть переведена на все встроенные языки.</summary>
    public class TranslationTests
    {
        private static readonly string[] Codes = { "ru", "en", "cs" };
        /// <summary>Ключи, к которым код добавляет номер или форму множественного числа.</summary>
        private static readonly Dictionary<string, string[]> Families = new Dictionary<string, string[]>
        {
            { "byte.poke", Numbers(1, 10, ".") },
            { "byte.idle", Numbers(1, 16, ".") },
            { "ui.visits", new[] { ".one", ".few", ".many" } },
            { "ui.store.perk", Numbers(1, 8, "") },
            { "ui.house.line", Numbers(1, HouseAdsManager.Cards - 1, "") }
        };

        private static string[] Numbers(int from, int to, string before)
        {
            var list = new List<string>();
            for (int i = from; i <= to; i++) list.Add(before + i);
            return list.ToArray();
        }

        private static IEnumerable<string> NamesOf<T>(string prefix, string end = "") where T : struct
        {
            foreach (string name in Enum.GetNames(typeof(T))) yield return prefix + name.ToLowerInvariant() + end;
        }

        /// <summary>Подписи, имена которых код собирает из перечислений и описаний: роли, редкости, награды, разделы магазина.</summary>
        private static IEnumerable<string> ComposedKeys(GameDatabase db)
        {
            foreach (string key in NamesOf<EmployeeRole>("ui.role.")) yield return key;
            foreach (string key in NamesOf<EmployeeRole>("ui.work.effect.")) yield return key;
            foreach (string key in NamesOf<CosmeticKind>("ui.look.")) yield return key;
            foreach (string key in NamesOf<Rarity>("rarity.")) if (key != "rarity.admin") yield return key;
            foreach (string key in NamesOf<RewardKind>("reward."))
            {
                // У обликов, украшений и гостей свои имена.
                if (key == "reward.cosmetic" || key == "reward.decor" || key == "reward.guest") continue;
                yield return key;
                if (key.EndsWith("boost") || key == "reward.freedelivery") yield return key + ".about";
            }
            foreach (CosmeticDefinition d in db.cosmetics)
                if (d.kind != CosmeticKind.ByteLook && d.kind != CosmeticKind.Checkout) yield return "ui.store.kind." + d.kind.ToString().ToLowerInvariant();
            foreach (UpgradeDefinition d in db.upgrades) yield return "ui.upgrades." + d.category;
            foreach (string id in new[] { "vip", "double_money", "double_xp", "prestige", "worlds", "collection", "boost" }) yield return "bonus." + id;
            foreach (string state in new[] { "online", "offline", "connecting", "limited", "server" }) yield return "ui.net." + state;
            yield return "ui.upgrades.shelves";
            yield return "ui.upgrades.shop";
            foreach (WorldDefinition d in db.worlds)
            {
                yield return "ui.worlds.bonus." + d.bonus.ToString().ToLowerInvariant();
                if (d.number > 1) yield return "byte.world." + d.number;
            }
            foreach (EventDefinition d in db.events) yield return "byte.event." + d.id;
            foreach (string n in Numbers(1, 3, "")) yield return "byte.team." + n;
            string window = File.ReadAllText(Path.Combine(Root, "Scripts/Game/UI/Screens/UIManager.cs"));
            foreach (string page in Regex.Match(window, "enum StorePage \\{([^}]*)\\}").Groups[1].Value.Split(',')) yield return "ui.store.page." + page.Trim().ToLowerInvariant();
        }
        private static string Root
        {
            get
            {
                // В Unity тесты запускаются из папки проекта, на стенде — из папки сборки.
                var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
                while (dir != null)
                {
                    foreach (string sub in new[] { "Assets/MonsterMart", "UnityProject/Assets/MonsterMart" })
                        if (Directory.Exists(Path.Combine(dir.FullName, sub))) return Path.Combine(dir.FullName, sub);
                    dir = dir.Parent;
                }
                throw new DirectoryNotFoundException("Не найдена папка Assets/MonsterMart");
            }
        }

        private static Dictionary<string, string> Table(string code)
        {
            return LocalizationManager.Parse(File.ReadAllText(Path.Combine(Root, "Resources/Localization/" + code + ".txt")));
        }

        private static HashSet<string> UsedKeys()
        {
            var keys = new HashSet<string>();
            var pattern = new Regex("\"((?:ui|byte|tutorial|shop|privacy)\\.[a-z0-9_.]+)\"");
            foreach (string file in Directory.GetFiles(Path.Combine(Root, "Scripts"), "*.cs", SearchOption.AllDirectories))
                foreach (Match m in pattern.Matches(File.ReadAllText(file)))
                {
                    string key = m.Groups[1].Value;
                    if (key.EndsWith(".")) continue; // начало ключа, к которому код добавляет имя: такие ключи перечислены ниже
                    string[] forms;
                    if (Families.TryGetValue(key, out forms)) foreach (string f in forms) keys.Add(key + f);
                    else keys.Add(key);
                }
            // Разделы политики конфиденциальности окно собирает по номерам.
            string window = File.ReadAllText(Path.Combine(Root, "Scripts/Game/UI/Screens/Modal.cs"));
            int sections = int.Parse(Regex.Match(window, "int Sections = (\\d+)").Groups[1].Value);
            for (int i = 1; i <= sections; i++) { keys.Add("privacy." + i + ".head"); keys.Add("privacy." + i + ".text"); }
            GameDatabase db = GameDatabase.CreateDefault();
            foreach (string key in ComposedKeys(db)) keys.Add(key);
            foreach (ProductDefinition d in db.products) { keys.Add(d.NameKey); keys.Add(d.DescriptionKey); }
            foreach (CustomerDefinition d in db.customers) { keys.Add(d.NameKey); keys.Add(d.DescriptionKey); keys.Add(d.AbilityKey); }
            foreach (EmployeeDefinition d in db.employees) { keys.Add(d.NameKey); keys.Add(d.DescriptionKey); }
            foreach (UpgradeDefinition d in db.upgrades) { keys.Add(d.NameKey); keys.Add(d.DescriptionKey); }
            foreach (RankDefinition d in db.ranks) keys.Add(d.NameKey);
            foreach (ShopLevelDefinition d in db.shopLevels) if (!string.IsNullOrEmpty(d.titleKey)) keys.Add(d.titleKey);
            foreach (WorldDefinition d in db.worlds) { keys.Add(d.NameKey); keys.Add(d.DescriptionKey); }
            foreach (EventDefinition d in db.events) { keys.Add(d.NameKey); keys.Add(d.DescriptionKey); }
            foreach (AchievementDefinition d in db.achievements) { keys.Add(d.NameKey); keys.Add(d.DescriptionKey); }
            foreach (QuestDefinition d in db.quests) keys.Add("quest." + d.metric);
            foreach (CosmeticDefinition d in db.cosmetics) keys.Add(d.NameKey);
            foreach (DecorDefinition d in db.decor) keys.Add(d.NameKey);
            foreach (SeasonDefinition d in db.seasons) keys.Add(d.NameKey);
            foreach (EggDefinition d in db.eggs) { keys.Add(d.NameKey); keys.Add(d.HintKey); }
            foreach (StoreItemDefinition d in db.store) { keys.Add(d.NameKey); keys.Add(d.DescriptionKey); }
            foreach (PackDefinition d in db.packs) keys.Add(d.NameKey);
            foreach (PrestigeUpgradeDefinition d in db.prestige) keys.Add(d.NameKey);
            return keys;
        }

        [TestCaseSource("Codes")]
        public void EveryKeyIsTranslated(string code)
        {
            Dictionary<string, string> table = Table(code);
            var missing = new List<string>();
            foreach (string key in UsedKeys())
                if (!table.ContainsKey(key) || table[key].Length == 0) missing.Add(key);
            Assert.IsEmpty(missing, code + ": нет перевода для " + string.Join(", ", missing.ToArray()));
        }

        [TestCaseSource("Codes")]
        public void NoUnusedKeys(string code)
        {
            HashSet<string> used = UsedKeys();
            var extra = new List<string>();
            foreach (string key in Table(code).Keys) if (!used.Contains(key)) extra.Add(key);
            Assert.IsEmpty(extra, code + ": лишние строки " + string.Join(", ", extra.ToArray()));
        }

        [Test]
        public void PlaceholdersMatch()
        {
            Dictionary<string, string> en = Table("en");
            foreach (string code in Codes)
                foreach (KeyValuePair<string, string> row in Table(code))
                    Assert.AreEqual(Placeholders(en[row.Key]), Placeholders(row.Value), code + ": " + row.Key);
        }

        private static string Placeholders(string text)
        {
            var found = new SortedSet<string>(StringComparer.Ordinal);
            foreach (Match m in Regex.Matches(text, "\\{\\d+\\}")) found.Add(m.Value);
            return string.Join("", new List<string>(found).ToArray());
        }
    }
}
