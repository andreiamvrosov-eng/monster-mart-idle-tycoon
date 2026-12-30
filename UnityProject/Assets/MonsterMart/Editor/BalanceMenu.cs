using System.Collections.Generic;
using System.IO;
using MonsterMart.Core;
using MonsterMart.Game;
using UnityEditor;
using UnityEngine;

namespace MonsterMart.EditorTools
{
    /// <summary>Баланс игры в инспекторе: цены, скорости, покупатели, награды. Программировать не нужно.</summary>
    internal static class BalanceMenu
    {
        public const string AssetPath = "Assets/MonsterMart/Resources/Config/GameDatabase.asset";
        private const string Menu = "Monster Mart/Баланс игры/", Title = "Баланс игры";

        [MenuItem(Menu + "Открыть для правки", priority = 60)]
        private static void Open()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameDatabaseAsset>(AssetPath);
            if (asset == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
                AssetDatabase.Refresh();
                asset = ScriptableObject.CreateInstance<GameDatabaseAsset>();
                asset.database = GameDatabase.CreateDefault();
                AssetDatabase.CreateAsset(asset, AssetPath);
                AssetDatabase.SaveAssets();
                Debug.Log("Создан файл баланса: " + AssetPath + ". Теперь игра берёт числа из него.");
            }
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        [MenuItem(Menu + "Проверить", priority = 61)]
        private static void Check()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameDatabaseAsset>(AssetPath);
            List<string> errors = (asset != null ? asset.database : GameDatabase.CreateDefault()).Validate();
            string text = errors.Count == 0 ? "Ошибок нет." : "Найдены ошибки — игра возьмёт значения по умолчанию, пока вы их не исправите:\n\n• " + string.Join("\n• ", errors.ToArray());
            if (errors.Count > 0) Debug.LogError(text);
            EditorUtility.DisplayDialog(Title, text, "Понятно");
        }

        [MenuItem(Menu + "Вернуть значения по умолчанию…", priority = 62)]
        private static void Restore()
        {
            if (AssetDatabase.LoadAssetAtPath<GameDatabaseAsset>(AssetPath) == null)
            {
                EditorUtility.DisplayDialog(Title, "Игра и так использует значения по умолчанию.", "Понятно");
                return;
            }
            if (!EditorUtility.DisplayDialog(Title, "Файл " + AssetPath + " со всеми вашими правками будет перемещён в корзину. Продолжить?", "Да, в корзину", "Отмена")) return;
            AssetDatabase.MoveAssetToTrash(AssetPath);
        }
    }
}
