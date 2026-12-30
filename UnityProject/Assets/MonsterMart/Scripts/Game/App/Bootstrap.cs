using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Запускает игру в любой сцене: вручную ничего расставлять не нужно.</summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            if (GameManager.Instance != null) return;
            new GameObject("Game").AddComponent<GameManager>();
        }
    }
}
