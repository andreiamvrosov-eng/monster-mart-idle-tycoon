using System;
using MonsterMart.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MonsterMart.Game
{
    /// <summary>Главный экран: счётчики сверху, цель слева, вкладки снизу, кнопка сканирования, комбо и TURBO.</summary>
    public sealed class HudView
    {
        public const float NavHeight = 168f;
        private static readonly SheetKind[] Tabs = { SheetKind.Goods, SheetKind.Upgrades, SheetKind.Staff, SheetKind.Build };
        private static readonly string[] TabIcons = { "box", "arrow", "employee_octavia", "hammer" };
        private static readonly string[] TabKeys = { "ui.tab.goods", "ui.tab.upgrades", "ui.tab.staff", "ui.tab.build" };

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

        private readonly GameManager _game;
        private readonly GameSimulation _sim;
        private readonly RectTransform _top, _bottom, _side;
        private readonly GameText _level, _rank, _coins, _rate, _crystals, _goalTitle, _goalCost, _multiplier, _comboCount, _turboText, _queueText, _scanText;
        private readonly UiBar _xp, _goalBar, _comboBar, _turboBar;
        private readonly UiIcon _coinIcon, _crystalIcon, _goalIcon, _scanIcon;
        private readonly UiShape _goalGlow, _comboPanel, _queueBadge, _turboPanel;
        private readonly UiButton _goal, _home;
        private readonly CanvasGroup _comboGroup, _goalGroup;
        private readonly TurboGlow _turboGlow;
        private readonly Tab[] _tabs = new Tab[4];
        private readonly ScanButton _scan;
        private readonly UiRing _scanRing;

        private BigNumber _shownCoins = BigNumber.Zero;
        private double _rolling;
        private bool _rollReady;
        private float _slow, _comboShow, _time, _hidden, _hideGoal, _hideAction;
        private long _shownCrystals = -1;
        private int _shownLevel = -1, _shownQueue = -1, _shownActions = -1, _shownTurbo = -1;
        private double _shownMultiplier = -1;
        private bool _goalReady;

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
            UiShape face = Ui.Panel("Face", avatar.Content, UiTheme.Round(UiTheme.ButtonViolet(), 104f));
            face.Place(Ui.Left, 6f, 0f, 104f, 104f);
            Ui.Icon("Logo", face.transform, "logo").Place(Ui.Centre, 0f, 6f, 92f, 92f);
            UiShape levelBadge = Ui.Panel("Level", avatar.Content, UiTheme.Badge(UiTheme.Violet));
            levelBadge.Place(Ui.BottomLeft, Ui.Centre, 92f, 18f, 58f, 42f);
            _level = Ui.Title("Text", levelBadge.transform, "1", 28f, UiTheme.White).Stretch();
            _rank = Ui.Label("Rank", avatar.Content, "", 27f, UiTheme.White, TextAnchor.LowerLeft);
            _rank.Place(Ui.Left, new Vector2(0f, 0f), 124f, 4f, 186f, 36f);
            _rank.Shrink = true;
            _xp = Ui.Bar("Xp", avatar.Content).Place(Ui.Left, new Vector2(0f, 1f), 124f, -4f, 180f, 22f);
            _xp.Paint(UiTheme.Hex(0xC9A7FF), UiTheme.Neon);

            UiShape coinPill = Ui.Panel("Coins", _top, UiTheme.Pill()).Place(Ui.TopLeft, 366f, -26f, 316f, 76f);
            _coinIcon = Ui.Icon("Icon", coinPill.transform, "coin").Place(Ui.Left, Ui.Centre, 38f, 2f, 88f, 88f);
            _coins = Ui.Title("Value", coinPill.transform, "0", 44f, UiTheme.Hex(0xFFF1B8), TextAnchor.MiddleLeft).Stretch(88f, 0f, 14f, 4f);
            _coins.Gradient(UiTheme.Hex(0xFFFFFF), UiTheme.Gold);
            _coins.Shrink = true;
            _rate = Ui.Title("Rate", coinPill.transform, "", 25f, UiTheme.Green, TextAnchor.MiddleLeft);
            _rate.Place(Ui.BottomLeft, new Vector2(0f, 1f), 88f, -3f, 230f, 32f);

            UiShape crystalPill = Ui.Panel("Crystals", _top, UiTheme.Pill()).Place(Ui.TopLeft, 706f, -26f, 226f, 76f);
            _crystalIcon = Ui.Icon("Icon", crystalPill.transform, "crystal").Place(Ui.Left, Ui.Centre, 36f, 2f, 84f, 84f);
            _crystals = Ui.Title("Value", crystalPill.transform, "0", 42f, UiTheme.White, TextAnchor.MiddleLeft).Stretch(80f, 0f, 12f, 4f);
            _crystals.Gradient(UiTheme.White, UiTheme.Hex(0xD9B8FF));
            _crystals.Shrink = true;

            Ui.IconButton("Settings", _top, UiTheme.Round(UiTheme.ButtonViolet(), 100f), "gear", 58f, () => _game.Ui.Settings.Open()).Place(Ui.TopRight, -18f, -18f, 100f, 100f);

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

            // Кнопки справа ----------------------------------------------------------------
            _side = Ui.Node("Side", layer.Safe).Place(Ui.TopRight, -18f, -168f, 92f, 320f);
            Ui.IconButton("Photo", _side, UiTheme.Round(UiTheme.ButtonViolet(), 88f), "camera", 50f, () => _game.Ui.SetPhotoMode(true)).Place(Ui.TopRight, -6f, 0f, 88f, 88f);
            _home = Ui.IconButton("Home", _side, UiTheme.Round(UiTheme.ButtonBlue(), 88f), "target", 50f, () => _game.Camera.GoHome());
            _home.Place(Ui.TopRight, -6f, -106f, 88f, 88f);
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

            // Комбо и TURBO ----------------------------------------------------------------
            RectTransform action = Ui.Node("Action", layer.Safe);
            action.anchorMin = Vector2.zero;
            action.anchorMax = new Vector2(1f, 0f);
            action.pivot = Ui.Bottom;
            action.offsetMin = new Vector2(0f, NavHeight);
            action.offsetMax = new Vector2(0f, NavHeight + 330f);

            _turboPanel = Ui.Panel("Turbo", action, UiTheme.Pill()).Place(Ui.BottomLeft, 22f, 26f, 470f, 62f);
            _turboBar = Ui.Bar("Bar", _turboPanel.transform).Stretch(56f, 10f, 12f, 10f);
            _turboBar.Paint(UiTheme.Hex(0xFFE88A), UiTheme.GoldDark);
            Ui.Icon("Bolt", _turboPanel.transform, "bolt").Place(Ui.Left, Ui.Centre, 34f, 2f, 86f, 86f);
            _turboText = Ui.Title("Text", _turboBar.transform, "TURBO", 27f, UiTheme.White).Stretch();

            _comboPanel = Ui.Panel("Combo", action, UiTheme.Radius(UiTheme.Pill(), 30f)).Place(Ui.BottomLeft, 22f, 104f, 300f, 92f);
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
            _scan = ScanButton.Create(action, UiTheme.Round(UiTheme.ButtonGreen(), 236f), game);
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
            _sim.Combo.TurboStarted += () => _turboBar.Stripes = true;
            _sim.Combo.TurboEnded += () => _turboBar.Stripes = false;
            Relocalize();
        }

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
            rt.anchorMin = new Vector2(i / 4f, 0f);
            rt.anchorMax = new Vector2((i + 1) / 4f, 1f);
            rt.pivot = Ui.Bottom;
            rt.offsetMin = new Vector2(8f, 0f);
            rt.offsetMax = new Vector2(-8f, -18f);
            tab.Button.Content.Stretch();
            tab.Glow = Ui.Panel("Glow", tab.Button.Content, new ShapeStyle { top = UiTheme.Hex(0xA47BFF, 235), bottom = UiTheme.Hex(0x6A38DA, 235), line = UiTheme.Hex(0xD9C4FF, 255), radius = 32f, border = 4f, shadow = UiTheme.Hex(0xA855F7, 150), shadowBlur = 26f, gloss = new Color32(255, 255, 255, 60) });
            tab.Glow.Stretch(4f, 6f, 4f, 10f);
            tab.Icon = Ui.Icon("Icon", tab.Button.Content, TabIcons[i]).Place(Ui.Centre, 0f, 20f, 100f, 100f);
            tab.Icon.Shadow = 0.06f;
            tab.Label = Ui.Title("Label", tab.Button.Content, "", 28f, UiTheme.White).Place(Ui.Bottom, 0f, 16f, 250f, 38f);
            tab.Label.Shrink = true;
            tab.Dot = Ui.Panel("Dot", tab.Button.Content, UiTheme.Badge(UiTheme.Green)).Place(Ui.Centre, 62f, 56f, 46f, 46f);
            tab.DotText = Ui.Title("Text", tab.Dot.transform, "", 28f, UiTheme.White).Stretch();
            Ui.Show(tab.Dot, false);
            return tab;
        }

        public Vector2 CoinTarget { get { return ScreenCentre(_coinIcon); } }
        public Vector2 CrystalTarget { get { return ScreenCentre(_crystalIcon); } }
        /// <summary>Свободное место над полосой комбо: сюда выводятся крупные надписи.</summary>
        public Vector2 ComboPoint { get { UiLayer l = _game.Ui.HudLayer; return new Vector2(l.Size.x * 0.36f, l.Safe.anchorMin.y * l.Size.y + NavHeight + 300f); } }
        public RectTransform ScanRect { get { return (RectTransform)_scan.transform; } }

        public RectTransform TabRect(SheetKind kind) { return (RectTransform)_tabs[Array.IndexOf(Tabs, kind)].Button.transform; }

        private static Vector2 ScreenCentre(Component c)
        {
            var rt = (RectTransform)c.transform;
            return rt.TransformPoint(rt.rect.center);
        }

        public void Relocalize()
        {
            for (int i = 0; i < Tabs.Length; i++) _tabs[i].Label.Text = L.Get(TabKeys[i]);
            _scanText.Text = L.Get("ui.scan");
            _shownLevel = -1;
            _shownActions = -1;
            _shownTurbo = -1;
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
            Ui.Group(_side).alpha = goal;
            Ui.Group(_side).blocksRaycasts = goal > 0.5f;
            Ui.Group(_bottom).alpha = bottom;
            Ui.Group(_bottom).blocksRaycasts = bottom > 0.5f;
        }

        public void SetScanVisible(bool visible)
        {
            if (_scan.gameObject.activeSelf == visible) return;
            _scan.gameObject.SetActive(visible);
            Ui.Show(_turboPanel, visible);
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
        }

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
            if (combo.TurboActive)
            {
                _turboBar.Value = combo.TurboLength > 0f ? combo.TurboLeft / combo.TurboLength : 0f;
                int left = Mathf.CeilToInt(combo.TurboLeft);
                if (left != _shownTurbo)
                {
                    _shownTurbo = left;
                    _turboText.Text = L.Get("ui.turbo_on", left);
                }
                _turboPanel.transform.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(_time * 14f));
            }
            else
            {
                _turboBar.Value = combo.Charge01;
                if (_shownTurbo != 0)
                {
                    _shownTurbo = 0;
                    _turboText.Text = "TURBO";
                }
                if (_turboPanel.transform.localScale != Vector3.one) _turboPanel.transform.localScale = Vector3.one;
            }
            float alpha = _game.Ui.Opened == SheetKind.None ? 1f : 0f;
            CanvasGroup action = Ui.Group(_scan.transform.parent);
            action.alpha = Mathf.MoveTowards(action.alpha, alpha * (1f - _hideAction), dt * 6f);
            action.blocksRaycasts = action.alpha > 0.5f;

            _scan.Tick(dt);
            _scanRing.Value = _sim.Checkout.Current != null ? _sim.Checkout.Progress : 0f;
            int queue = _sim.Checkout.Queue.Count;
            if (queue == _shownQueue) return;
            _shownQueue = queue;
            Ui.Show(_queueBadge, queue > 0);
            _queueText.Text = queue.ToString();
            _queueBadge.Style = UiTheme.Badge(queue >= 4 ? UiTheme.Red : UiTheme.Violet);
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

        /// <summary>Редкое обновление: доход, цель, подсказки на вкладках.</summary>
        private void SlowUpdate()
        {
            BigNumber rate = _sim.Economy.ProfitPerSecond;
            _rate.Text = rate.IsPositive ? "+" + NumberFormatter.PerSecond(rate) + L.Get("ui.per_second") : "";
            Ui.Show(_home, _game.Camera.IsAway && _game.Ui.Opened == SheetKind.None);

            ShopLevelDefinition next = _sim.Building.NextShopLevel;
            if (next != null)
            {
                BigNumber cost = BigNumber.FromDouble(next.cost);
                bool ready = _sim.Wallet.CanAfford(cost);
                _goalTitle.Text = L.Get(ready ? "ui.goal_ready" : "ui.goal", next.level);
                _goalBar.Value = (float)Math.Min(1d, _sim.Wallet.Coins.ToDouble() / next.cost);
                _goalCost.Text = "<coin> " + L.Num(cost);
                if (ready != _goalReady)
                {
                    _goalReady = ready;
                    if (ready) Tween.Punch(_goalIcon.transform, 0.25f, 0.6f);
                }
                if (!ready) _goalGlow.color = new Color(1f, 1f, 1f, 0f);
            }

            SetDot(0, StockProblems(), UiTheme.Red, "!");
            SetDot(1, AffordableUpgrades(), UiTheme.Green, null);
            SetDot(2, StaffOffers(), UiTheme.Green, null);
            SetDot(3, BuildOffers(), UiTheme.Green, null);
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
            return n;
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
            _game.TapRegister(null);
        }

        public void OnPointerUp(PointerEventData e) { _down = false; }
        public void OnPointerExit(PointerEventData e) { _down = false; }

        private void OnDisable() { _down = false; }

        public void Pulse() { _punch = 1f; }

        public void Tick(float dt)
        {
            if (_down)
            {
                _repeat -= dt;
                if (_repeat <= 0f)
                {
                    _repeat = 1f / _game.Sim.Config.clicker.holdTapsPerSecond;
                    _game.TapRegister(null);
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
