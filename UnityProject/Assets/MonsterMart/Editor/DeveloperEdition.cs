using System;
using MonsterMart.Game;
using UnityEditor;
using UnityEditor.Build;

namespace MonsterMart.EditorTools
{
    /// <summary>
    /// Сборка разработчика: своё имя, свой номер приложения и свой значок. Она ставится рядом с обычной игрой
    /// и хранит отдельное сохранение. Код только для разработчика включает символ MM_DEVELOPER,
    /// и передаётся он одной сборке, в настройки проекта не попадает.
    /// </summary>
    internal static class DeveloperEdition
    {
        public const string Define = "MM_DEVELOPER";
        private const string IdSuffix = ".dev", NameSuffix = " DEV";

        /// <summary>Сейчас собирается версия разработчика.</summary>
        public static bool Building { get; private set; }

        public static void Enter()
        {
            Building = true;
            string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (!id.EndsWith(IdSuffix, StringComparison.Ordinal)) PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, id + IdSuffix);
            if (!PlayerSettings.productName.EndsWith(NameSuffix, StringComparison.Ordinal)) PlayerSettings.productName += NameSuffix;
            AppIcons.Apply(AppIcons.Developer);
        }

        /// <summary>Возвращает настройки обычной игры. Возвращает true, если было что возвращать.</summary>
        public static bool Leave()
        {
            Building = false;
            string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android), name = PlayerSettings.productName;
            bool changed = false;
            if (id.EndsWith(IdSuffix, StringComparison.Ordinal))
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, id.Substring(0, id.Length - IdSuffix.Length));
                changed = true;
            }
            if (name.EndsWith(NameSuffix, StringComparison.Ordinal))
            {
                PlayerSettings.productName = name.Substring(0, name.Length - NameSuffix.Length);
                changed = true;
            }
            if (!changed) return false;
            AppIcons.Apply(AppIcons.Release);
            AssetDatabase.SaveAssets();
            return true;
        }
    }
}
