using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Выдвижная панель над вкладками. Магазин остаётся виден в верхней части экрана.</summary>
    public abstract class Sheet
    {
        protected const float CardGap = 14f;

        public readonly SheetKind Kind;
        protected readonly GameManager Game;
        protected readonly GameSimulation Sim;
        protected readonly UiScroll Scroll;
        protected readonly RectTransform Head;
        private readonly UiLayer _layer;
        private readonly RectTransform _root;
        private readonly GameText _title;
        private readonly CanvasGroup _group;
        private readonly string _titleKey;
        private readonly float _share;
        private float _refresh;

        protected Sheet(GameManager game, UiLayer layer, SheetKind kind, string titleKey, string icon, float share, float headHeight)
        {
            Game = game;
            Sim = game.Sim;
            Kind = kind;
            _layer = layer;
            _titleKey = titleKey;
            _share = share;
            UiShape panel = Ui.Panel("Sheet" + kind, layer.Safe, UiTheme.Panel(50f), true);
            _root = panel.rectTransform;
            _root.anchorMin = new Vector2(0f, 0f);
            _root.anchorMax = new Vector2(1f, share);
            _root.pivot = Ui.Bottom;
            _root.offsetMin = new Vector2(10f, HudView.NavHeight - 4f);
            _root.offsetMax = new Vector2(-10f, 0f);
            _group = Ui.Group(panel);
            Ui.Icon("Icon", _root, icon).Place(Ui.TopLeft, Ui.Centre, 74f, -50f, 104f, 104f);
            _title = Ui.Title("Title", _root, "", 46f, UiTheme.White, TextAnchor.MiddleLeft);
            _title.Row(136f, 14f, 130f, 72f);
            _title.Gradient(UiTheme.White, UiTheme.Hex(0xD9C4FF));
            _title.Shrink = true;
            Ui.IconButton("Close", _root, UiTheme.Round(UiTheme.ButtonRed(), 80f), "close", 40f, () => Game.Ui.CloseSheet()).Place(Ui.TopRight, -20f, -16f, 80f, 80f);
            Head = Ui.Node("Head", _root).Row(24f, 104f, 24f, headHeight);
            Scroll = new UiScroll(_root);
            Scroll.View.Stretch(16f, 108f + headHeight + (headHeight > 0f ? 10f : 0f), 16f, 18f);
            Ui.Show(_root, false);
        }

        /// <summary>Доля экрана, закрытая панелью вместе с вкладками.</summary>
        public float Cover { get { return _share; } }

        protected bool Visible { get { return _root.gameObject.activeSelf; } }

        /// <summary>Место в списке: после примерки игрок возвращается туда, где был.</summary>
        public float Place
        {
            get { return Scroll.Position; }
            set { Scroll.JumpTo(value); }
        }
        protected string Title { set { _title.Text = value; } }

        public void Show(bool instant)
        {
            Ui.Show(_root, true);
            _group.blocksRaycasts = true;
            Scroll.ToTop();
            Relocalize();
            OnShown();
            Refresh();
            Vector2 rest = new Vector2(10f, HudView.NavHeight - 4f);
            if (instant)
            {
                Tween.Kill(_root, 2);
                Slide(rest, 1f);
                return;
            }
            Tween.Run(_root, 2, 0.30f, Ease.OutCubic, k => Slide(rest, k));
        }

        private void Slide(Vector2 rest, float k)
        {
            float shift = (k - 1f) * 700f;
            _root.offsetMin = new Vector2(rest.x, rest.y + shift);
            _root.offsetMax = new Vector2(-rest.x, shift);
            _group.alpha = Mathf.Clamp01(k * 1.6f);
        }

        public void Hide(bool instant)
        {
            _group.blocksRaycasts = false;
            Vector2 rest = new Vector2(10f, HudView.NavHeight - 4f);
            if (instant)
            {
                Tween.Kill(_root, 2);
                Ui.Show(_root, false);
                return;
            }
            Tween.Run(_root, 2, 0.20f, Ease.InCubic, k => Slide(rest, 1f - k)).Then(() => Ui.Show(_root, false));
        }

        public virtual void Relocalize() { _title.Text = L.Get(_titleKey); }

        protected virtual void OnShown() { }

        /// <summary>Обновить все значения.</summary>
        public abstract void Refresh();

        public virtual void Tick(float dt)
        {
            _refresh -= dt;
            if (_refresh > 0f) return;
            _refresh = 0.15f;
            Refresh();
        }
    }

    /// <summary>Карточка улучшения: предмет, уровень, что изменится, цена.</summary>
    public sealed class UpgradeCard
    {
        public const float Height = 186f;

        public readonly UiShape Shape;
        public readonly UiButton Buy;
        private readonly UiShape _slot, _badge;
        private readonly UiIcon _icon, _lock, _nextIcon;
        private readonly GameText _name, _effect, _level, _top, _cost, _tier;
        private readonly UiBar _tierBar;
        private bool _green = true, _locked;

        public UpgradeCard(Transform parent, string name, System.Func<UpgradeCard, bool> buy)
        {
            Shape = Ui.Panel(name, parent, UiTheme.Card());
            Transform t = Shape.transform;
            _slot = Ui.Panel("Slot", t, UiTheme.Slot()).Place(Ui.Left, 16f, 4f, 140f, 140f);
            _icon = Ui.Icon("Icon", _slot.transform, "").Stretch(4f, 4f, 4f, 4f);
            _icon.Shadow = 0.04f;
            _lock = Ui.Icon("Lock", _slot.transform, "lock").Place(Ui.Centre, 0f, 0f, 62f, 62f);
            _badge = Ui.Panel("Level", t, UiTheme.Badge(UiTheme.Violet)).Place(Ui.Left, Ui.Centre, 86f, -64f, 122f, 42f);
            _level = Ui.Title("Text", _badge.transform, "", 25f, UiTheme.White).Stretch(6f, 0f, 6f, 0f);
            _level.Shrink = true;
            _name = Ui.Title("Name", t, "", 33f, UiTheme.White, TextAnchor.MiddleLeft);
            _name.Row(176f, 12f, 290f, 44f);
            _name.Shrink = true;
            _effect = Ui.Label("Effect", t, "", 27f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperLeft);
            _effect.Row(176f, 58f, 290f, 68f);
            _effect.Wrap = true;
            _effect.Shrink = true;
            _nextIcon = Ui.Icon("NextLook", t, "").Place(Ui.BottomLeft, 174f, 10f, 46f, 46f);
            _tierBar = Ui.Bar("Tier", t).Row(228f, Height - 44f, 296f, 26f);
            _tierBar.Paint(UiTheme.Hex(0xFFE88A), UiTheme.GoldDark);
            _tier = Ui.Title("TierText", _tierBar.transform, "", 20f, UiTheme.White).Stretch();
            Buy = Ui.Button("Buy", t, UiTheme.ButtonGreen(), () => { if (!buy(this)) Buy.Refuse(); });
            Buy.Place(Ui.Right, -16f, 0f, 258f, 128f);
            Buy.Sound = "";
            Buy.Repeat = () => buy(this);
            _top = Ui.Label("Top", Buy.Content, "", 26f, UiTheme.White, TextAnchor.MiddleCenter).Row(4f, 12f, 4f, 36f);
            _top.Shrink = true;
            _cost = Ui.Title("Cost", Buy.Content, "", 40f, UiTheme.White).Row(2f, 46f, 2f, 56f);
            _cost.Shrink = true;
            SetLock(false);
        }

        public RectTransform Rect { get { return Shape.rectTransform; } }

        private void SetLock(bool locked)
        {
            _locked = locked;
            Shape.Style = locked ? UiTheme.CardLocked() : UiTheme.Card();
            Ui.Show(_lock, locked);
            Ui.Show(_badge, !locked);
            Ui.Show(Buy, !locked);
            Ui.Show(_effect, true);
            _icon.Overlay = locked ? UiTheme.Hex(0x160B33, 235) : UiTheme.Clear;
            _name.Solid(locked ? UiTheme.Muted : UiTheme.White);
            if (locked) { Ui.Show(_tierBar, false); Ui.Show(_nextIcon, false); }
        }

        public void ShowLocked(string icon, string name, string reason)
        {
            if (!_locked) SetLock(true);
            _icon.Icon = icon;
            _name.Text = name;
            _effect.Text = reason;
        }

        /// <summary>nextLook — уровень, на котором изменится вид; 0 — дальше вид не меняется.</summary>
        public void ShowLevel(string icon, string name, int level, string effect, int lookFrom, int nextLook, string nextIcon)
        {
            if (_locked) SetLock(false);
            _icon.Icon = icon;
            _name.Text = name;
            _level.Text = L.Get("ui.level_short", level);
            _effect.Text = effect;
            bool look = nextLook > 0;
            Ui.Show(_tierBar, look);
            Ui.Show(_nextIcon, look);
            if (!look) return;
            _nextIcon.Icon = nextIcon;
            _tierBar.Value = Mathf.InverseLerp(lookFrom, nextLook, level);
            _tier.Text = L.Get("ui.new_look", level + "/" + nextLook);
        }

        public void ShowPrice(UpgradeQuote quote, string verb)
        {
            if (quote.MaxedOut)
            {
                SetGreen(false);
                _top.Text = "";
                _cost.Text = L.Get("ui.max");
                return;
            }
            SetGreen(quote.Affordable);
            _top.Text = verb ?? L.Get("ui.plus_levels", quote.Levels);
            _cost.Text = "<coin> " + L.Num(quote.Cost);
        }

        private void SetGreen(bool green)
        {
            if (_green == green) return;
            _green = green;
            Buy.Shape.Style = green ? UiTheme.ButtonGreen() : UiTheme.ButtonGrey();
            _cost.Solid(green ? UiTheme.White : UiTheme.Hex(0xD0C4EA));
        }

        /// <summary>Радость покупки: карточка вспыхивает, иконка подпрыгивает.</summary>
        public void Celebrate()
        {
            Buy.Celebrate();
            Tween.Punch(_icon.transform, 0.16f, 0.35f);
            UiIcon icon = _icon;
            Tween.Run(icon, 6, 0.3f, Ease.OutCubic, k => icon.Overlay = new Color32(255, 255, 255, (byte)(150f * (1f - k))));
        }
    }

    /// <summary>Выбор количества уровней: ×1, ×10, ×25, MAX. Общий для всех панелей.</summary>
    public sealed class BuyModeBar
    {
        public static BuyMode Mode = BuyMode.One;
        private readonly UiSegments _segments;

        public BuyModeBar(Transform parent, System.Action changed)
        {
            _segments = new UiSegments(parent, 4, 31f, i => { Mode = (BuyMode)i; changed(); });
            _segments.SetText(0, "×1");
            _segments.SetText(1, "×10");
            _segments.SetText(2, "×25");
        }

        public RectTransform Rect { get { return _segments.Rect; } }

        public void Sync()
        {
            _segments.SetText(3, L.Get("ui.max"));
            _segments.Select((int)Mode);
        }
    }
}
