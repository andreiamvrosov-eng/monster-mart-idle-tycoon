using System;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Короткий доступ к переводам из интерфейса.</summary>
    public static class L
    {
        /// <summary>Языки, встроенные в сборку. Остальные добавит этап локализации.</summary>
        private static readonly string[,] Builtin = { { "ru", "Русский" }, { "en", "English" }, { "cs", "Čeština" } };

        public static LocalizationManager Manager { get; private set; }

        public static void Load(string preferred)
        {
            Manager = new LocalizationManager();
            for (int i = 0; i < Builtin.GetLength(0); i++)
            {
                var table = Resources.Load<TextAsset>("Localization/" + Builtin[i, 0]);
                if (table != null) Manager.AddLanguage(Builtin[i, 0], Builtin[i, 1], table.text);
                else Debug.LogError("Нет файла перевода " + Builtin[i, 0]);
            }
            if (string.IsNullOrEmpty(preferred) || !Manager.Has(preferred)) preferred = SystemCode();
            if (!Manager.SetLanguage(preferred)) Manager.SetLanguage("en");
        }

        private static string SystemCode()
        {
            switch (Application.systemLanguage)
            {
                case SystemLanguage.Russian:
                case SystemLanguage.Ukrainian:
                case SystemLanguage.Belarusian: return "ru";
                case SystemLanguage.Czech:
                case SystemLanguage.Slovak: return "cs";
                default: return "en";
            }
        }

        public static string Get(string key) { return Manager.Get(key); }
        public static string Get(string key, object a) { return Manager.Get(key, a); }
        public static string Get(string key, object a, object b) { return Manager.Get(key, a, b); }
        public static string Get(string key, object a, object b, object c) { return Manager.Get(key, a, b, c); }
        public static string Plural(string key, long count) { return Manager.Plural(key, count); }

        public static string Num(BigNumber v) { return NumberFormatter.Short(v); }
        public static string Num(double v) { return NumberFormatter.Short(BigNumber.FromDouble(v)); }
    }
}
