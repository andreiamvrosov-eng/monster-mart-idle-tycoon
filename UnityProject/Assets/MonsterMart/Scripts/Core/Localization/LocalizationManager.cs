using System;
using System.Collections.Generic;
using System.Globalization;

namespace MonsterMart.Core
{
    public sealed class LanguageInfo
    {
        public readonly string Code;
        public readonly string NativeName;

        public LanguageInfo(string code, string nativeName)
        {
            Code = code;
            NativeName = nativeName;
        }
    }

    /// <summary>
    /// Переводы NOVA Localization. Таблица языка — текст из строк «ключ = значение».
    /// Нет перевода — берётся английский, нет и его — показывается сам ключ, чтобы пропуск был заметен.
    /// </summary>
    public sealed class LocalizationManager
    {
        public const string Fallback = "en";

        private readonly Dictionary<string, Dictionary<string, string>> _tables =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        private readonly List<LanguageInfo> _languages = new List<LanguageInfo>();

        public event Action LanguageChanged;

        public string Current { get; private set; }
        public List<LanguageInfo> Languages { get { return _languages; } }

        public LocalizationManager()
        {
            Current = Fallback;
        }

        public void AddLanguage(string code, string nativeName, string tableText)
        {
            _tables[code] = Parse(tableText);
            for (int i = 0; i < _languages.Count; i++)
            {
                if (_languages[i].Code != code) continue;
                _languages[i] = new LanguageInfo(code, nativeName);
                return;
            }

            _languages.Add(new LanguageInfo(code, nativeName));
        }

        public bool Has(string code) { return _tables.ContainsKey(code); }

        public bool SetLanguage(string code)
        {
            if (!_tables.ContainsKey(code)) return false;
            Current = code;
            NumberFormatter.DecimalSeparator = code == "ru" || code == "cs" ? ',' : '.';
            if (LanguageChanged != null) LanguageChanged();
            return true;
        }

        public string Get(string key)
        {
            string value;
            Dictionary<string, string> table;
            if (_tables.TryGetValue(Current, out table) && table.TryGetValue(key, out value)) return value;
            if (_tables.TryGetValue(Fallback, out table) && table.TryGetValue(key, out value)) return value;
            return key;
        }

        public string Get(string key, params object[] args)
        {
            string pattern = Get(key);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        /// <summary>Строка с числом: выбирает форму «key.one / key.few / key.many» по правилам языка.</summary>
        public string Plural(string key, long count)
        {
            return Get(key + "." + PluralForm(Current, count), count);
        }

        public static string PluralForm(string language, long n)
        {
            n = Math.Abs(n);
            if (language == "ru")
            {
                long mod10 = n % 10, mod100 = n % 100;
                if (mod10 == 1 && mod100 != 11) return "one";
                return mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14) ? "few" : "many";
            }

            if (language == "cs") return n == 1 ? "one" : n >= 2 && n <= 4 ? "few" : "many";
            return n == 1 ? "one" : "many";
        }

        public IEnumerable<string> Keys(string code)
        {
            Dictionary<string, string> table;
            return _tables.TryGetValue(code, out table) ? (IEnumerable<string>)table.Keys : Array.Empty<string>();
        }

        public static Dictionary<string, string> Parse(string text)
        {
            var table = new Dictionary<string, string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text)) return table;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim('\r', ' ', '\t', '\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                table[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim().Replace("\\n", "\n");
            }

            return table;
        }
    }
}
