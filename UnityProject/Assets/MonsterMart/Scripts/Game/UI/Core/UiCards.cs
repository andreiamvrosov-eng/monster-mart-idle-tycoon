using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    public enum ButtonLook { None, Grey, Green, Gold, Violet, Blue, Red, Done }

    /// <summary>Строка-карточка: картинка, название, пояснение, полоса хода дела и кнопка справа.</summary>
    public sealed class RowCard
    {
        public readonly UiShape Shape, Slot;
        public readonly UiIcon Icon;
        public readonly GameText Name, Text, BarText;
        public readonly UiBar Bar;
        public readonly UiButton Button;
        private readonly UiIcon _done;
        private readonly GameText _top, _cost;
        private readonly float _left, _height;
        private ButtonLook _look = ButtonLook.None;
        private bool _single;

        /// <summary>height — высота карточки, button — ширина кнопки (0 — без кнопки).</summary>
        public RowCard(RectTransform root, float height, string icon, float button, Action click)
        {
            _height = height;
            Shape = Ui.Panel("Card", root, UiTheme.Card()).Stretch();
            Transform t = Shape.transform;
            float slot = Mathf.Min(146f, height - 26f);
            Slot = Ui.Panel("Slot", t, UiTheme.Slot()).Place(Ui.Left, 13f, 0f, slot, slot);
            Icon = Ui.Icon("Icon", Slot.transform, icon).Stretch(4f, 4f, 4f, 4f);
            Icon.Shadow = 0.04f;
            _left = slot + 32f;
            float right = button > 0f ? button + 32f : 24f;
            Name = Ui.Title("Name", t, "", 33f, UiTheme.White, TextAnchor.MiddleLeft).Row(_left, 10f, right, 44f);
            Name.Shrink = true;
            Text = Ui.Label("Text", t, "", 26f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperLeft);
            Text.Wrap = true;
            Text.Shrink = true;
            Bar = Ui.Bar("Bar", t).Row(_left, height - 46f, right, 32f);
            Bar.Paint(UiTheme.Hex(0xC9A7FF), UiTheme.Neon);
            BarText = Ui.Title("Text", Bar.transform, "", 23f, UiTheme.White).Stretch(8f, 0f, 8f, 0f);
            BarText.Shrink = true;
            Ui.Show(Bar, false);
            Place(right, false);
            if (button <= 0f) return;
            Button = Ui.Button("Button", t, UiTheme.ButtonGrey(), click);
            Button.Place(Ui.Right, -14f, 0f, button, Mathf.Min(122f, height - 36f));
            Button.Sound = "";
            _top = Ui.Label("Top", Button.Content, "", 25f, UiTheme.White, TextAnchor.MiddleCenter);
            _top.Shrink = true;
            _cost = Ui.Title("Cost", Button.Content, "", 36f, UiTheme.White);
            _cost.Shrink = true;
            _cost.Wrap = true;
            _cost.LineSpacing = 1.02f;
            _done = Ui.Icon("Done", t, "check").Place(Ui.Right, Ui.Centre, -14f - button * 0.5f, 0f, 70f, 70f);
            _done.color = UiTheme.Green;
            Ui.Show(_done, false);
            Ui.Show(Button, false);
        }

        private void Place(float right, bool bar)
        {
            Text.Row(_left, _textTop, right, _height - _textTop - 10f - (bar ? 42f : 0f));
        }

        private float _textTop = 56f;

        /// <summary>Название занимает две строки: длинные задания и описания.</summary>
        public RowCard Long()
        {
            Name.Wrap = true;
            Name.Size = 31f;
            Name.LineSpacing = 1.08f;
            Name.rectTransform.offsetMin = new Vector2(Name.rectTransform.offsetMin.x, -84f);
            _textTop = 86f;
            Place(Button != null ? ((RectTransform)Button.transform).sizeDelta.x + 32f : 24f, Bar.gameObject.activeSelf);
            return this;
        }
        public void ShowBar(float value, string text)
        {
            if (!Bar.gameObject.activeSelf)
            {
                Ui.Show(Bar, true);
                Place(Button != null ? ((RectTransform)Button.transform).sizeDelta.x + 32f : 24f, true);
            }
            Bar.Value = value;
            BarText.Text = text;
        }

        /// <summary>Вид кнопки: сверху пояснение (может быть пустым), крупно — цена или действие.</summary>
        public void SetButton(ButtonLook look, string top, string cost)
        {
            if (Button == null) return;
            if (_look != look)
            {
                _look = look;
                bool done = look == ButtonLook.Done, none = look == ButtonLook.None;
                Ui.Show(_done, done);
                Ui.Show(Button, !done && !none);
                if (!done && !none) Button.Shape.Style = StyleOf(look);
            }
            _top.Text = top;
            _cost.Text = cost;
            bool single = top.Length == 0;
            if (single == _single && _cost.Size > 0f && _placed) return;
            _placed = true;
            _single = single;
            Ui.Show(_top, !single);
            if (single) _cost.Stretch(2f, 4f, 2f, 4f);
            else
            {
                float h = ((RectTransform)Button.transform).sizeDelta.y - 11f;
                _top.Row(2f, h * 0.08f, 2f, h * 0.34f);
                _cost.Row(2f, h * 0.42f, 2f, h * 0.5f);
            }
        }

        private bool _placed;

        public static ShapeStyle StyleOf(ButtonLook look)
        {
            switch (look)
            {
                case ButtonLook.Green: return UiTheme.ButtonGreen();
                case ButtonLook.Gold: return UiTheme.ButtonGold();
                case ButtonLook.Violet: return UiTheme.ButtonViolet();
                case ButtonLook.Blue: return UiTheme.ButtonBlue();
                case ButtonLook.Red: return UiTheme.ButtonRed();
                default: return UiTheme.ButtonGrey();
            }
        }

        /// <summary>Закрытая карточка: тёмная, с силуэтом вместо картинки.</summary>
        public void SetLocked(bool locked)
        {
            Shape.Style = locked ? UiTheme.CardLocked() : UiTheme.Card();
            Icon.Overlay = locked ? UiTheme.Hex(0x160B33, 235) : UiTheme.Clear;
            Name.Solid(locked ? UiTheme.Muted : UiTheme.White);
        }

        public void Gild() { Shape.Style = UiTheme.CardGold(); }
    }

    /// <summary>Плитка в сетке: картинка или образец, название, строка снизу. Вся плитка — кнопка.</summary>
    public sealed class Tile
    {
        public readonly UiButton Button;
        public readonly UiShape Slot, Foot;
        public readonly UiIcon Icon, Mark;
        public readonly GameText Name, Label;
        private Color32 _line;
        private ButtonLook _look = ButtonLook.None;
        private int _state = -1;

        public Tile(RectTransform row, int column, int columns, float height, string icon, Action click)
        {
            ShapeStyle card = UiTheme.Card();
            Button = Ui.Button("Tile" + column, row, card, click);
            var rt = (RectTransform)Button.transform;
            rt.anchorMin = new Vector2(column / (float)columns, 0f);
            rt.anchorMax = new Vector2((column + 1) / (float)columns, 1f);
            rt.offsetMin = new Vector2(column == 0 ? 0f : 6f, 0f);
            rt.offsetMax = new Vector2(column == columns - 1 ? 0f : -6f, 0f);
            Button.Content.Stretch();
            Transform t = Button.Content;
            Slot = Ui.Panel("Slot", t, UiTheme.Slot(24f)).Row(10f, 10f, 10f, height - 128f);
            Icon = Ui.Icon("Icon", Slot.transform, icon).Stretch(4f, 2f, 4f, 2f);
            Icon.Shadow = 0.04f;
            Name = Ui.Label("Name", t, "", 25f, UiTheme.White, TextAnchor.MiddleCenter).Row(8f, height - 116f, 8f, 58f);
            Name.Wrap = true;
            Name.Shrink = true;
            Name.LineSpacing = 1.04f;
            Foot = Ui.Panel("Foot", t, UiTheme.Radius(UiTheme.Slot(), 22f));
            RectTransform foot = Foot.rectTransform;
            foot.anchorMin = Vector2.zero;
            foot.anchorMax = new Vector2(1f, 0f);
            foot.pivot = Ui.Bottom;
            foot.offsetMin = new Vector2(10f, 8f);
            foot.offsetMax = new Vector2(-10f, 52f);
            Label = Ui.Title("Label", Foot.transform, "", 25f, UiTheme.White).Stretch(6f, 0f, 6f, 0f);
            Label.Shrink = true;
            Mark = Ui.Icon("Mark", Slot.transform, "check").Place(Ui.TopRight, 0f, 0f, 46f, 46f);
            Ui.Show(Mark, false);
        }

        public RectTransform Rect { get { return (RectTransform)Button.transform; } }

        /// <summary>Рамка цвета редкости; selected — плитка выбрана.</summary>
        public void Paint(Color32 line, bool selected, bool locked)
        {
            int state = (selected ? 1 : 0) | (locked ? 2 : 0);
            if (state == _state && line.r == _line.r && line.g == _line.g && line.b == _line.b) return;
            _state = state;
            _line = line;
            ShapeStyle s = locked ? UiTheme.CardLocked() : UiTheme.Card();
            s.line = selected ? UiTheme.Green : new Color32(line.r, line.g, line.b, (byte)(locked ? 120 : 220));
            s.border = selected ? 7f : 4f;
            Button.Shape.Style = s;
            Name.color = locked ? UiTheme.Muted : UiTheme.White;
        }

        /// <summary>Строка снизу: цена, «выбрано», «закрыто».</summary>
        public void SetFoot(ButtonLook look, string text)
        {
            Label.Text = text;
            if (_look == look) return;
            _look = look;
            if (look == ButtonLook.None || look == ButtonLook.Done) { Foot.Style = UiTheme.Radius(UiTheme.Slot(), 22f); return; }
            ShapeStyle s = RowCard.StyleOf(look);
            s.radius = 22f;
            s.edgeHeight = 0f;
            s.shadow = UiTheme.Clear;
            s.shadowBlur = 0f;
            Foot.Style = s;
        }

        public void Darken(bool on) { Icon.Overlay = on ? UiTheme.Hex(0x160B33, 240) : UiTheme.Clear; }

        /// <summary>Гость, которого игрок ещё не встретил, виден светящимся силуэтом.</summary>
        public void Conceal(bool on) { Icon.Overlay = UiTheme.Silhouette(!on); }

        public void ShowMark(string icon, Color32 color)
        {
            Ui.Show(Mark, icon != null);
            if (icon == null) return;
            Mark.Icon = icon;
            Mark.color = color;
        }
    }

    /// <summary>Ряд наград: картинка и количество под ней.</summary>
    public sealed class RewardStrip
    {
        private readonly UiShape[] _slots;
        private readonly UiIcon[] _icons;
        private readonly GameText[] _texts;
        private readonly float _step, _align;

        /// <summary>align: 0 — от левого края, 0.5 — по центру, 1 — от правого.</summary>
        public RewardStrip(RectTransform parent, int count, float width, float height, float align)
        {
            _step = width + 10f;
            _align = align;
            _slots = new UiShape[count];
            _icons = new UiIcon[count];
            _texts = new GameText[count];
            for (int i = 0; i < count; i++)
            {
                _slots[i] = Ui.Panel("Reward" + i, parent, UiTheme.Slot(24f)).Place(new Vector2(align, 0.5f), 0f, 0f, width, height);
                float label = Mathf.Min(38f, height * 0.3f), icon = Mathf.Min(width - 8f, height - label - 6f);
                _icons[i] = Ui.Icon("Icon", _slots[i].transform, "").Place(Ui.Top, 0f, -4f, icon, icon);
                _texts[i] = Ui.Title("Text", _slots[i].transform, "", Mathf.Min(24f, label * 0.72f), UiTheme.White).Place(Ui.Bottom, 0f, 4f, width - 8f, label);
                _texts[i].Shrink = true;
                _texts[i].Wrap = true;
                _texts[i].LineSpacing = 1f;
            }
        }

        public void Show(GameSimulation sim, IList<RewardItem> rewards)
        {
            int n = Mathf.Min(_slots.Length, rewards.Count);
            for (int i = 0; i < _slots.Length; i++)
            {
                Ui.Show(_slots[i], i < n);
                if (i >= n) continue;
                _icons[i].Icon = Art.Reward(sim.Database, rewards[i].kind, rewards[i].id);
                _texts[i].Text = Art.Amount(sim, rewards[i]);
                _slots[i].rectTransform.anchoredPosition = new Vector2(_align == 0f ? i * _step : _align == 1f ? (i - n + 1) * _step : (i - (n - 1) * 0.5f) * _step, 0f);
            }
        }

        public void Fade(bool on)
        {
            for (int i = 0; i < _icons.Length; i++) _icons[i].Grey = on ? 0.85f : 0f;
        }
    }

    /// <summary>Окно со списком: закладки сверху, прокручиваемая лента блоков.</summary>
    public abstract class ListModal : Modal
    {
        protected readonly UiScroll Scroll;
        protected readonly UiFlow Flow;
        protected readonly UiSegments Tabs;
        protected readonly RectTransform Head, Foot;
        private readonly string _titleKey;
        private readonly string[] _tabKeys;
        private float _refresh;

        protected ListModal(GameManager game, UiLayer layer, string name, string titleKey, float width, float height, string[] tabKeys, float head, float foot)
            : base(game, layer, name, width, height, true)
        {
            _titleKey = titleKey;
            _tabKeys = tabKeys;
            float top = 72f;
            if (tabKeys != null)
            {
                Tabs = new UiSegments(Window, tabKeys.Length, 28f, i => { Tab = i; Refill(true); });
                Tabs.Rect.Row(26f, top, 26f, 78f);
                top += 90f;
            }
            Head = Ui.Node("Head", Window).Row(26f, top, 26f, head);
            if (head > 0f) top += head + 10f;
            Foot = Ui.Node("Foot", Window);
            Foot.anchorMin = Vector2.zero;
            Foot.anchorMax = new Vector2(1f, 0f);
            Foot.pivot = Ui.Bottom;
            Foot.offsetMin = new Vector2(26f, 24f);
            Foot.offsetMax = new Vector2(-26f, 24f + foot);
            Scroll = new UiScroll(Window);
            Scroll.View.Stretch(20f, top, 20f, 24f + (foot > 0f ? foot + 12f : 0f));
            Flow = new UiFlow(Scroll);
        }

        protected GameSimulation Sim { get { return Game.Sim; } }
        protected int Tab { get; private set; }

        public void Open() { Appear(); }

        public void Open(int tab)
        {
            Tab = tab;
            Appear();
        }

        /// <summary>Наполнить ленту блоками открытой закладки.</summary>
        protected abstract void Fill();
        protected virtual void Refresh() { }

        protected void Refill(bool toTop)
        {
            Flow.Clear();
            Fill();
            Flow.Layout();
            if (toTop) Scroll.ToTop();
            Refresh();
            Flow.Tick(true);
        }

        public override void Relocalize()
        {
            SetTitle(L.Get(_titleKey));
            if (Tabs != null)
            {
                for (int i = 0; i < _tabKeys.Length; i++) Tabs.SetText(i, L.Get(_tabKeys[i]));
                Tabs.Select(Tab);
            }
            if (Visible) Refill(true);
        }

        protected override void OnClosed() { Flow.Clear(); }

        public override void Tick(float dt)
        {
            _refresh -= dt;
            bool now = _refresh <= 0f;
            if (now) { _refresh = 0.2f; Refresh(); }
            Flow.Tick(now);
        }
    }
}
