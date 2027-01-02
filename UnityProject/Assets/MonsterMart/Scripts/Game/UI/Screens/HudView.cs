using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MonsterMart.Game
{
    /// <summary>
    /// Главный экран: счётчики сверху, задания и подарки слева, коллекции и TURBO справа, пять разделов снизу.
    /// Кнопки появляются по мере развития магазина, чтобы не перегружать новичка.
    /// </summary>
    public sealed class HudView
    {
        public const float NavHeight = 168f;
        private static readonly SheetKind[] Tabs = { SheetKind.Store, SheetKind.Upgrades, SheetKind.Staff, SheetKind.Build, SheetKind.Worlds };
        private static readonly string[] TabIcons = { "bag", "arrow", "employee_octavia", "hammer", "planet" };
        private static readonly string[] TabKeys = { "ui.tab.store", "ui.tab.upgrades", "ui.tab.staff", "ui.tab.build", "ui.tab.worlds" };

        private sealed class Tab
        {
            public UiButton Button;
            public UiShape Glow;
            public UiIcon Icon;
            public GameText Label;
            public UiShape Dot;
            public GameText DotText;
            public float Lift;
        }

        /// <summary>Круглая кнопка сбоку: картинка, кольцо, значок с числом. Выскакивает, когда становится нужной.</summary>
        private sealed class Side
        {
            public readonly UiButton Button;
            public readonly UiIcon Icon;
            public readonly UiRing Ring;
            public readonly GameText Text;
            private readonly UiShape _dot;
            private readonly GameText _dotText;
            private readonly float _x, _y;
            private float _pop;
            private bool _shown;
            public bool Wanted;

            public Side(string name, RectTransform column, int index, bool left, string icon, ShapeStyle style, Action click)
            {
                _x = left ? 8f : -8f;
                _y = -8f - index * 112f;
                Button = Ui.Button(name, column, UiTheme.Round(style, 98f), click);
                Button.Place(left ? Ui.TopLeft : Ui.TopRight, _x, _y, 98f, 98f);
                Button.Content.Stretch();
                Icon = Ui.Icon("Icon", Button.Content, icon).Place(Ui.Centre, 0f, 4f, 92f, 92f);
                Icon.Shadow = 0.05f;
                Ring = Ui.Ring("Ring", Button.transform).Stretch(-7f, -7f, -7f, -7f);
                Ring.Thickness = 8f;
                Ring.color = UiTheme.Gold;
                Text = Ui.Title("Text", Button.transform, "", 25f, UiTheme.White).Place(Ui.Bottom, Ui.Centre, 0f, 4f, 110f, 34f);
                Text.Shrink = true;
                _dot = Ui.Panel("Dot", Button.transform, UiTheme.Badge(UiTheme.Green)).Place(left ? Ui.TopRight : Ui.TopLeft, Ui.Centre, left ? -10f : 10f, -10f, 42f, 42f);
                _dotText = Ui.Title("Text", _dot.transform, "", 25f, UiTheme.White).Stretch(2f, 0f, 2f, 0f);
                _dotText.Shrink = true;
                Ui.Show(_dot, false);
                Ui.Show(Ring, false);
                Ui.Show(Button, false);
            }

            /// <summary>Место в столбце: пустых промежутков между кнопками не остаётся.</summary>
            public void Slot(int index)
            {
                _index = index;
            }

            private int _index;
            private float _at = -1f;

            public void SetDot(int count, string text, Color32 color)
            {
                Ui.Show(_dot, count > 0);
                if (count <= 0) return;
                _dotText.Text = text ?? (count > 99 ? "99" : count.ToString());
                _dot.Style = UiTheme.Badge(color);
            }

            public void Tick(float dt, float time)
            {
                if (Wanted != _shown)
                {
                    _shown = Wanted;
                    if (Wanted) { Ui.Show(Button, true); _at = _index; }
                }
                float want = Wanted ? 1f : 0f;
                if (_pop != want)
                {
                    _pop = Mathf.MoveTowards(_pop, want, dt * 3.2f);
                    Button.transform.localScale = Vector3.one * Mathf.Max(0.001f, Tween.Evaluate(Ease.OutBack, _pop));
                    if (_pop <= 0f) Ui.Show(Button, false);
                }
                if (!_shown) return;
                if (_at != _index)
                {
                    _at = Mathf.MoveTowards(_at, _index, dt * 6f);
                }
                ((RectTransform)Button.transform).anchoredPosition = new Vector2(_x, -8f - _at * 112f);
                if (_dot.gameObject.activeSelf) _dot.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(time * 5f + _y));
            }
        }

        private readonly GameManager _game;
        private readonly GameSimulation _sim;
        private readonly RectTransform _top, _bottom, _left, _side, _action;
        private readonly GameText _level, _rank, _coins, _rate, _crystals, _goalTitle, _goalCost, _multiplier, _comboCount, _queueText, _scanText, _eventName, _eventTime;
        private readonly UiBar _xp, _goalBar, _comboBar, _eventBar;
        private readonly UiIcon _coinIcon, _crystalIcon, _goalIcon, _scanIcon, _crown, _double, _eventIcon, _goodsIcon;
        private readonly UiShape _goalGlow, _comboPanel, _queueBadge, _avatarDot, _net, _face, _goodsDot;
        private readonly UiButton _goal, _home, _event, _goods;
        private readonly CanvasGroup _comboGroup, _goalGroup;
        private readonly TurboGlow _turboGlow;
        private readonly Tab[] _tabs = new Tab[5];
        private readonly Side _quests, _medals, _gift, _events, _album, _turbo, _bonus, _photo;
        private readonly Side[] _leftSides, _rightSides;
        private readonly ScanButton _scan;
        private readonly UiRing _scanRing, _goodsRing;

        private BigNumber _shownCoins = BigNumber.Zero;
        private double _rolling;
        private bool _rollReady;
        private float _slow, _comboShow, _time, _hidden, _hideGoal, _hideAction, _eventShow;
        private long _shownCrystals = -1;
        private int _shownLevel = -1, _shownQueue = -1, _shownActions = -1, _shownTurbo = -1;
        private double _shownMultiplier = -1;
        private bool _goalReady;
        private BigAction _big;
        private int _goalLevel = -1;
        private float _idle;
        private string _goalName = "";
        private string _frame = "", _shownEvent = "";
        private ConnectionState _netState = (ConnectionState)(-1);

        public HudView(GameManager game, UiLayer layer)
        {
            _game = game;
            _sim = game.Sim;
            _turboGlow = new TurboGlow(layer);

            // Верх: профиль, монеты, кристаллы, настройки ---------------------------------
            _top = Ui.Node("Top", layer.Safe).Row(0f, 0f, 0f, 150f);
            UiButton avatar = Ui.Button("Profile", _top, UiTheme.Radius(UiTheme.Pill(), 58f), () => _game.Ui.Profile.Open());
            avatar.Place(Ui.TopLeft, 18f, -18f, 326f, 116f);
            avatar.Content.Stretch();
            _face = Ui.Panel("Face", avatar.Content, UiTheme.Round(UiTheme.ButtonViolet(), 104f));
            _face.Place(Ui.Left, 6f, 0f, 104f, 104f);
            Ui.Icon("Logo", _face.transform, "logo").Place(Ui.Centre, 0f, 6f, 92f, 92f);
            _crown = Ui.Icon("Crown", avatar.Content, "crown").Place(Ui.TopLeft, Ui.Centre, 26f, -8f, 62f, 62f);
            _crown.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            Ui.Show(_crown, false);
            UiShape levelBadge = Ui.Panel("Level", avatar.Content, UiTheme.Badge(UiTheme.Violet));
            levelBadge.Place(Ui.BottomLeft, Ui.Centre, 92f, 18f, 62f, 42f);
            _level = Ui.Title("Text", levelBadge.transform, "1", 28f, UiTheme.White).Stretch(4f, 0f, 4f, 0f);
            _level.Shrink = true;
            _rank = Ui.Label("Rank", avatar.Content, "", 27f, UiTheme.White, TextAnchor.LowerLeft);
            _rank.Place(Ui.Left, new Vector2(0f, 0f), 128f, 4f, 182f, 36f);
            _rank.Shrink = true;
            _xp = Ui.Bar("Xp", avatar.Content).Place(Ui.Left, new Vector2(0f, 1f), 128f, -4f, 176f, 22f);
            _xp.Paint(UiTheme.Hex(0xC9A7FF), UiTheme.Neon);
            _avatarDot = Ui.Panel("Dot", avatar.Content, UiTheme.Badge(UiTheme.Green)).Place(Ui.TopRight, Ui.Centre, -14f, -14f, 40f, 40f);
            Ui.Icon("Gift", _avatarDot.transform, "gift").Place(Ui.Centre, 0f, 1f, 44f, 44f);
            Ui.Show(_avatarDot, false);

            UiShape coinPill = Ui.Panel("Coins", _top, UiTheme.Pill()).Place(Ui.TopLeft, 366f, -26f, 316f, 76f);
            _coinIcon = Ui.Icon("Icon", coinPill.transform, "coin").Place(Ui.Left, Ui.Centre, 38f, 2f, 88f, 88f);
            _coins = Ui.Title("Value", coinPill.transform, "0", 44f, UiTheme.Hex(0xFFF1B8), TextAnchor.MiddleLeft).Stretch(88f, 0f, 14f, 4f);
            _coins.Gradient(UiTheme.Hex(0xFFFFFF), UiTheme.Gold);
            _coins.Shrink = true;
            _rate = Ui.Title("Rate", coinPill.transform, "", 25f, UiTheme.Green, TextAnchor.MiddleLeft);
            _rate.Place(Ui.BottomLeft, new Vector2(0f, 1f), 88f, -3f, 230f, 32f);
            // Золотой значок ×2 рядом с балансом у владельцев DOUBLE MONEY.
            _double = Ui.Icon("Double", coinPill.transform, "coins").Place(Ui.TopRight, Ui.Centre, -8f, 2f, 54f, 54f);
            GameText twice = Ui.Title("Text", _double.transform, "×2", 25f, UiTheme.White).Place(Ui.Centre, 2f, -14f, 60f, 30f);
            twice.Gradient(UiTheme.White, UiTheme.Gold);
            Ui.Show(_double, false);

            UiShape crystalPill = Ui.Panel("Crystals", _top, UiTheme.Pill()).Place(Ui.TopLeft, 706f, -26f, 226f, 76f);
            _crystalIcon = Ui.Icon("Icon", crystalPill.transform, "crystal").Place(Ui.Left, Ui.Centre, 36f, 2f, 84f, 84f);
            _crystals = Ui.Title("Value", crystalPill.transform, "0", 42f, UiTheme.White, TextAnchor.MiddleLeft).Stretch(80f, 0f, 12f, 4f);
            _crystals.Gradient(UiTheme.White, UiTheme.Hex(0xD9B8FF));
            _crystals.Shrink = true;

            UiButton gear = Ui.IconButton("Settings", _top, UiTheme.Round(UiTheme.ButtonViolet(), 100f), "gear", 58f, () => _game.Ui.Settings.Open());
            gear.Place(Ui.TopRight, -18f, -18f, 100f, 100f);
            // Связь: зелёная — интернет есть, серая — нет, жёлтая — проверяется или работает плохо.
            _net = Ui.Panel("Network", gear.transform, UiTheme.Badge(UiTheme.Hex(0x7A6CA8))).Place(Ui.BottomRight, Ui.Centre, -14f, 18f, 26f, 26f);

            // Ближайшая цель ---------------------------------------------------------------
            _goal = Ui.Button("Goal", layer.Safe, UiTheme.Radius(UiTheme.Pill(), 34f), () => _game.Ui.Open(SheetKind.Build));
            _goal.Place(Ui.TopLeft, 18f, -168f, 364f, 104f);
            _goal.Content.Stretch();
            _goalGroup = Ui.Group(_goal);
            _goalGlow = Ui.Panel("Glow", _goal.Content, GoalGlow()).Stretch();
            _goalIcon = Ui.Icon("Icon", _goal.Content, "shop").Place(Ui.Left, 10f, 2f, 84f, 84f);
            _goalTitle = Ui.Label("Title", _goal.Content, "", 26f, UiTheme.White, TextAnchor.LowerLeft);
            _goalTitle.Place(Ui.Left, new Vector2(0f, 0f), 102f, 6f, 248f, 36f);
            _goalTitle.Shrink = true;
            _goalBar = Ui.Bar("Bar", _goal.Content).Place(Ui.Left, new Vector2(0f, 1f), 102f, 0f, 244f, 34f);
            _goalBar.Paint(UiTheme.Hex(0xC9A7FF), UiTheme.Neon);
            _goalCost = Ui.Title("Cost", _goalBar.transform, "", 23f, UiTheme.White).Stretch();

            // Идущее событие ---------------------------------------------------------------
            _event = Ui.Button("Event", layer.Safe, UiTheme.Radius(UiTheme.Pill(), 34f), () =>
            {
                if (_sim.Events.Is(EventManager.Riot)) _game.Ui.Wires.Open(); else _game.Ui.Events.Open();
            });
            _event.Place(Ui.TopLeft, 400f, -168f, 540f, 104f);
            _event.Content.Stretch();
            _eventIcon = Ui.Icon("Icon", _event.Content, "").Place(Ui.Left, Ui.Centre, 54f, 2f, 104f, 104f);
            _eventIcon.Shadow = 0.05f;
            _eventName = Ui.Title("Name", _event.Content, "", 30f, UiTheme.White, TextAnchor.MiddleLeft).Place(Ui.Left, new Vector2(0f, 0f), 114f, 4f, 404f, 40f);
            _eventName.Shrink = true;
            _eventBar = Ui.Bar("Bar", _event.Content).Place(Ui.Left, new Vector2(0f, 1f), 114f, 0f, 400f, 34f);
            _eventTime = Ui.Title("Time", _eventBar.transform, "", 23f, UiTheme.White).Stretch(8f, 0f, 8f, 0f);
            _eventTime.Shrink = true;
            Ui.Show(_event, false);

            // Кнопки по бокам --------------------------------------------------------------
            _left = Ui.Node("Left", layer.Safe).Place(Ui.TopLeft, 10f, -288f, 130f, 470f);
            _quests = new Side("Quests", _left, 0, true, "quests", UiTheme.ButtonViolet(), () => _game.Ui.Quests.Open());
            _medals = new Side("Achievements", _left, 1, true, "trophy", UiTheme.ButtonViolet(), () => _game.Ui.Achievements.Open());
            _gift = new Side("Daily", _left, 2, true, "gift", UiTheme.ButtonViolet(), () => _game.Ui.Daily.Open());
            _events = new Side("Events", _left, 3, true, "party", UiTheme.ButtonViolet(), () => _game.Ui.Events.Open());
            _leftSides = new[] { _quests, _medals, _gift, _events };
            _side = Ui.Node("Side", layer.Safe).Place(Ui.TopRight, -10f, -160f, 130f, 600f);
            _album = new Side("Collection", _side, 0, false, "album", UiTheme.ButtonViolet(), () => _game.Ui.Collection.Open());
            _turbo = new Side("Turbo", _side, 1, false, "bolt", UiTheme.ButtonViolet(), () => _game.Ui.Bonus.Open());
            _bonus = new Side("Bonuses", _side, 2, false, "coins", UiTheme.ButtonViolet(), () => _game.Ui.Bonus.Open());
            _photo = new Side("Photo", _side, 3, false, "", UiTheme.ButtonViolet(), () => _game.Ui.SetPhotoMode(true));
            Ui.Icon("Camera", _photo.Button.Content, "camera").Place(Ui.Centre, 0f, 4f, 54f, 54f);
            _rightSides = new[] { _album, _turbo, _bonus, _photo };
            _home = Ui.IconButton("Home", _side, UiTheme.Round(UiTheme.ButtonBlue(), 98f), "target", 54f, () => _game.Camera.GoHome());
            _home.Place(Ui.TopRight, -8f, -456f, 98f, 98f);
            Ui.Show(_home, false);

            // Низ: вкладки -----------------------------------------------------------------
            _bottom = Ui.Node("Bottom", layer.Safe);
            _bottom.anchorMin = Vector2.zero;
            _bottom.anchorMax = new Vector2(1f, 0f);
            _bottom.pivot = Ui.Bottom;
            _bottom.offsetMin = Vector2.zero;
            _bottom.offsetMax = new Vector2(0f, NavHeight);
            UiShape bar = Ui.Panel("Bar", _bottom, NavStyle(), true);
            bar.Stretch(-6f, 18f, -6f, -200f);
            for (int i = 0; i < Tabs.Length; i++) _tabs[i] = CreateTab(i);

            // Комбо и склад ----------------------------------------------------------------
            _action = Ui.Node("Action", layer.Safe);
            _action.anchorMin = Vector2.zero;
            _action.anchorMax = new Vector2(1f, 0f);
            _action.pivot = Ui.Bottom;
            _action.offsetMin = new Vector2(0f, NavHeight);
            _action.offsetMax = new Vector2(0f, NavHeight + 330f);

            _goods = Ui.Button("Goods", _action, UiTheme.Round(UiTheme.ButtonBlue(), 138f), () => _game.Ui.Open(SheetKind.Goods));
            _goods.Place(Ui.BottomLeft, 24f, 24f, 138f, 138f);
            _goodsRing = Ui.Ring("Ring", _goods.transform).Stretch(-9f, -9f, -9f, -9f);
            _goodsRing.Thickness = 10f;
            _goodsRing.color = UiTheme.Hex(0x8FE3FF);
            _goodsIcon = Ui.Icon("Icon", _goods.Content, "storage").Place(Ui.Centre, 0f, 12f, 112f, 112f);
            _goodsText = Ui.Title("Text", _goods.Content, "", 25f, UiTheme.White).Place(Ui.Bottom, 0f, 4f, 126f, 34f);
            _goodsText.Shrink = true;
            _goodsDot = Ui.Panel("Dot", _goods.transform, UiTheme.Badge(UiTheme.Red)).Place(Ui.TopRight, Ui.Centre, -14f, -14f, 50f, 50f);
            Ui.Title("Text", _goodsDot.transform, "!", 32f, UiTheme.White).Stretch();
            Ui.Show(_goodsDot, false);

            _comboPanel = Ui.Panel("Combo", _action, UiTheme.Radius(UiTheme.Pill(), 30f)).Place(Ui.BottomLeft, 190f, 40f, 300f, 92f);
            _comboGroup = Ui.Group(_comboPanel);
            _comboGroup.alpha = 0f;
            _multiplier = Ui.Title("Multiplier", _comboPanel.transform, "x1", 58f, UiTheme.Gold, TextAnchor.MiddleLeft);
            _multiplier.Place(Ui.Left, 22f, 6f, 126f, 80f);
            _multiplier.Shrink = true;
            _multiplier.Gradient(UiTheme.Hex(0xFFF6CF), UiTheme.GoldDark);
            _comboCount = Ui.Label("Count", _comboPanel.transform, "", 25f, UiTheme.White, TextAnchor.LowerLeft);
            _comboCount.Place(Ui.Left, new Vector2(0f, 0f), 156f, 2f, 132f, 34f);
            _comboCount.Shrink = true;
            _comboBar = Ui.Bar("Window", _comboPanel.transform).Place(Ui.Left, new Vector2(0f, 1f), 156f, -4f, 126f, 18f);
            _comboBar.Paint(UiTheme.Hex(0xB6FFA3), UiTheme.GreenDark);

            // Большая кнопка сканирования --------------------------------------------------
            _scan = ScanButton.Create(_action, UiTheme.Round(UiTheme.ButtonGreen(), 236f), game);
            _scan.Place(Ui.BottomRight, -24f, 22f, 236f, 236f);
            _scanRing = Ui.Ring("Ring", _scan.transform).Stretch(-16f, -16f, -16f, -16f);
            _scanRing.Thickness = 15f;
            _scanRing.color = UiTheme.Gold;
            _scanIcon = Ui.Icon("Icon", _scan.Content, "register").Place(Ui.Centre, 0f, 30f, 158f, 158f);
            _scanText = Ui.Title("Text", _scan.Content, "", 35f, UiTheme.White).Place(Ui.Bottom, 0f, 30f, 186f, 44f);
            _scanText.Shrink = true;
            _queueBadge = Ui.Panel("Queue", _scan.transform, UiTheme.Badge(UiTheme.Red)).Place(Ui.TopRight, Ui.Centre, -26f, -26f, 88f, 58f);
            Ui.Icon("Users", _queueBadge.transform, "users").Place(Ui.Left, 11f, 0f, 34f, 34f);
            _queueText = Ui.Title("Text", _queueBadge.transform, "0", 34f, UiTheme.White).Stretch(38f, 0f, 6f, 0f);

            _sim.Combo.StepReached += OnComboStep;
            Relocalize();
        }

        private readonly GameText _goodsText;

        private static ShapeStyle GoalGlow()
        {
            return new ShapeStyle { top = UiTheme.Hex(0x73FF57, 40), bottom = UiTheme.Hex(0x73FF57, 90), line = UiTheme.Green, radius = 34f, border = 5f, shadow = UiTheme.Hex(0x73FF57, 90), shadowBlur = 24f };
        }

        private static ShapeStyle NavStyle()
        {
            return new ShapeStyle { top = UiTheme.Hex(0x3A2476, 252), bottom = UiTheme.Hex(0x1A0F3A, 252), line = UiTheme.Hex(0x8B68EE, 230), radius = 46f, border = 4f, shadow = new Color32(5, 2, 16, 190), shadowBlur = 30f };
        }

        private Tab CreateTab(int i)
        {
            var tab = new Tab();
            SheetKind kind = Tabs[i];
            tab.Button = Ui.Button("Tab" + kind, _bottom, new ShapeStyle { radius = 30f }, () => _game.Ui.Toggle(kind));
            var rt = (RectTransform)tab.Button.transform;
            rt.anchorMin = new Vector2(i / (float)Tabs.Length, 0f);
            rt.anchorMax = new Vector2((i + 1) / (float)Tabs.Length, 1f);
            rt.pivot = Ui.Bottom;
            rt.offsetMin = new Vector2(5f, 0f);
            rt.offsetMax = new Vector2(-5f, -18f);
            tab.Button.Content.Stretch();
            tab.Glow = Ui.Panel("Glow", tab.Button.Content, new ShapeStyle { top = UiTheme.Hex(0xA47BFF, 235), bottom = UiTheme.Hex(0x6A38DA, 235), line = UiTheme.Hex(0xD9C4FF, 255), radius = 32f, border = 4f, shadow = UiTheme.Hex(0xA855F7, 150), shadowBlur = 26f, gloss = new Color32(255, 255, 255, 60) });
            tab.Glow.Stretch(4f, 6f, 4f, 10f);
            tab.Icon = Ui.Icon("Icon", tab.Button.Content, TabIcons[i]).Place(Ui.Centre, 0f, 20f, 96f, 96f);
            tab.Icon.Shadow = 0.06f;
            tab.Label = Ui.Title("Label", tab.Button.Content, "", 27f, UiTheme.White).Place(Ui.Bottom, 0f, 16f, 204f, 38f);
            tab.Label.Shrink = true;
            tab.Dot = Ui.Panel("Dot", tab.Button.Content, UiTheme.Badge(UiTheme.Green)).Place(Ui.Centre, 56f, 56f, 46f, 46f);
            tab.DotText = Ui.Title("Text", tab.Dot.transform, "", 28f, UiTheme.White).Stretch(3f, 0f, 3f, 0f);
            tab.DotText.Shrink = true;
            Ui.Show(tab.Dot, false);
            return tab;
        }

        public Vector2 CoinTarget { get { return ScreenCentre(_coinIcon); } }
        public Vector2 CrystalTarget { get { return ScreenCentre(_crystalIcon); } }
        /// <summary>Свободное место над полосой комбо: сюда выводятся крупные надписи.</summary>
        public Vector2 ComboPoint { get { UiLayer l = _game.Ui.HudLayer; return new Vector2(l.Size.x * 0.40f, l.Safe.anchorMin.y * l.Size.y + NavHeight + 300f); } }
        public RectTransform ScanRect { get { return (RectTransform)_scan.transform; } }
        public RectTransform GoodsRect { get { return (RectTransform)_goods.transform; } }

        public RectTransform TabRect(SheetKind kind) { return (RectTransform)_tabs[Array.IndexOf(Tabs, kind)].Button.transform; }

        private static Vector2 ScreenCentre(Component c)
        {
            var rt = (RectTransform)c.transform;
            return rt.TransformPoint(rt.rect.center);
        }

        public void Relocalize()
        {
            for (int i = 0; i < Tabs.Length; i++) _tabs[i].Label.Text = L.Get(TabKeys[i]);
            _scanText.Text = L.Get(ActionKey);
            _goalLevel = -1;
            _goodsText.Text = L.Get("ui.tab.goods");
            _shownLevel = -1;
            _shownActions = -1;
            _shownTurbo = -1;
            _shownEvent = "";
            _slow = 0f;
        }

        public void OnSheet(SheetKind kind)
        {
            for (int i = 0; i < Tabs.Length; i++) _tabs[i].Lift = Mathf.Min(_tabs[i].Lift, 0.99f);
        }

        /// <summary>Монеты долетели до счётчика.</summary>
        public void PulseCoins() { Tween.Punch(_coinIcon.transform, 0.16f, 0.28f); }
        public void PulseCrystals() { Tween.Punch(_crystalIcon.transform, 0.20f, 0.35f); }

        public void PulseScan() { _scan.Pulse(); }

        /// <summary>Звонок на кнопке качнулся: игрок позвал покупателей.</summary>
        public void RingBell()
        {
            _ringing = 1f;
        }

        private float _ringing;

        private enum BigAction { Scan, Fill, Call }

        private string ActionKey { get { return _big == BigAction.Scan ? "ui.scan" : _big == BigAction.Fill ? "ui.fill" : "ui.call"; } }

        /// <summary>Большая кнопка всегда предлагает полезное дело: пробить товар, пополнить пустую полку или позвать гостей.</summary>
        private void TickAction(float dt)
        {
            bool work = _sim.Tutorial.IsActive || _sim.Checkouts.HasWork;
            _idle = work ? 0f : _idle + dt;
            // Между двумя покупателями кнопка не мигает: сначала чуть ждёт.
            BigAction want = work || (_big == BigAction.Scan && _idle < 0.7f) ? BigAction.Scan : _sim.Building.EmptyShelf() != null ? BigAction.Fill : BigAction.Call;
            if (want != _big)
            {
                _big = want;
                _scanIcon.Icon = want == BigAction.Scan ? "register" : want == BigAction.Fill ? "box" : "callbell";
                _scanText.Text = L.Get(ActionKey);
                _scan.Paint(UiTheme.Round(want == BigAction.Scan ? UiTheme.ButtonGreen() : want == BigAction.Fill ? UiTheme.ButtonBlue() : UiTheme.ButtonGold(), 236f));
                Tween.Punch(_scanIcon.transform, 0.16f, 0.3f);
            }
            _ringing = Mathf.Max(0f, _ringing - dt * 1.8f);
            // Звонок едва заметно покачивается сам и звенит всем корпусом, когда его нажали.
            float swing = want == BigAction.Call ? Mathf.Sin(_time * 2.6f) * 3f + Mathf.Sin(_ringing * 34f) * 13f * _ringing : 0f;
            _scanIcon.transform.localRotation = Quaternion.Euler(0f, 0f, swing);
        }

        private void OnComboStep(int step, double multiplier)
        {
            Tween.Punch(_multiplier.transform, 0.35f, 0.45f);
        }

        /// <summary>Скрыть игровые элементы: вступление и обучение показывают их постепенно (0 — скрыто, 1 — видно).</summary>
        public void Reveal(float top, float bottom, float goal, float action)
        {
            _hidden = 1f - bottom;
            _hideGoal = 1f - goal;
            _hideAction = 1f - action;
            Ui.Group(_top).alpha = top;
            Ui.Group(_top).blocksRaycasts = top > 0.5f;
            Ui.Group(_bottom).alpha = bottom;
            Ui.Group(_bottom).blocksRaycasts = bottom > 0.5f;
        }

        public void SetScanVisible(bool visible)
        {
            if (_scan.gameObject.activeSelf == visible) return;
            _scan.gameObject.SetActive(visible);
            if (visible) Tween.Scale(_scan.transform, 0.2f, 1f, 0.45f, Ease.OutBack);
        }

        public void Tick(float dt)
        {
            _time += dt;
            TickCounters(dt);
            TickCombo(dt);
            TickTabs(dt);
            _slow -= dt;
            if (_slow <= 0f)
            {
                _slow = 0.25f;
                SlowUpdate();
            }
            float alpha = _game.Ui.Opened == SheetKind.None ? 1f : 0f;
            float goal = (_game.Sim.Building.NextShopLevel == null ? 0f : 1f - _hideGoal) * alpha;
            _goalGroup.alpha = Mathf.MoveTowards(_goalGroup.alpha, goal, dt * 5f);
            _goalGroup.blocksRaycasts = _goalGroup.alpha > 0.6f;
            if (_goalReady) _goalGlow.color = new Color(1f, 1f, 1f, 0.55f + 0.45f * Mathf.Sin(_time * 5f));
            TickSides(dt, (1f - _hideGoal) * alpha);
            TickEvent(dt, (1f - _hideGoal) * alpha);
        }

        private void TickSides(float dt, float alpha)
        {
            CanvasGroup left = Ui.Group(_left), right = Ui.Group(_side);
            left.alpha = right.alpha = Mathf.MoveTowards(right.alpha, alpha, dt * 5f);
            left.blocksRaycasts = right.blocksRaycasts = right.alpha > 0.6f;
            if (right.alpha <= 0f) return;
            for (int i = 0; i < _leftSides.Length; i++) _leftSides[i].Tick(dt, _time);
            for (int i = 0; i < _rightSides.Length; i++) _rightSides[i].Tick(dt, _time);
        }

        /// <summary>Полоса идущего события: что происходит и сколько осталось.</summary>
        private void TickEvent(float dt, float alpha)
        {
            ShopEvent e = _sim.Events.Active.Count > 0 ? _sim.Events.Active[0] : null;
            _eventShow = Mathf.MoveTowards(_eventShow, e != null && alpha > 0.5f ? 1f : 0f, dt * 4f);
            Ui.Show(_event, _eventShow > 0f);
            if (_eventShow <= 0f || e == null) return;
            _event.transform.localScale = Vector3.one * Mathf.Max(0.001f, Tween.Evaluate(Ease.OutBack, _eventShow));
            if (_shownEvent != e.Id)
            {
                _shownEvent = e.Id;
                _eventIcon.Icon = Art.Event(e.Id);
                _eventName.Text = L.Get(e.Def.NameKey);
                Color32 c = UiTheme.Parse(e.Def.color);
                ShapeStyle s = UiTheme.Radius(UiTheme.Pill(), 34f);
                s.line = c;
                s.shadow = new Color32(c.r, c.g, c.b, 90);
                s.shadowBlur = 20f;
                _event.Shape.Style = s;
                _eventBar.Paint(Color32.Lerp(c, UiTheme.White, 0.45f), c);
                _shownTime = -1;
            }
            _eventIcon.transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(_time * 4f));
            _eventBar.Value = e.Left01;
            int left = Mathf.CeilToInt(e.TimeLeft), key = left * 1000 + e.Score;
            if (key == _shownTime) return;
            _shownTime = key;
            bool riot = e.Id == EventManager.Riot;
            _eventTime.Text = NumberFormatter.Time(left) + (e.Goal > 0 ? "  ·  " + e.Score + "/" + e.Goal : riot ? "  ·  " + L.Get("ui.events.repair") : "");
        }

        private int _shownTime = -1;

        private void TickCounters(float dt)
        {
            // Счётчик монет «докручивается» до нового значения.
            BigNumber coins = _sim.Wallet.Coins;
            double target = coins.ToDouble();
            if (!_rollReady) { _rolling = target; _rollReady = true; _shownCoins = BigNumber.FromDouble(-1d); }
            if (_rolling != target)
            {
                double step = (target - _rolling) * (1f - Mathf.Exp(-dt * 11f));
                _rolling = Math.Abs(target - _rolling) < Math.Max(0.6, Math.Abs(target) * 0.0004) ? target : _rolling + step;
            }
            BigNumber show = BigNumber.FromDouble(Math.Floor(_rolling + 0.5));
            if (show != _shownCoins)
            {
                _shownCoins = show;
                _coins.Text = L.Num(show);
            }
            long crystals = _sim.Wallet.Crystals;
            if (crystals != _shownCrystals)
            {
                _shownCrystals = crystals;
                _crystals.Text = L.Num(crystals);
            }
            _xp.Value = _sim.Experience.Progress01;
            if (_shownLevel != _sim.Experience.Level)
            {
                _shownLevel = _sim.Experience.Level;
                _level.Text = _shownLevel.ToString();
                _rank.Text = L.Get(_sim.Experience.Rank.NameKey);
                _rank.Solid(UiTheme.Parse(_sim.Experience.Rank.color));
            }
        }

        private void TickCombo(float dt)
        {
            ComboSystem combo = _sim.Combo;
            bool visible = combo.Actions >= 2 && _game.Ui.Opened == SheetKind.None;
            _comboShow = Mathf.MoveTowards(_comboShow, visible ? 1f : 0f, dt * 6f);
            _comboGroup.alpha = _comboShow;
            _comboBar.Value = combo.Window01;
            if (combo.Actions != _shownActions)
            {
                _shownActions = combo.Actions;
                _comboCount.Text = L.Get("ui.combo", combo.Actions);
            }
            if (combo.Multiplier != _shownMultiplier)
            {
                _shownMultiplier = combo.Multiplier;
                _multiplier.Text = NumberFormatter.Multiplier(combo.Multiplier);
            }
            _turboGlow.Tick(dt, combo.TurboActive);
            TickTurbo(combo);
            float alpha = _game.Ui.Opened == SheetKind.None ? 1f : 0f;
            CanvasGroup action = Ui.Group(_action);
            action.alpha = Mathf.MoveTowards(action.alpha, alpha * (1f - _hideAction), dt * 6f);
            action.blocksRaycasts = action.alpha > 0.5f;

            _scan.Tick(dt);
            TickAction(dt);
            CheckoutStation station = _sim.Checkouts.Focus;
            _scanRing.Value = station != null && station.Current != null ? station.Progress : 0f;
            int queue = _sim.Checkouts.Waiting;
            if (queue == _shownQueue) return;
            _shownQueue = queue;
            Ui.Show(_queueBadge, queue > 0);
            _queueText.Text = queue.ToString();
            _queueBadge.Style = UiTheme.Badge(queue >= 4 ? UiTheme.Red : UiTheme.Violet);
        }

        /// <summary>Кнопка TURBO: кольцо заполняется серией сканирований, а во время ускорения отсчитывает секунды.</summary>
        private void TickTurbo(ComboSystem combo)
        {
            Ui.Show(_turbo.Ring, true);
            if (combo.TurboActive)
            {
                _turbo.Ring.Value = combo.TurboLength > 0f ? combo.TurboLeft / combo.TurboLength : 0f;
                int left = Mathf.CeilToInt(combo.TurboLeft);
                if (left != _shownTurbo)
                {
                    _shownTurbo = left;
                    _turbo.Text.Text = left.ToString();
                    _turbo.Text.Size = 36f;
                    _turbo.Icon.Grey = 0f;
                }
                _turbo.Icon.transform.localScale = Vector3.one * (1.08f + 0.10f * Mathf.Sin(_time * 14f));
                return;
            }
            _turbo.Ring.Value = combo.Charge01;
            if (_shownTurbo != 0)
            {
                _shownTurbo = 0;
                _turbo.Text.Text = "TURBO";
                _turbo.Text.Size = 25f;
                _turbo.Icon.transform.localScale = Vector3.one;
            }
            _turbo.Icon.Grey = 0.55f * (1f - combo.Charge01);
        }

        private void TickTabs(float dt)
        {
            SheetKind opened = _game.Ui.Opened;
            for (int i = 0; i < _tabs.Length; i++)
            {
                Tab tab = _tabs[i];
                float want = opened == Tabs[i] ? 1f : 0f;
                if (tab.Lift != want || _time < 0.2f)
                {
                    tab.Lift = Mathf.MoveTowards(tab.Lift, want, dt * 7f);
                    float k = Tween.Evaluate(Ease.OutBack, tab.Lift);
                    tab.Glow.color = new Color(1f, 1f, 1f, tab.Lift);
                    ((RectTransform)tab.Icon.transform).anchoredPosition = new Vector2(0f, 20f + 14f * k);
                    tab.Icon.transform.localScale = Vector3.one * (1f + 0.14f * k);
                }
                if (tab.Dot.gameObject.activeSelf) tab.Dot.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(_time * 5f + i));
            }
        }

        /// <summary>Редкое обновление: доход, цель, подсказки на вкладках и кнопках.</summary>
        private void SlowUpdate()
        {
            BigNumber rate = _sim.Economy.ProfitPerSecond;
            _rate.Text = rate.IsPositive ? "+" + NumberFormatter.PerSecond(rate) + L.Get("ui.per_second") : "";
            Ui.Show(_home, _game.Camera.IsAway && _game.Ui.Opened == SheetKind.None && _sim.Events.Giant == null);
            Ui.Show(_crown, _sim.Vip.IsActive);
            Ui.Show(_double, _sim.Purchases.Has("double_money"));
            PaintFrame();
            PaintNetwork();

            ShopLevelDefinition next = _sim.Building.NextShopLevel;
            if (next != null)
            {
                BigNumber cost = BigNumber.FromDouble(next.cost);
                bool ready = _sim.Wallet.CanAfford(cost);
                if (_goalLevel != next.level)
                {
                    // Цель показывает не просто номер уровня, а то, что он откроет.
                    _goalLevel = next.level;
                    List<Unlocks.Item> items = Unlocks.At(_sim, next.level);
                    _goalIcon.Icon = items.Count > 0 ? items[0].Icon : "shop";
                    _goalName = items.Count > 0 ? items[0].Name : "";
                }
                _goalTitle.Text = ready ? L.Get("ui.goal_ready", next.level) : _goalName.Length > 0 ? L.Get("ui.goal_next", next.level, _goalName) : L.Get("ui.goal", next.level);
                _goalBar.Value = (float)Math.Min(1d, _sim.Wallet.Coins.ToDouble() / next.cost);
                _goalCost.Text = "<coin> " + L.Num(cost);
                if (ready != _goalReady)
                {
                    _goalReady = ready;
                    if (ready) Tween.Punch(_goalIcon.transform, 0.25f, 0.6f);
                }
                if (!ready) _goalGlow.color = new Color(1f, 1f, 1f, 0f);
            }
            bool calm = _sim.Tutorial.IsActive;
            int level = _sim.Building.ShopLevel;
            _goodsRing.Value = _sim.Inventory.Capacity > 0 ? _sim.Inventory.StoredTotal / (float)_sim.Inventory.Capacity : 0f;
            Ui.Show(_goodsDot, !calm && StockProblems() > 0);

            SetDot(0, level >= 3 && _sim.HouseAds.CanShow ? 1 : 0, UiTheme.Green, "!");
            SetDot(1, AffordableUpgrades(), UiTheme.Green, null);
            SetDot(2, StaffOffers(), UiTheme.Green, null);
            SetDot(3, BuildOffers(), UiTheme.Green, null);
            SetDot(4, WorldOffers(), UiTheme.Gold, "!");

            // Кнопки по бокам открываются постепенно.
            _quests.Wanted = !calm;
            _gift.Wanted = !calm;
            _medals.Wanted = !calm && level >= 2;
            _events.Wanted = !calm && (level >= 3 || _sim.Events.Active.Count > 0);
            _album.Wanted = !calm;
            _turbo.Wanted = !calm;
            _bonus.Wanted = !calm && level >= 3;
            _photo.Wanted = !calm;
            Arrange(_leftSides);
            Arrange(_rightSides);
            _quests.SetDot(_sim.Quests.Ready, null, UiTheme.Green);
            _medals.SetDot(_sim.Achievements.Ready, null, UiTheme.Green);
            _gift.SetDot(_sim.Daily.CanClaim ? 1 : 0, "!", UiTheme.Green);
            _events.SetDot(_sim.Seasons.Ready, null, UiTheme.Green);
            // Великан в магазине — лучший повод для снимка.
            _photo.SetDot(_game.World.Events.Giant.Active ? 1 : 0, "!", UiTheme.Gold);
            Ui.Show(_avatarDot, !calm && _sim.LevelRoad.Ready > 0);
            SeasonDefinition season = _sim.Seasons.Current;
            _events.Icon.Icon = season != null ? Art.Season(season.id) : "party";
        }

        private void Arrange(Side[] sides)
        {
            int n = 0;
            for (int i = 0; i < sides.Length; i++) if (sides[i].Wanted) sides[i].Slot(n++);
            if (sides == _rightSides) _home.Place(Ui.TopRight, -8f, -8f - n * 112f, 98f, 98f);
        }

        /// <summary>Рамка профиля: выбранное оформление; у VIP — золотая.</summary>
        private void PaintFrame()
        {
            CosmeticDefinition frame = _sim.Cosmetics.Selected(CosmeticKind.Frame);
            string id = frame != null ? frame.id : "";
            if (id == _frame) return;
            _frame = id;
            _face.Style = Art.Frame(_sim, 104f);
        }

        private void PaintNetwork()
        {
            ConnectionState state = _sim.Network.State;
            if (state == _netState) return;
            _netState = state;
            _net.Style = UiTheme.Badge(state == ConnectionState.Online ? UiTheme.GreenDark : state == ConnectionState.Offline ? UiTheme.Hex(0x7A6CA8) : UiTheme.Gold);
        }

        private void SetDot(int tab, int count, Color32 color, string text)
        {
            bool visible = count > 0 && _hidden < 0.5f && !_sim.Tutorial.IsActive;
            Ui.Show(_tabs[tab].Dot, visible);
            if (!visible) return;
            _tabs[tab].Dot.Style = UiTheme.Badge(color);
            _tabs[tab].DotText.Text = text ?? count.ToString();
        }

        private int StockProblems()
        {
            int n = 0;
            foreach (ShelfState s in _sim.Building.Shelves)
                if (s.Built && s.Product != null && s.Product.Stored == 0 && _sim.Inventory.IncomingOf(s.Product) == 0 && s.Stock <= s.Capacity / 3) n++;
            return n;
        }

        private int AffordableUpgrades()
        {
            int n = 0;
            foreach (UpgradeDefinition def in _sim.Database.upgrades)
                if (_sim.Upgrades.IsUnlocked(def))
                {
                    UpgradeQuote q = _sim.Upgrades.Quote(def, BuyMode.One);
                    if (q.Affordable && !q.MaxedOut) n++;
                }
            for (int i = 0; i < _sim.Building.Shelves.Count; i++)
            {
                ShelfState s = _sim.Building.Shelves[i];
                if (!s.Built || s.Product == null || ShownBefore(i)) continue;
                UpgradeQuote q = _sim.Building.QuoteShelf(s, BuyMode.One);
                if (q.Affordable && !q.MaxedOut) n++;
            }
            return n;
        }

        /// <summary>Уровень принадлежит товару, поэтому две полки с одним товаром считаются один раз.</summary>
        private bool ShownBefore(int index)
        {
            for (int i = 0; i < index; i++)
                if (_sim.Building.Shelves[i].Built && _sim.Building.Shelves[i].Product == _sim.Building.Shelves[index].Product) return true;
            return false;
        }

        private int StaffOffers()
        {
            int n = 0;
            foreach (EmployeeState e in _sim.Employees.All)
            {
                if (!e.Hired) { if (_sim.Employees.CheckHire(e) == BuyResult.Ok) n++; continue; }
                UpgradeQuote q = _sim.Employees.Quote(e, BuyMode.One);
                if (q.Affordable && !q.MaxedOut) n++;
            }
            return n;
        }

        private int BuildOffers()
        {
            int n = _sim.Building.CheckShopUpgrade() == BuyResult.Ok ? 1 : 0;
            foreach (ShelfState s in _sim.Building.Shelves) if (!s.Built && _sim.Building.CheckShelfSlot(s) == BuyResult.Ok) n++;
            foreach (CheckoutStation c in _sim.Checkouts.All) if (!c.Built && _sim.Checkouts.CheckBuy(c) == BuyResult.Ok) n++;
            return n;
        }

        /// <summary>Открылся новый мир или пришло время последнего задания нынешнего.</summary>
        private int WorldOffers()
        {
            return (_sim.Worlds.NextUnvisited != null ? 1 : 0) + (_sim.Worlds.FinaleReady ? 1 : 0);
        }
    }

    /// <summary>Кнопка кассы: срабатывает в момент касания и повторяется при удержании.</summary>
    public sealed class ScanButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        private GameManager _game;
        private UiShape _shape;
        private bool _down;
        private float _repeat, _press, _punch;

        public RectTransform Content { get; private set; }

        public static ScanButton Create(Transform parent, ShapeStyle style, GameManager game)
        {
            UiShape shape = Ui.Panel("Scan", parent, style, true);
            var b = shape.gameObject.AddComponent<ScanButton>();
            b._game = game;
            b._shape = shape;
            b.Content = Ui.Node("Content", shape.transform).Stretch(0f, 0f, 0f, style.edgeHeight);
            return b;
        }

        public void OnPointerDown(PointerEventData e)
        {
            _down = true;
            _repeat = 0.35f;
            _game.TapAction();
        }

        public void OnPointerUp(PointerEventData e) { _down = false; }
        public void OnPointerExit(PointerEventData e) { _down = false; }

        private void OnDisable() { _down = false; }

        public void Pulse() { _punch = 1f; }

        /// <summary>Сменить цвет: зелёная кнопка сканирует, синяя пополняет полку, золотая зовёт покупателей.</summary>
        public void Paint(ShapeStyle style) { _shape.Style = style; }

        public void Tick(float dt)
        {
            if (_down)
            {
                _repeat -= dt;
                if (_repeat <= 0f)
                {
                    _repeat = 1f / _game.Sim.Config.clicker.holdTapsPerSecond;
                    _game.TapAction();
                }
            }
            float press = Mathf.MoveTowards(_press, _down ? 1f : 0f, dt * (_down ? 18f : 9f));
            _punch = Mathf.Max(0f, _punch - dt * 5f);
            _press = press;
            _shape.Pressed = press;
            float edge = _shape.Style.edgeHeight;
            Content.offsetMin = new Vector2(0f, edge * (1f - press));
            Content.offsetMax = new Vector2(0f, -edge * press * 0.6f);
            float k = 1f - 0.035f * press + 0.05f * Mathf.Sin(_punch * Mathf.PI);
            transform.localScale = new Vector3(k, k, 1f);
        }
    }

    /// <summary>Золотое сияние по краям экрана, пока работает TURBO.</summary>
    public sealed class TurboGlow
    {
        private readonly UiLayer _layer;
        private readonly RectTransform _root;
        private readonly CanvasGroup _group;
        private readonly RectTransform[] _edges = new RectTransform[4];
        private float _power, _time;

        public TurboGlow(UiLayer layer)
        {
            _layer = layer;
            _root = Ui.Node("TurboGlow", layer.Full).Stretch();
            _root.SetAsFirstSibling();
            _group = Ui.Group(_root);
            _group.blocksRaycasts = false;
            for (int i = 0; i < _edges.Length; i++)
            {
                UiShape edge = Ui.Panel("Edge" + i, _root, new ShapeStyle { top = UiTheme.Hex(0xFFB020, 0), bottom = UiTheme.Hex(0xFFC22E, 205) });
                _edges[i] = edge.rectTransform;
                edge.Place(new Vector2(i == 1 ? 1f : i == 3 ? 0f : 0.5f, i == 0 ? 0f : i == 2 ? 1f : 0.5f), Ui.Bottom, 0f, 0f, 10f, 10f);
                edge.transform.localRotation = Quaternion.Euler(0f, 0f, 90f * i);
            }
            Ui.Show(_root, false);
        }

        public void Tick(float dt, bool on)
        {
            _power = Mathf.MoveTowards(_power, on ? 1f : 0f, dt * 2f);
            if (_power <= 0f)
            {
                if (_root.gameObject.activeSelf) Ui.Show(_root, false);
                return;
            }
            if (!_root.gameObject.activeSelf) Ui.Show(_root, true);
            _time += dt;
            _group.alpha = _power * (0.78f + 0.22f * Mathf.Sin(_time * 7f));
            Vector2 size = _layer.Size;
            for (int i = 0; i < _edges.Length; i++) _edges[i].sizeDelta = i % 2 == 0 ? new Vector2(size.x, 210f) : new Vector2(size.y, 130f);
        }
    }
}
