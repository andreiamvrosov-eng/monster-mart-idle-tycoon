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
            { "byte.poke", new[] { "1", "2", "3", "4", "5", "6" } },
            { "byte.idle", new[] { "1", "2", "3", "4", "5", "6", "7", "8" } },
            { "ui.visits", new[] { "one", "few", "many" } }
        };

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
                    if (Families.TryGetValue(key, out forms)) foreach (string f in forms) keys.Add(key + "." + f);
                    else keys.Add(key);
                }
            // Разделы политики конфиденциальности окно собирает по номерам.
            string window = File.ReadAllText(Path.Combine(Root, "Scripts/Game/UI/Screens/Modal.cs"));
            int sections = int.Parse(Regex.Match(window, "int Sections = (\\d+)").Groups[1].Value);
            for (int i = 1; i <= sections; i++) { keys.Add("privacy." + i + ".head"); keys.Add("privacy." + i + ".text"); }
            GameDatabase db = GameDatabase.CreateDefault();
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
