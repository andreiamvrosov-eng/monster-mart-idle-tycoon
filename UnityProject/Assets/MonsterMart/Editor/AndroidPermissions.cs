using System.IO;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace MonsterMart.EditorTools
{
    /// <summary>
    /// Лишние разрешения. На первом этапе игра работает полностью без сети, поэтому доступ к интернету
    /// из неё убирается: на странице установки у игры не будет ни одного разрешения.
    /// </summary>
    internal sealed class AndroidPermissions : IPostGenerateGradleAndroidProject
    {
        /// <summary>Что вырезать. Когда появятся магазин и реклама (этап 4), уберите отсюда INTERNET и ACCESS_NETWORK_STATE.</summary>
        private static readonly string[] Unneeded =
        {
            "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE", "android.permission.ACCESS_WIFI_STATE",
            "android.permission.READ_PHONE_STATE", "android.permission.WRITE_EXTERNAL_STORAGE", "android.permission.READ_EXTERNAL_STORAGE"
        };

        public int callbackOrder { get { return 100; } }

        /// <param name="path">Папка unityLibrary; рядом с ней лежит launcher — главный модуль приложения.</param>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // Отладочной сборке сеть нужна для профилировщика Unity.
            if (EditorUserBuildSettings.development) return;
            Edit(Path.Combine(path, "src/main/AndroidManifest.xml"), false);
            Edit(Path.Combine(path, "../launcher/src/main/AndroidManifest.xml"), true);
        }

        private static void Edit(string file, bool launcher)
        {
            if (!File.Exists(file))
            {
                Debug.LogWarning("Не найден " + file + ": лишние разрешения убрать не удалось.");
                return;
            }
            var xml = new XmlDocument();
            xml.Load(file);
            ManifestRules.Remove(xml, Unneeded);
            if (launcher) ManifestRules.Forbid(xml, Unneeded);
            xml.Save(file);
        }
    }
}
