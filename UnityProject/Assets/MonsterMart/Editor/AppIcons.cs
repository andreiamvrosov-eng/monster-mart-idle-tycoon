using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace MonsterMart.EditorTools
{
    /// <summary>Значки приложения: обычные для игроков и оранжевые с меткой DEV для разработчика.</summary>
    internal static class AppIcons
    {
        public const string Release = "icon", Developer = "icon_dev";
        private const string Folder = "Assets/MonsterMart/Branding/";

        /// <summary>Ставит значки с нужной приставкой. Без модуля Android ничего не делает.</summary>
        public static void Apply(string prefix)
        {
            Texture2D back = Load(prefix + "_background"), front = Load(prefix + "_foreground");
            Texture2D round = Load(prefix + "_round"), square = Load(prefix + "_square"), mono = Load("icon_monochrome");
            foreach (PlatformIconKind kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
            {
                PlatformIcon[] icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
                foreach (PlatformIcon icon in icons)
                {
                    // Адаптивный значок: фон, рисунок и (если Unity поддерживает) одноцветный слой для Android 13+.
                    if (icon.maxLayerCount >= 3) icon.SetTextures(back, front, mono);
                    else if (icon.maxLayerCount == 2) icon.SetTextures(back, front);
                    else icon.SetTexture(kind.ToString().Contains("Round") ? round : square);
                }
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
            }
        }

        private static Texture2D Load(string name)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + name + ".png");
            if (texture == null) Debug.LogWarning("Не найден значок " + Folder + name + ".png");
            return texture;
        }
    }
}
