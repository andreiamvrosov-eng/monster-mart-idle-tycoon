using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MonsterMart.EditorTools
{
    /// <summary>Готовит редактор при открытии проекта: сразу показывает главную сцену и вид «телефон».</summary>
    [InitializeOnLoad]
    internal static class ProjectSetup
    {
        public const string MainScene = "Assets/MonsterMart/Scenes/Main.unity";
        private const string OpenedKey = "MonsterMart.Opened";

        static ProjectSetup() { EditorApplication.delayCall += OnEditorReady; }

        private static void OnEditorReady()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            // Unity закрыли посреди сборки разработчика: возвращаем имя и номер обычной игры.
            if (!DeveloperEdition.Building && DeveloperEdition.Leave()) Debug.Log("Настройки обычной игры восстановлены после прерванной сборки разработчика.");
            if (SessionState.GetBool(OpenedKey, false)) return;
            SessionState.SetBool(OpenedKey, true);
            Scene current = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(current.path) && !current.isDirty) OpenMainScene();
            PhoneView.Select();
        }

        [MenuItem("Monster Mart/Открыть главную сцену", priority = 41)]
        private static void OpenFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            OpenMainScene();
        }

        private static void OpenMainScene()
        {
            if (System.IO.File.Exists(MainScene)) EditorSceneManager.OpenScene(MainScene);
        }
    }
}
