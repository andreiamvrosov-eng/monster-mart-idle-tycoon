using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Баланс игры для правки в инспекторе Unity: Resources/Config/GameDatabase.
    /// Если файла нет или в нём ошибка, игра берёт значения по умолчанию из кода.
    /// </summary>
    [CreateAssetMenu(menuName = "Monster Mart/Баланс игры", fileName = "GameDatabase")]
    public sealed class GameDatabaseAsset : ScriptableObject
    {
        public GameDatabase database = new GameDatabase();

        public static GameDatabase LoadDatabase()
        {
            var asset = Resources.Load<GameDatabaseAsset>("Config/GameDatabase");
            if (asset == null || asset.database == null || asset.database.products.Count == 0) return GameDatabase.CreateDefault();
            var errors = asset.database.Validate();
            if (errors.Count == 0) return asset.database;
            foreach (string e in errors) Debug.LogError("Баланс игры: " + e);
            return GameDatabase.CreateDefault();
        }
    }
}
