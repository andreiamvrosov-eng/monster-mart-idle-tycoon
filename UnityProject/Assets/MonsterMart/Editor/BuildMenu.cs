using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MonsterMart.EditorTools
{
    /// <summary>
    /// Сборка игры одной кнопкой: меню «Monster Mart». Готовые файлы появляются в папке Builds рядом с Assets.
    /// Те же методы можно вызвать из командной строки: Unity -batchmode -quit -projectPath … -executeMethod MonsterMart.EditorTools.BuildMenu.TestApk
    /// </summary>
    public static class BuildMenu
    {
        private const string Menu = "Monster Mart/", Title = "Monster Mart — сборка";
        private const string Folder = "Builds/Android";

        [MenuItem(Menu + "Собрать тестовый APK", priority = 1)]
        public static void TestApk() { Build("test", false, false, false); }

        [MenuItem(Menu + "Собрать тестовый APK и запустить на телефоне", priority = 2)]
        public static void TestApkAndRun() { Build("test", false, false, true); }

        [MenuItem(Menu + "Собрать AAB для Google Play (RELEASE)", priority = 13)]
        public static void ReleaseAab() { Build("release", true, false, false); }

        [MenuItem(Menu + "Собрать APK разработчика (DEVELOPER)", priority = 14)]
        public static void DeveloperApk() { Build("developer", false, true, false); }

        [MenuItem(Menu + "Открыть папку с готовыми файлами", priority = 25)]
        private static void OpenFolder()
        {
            Directory.CreateDirectory(Folder);
            EditorUtility.RevealInFinder(Folder);
        }

        private static void Build(string label, bool bundle, bool developer, bool run)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Stop("Сначала остановите игру кнопкой Play.");
                return;
            }
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Stop("В Unity не установлен модуль Android.\n\nОткройте Unity Hub → Installs → шестерёнка у версии " + Application.unityVersion +
                     " → Add modules → Android Build Support (вместе с OpenJDK и Android SDK & NDK Tools).");
                return;
            }
            string problem = ProjectCheck.FirstProblem();
            if (problem != null)
            {
                Stop("Проект не готов к сборке:\n\n" + problem);
                return;
            }
            if (bundle && !SigningReady()) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Stop("Не получилось переключить проект на Android. Подробности — в окне Console.");
                return;
            }

            Directory.CreateDirectory(Folder);
            string file = Folder + "/MonsterMart-" + PlayerSettings.bundleVersion + "-" + label + (bundle ? ".aab" : ".apk");
            bool oldBundle = EditorUserBuildSettings.buildAppBundle;
            AndroidArchitecture oldArchitectures = PlayerSettings.Android.targetArchitectures;
            BuildReport report = null;
            try
            {
                EditorUserBuildSettings.buildAppBundle = bundle;
                // Телефону Google Play отдаёт только его часть AAB, поэтому в релиз входят и старые 32-битные модели.
                PlayerSettings.Android.targetArchitectures = bundle ? AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64 : AndroidArchitecture.ARM64;
                if (developer) DeveloperEdition.Enter();
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ProjectSetup.MainScene },
                    locationPathName = file,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None,
                    extraScriptingDefines = developer ? new[] { DeveloperEdition.Define } : new string[0]
                });
            }
            finally
            {
                if (developer) DeveloperEdition.Leave();
                PlayerSettings.Android.targetArchitectures = oldArchitectures;
                EditorUserBuildSettings.buildAppBundle = oldBundle;
                AssetDatabase.SaveAssets();
            }
            Finish(report, file, bundle);
        }

        /// <summary>Подпись для Google Play создаёт и хранит владелец. Пароли в проект не записываются.</summary>
        private static bool SigningReady()
        {
            if (PlayerSettings.Android.useCustomKeystore)
            {
                if (!string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) && !string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass)) return true;
                Stop("Введите пароли ключа подписи: Edit → Project Settings → Player → Publishing Settings.\n\nUnity намеренно не запоминает их после перезапуска.");
                return false;
            }
            const string text = "Ключ подписи владельца ещё не создан, поэтому AAB будет подписан отладочным ключом. " +
                                "Для проверки сборки этого хватит, но Google Play такой файл не примет.\n\nКак создать ключ: Docs/03_СБОРКА_APK_AAB.md";
            if (!Application.isBatchMode) return EditorUtility.DisplayDialog(Title, text, "Собрать для проверки", "Отмена");
            Debug.LogWarning(text);
            return true;
        }

        private static void Finish(BuildReport report, string file, bool bundle)
        {
            if (report == null || report.summary.result != BuildResult.Succeeded)
            {
                bool cancelled = report != null && report.summary.result == BuildResult.Cancelled;
                Stop(cancelled ? "Сборка отменена." : "Сборка не удалась. Красные строки в окне Console объясняют причину.\n\nЧастые случаи разобраны в Docs/03_СБОРКА_APK_AAB.md");
                return;
            }
            double size = new FileInfo(file).Length / 1048576.0;
            string text = "Готово за " + Mathf.CeilToInt((float)report.summary.totalTime.TotalMinutes) + " мин.\n\n" + Path.GetFullPath(file) +
                          "\nРазмер: " + size.ToString("0.0") + " МБ" + (bundle ? " (телефон скачает меньше)" : "");
            Debug.Log(text);
            if (Application.isBatchMode) return;
            EditorUtility.RevealInFinder(file);
            EditorUtility.DisplayDialog(Title, text, "Отлично");
        }

        private static void Stop(string text)
        {
            if (Application.isBatchMode) throw new BuildFailedException(text);
            Debug.LogWarning(text);
            EditorUtility.DisplayDialog(Title, text, "Понятно");
        }
    }
}
