using System;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterMart.Game
{
    /// <summary>Сборка интерфейса из кода.</summary>
    public static class Ui
    {
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f), Top = new Vector2(0.5f, 1f), TopRight = new Vector2(1f, 1f), Left = new Vector2(0f, 0.5f), Centre = new Vector2(0.5f, 0.5f),
            Right = new Vector2(1f, 0.5f), BottomLeft = new Vector2(0f, 0f), Bottom = new Vector2(0.5f, 0f), BottomRight = new Vector2(1f, 0f);

        public static RectTransform Node(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static T Create<T>(string name, Transform parent) where T : Graphic
        {
            RectTransform rt = Node(name, parent);
            rt.gameObject.AddComponent<CanvasRenderer>();
            var g = rt.gameObject.AddComponent<T>();
            g.raycastTarget = false;
            return g;
        }

        /// <summary>Ставит элемент относительно точки привязки; эта же точка — опорная.</summary>
        public static T Place<T>(this T c, Vector2 anchor, float x, float y, float w, float h) where T : Component
        {
            return Place(c, anchor, anchor, x, y, w, h);
        }

        public static T Place<T>(this T c, Vector2 anchor, Vector2 pivot, float x, float y, float w, float h) where T : Component
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, y);
            return c;
        }

        /// <summary>Растягивает на весь родитель с отступами.</summary>
        public static T Stretch<T>(this T c, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f) where T : Component
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = Centre;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return c;
        }

        /// <summary>Полоса во всю ширину у верхнего края родителя.</summary>
        public static T Row<T>(this T c, float left, float top, float right, float height) where T : Component
        {
            var rt = (RectTransform)c.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = Top;
            rt.offsetMin = new Vector2(left, -top - height);
            rt.offsetMax = new Vector2(-right, -top);
            return c;
        }

        public static UiShape Panel(string name, Transform parent, ShapeStyle style, bool blocks = false)
        {
            var s = Create<UiShape>(name, parent);
            s.Style = style;
            s.raycastTarget = blocks;
            return s;
        }

        public static UiIcon Icon(string name, Transform parent, string icon)
        {
            var i = Create<UiIcon>(name, parent);
            i.Icon = icon;
            return i;
        }

        public static UiBar Bar(string name, Transform parent) { return Create<UiBar>(name, parent); }
        public static UiRing Ring(string name, Transform parent) { return Create<UiRing>(name, parent); }

        public static UiTouchArea Area(string name, Transform parent)
        {
            var a = Create<UiTouchArea>(name, parent);
            a.raycastTarget = true;
            return a;
        }

        /// <summary>Обычная подпись.</summary>
        public static GameText Label(string name, Transform parent, string text, float size, Color32 color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var t = Create<GameText>(name, parent);
            t.Weight = 1;
            t.Size = size;
            t.color = color;
            t.Align = align;
            t.Text = text;
            return t;
        }

        /// <summary>Крупный заголовок или число: жирный, с тёмной обводкой и тенью.</summary>
        public static GameText Title(string name, Transform parent, string text, float size, Color32 color, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = Create<GameText>(name, parent);
            t.Weight = 0;
            t.Size = size;
            t.color = color;
            t.Align = align;
            t.Text = text;
            t.Outline(UiTheme.Ink, Mathf.Clamp(size * 0.085f, 2.4f, 7f));
            t.Shadow(new Color32(12, 4, 32, 170), size * 0.07f, 1.5f);
            return t;
        }

        public static UiButton Button(string name, Transform parent, ShapeStyle style, Action onClick)
        {
            UiShape s = Panel(name, parent, style, true);
            var b = s.gameObject.AddComponent<UiButton>();
            b.Shape = s;
            b.Clicked = onClick;
            RectTransform content = Node("Content", s.transform);
            content.Stretch(10f, 0f, 10f, style.edgeHeight);
            b.Content = content;
            return b;
        }

        public static UiButton TextButton(string name, Transform parent, ShapeStyle style, string text, float size, Action onClick)
        {
            UiButton b = Button(name, parent, style, onClick);
            b.Label = Title("Label", b.Content, text, size, UiTheme.White);
            b.Label.Stretch(6f, 0f, 6f, 0f);
            return b;
        }

        public static UiButton IconButton(string name, Transform parent, ShapeStyle style, string icon, float iconSize, Action onClick)
        {
            UiButton b = Button(name, parent, style, onClick);
            b.Content.Stretch(0f, 0f, 0f, style.edgeHeight);
            b.IconView = Icon("Icon", b.Content, icon);
            b.IconView.Place(Centre, 0f, 0f, iconSize, iconSize);
            return b;
        }

        public static CanvasGroup Group(Component c)
        {
            var g = c.GetComponent<CanvasGroup>();
            return g != null ? g : c.gameObject.AddComponent<CanvasGroup>();
        }

        public static void Show(Component c, bool visible)
        {
            if (c.gameObject.activeSelf != visible) c.gameObject.SetActive(visible);
        }
    }
}
