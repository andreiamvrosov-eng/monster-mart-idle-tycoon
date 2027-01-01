using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Окно поверх игры: затемнение, заголовок-лента, крестик. Закрывается касанием фона и кнопкой «Назад».</summary>
    public abstract class Modal
    {
        protected readonly GameManager Game;
        protected readonly RectTransform Window, Behind;
        protected readonly GameText TitleText;
        private readonly UiLayer _layer;
        private readonly RectTransform _root;
        private readonly CanvasGroup _group;
        private readonly UiShape _ribbon;
        private readonly float _width, _height;
        private float _shownAt;

        protected Modal(GameManager game, UiLayer layer, string name, float width, float height, bool cross)
        {
            Game = game;
            _layer = layer;
            _width = width;
            _height = height;
            _root = Ui.Node(name, layer.Safe).Stretch();
            _group = Ui.Group(_root);
            UiShape dim = Ui.Panel("Dim", _root, UiTheme.Flat(UiTheme.Hex(0x0A0418, 200), 0f), true).Stretch(-400f, -400f, -400f, -400f);
            // Окно может появиться посреди быстрых нажатий: первые мгновения случайные касания фона его не закрывают.
            dim.gameObject.AddComponent<UiClick>().Clicked = () => { if (cross && Time.unscaledTime - _shownAt > 0.8f) Close(); };
            Behind = Ui.Node("Behind", _root).Place(Ui.Centre, 0f, 0f, 10f, 10f);
            UiShape window = Ui.Panel("Window", _root, UiTheme.Panel(56f), true);
            Window = window.rectTransform;
            Window.Place(Ui.Centre, 0f, 0f, width, height);
            ShapeStyle ribbon = UiTheme.ButtonViolet();
            ribbon.radius = 40f;
            ribbon.line = UiTheme.Hex(0xD9C4FF);
            _ribbon = Ui.Panel("Ribbon", Window, ribbon).Place(Ui.Top, Ui.Centre, 0f, 0f, 520f, 100f);
            TitleText = Ui.Title("Title", _ribbon.transform, "", 46f, UiTheme.White).Stretch(30f, 0f, 30f, 10f);
            TitleText.Shrink = true;
            if (cross) Ui.IconButton("Close", Window, UiTheme.Round(UiTheme.ButtonRed(), 90f), "close", 44f, Close).Place(Ui.TopRight, Ui.Centre, -30f, -26f, 90f, 90f);
            Ui.Show(_root, false);
        }

        public bool Visible { get { return _root.gameObject.activeSelf; } }

        /// <summary>Окно открыто и не закрывается прямо сейчас.</summary>
        public bool Active { get { return Visible && _group.blocksRaycasts; } }

        /// <summary>Чем больше число, тем выше окно лежит в стопке.</summary>
        public int Order { get { return _root.GetSiblingIndex(); } }

        protected void SetTitle(string text)
        {
            TitleText.Text = text;
            float w = Mathf.Clamp(TitleText.MeasureWidth() + 110f, 360f, Window.rect.width - 180f);
            _ribbon.rectTransform.sizeDelta = new Vector2(w, 100f);
        }

        /// <summary>Высота окна меняется вместе с содержимым.</summary>
        protected void SetHeight(float height)
        {
            Rect safe = _layer.Safe.rect;
            Window.sizeDelta = new Vector2(Mathf.Min(_width, safe.width - 44f), Mathf.Min(height, safe.height - 150f));
        }

        protected void Appear()
        {
            SetHeight(_height);
            _shownAt = Time.unscaledTime;
            Ui.Show(_root, true);
            _root.SetAsLastSibling();
            _group.blocksRaycasts = true;
            Relocalize();
            AudioManager.Play("panel_open", 0.8f);
            Tween.Run(_root, 4, 0.32f, Ease.Linear, k =>
            {
                _group.alpha = Mathf.Clamp01(k * 2.5f);
                Window.localScale = Vector3.one * Mathf.LerpUnclamped(0.72f, 1f, Tween.Evaluate(Ease.OutBack, k));
            });
        }

        public virtual void Close()
        {
            if (!Visible || !_group.blocksRaycasts) return;
            _group.blocksRaycasts = false;
            AudioManager.Play("panel_close", 0.7f);
            Tween.Run(_root, 4, 0.18f, Ease.Linear, k =>
            {
                _group.alpha = 1f - k;
                Window.localScale = Vector3.one * (1f - 0.12f * k);
            }).Then(() =>
            {
                Ui.Show(_root, false);
                OnClosed();
            });
        }

        protected virtual void OnClosed() { }
        public virtual void Relocalize() { }
        public virtual void Tick(float dt) { }
    }

    /// <summary>Вопрос с двумя ответами. Опасное действие можно включить только после паузы.</summary>
    public sealed class ConfirmModal : Modal
    {
        private readonly UiIcon _icon;
        private readonly GameText _text;
        private readonly UiButton _yes, _no;
        private Action _confirmed;
        private string _title = "", _message = "", _yesText = "", _iconName = "info";
        private float _wait;
        private bool _danger, _single;

        public ConfirmModal(GameManager game, UiLayer layer) : base(game, layer, "Confirm", 860f, 700f, true)
        {
            _icon = Ui.Icon("Icon", Window, "").Place(Ui.Top, 0f, -70f, 150f, 150f);
            _text = Ui.Label("Text", Window, "", 34f, UiTheme.White, TextAnchor.MiddleCenter).Stretch(50f, 230f, 50f, 180f);
            _text.Wrap = true;
            _text.Shrink = true;
            _no = Ui.TextButton("No", Window, UiTheme.ButtonViolet(), "", 38f, Close).Place(Ui.BottomLeft, 40f, 36f, 370f, 122f);
            _yes = Ui.TextButton("Yes", Window, UiTheme.ButtonGreen(), "", 38f, () =>
            {
                if (_wait > 0f) { _yes.Refuse(); return; }
                Action action = _confirmed;
                _confirmed = null;
                Close();
                if (action != null) action();
            }).Place(Ui.BottomRight, -40f, 36f, 370f, 122f);
            _yes.Label.Shrink = _no.Label.Shrink = true;
        }

        public void Ask(string icon, string title, string message, string yes, bool danger, float wait, Action confirmed)
        {
            _iconName = icon;
            _title = title;
            _message = message;
            _yesText = yes;
            _danger = danger;
            _wait = wait;
            _confirmed = confirmed;
            _single = false;
            Appear();
        }

        /// <summary>Просто рассказать: одна кнопка, решать ничего не нужно.</summary>
        public void Tell(string icon, string title, string message)
        {
            Ask(icon, title, message, L.Get("ui.great"), false, 0f, null);
            _single = true;
            Relocalize();
        }

        public override void Relocalize()
        {
            SetTitle(_title);
            _icon.Icon = _iconName;
            _text.Text = _message;
            _no.Label.Text = L.Get("ui.cancel");
            Ui.Show(_no, !_single);
            _yes.Place(_single ? Ui.Bottom : Ui.BottomRight, _single ? 0f : -40f, 36f, 370f, 122f);
            Paint();
        }

        private void Paint()
        {
            bool ready = _wait <= 0f;
            _yes.Shape.Style = !ready ? UiTheme.ButtonGrey() : _danger ? UiTheme.ButtonRed() : UiTheme.ButtonGreen();
            _yes.Label.Text = ready ? _yesText : _yesText + " (" + Mathf.CeilToInt(_wait) + ")";
        }

        public override void Tick(float dt)
        {
            if (_wait <= 0f) return;
            int before = Mathf.CeilToInt(_wait);
            _wait -= dt;
            if (_wait <= 0f || Mathf.CeilToInt(_wait) != before) Paint();
        }
    }

    /// <summary>Праздничное окно: новый ранг, расширение магазина, подарок. Несколько событий показываются по очереди.</summary>
    public sealed class LevelUpModal : Modal
    {
        private const int Slots = 4;

        private sealed class Page
        {
            public string Icon, Title, Name, Text;
            public Color32 Color;
            public readonly List<string> Icons = new List<string>();
            public readonly List<string> Labels = new List<string>();
            public string Sound;
        }

        private readonly Queue<Page> _pages = new Queue<Page>();
        private readonly UiRays _rays, _rays2;
        private readonly UiIcon _icon;
        private readonly GameText _name, _text;
        private readonly UiShape[] _slots = new UiShape[Slots];
        private readonly UiIcon[] _slotIcons = new UiIcon[Slots];
        private readonly GameText[] _slotTexts = new GameText[Slots];
        private readonly UiButton _ok;
        private Page _page;
        private float _time, _pause;

        public LevelUpModal(GameManager game, UiLayer layer) : base(game, layer, "Celebration", 860f, 880f, true)
        {
            _rays = Rays(Behind, 1500f, 12);
            _rays2 = Rays(Behind, 1200f, 9);
            _icon = Ui.Icon("Icon", Window, "").Place(Ui.Top, Ui.Centre, 0f, -190f, 260f, 260f);
            _icon.Shadow = 0.05f;
            _name = Ui.Title("Name", Window, "", 62f, UiTheme.White).Row(40f, 326f, 40f, 78f);
            _name.Shrink = true;
            _text = Ui.Label("Text", Window, "", 32f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleCenter).Row(50f, 408f, 50f, 84f);
            _text.Wrap = true;
            _text.Shrink = true;
            for (int i = 0; i < Slots; i++)
            {
                _slots[i] = Ui.Panel("Reward" + i, Window, UiTheme.Slot(34f)).Place(Ui.Top, 0f, -500f, 188f, 200f);
                _slotIcons[i] = Ui.Icon("Icon", _slots[i].transform, "").Place(Ui.Top, 0f, -8f, 118f, 118f);
                _slotTexts[i] = Ui.Title("Text", _slots[i].transform, "", 27f, UiTheme.White).Place(Ui.Bottom, 0f, 8f, 180f, 66f);
                _slotTexts[i].Shrink = true;
                _slotTexts[i].Wrap = true;
                _slotTexts[i].LineSpacing = 1.02f;
            }
            _ok = Ui.TextButton("Ok", Window, UiTheme.ButtonGreen(), "", 46f, Close).Place(Ui.Bottom, 0f, 40f, 460f, 128f);
        }

        private static UiRays Rays(Transform parent, float size, int count)
        {
            RectTransform rt = Ui.Node("Rays", parent);
            rt.gameObject.AddComponent<CanvasRenderer>();
            var rays = rt.gameObject.AddComponent<UiRays>();
            rays.raycastTarget = false;
            rays.Count = count;
            return rays.Place(Ui.Centre, 0f, 180f, size, size);
        }

        public void ShowRank(RankDefinition rank, LevelReward reward)
        {
            var p = new Page { Icon = "trophy", Title = L.Get("ui.rank_title"), Name = L.Get(rank.NameKey), Text = L.Get("ui.rank_text", reward.Level), Color = UiTheme.Parse(rank.color), Sound = "levelup" };
            if (reward.Coins.IsPositive) Add(p, "coin", "+" + L.Num(reward.Coins));
            if (reward.Crystals > 0) Add(p, "crystal", "+" + reward.Crystals);
            Enqueue(p);
        }

        public void ShowShop(int level)
        {
            GameSimulation sim = Game.Sim;
            var p = new Page { Icon = "shop", Title = L.Get("ui.shop_title"), Name = L.Get(sim.Database.ShopTitleKey(level)), Text = L.Get("ui.shop_text", level), Color = UiTheme.Gold, Sound = "build" };
            foreach (ProductDefinition d in sim.Database.products) if (d.requiredShopLevel == level) Add(p, "product_" + d.id, L.Get(d.NameKey));
            foreach (CustomerDefinition d in sim.Database.customers) if (d.requiredShopLevel == level) Add(p, "customer_" + d.id, L.Get("ui.new_guest"));
            foreach (ShelfState s in sim.Building.Shelves) if (sim.Building.SlotOf(s).requiredShopLevel == level) Add(p, "shelf_1", L.Get("ui.new_place"));
            foreach (UpgradeDefinition d in sim.Database.upgrades)
                if (d.requiredShopLevel == level) { Add(p, d.id == "delivery" ? "drone" : d.id == "turbo" ? "bolt" : "arrow", L.Get("ui.new_upgrades")); break; }
            Enqueue(p);
        }

        public void ShowGift(int crystals)
        {
            var p = new Page { Icon = "gift", Title = L.Get("ui.gift_title"), Name = L.Get("ui.gift_name"), Text = L.Get("ui.gift_text"), Color = UiTheme.Green, Sound = "reward" };
            Add(p, "crystal", "+" + crystals);
            Enqueue(p);
        }

        private static void Add(Page p, string icon, string text)
        {
            if (p.Icons.Count >= Slots) return;
            p.Icons.Add(icon);
            p.Labels.Add(text);
        }

        private void Enqueue(Page p)
        {
            _pages.Enqueue(p);
            if (!Visible) Next();
        }

        private void Next()
        {
            if (_pages.Count == 0) return;
            _page = _pages.Dequeue();
            _time = 0f;
            _pause = 0.4f;
            Appear();
            AudioManager.Play(_page.Sound);
            Haptics.Heavy();
        }

        public override void Close()
        {
            // Случайное касание в первый миг не должно закрыть награду, которую игрок ещё не увидел.
            if (_pause > 0f) return;
            base.Close();
        }

        protected override void OnClosed() { Next(); }

        public override void Relocalize()
        {
            if (_page == null) return;
            SetTitle(_page.Title);
            _icon.Icon = _page.Icon;
            _name.Text = _page.Name;
            _name.Gradient(UiTheme.White, _page.Color);
            _text.Text = _page.Text;
            _ok.Label.Text = L.Get("ui.great");
            Color32 ray = _page.Color;
            _rays.color = new Color32(ray.r, ray.g, ray.b, 110);
            _rays2.color = new Color32(255, 255, 255, 60);
            int n = _page.Icons.Count;
            for (int i = 0; i < Slots; i++)
            {
                Ui.Show(_slots[i], i < n);
                if (i >= n) continue;
                _slotIcons[i].Icon = _page.Icons[i];
                _slotTexts[i].Text = _page.Labels[i];
                _slots[i].rectTransform.anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * 200f, -500f);
            }
        }

        public override void Tick(float dt)
        {
            _time += dt;
            _pause -= dt;
            _rays.transform.localRotation = Quaternion.Euler(0f, 0f, _time * 14f);
            _rays2.transform.localRotation = Quaternion.Euler(0f, 0f, -_time * 22f);
            float k = Mathf.Clamp01(_time * 2.2f);
            _icon.transform.localScale = Vector3.one * (Tween.Evaluate(Ease.OutElastic, k) * (1f + 0.03f * Mathf.Sin(_time * 3f)));
            for (int i = 0; i < Slots; i++)
                _slots[i].transform.localScale = Vector3.one * Mathf.Max(0.001f, Tween.Evaluate(Ease.OutBack, Mathf.Clamp01((_time - 0.25f - i * 0.1f) * 4f)));
        }
    }

    /// <summary>Профиль: уровень, ранг и статистика магазина.</summary>
    public sealed class ProfileModal : Modal
    {
        private const float RowHeight = 78f;
        private static readonly string[] Keys = { "ui.stat.time", "ui.stat.served", "ui.stat.sold", "ui.stat.earned", "ui.stat.receipt", "ui.stat.combo", "ui.stat.turbo", "ui.stat.lost" };
        private static readonly string[] Icons = { "clock", "users", "box", "coin", "document", "flame", "bolt", "sad" };

        private readonly GameText _level, _rank, _honour, _xpText, _next, _roadText, _rebirthText;
        private readonly UiShape _face;
        private readonly UiIcon _look, _crown;
        private readonly UiBar _xp;
        private readonly GameText[] _names = new GameText[Keys.Length], _values = new GameText[Keys.Length];
        private float _refresh;

        public ProfileModal(GameManager game, UiLayer layer) : base(game, layer, "ProfileWindow", 900f, 1160f, true)
        {
            _face = Ui.Panel("Face", Window, UiTheme.Round(UiTheme.ButtonViolet(), 220f)).Place(Ui.TopLeft, 44f, -84f, 220f, 220f);
            _look = Ui.Icon("Look", _face.transform, "logo").Place(Ui.Centre, 0f, 10f, 196f, 196f);
            _crown = Ui.Icon("Crown", _face.transform, "crown").Place(Ui.TopLeft, Ui.Centre, 40f, -14f, 110f, 110f);
            _crown.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            UiShape badge = Ui.Panel("Level", _face.transform, UiTheme.Badge(UiTheme.Violet)).Place(Ui.Bottom, Ui.Centre, 0f, 8f, 170f, 60f);
            _level = Ui.Title("Text", badge.transform, "", 34f, UiTheme.White).Stretch(6f, 0f, 6f, 0f);
            _level.Shrink = true;
            _rank = Ui.Title("Rank", Window, "", 52f, UiTheme.White, TextAnchor.MiddleLeft).Row(296f, 78f, 44f, 64f);
            _rank.Shrink = true;
            _honour = Ui.Label("Title", Window, "", 31f, UiTheme.Gold, TextAnchor.MiddleLeft).Row(298f, 140f, 44f, 40f);
            _honour.Shrink = true;
            _xp = Ui.Bar("Xp", Window).Row(296f, 186f, 44f, 46f);
            _xp.Paint(UiTheme.Hex(0xC9A7FF), UiTheme.Neon);
            _xpText = Ui.Title("Text", _xp.transform, "", 28f, UiTheme.White).Stretch();
            _next = Ui.Label("Next", Window, "", 28f, UiTheme.Muted, TextAnchor.UpperLeft).Row(298f, 240f, 44f, 70f);
            _next.Wrap = true;
            _next.Shrink = true;
            _roadText = Entry("Road", UiTheme.ButtonViolet(), "star", 36f, () => { Close(); Game.Ui.Road.Open(); });
            _rebirthText = Entry("Rebirth", UiTheme.ButtonBlue(), "core", 454f, () => { Close(); Game.Ui.Prestige.Open(); });
            float y = 484f;
            for (int i = 0; i < Keys.Length; i++)
            {
                UiShape row = Ui.Panel("Stat" + i, Window, i % 2 == 0 ? UiTheme.Slot(22f) : new ShapeStyle { radius = 22f }).Row(36f, y, 36f, RowHeight - 6f);
                Ui.Icon("Icon", row.transform, Icons[i]).Place(Ui.Left, 18f, 0f, 58f, 58f);
                _names[i] = Ui.Label("Name", row.transform, "", 32f, UiTheme.Hex(0xE3D7FF)).Stretch(92f, 0f, 260f, 0f);
                _names[i].Shrink = true;
                _values[i] = Ui.Title("Value", row.transform, "", 36f, UiTheme.White, TextAnchor.MiddleRight).Place(Ui.Right, -24f, 0f, 240f, 60f);
                _values[i].Shrink = true;
                y += RowHeight;
            }
        }

        private GameText Entry(string name, ShapeStyle style, string icon, float x, Action click)
        {
            UiButton button = Ui.Button(name, Window, style, click).Place(Ui.TopLeft, x, -338f, 410f, 120f);
            Ui.Icon("Icon", button.Content, icon).Place(Ui.Left, 14f, 2f, 92f, 92f);
            GameText text = Ui.Title("Text", button.Content, "", 31f, UiTheme.White, TextAnchor.MiddleLeft).Stretch(114f, 8f, 14f, 8f);
            text.Wrap = true;
            text.Shrink = true;
            return text;
        }

        public void Open() { Appear(); }

        public override void Relocalize()
        {
            SetTitle(L.Get("ui.profile.title"));
            for (int i = 0; i < Keys.Length; i++) _names[i].Text = L.Get(Keys[i]);
            _look.Icon = "look_" + Game.Sim.Cosmetics.Selected(CosmeticKind.ByteLook).id;
            _face.Style = Art.Frame(Game.Sim, 220f);
            Ui.Show(_crown, Game.Sim.Vip.IsActive);
            CosmeticDefinition honour = Game.Sim.Cosmetics.Selected(CosmeticKind.Title);
            bool standard = Game.Sim.Cosmetics.IsStandard(CosmeticKind.Title);
            _honour.Text = standard ? L.Get("ui.profile.owner") : "«" + L.Get(honour.NameKey) + "»";
            _honour.color = standard ? UiTheme.Muted : (Color)UiTheme.Parse(honour.color);
            Refresh();
        }

        private void Refresh()
        {
            GameSimulation sim = Game.Sim;
            ExperienceManager xp = sim.Experience;
            _level.Text = L.Get("ui.level", xp.Level);
            _rank.Text = L.Get(xp.Rank.NameKey);
            _rank.Gradient(UiTheme.White, UiTheme.Parse(xp.Rank.color));
            _xp.Value = xp.Progress01;
            _xpText.Text = xp.IsMaxLevel ? L.Get("ui.max") : L.Num(xp.Xp) + " / " + L.Num(xp.Required);
            RankDefinition next = null;
            foreach (RankDefinition r in sim.Database.ranks) if (r.level > xp.Level && (next == null || r.level < next.level)) next = r;
            _next.Text = next == null ? L.Get("ui.profile.top_rank") : L.Get("ui.profile.next_rank", L.Get(next.NameKey), next.level);
            int gifts = sim.LevelRoad.Ready;
            _roadText.Text = L.Get("ui.road.title") + (gifts > 0 ? "\n<#FFE27A><gift> " + gifts + "</>" : "");
            PrestigeManager rebirth = sim.Prestige;
            _rebirthText.Text = L.Get("ui.prestige.title") + "\n" + (rebirth.IsOpen ? "<#FFE27A><core> +" + L.Num(rebirth.PotentialCores) + "</>" : "<lock> <shop> " + sim.Config.prestige.requiredShopLevel);
            StatsTracker s = sim.Stats;
            _values[0].Text = NumberFormatter.Time(s.PlaySeconds);
            _values[1].Text = L.Num(s.CustomersServed);
            _values[2].Text = L.Num(s.ItemsSold);
            _values[3].Text = L.Num(s.TotalEarned);
            _values[4].Text = L.Num(s.BestReceipt);
            _values[5].Text = L.Num(s.BestCombo);
            _values[6].Text = L.Num(s.TurboCount);
            _values[7].Text = L.Num(s.CustomersLost);
        }

        public override void Tick(float dt)
        {
            _refresh -= dt;
            if (_refresh > 0f) return;
            _refresh = 0.5f;
            Refresh();
        }
    }

    /// <summary>Настройки: звук, графика, язык, данные. Каждое изменение действует сразу.</summary>
    public sealed class SettingsModal : Modal
    {
        private const float RowHeight = 104f;

        private readonly UiScroll _scroll;
        private readonly List<GameText> _texts = new List<GameText>();
        private readonly List<string> _keys = new List<string>();
        private readonly UiSlider _master, _sound, _music;
        private readonly UiSwitch _vibration, _shadows, _particles, _reduced, _shake, _hints, _notices;
        private readonly UiSegments _quality, _fps, _size, _language;
        private readonly GameText _saved, _about;
        private readonly UiButton _save, _reset;
        private float _y, _refresh;

        public SettingsModal(GameManager game, UiLayer layer) : base(game, layer, "SettingsWindow", 980f, 1640f, true)
        {
            GameSettings s = game.Settings;
            _scroll = new UiScroll(Window);
            _scroll.View.Stretch(22f, 72f, 22f, 26f);
            _y = 6f;

            Section("ui.set.audio");
            _master = Slider("speaker", "ui.set.master", s.Master, v => s.Master = v);
            _sound = Slider("chat", "ui.set.sound", s.Sound, v => s.Sound = v);
            _music = Slider("music", "ui.set.music", s.Music, v => s.Music = v);
            _vibration = Switch("vibrate", "ui.set.vibration", s.Vibration, v => { s.Vibration = v; Haptics.Enabled = v; Haptics.Medium(); });

            Section("ui.set.graphics");
            _quality = Segments("eye", "ui.set.quality", 3, i => { s.Quality = (GraphicsQuality)i; s.Apply(); });
            _fps = Segments("fps", "ui.set.fps", 2, i => { s.FpsLimit = i == 0 ? 30 : 60; s.Apply(); });
            _shadows = Switch("shadow", "ui.set.shadows", s.Shadows, v => s.Shadows = v);
            _particles = Switch("spark", "ui.set.particles", s.Particles, v => s.Particles = v);
            _reduced = Switch("flame_flat", "ui.set.reduced", s.ReducedEffects, v => s.ReducedEffects = v);
            _shake = Switch("shake", "ui.set.shake", s.CameraShake, v => s.CameraShake = v);

            Section("ui.set.game");
            _language = Segments("globe", "ui.set.language", L.Manager.Languages.Count, i => game.SetLanguage(L.Manager.Languages[i].Code));
            _size = Segments("resize", "ui.set.size", 3, i => { s.UiScale = i == 0 ? 0.88f : i == 1 ? 1f : 1.1f; s.Apply(); });
            _hints = Switch("chat", "ui.set.hints", s.ByteHints, v => s.ByteHints = v);
            if (Reminders.Supported) _notices = Switch("bell", "ui.set.notifications", s.Notifications, v => { s.Notifications = v; if (v) Reminders.Ask(); });

            Section("ui.set.data");
            RectTransform row = Row("document", null);
            _saved = Ui.Label("Saved", row, "", 29f, UiTheme.White).Stretch(92f, 0f, 330f, 0f);
            _saved.Wrap = true;
            _saved.Shrink = true;
            _save = Ui.TextButton("Save", row, UiTheme.ButtonBlue(), "", 32f, () =>
            {
                if (game.SaveNow()) _save.Celebrate(); else _save.Refuse();
                Refresh();
            }).Place(Ui.Right, -14f, 0f, 300f, 78f);
            Bind(_save.Label, "ui.set.save");
            Entry("cloud", "ui.set.cloud", UiTheme.ButtonViolet(), "ui.set.open", () =>
            {
                if (Game.Cloud.Backend.Ready) Game.Ui.Cloud.Open();
                else Game.Ui.Confirm.Tell("bag", L.Get("ui.set.cloud"), L.Get(Reminders.Supported ? "ui.cloud.phone" : "ui.cloud.browser"));
            });
            Entry("cart", "ui.set.restore", UiTheme.ButtonViolet(), "ui.set.find", Restore);
            row = Row("trash", "ui.set.reset_note");
            _reset = Ui.TextButton("Reset", row, UiTheme.ButtonRed(), "", 32f, AskReset).Place(Ui.Right, -14f, 0f, 300f, 78f);
            Bind(_reset.Label, "ui.set.reset");

            Section("ui.set.about");
            UiShape about = Ui.Panel("About", _scroll.Content, RowStyle()).Row(6f, _y, 6f, 232f);
            Ui.Icon("Logo", about.transform, "logo").Place(Ui.Left, 18f, 0f, 170f, 170f);
            _about = Ui.Label("Text", about.transform, "", 28f, UiTheme.Hex(0xE3D7FF)).Stretch(206f, 14f, 24f, 14f);
            _about.Wrap = true;
            _about.Shrink = true;
            _y += 244f;
            Entry("mail", "ui.set.support", UiTheme.ButtonViolet(), "ui.set.open", () => Game.Ui.Confirm.Tell("chat", L.Get("ui.set.support"), L.Get("ui.support.text", Application.version)));
            Entry("lock", "ui.set.privacy", UiTheme.ButtonViolet(), "ui.set.open", () => Game.Ui.Privacy.Open());
            _scroll.SetHeight(_y);
        }

        private void Entry(string icon, string key, ShapeStyle style, string action, Action click)
        {
            UiButton button = Ui.TextButton("Button", Row(icon, key), style, "", 32f, click).Place(Ui.Right, -14f, 0f, 300f, 78f);
            Bind(button.Label, action);
        }

        /// <summary>Вернуть прежние покупки: после новой установки игры или смены телефона.</summary>
        private void Restore()
        {
            PurchaseManager store = Game.Sim.Purchases;
            if (!store.Backend.Ready) { Game.Ui.Toasts.Hint("cart", L.Get("ui.store.soon_text")); return; }
            int before = store.OwnedCount;
            store.Restore(result =>
            {
                int found = store.OwnedCount - before;
                if (result != PurchaseResult.Success) Game.Ui.Toasts.Hint("wifi_off", L.Get(result == PurchaseResult.NoInternet ? "ui.purchase.no_internet" : "ui.purchase.failed"));
                else Game.Ui.Toasts.Hint("cart", found > 0 ? L.Get("ui.purchase.restored", found) : L.Get("ui.purchase.nothing"));
            });
        }
        public void Open()
        {
            Sync();
            _scroll.ToTop();
            Appear();
        }

        private static ShapeStyle RowStyle()
        {
            return new ShapeStyle { top = UiTheme.Hex(0x4A3192, 190), bottom = UiTheme.Hex(0x3B2578, 190), line = UiTheme.Hex(0x7E5FE0, 110), radius = 26f, border = 2f };
        }

        private void Bind(GameText text, string key)
        {
            text.Shrink = true;
            _texts.Add(text);
            _keys.Add(key);
        }

        private void Section(string key)
        {
            GameText t = Ui.Title("Section", _scroll.Content, "", 36f, UiTheme.Gold, TextAnchor.MiddleLeft).Row(18f, _y + 8f, 18f, 48f);
            Bind(t, key);
            _y += 64f;
        }

        private RectTransform Row(string icon, string key)
        {
            UiShape row = Ui.Panel("Row_" + (key ?? icon), _scroll.Content, RowStyle()).Row(6f, _y, 6f, RowHeight - 10f);
            Ui.Icon("Icon", row.transform, icon).Place(Ui.Left, 20f, 0f, 54f, 54f).color = UiTheme.Hex(0xC9B4FF);
            if (key != null) Bind(Ui.Label("Name", row.transform, "", 32f, UiTheme.White).Place(Ui.Left, 92f, 0f, 400f, 70f), key);
            _y += RowHeight;
            return row.rectTransform;
        }

        private UiSlider Slider(string icon, string key, float value, Action<float> set)
        {
            RectTransform row = Row(icon, key);
            UiSlider slider = UiSlider.Create(row, value, v => { set(v); Game.Settings.Preview(); }, v =>
            {
                Game.Settings.Apply();
                AudioManager.Play("coin", 0.7f);
            });
            return slider.Place(Ui.Right, -22f, 0f, 380f, 80f);
        }

        private UiSwitch Switch(string icon, string key, bool value, Action<bool> set)
        {
            var toggle = new UiSwitch(Row(icon, key), value, v => { set(v); Game.Settings.Apply(); });
            toggle.Rect.Place(Ui.Right, -22f, 0f, 120f, 64f);
            return toggle;
        }

        private UiSegments Segments(string icon, string key, int count, Action<int> set)
        {
            var s = new UiSegments(Row(icon, key), count, 27f, set);
            s.Rect.Place(Ui.Right, -14f, 0f, 500f, 76f);
            return s;
        }

        private void Sync()
        {
            GameSettings s = Game.Settings;
            _master.Set(s.Master);
            _sound.Set(s.Sound);
            _music.Set(s.Music);
            _vibration.Set(s.Vibration);
            _shadows.Set(s.Shadows);
            _particles.Set(s.Particles);
            _reduced.Set(s.ReducedEffects);
            _shake.Set(s.CameraShake);
            _hints.Set(s.ByteHints);
            if (_notices != null) _notices.Set(s.Notifications && Reminders.Allowed);
            _quality.Select((int)s.Quality);
            _fps.Select(s.FpsLimit <= 30 ? 0 : 1);
            _size.Select(s.UiScale < 0.95f ? 0 : s.UiScale > 1.05f ? 2 : 1);
            for (int i = 0; i < L.Manager.Languages.Count; i++) if (L.Manager.Languages[i].Code == L.Manager.Current) _language.Select(i);
        }

        public override void Relocalize()
        {
            SetTitle(L.Get("ui.set.title"));
            for (int i = 0; i < _texts.Count; i++) _texts[i].Text = L.Get(_keys[i]);
            _quality.SetText(0, L.Get("ui.set.quality.low"));
            _quality.SetText(1, L.Get("ui.set.quality.medium"));
            _quality.SetText(2, L.Get("ui.set.quality.high"));
            _fps.SetText(0, "30");
            _fps.SetText(1, "60");
            _size.SetText(0, L.Get("ui.set.size.small"));
            _size.SetText(1, L.Get("ui.set.size.normal"));
            _size.SetText(2, L.Get("ui.set.size.large"));
            for (int i = 0; i < L.Manager.Languages.Count; i++) _language.SetText(i, L.Manager.Languages[i].NativeName);
            _about.Text = "<#FFFFFF>MONSTER MART: IDLE TYCOON</>\n" + L.Get("ui.set.version", Application.version) + "\n" + L.Get("ui.set.about_text");
            Sync();
            Refresh();
        }

        private void Refresh()
        {
            double ago = Game.SecondsSinceSave;
            _saved.Text = ago < 0d ? L.Get("ui.set.not_saved") : ago < 5d ? L.Get("ui.set.saved_now") : L.Get("ui.set.saved", NumberFormatter.Time(Math.Floor(ago)));
        }

        public override void Tick(float dt)
        {
            _refresh -= dt;
            if (_refresh > 0f) return;
            _refresh = 0.5f;
            Refresh();
        }

        /// <summary>Сброс прогресса — только после двух подтверждений, второе открывается с задержкой.</summary>
        private void AskReset()
        {
            GameSimulation sim = Game.Sim;
            string what = L.Get("ui.reset.text", sim.Experience.Level, L.Num(sim.Wallet.Coins), sim.Wallet.Crystals);
            Game.Ui.Confirm.Ask("sad", L.Get("ui.reset.title"), what, L.Get("ui.reset.continue"), true, 0f, () =>
                Tween.After(Window, 0.25f, () =>
                    Game.Ui.Confirm.Ask("sad", L.Get("ui.reset.title2"), L.Get("ui.reset.text2"), L.Get("ui.reset.yes"), true, 3f, Game.ResetProgress)));
        }
    }

    /// <summary>
    /// Политика конфиденциальности: по правилам Google Play она должна быть и внутри игры. Страница для сайта
    /// собирается из тех же строк «privacy.…» командой Tools/Store/privacy.py, поэтому тексты всегда совпадают.
    /// </summary>
    public sealed class PrivacyModal : Modal
    {
        public const int Sections = 9;

        private readonly UiScroll _scroll;
        private readonly GameText _date;
        private readonly GameText[] _heads = new GameText[Sections], _bodies = new GameText[Sections];

        public PrivacyModal(GameManager game, UiLayer layer) : base(game, layer, "PrivacyWindow", 980f, 1640f, true)
        {
            _scroll = new UiScroll(Window);
            _scroll.View.Stretch(48f, 72f, 48f, 30f);
            _date = Paragraph("Date", 28f, UiTheme.Hex(0xC9B4FF));
            for (int i = 0; i < Sections; i++)
            {
                _heads[i] = Ui.Title("Head", _scroll.Content, "", 36f, UiTheme.Gold, TextAnchor.UpperLeft);
                _bodies[i] = Paragraph("Text", 31f, UiTheme.White);
            }
        }

        private GameText Paragraph(string name, float size, Color32 color)
        {
            GameText t = Ui.Label(name, _scroll.Content, "", size, color, TextAnchor.UpperLeft);
            t.Wrap = true;
            t.Shrink = false;
            t.LineSpacing = 1.24f;
            return t;
        }

        public void Open()
        {
            _scroll.ToTop();
            Appear();
        }

        public override void Relocalize()
        {
            SetTitle(L.Get("privacy.title"));
            float y = Put(_date, "privacy.date", 12f);
            for (int i = 0; i < Sections; i++)
            {
                y = Put(_heads[i], "privacy." + (i + 1) + ".head", y + 30f);
                y = Put(_bodies[i], "privacy." + (i + 1) + ".text", y + 4f);
            }
            _scroll.SetHeight(y + 24f);
        }

        /// <summary>Ставит абзац под предыдущим и возвращает его нижний край.</summary>
        private float Put(GameText text, string key, float y)
        {
            text.Text = L.Get(key);
            float height = text.MeasureHeight(_scroll.View.rect.width);
            text.Row(0f, y, 0f, height);
            return y + height;
        }
    }
}
