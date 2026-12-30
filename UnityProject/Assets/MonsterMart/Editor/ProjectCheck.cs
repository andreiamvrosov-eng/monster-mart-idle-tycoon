using System.Collections.Generic;
using System.IO;
using MonsterMart.Core;
using MonsterMart.Game;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace MonsterMart.EditorTools
{
    /// <summary>Быстрая проверка проекта: всё ли на месте для игры и сборки. Запускается перед каждой сборкой и из меню.</summary>
    internal static class ProjectCheck
    {
        private const string Resources = "Assets/MonsterMart/Resources/";

        /// <summary>Без этих файлов игра не запустится или будет выглядеть сломанной.</summary>
        private static readonly string[] Needed =
        {
            ProjectSetup.MainScene, Resources + "Fonts/nunito.png", Resources + "Fonts/nunito.bytes", Resources + "Textures/UI/icons.png", Resources + "Textures/UI/icons.txt",
            Resources + "Textures/World/fx.png", Resources + "Textures/World/faces.png", Resources + "Shaders/MMLit.shader", Resources + "Shaders/MMUI.shader",
            Resources + "Shaders/MMDecal.shader", Resources + "Shaders/MMGlow.shader", Resources + "Shaders/MMParticle.shader", Resources + "Shaders/MMScreen.shader",
            Resources + "Localization/ru.txt", Resources + "Localization/en.txt", Resources + "Localization/cs.txt", Resources + "Audio/music_shop.ogg"
        };

        [MenuItem("Monster Mart/Проверить проект", priority = 40)]
        private static void Show()
        {
            List<string> problems = Run();
            string text = problems.Count == 0 ? "Всё в порядке: проект готов к запуску и сборке." : "Нужно исправить:\n\n• " + string.Join("\n• ", problems.ToArray());
            if (problems.Count == 0) Debug.Log(text); else Debug.LogError(text);
            EditorUtility.DisplayDialog("Monster Mart — проверка", text, "Понятно");
        }

        public static string FirstProblem()
        {
            List<string> problems = Run();
            return problems.Count == 0 ? null : problems[0];
        }

        public static List<string> Run()
        {
            var problems = new List<string>();
            foreach (string file in Needed)
                if (!File.Exists(file)) problems.Add("Нет файла " + file + ". Верните его из архива проекта.");

            var balance = AssetDatabase.LoadAssetAtPath<GameDatabaseAsset>(BalanceMenu.AssetPath);
            if (balance != null)
                foreach (string e in balance.database.Validate()) problems.Add("Баланс игры: " + e);

            GameDatabase data = balance != null ? balance.database : GameDatabase.CreateDefault();
            foreach (ProductDefinition p in data.products) Model(problems, p.id);
            foreach (CustomerDefinition c in data.customers) Model(problems, c.id);

            string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (string.IsNullOrEmpty(id) || !id.Contains(".")) problems.Add("Не задан номер приложения: Project Settings → Player → Package Name.");
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP) problems.Add("Для Android нужен Scripting Backend: IL2CPP (требование Google Play).");
            return problems;
        }

        private static void Model(List<string> problems, string id)
        {
            string file = Resources + "Models/" + id + ".bytes";
            if (!File.Exists(file)) problems.Add("Нет модели " + file + " для «" + id + "».");
        }
    }
}
