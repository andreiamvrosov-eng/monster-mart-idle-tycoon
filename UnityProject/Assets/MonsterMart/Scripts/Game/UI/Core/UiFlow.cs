using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MonsterMart.Game
{
    /// <summary>
    /// Длинная лента блоков. Блок создаётся, когда до него докрутили, и убирается, когда он далеко:
    /// список на сотни строк открывается мгновенно и почти не занимает память телефона.
    /// </summary>
    public sealed class UiFlow
    {
        public sealed class Block
        {
            public string Name = "";
            public float Height, Top;
            public bool Visible = true;
            internal Func<RectTransform, Action> Build;
            internal RectTransform Root;
            internal Action Refresh;
        }

        private const float Ahead = 420f, Far = 2400f;
        private readonly UiScroll _scroll;
        private readonly List<Block> _blocks = new List<Block>();
        private readonly GameText _measure;
        private readonly float _side, _gap;

        public UiFlow(UiScroll scroll, float side = 8f, float gap = 14f)
        {
            _scroll = scroll;
            _side = side;
            _gap = gap;
            _measure = Ui.Label("Measure", scroll.View, "", 28f, UiTheme.Clear, TextAnchor.UpperLeft);
            _measure.Wrap = true;
            Ui.Show(_measure, false);
        }

        public List<Block> Blocks { get { return _blocks; } }
        /// <summary>Ширина блока внутри ленты.</summary>
        public float Width { get { return _scroll.View.rect.width - _side * 2f; } }

        /// <summary>Добавить блок. build наполняет его и возвращает действие, обновляющее числа (или null).</summary>
        public Block Add(string name, float height, Func<RectTransform, Action> build)
        {
            var b = new Block { Name = name, Height = height, Build = build };
            _blocks.Add(b);
            return b;
        }

        /// <summary>Заголовок раздела.</summary>
        public Block Heading(string text, Color32 color)
        {
            return Add("Heading", 54f, root =>
            {
                GameText t = Ui.Title("Text", root, text, 36f, color, TextAnchor.LowerLeft).Stretch(14f, 0f, 14f, 2f);
                t.Shrink = true;
                return null;
            });
        }

        public Block Heading(string text) { return Heading(text, UiTheme.Gold); }

        /// <summary>Абзац: высота считается по тексту.</summary>
        public Block Note(string text, float size, Color32 color, TextAnchor align = TextAnchor.UpperLeft)
        {
            _measure.Size = size;
            _measure.LineSpacing = 1.18f;
            _measure.Text = text;
            float height = _measure.MeasureHeight(Width - 28f) + 8f;
            return Add("Note", height, root =>
            {
                GameText t = Ui.Label("Text", root, text, size, color, align).Stretch(14f, 0f, 14f, 0f);
                t.Wrap = true;
                t.LineSpacing = 1.18f;
                return null;
            });
        }

        public Block Note(string text) { return Note(text, 27f, UiTheme.Muted); }

        public void Clear()
        {
            for (int i = 0; i < _blocks.Count; i++) Drop(_blocks[i]);
            _blocks.Clear();
        }

        /// <summary>Создать видимые блоки заново: сменился язык или сам состав.</summary>
        public void Rebuild()
        {
            for (int i = 0; i < _blocks.Count; i++) Drop(_blocks[i]);
            Layout();
            Tick(true);
        }

        private static void Drop(Block b)
        {
            if (b.Root == null) return;
            UnityEngine.Object.Destroy(b.Root.gameObject);
            b.Root = null;
            b.Refresh = null;
        }

        /// <summary>Расставить блоки друг под другом.</summary>
        public void Layout()
        {
            float y = 4f;
            for (int i = 0; i < _blocks.Count; i++)
            {
                Block b = _blocks[i];
                b.Top = y;
                if (!b.Visible) { Drop(b); continue; }
                if (b.Root != null) b.Root.Row(_side, y, _side, b.Height);
                y += b.Height + _gap;
            }
            _scroll.SetHeight(y);
        }

        public void Tick(bool refresh)
        {
            float top = _scroll.Position, bottom = top + _scroll.View.rect.height;
            // За один кадр готовится только один блок про запас, а видимые появляются сразу.
            bool spare = true;
            for (int i = 0; i < _blocks.Count; i++)
            {
                Block b = _blocks[i];
                if (!b.Visible) continue;
                float end = b.Top + b.Height;
                bool seen = b.Top < bottom + 30f && end > top - 30f;
                if (b.Root == null)
                {
                    if (!seen && !(spare && b.Top < bottom + Ahead && end > top - Ahead)) continue;
                    if (!seen) spare = false;
                    Create(b);
                    Ui.Show(b.Root, seen);
                    if (b.Refresh != null) b.Refresh();
                    continue;
                }
                if (b.Top > bottom + Far || end < top - Far) { Drop(b); continue; }
                bool was = b.Root.gameObject.activeSelf;
                Ui.Show(b.Root, seen);
                if (seen && (refresh || !was) && b.Refresh != null) b.Refresh();
            }
        }

        private void Create(Block b)
        {
            b.Root = Ui.Node(b.Name, _scroll.Content).Row(_side, b.Top, _side, b.Height);
            b.Refresh = b.Build(b.Root);
        }

        public void ScrollTo(Block b) { _scroll.ScrollTo(Mathf.Max(0f, b.Top - 4f)); }

        /// <summary>Сразу показать блок у верхнего края, без анимации.</summary>
        public void JumpTo(Block b)
        {
            _scroll.JumpTo(Mathf.Max(0f, b.Top - 4f));
            Tick(true);
        }

        public Block Find(string name)
        {
            for (int i = 0; i < _blocks.Count; i++) if (_blocks[i].Name == name) return _blocks[i];
            return null;
        }
    }

    /// <summary>Лента круглых кнопок-разделов; прокручивается вбок.</summary>
    public sealed class UiStrip
    {
        public readonly RectTransform View;
        private readonly RectTransform _content;
        private readonly UiButton[] _buttons;
        private readonly UiShape[] _dots;
        private readonly float _step;
        private int _selected = -1;

        public UiStrip(Transform parent, string[] icons, float size, Action<int> chosen)
        {
            UiTouchArea area = Ui.Area("Strip", parent);
            View = area.rectTransform;
            View.gameObject.AddComponent<RectMask2D>();
            _content = Ui.Node("Content", View);
            _content.anchorMin = new Vector2(0f, 0f);
            _content.anchorMax = new Vector2(0f, 1f);
            _content.pivot = new Vector2(0f, 0.5f);
            _step = size + 12f;
            _content.offsetMin = Vector2.zero;
            _content.offsetMax = new Vector2(icons.Length * _step + 8f, 0f);
            var scroll = View.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = View;
            scroll.content = _content;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.08f;
            scroll.decelerationRate = 0.12f;
            _buttons = new UiButton[icons.Length];
            _dots = new UiShape[icons.Length];
            for (int i = 0; i < icons.Length; i++)
            {
                int index = i;
                _buttons[i] = Ui.IconButton("Go" + i, _content, Style(false, size), icons[i], size * 0.78f, () => { Select(index); chosen(index); });
                _buttons[i].Place(Ui.Left, 6f + i * _step, 0f, size, size);
                _dots[i] = Ui.Panel("Dot", _buttons[i].transform, UiTheme.Badge(UiTheme.Green)).Place(Ui.TopRight, Ui.Centre, -10f, -10f, 26f, 26f);
                Ui.Show(_dots[i], false);
            }
        }

        private static ShapeStyle Style(bool on, float size)
        {
            ShapeStyle s = UiTheme.Round(on ? UiTheme.ButtonViolet() : UiTheme.ButtonGrey(), size);
            s.radius = size * 0.32f;
            s.shadowBlur = 0f;
            s.shadow = UiTheme.Clear;
            return s;
        }

        public int Selected { get { return _selected; } }
        public void SetDot(int i, bool on) { Ui.Show(_dots[i], on); }

        public void Select(int index)
        {
            if (_selected == index) return;
            float size = _step - 12f;
            if (_selected >= 0) _buttons[_selected].Shape.Style = Style(false, size);
            _selected = index;
            if (index < 0) return;
            _buttons[index].Shape.Style = Style(true, size);
            // Выбранная кнопка остаётся на виду.
            float max = Mathf.Max(0f, _content.rect.width - View.rect.width), at = -_content.anchoredPosition.x;
            float left = index * _step - View.rect.width * 0.5f + _step * 0.5f, to = Mathf.Clamp(left, 0f, max);
            if (Mathf.Abs(to - at) < 1f) return;
            RectTransform c = _content;
            Tween.Run(c, 5, 0.25f, Ease.InOut, k => c.anchoredPosition = new Vector2(-Mathf.Lerp(at, to, k), c.anchoredPosition.y));
        }
    }
}
