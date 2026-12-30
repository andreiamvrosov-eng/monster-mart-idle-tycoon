using System.IO;
using UnityEditor;
using UnityEngine;

namespace MonsterMart.EditorTools
{
    /// <summary>Сохранение игры на этом компьютере (оно появляется, когда игру запускают кнопкой Play).</summary>
    internal static class SaveMenu
    {
        private const string Menu = "Monster Mart/Сохранение на этом компьютере/", Title = "Сохранение игры";

        private static string Folder { get { return Path.Combine(Application.persistentDataPath, "saves", "release"); } }

        [MenuItem(Menu + "Показать файлы", priority = 80)]
        private static void Show()
        {
            Directory.CreateDirectory(Folder);
            EditorUtility.RevealInFinder(Folder);
        }

        [MenuItem(Menu + "Удалить и начать заново…", priority = 81)]
        private static void Delete()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "Сначала остановите игру кнопкой Play.", "Понятно");
                return;
            }
            if (!Directory.Exists(Folder) || Directory.GetFiles(Folder).Length == 0)
            {
                EditorUtility.DisplayDialog(Title, "Сохранений пока нет.", "Понятно");
                return;
            }
            if (!EditorUtility.DisplayDialog(Title, "Удалить прогресс игры на этом компьютере?", "Дальше", "Отмена")) return;
            if (!EditorUtility.DisplayDialog(Title, "Вернуть его будет нельзя. Точно удалить?", "Удалить", "Отмена")) return;
            Directory.Delete(Folder, true);
            Debug.Log("Сохранение удалено. При следующем запуске игра начнётся с обучения.");
        }
    }
}
