using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MonsterMart.EditorTools
{
    /// <summary>
    /// Ставит окну Game вертикальный экран телефона. Открытого способа сделать это в Unity нет,
    /// поэтому используются внутренние классы редактора; если они изменятся, размер можно выбрать вручную.
    /// </summary>
    internal static class PhoneView
    {
        private const string Label = "Телефон";
        private const int Width = 1080, Height = 2340;
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy;

        [MenuItem("Monster Mart/Окно Game: экран телефона", priority = 42)]
        public static void Select()
        {
            try
            {
                Assembly editor = typeof(EditorWindow).Assembly;
                Type sizesType = editor.GetType("UnityEditor.GameViewSizes", true), sizeType = editor.GetType("UnityEditor.GameViewSize", true);
                Type kindType = editor.GetType("UnityEditor.GameViewSizeType", true), viewType = editor.GetType("UnityEditor.GameView", true);
                object sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance", Any).GetValue(null, null);
                object group = sizesType.GetProperty("currentGroup", Any).GetValue(sizes, null);
                Type groupType = group.GetType();

                int index = Find(group, groupType);
                if (index < 0)
                {
                    object size = Activator.CreateInstance(sizeType, Enum.Parse(kindType, "FixedResolution"), Width, Height, Label);
                    groupType.GetMethod("AddCustomSize", Any).Invoke(group, new[] { size });
                    sizesType.GetMethod("SaveToHDD", Any).Invoke(sizes, null);
                    index = Find(group, groupType);
                }
                if (index < 0) return;
                EditorWindow view = EditorWindow.GetWindow(viewType, false, null, false);
                viewType.GetMethod("SizeSelectionCallback", Any).Invoke(view, new object[] { index, null });
                view.Repaint();
            }
            catch (Exception e)
            {
                Debug.Log("Выберите размер экрана вручную: окно Game → список размеров → 1080×1920 Portrait. (" + e.GetBaseException().Message + ")");
            }
        }

        private static int Find(object group, Type type)
        {
            var names = (string[])type.GetMethod("GetDisplayTexts", Any).Invoke(group, null);
            return Array.FindIndex(names, n => n.StartsWith(Label, StringComparison.Ordinal));
        }
    }
}
