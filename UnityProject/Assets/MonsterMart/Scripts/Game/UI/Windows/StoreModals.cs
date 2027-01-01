using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Общее для витрины: откуда берётся вещь, что можно примерить, как подписать цену.</summary>
    public static class Shopping
    {
        /// <summary>Вещь видна в магазине, поэтому её можно примерить.</summary>
        public static bool CanTry(CosmeticDefinition c)
        {
            return c.kind != CosmeticKind.Frame && c.kind != CosmeticKind.Title && c.kind != CosmeticKind.Sticker;
        }

        public static bool ForSale(CosmeticDefinition c) { return c.crystals > 0 || c.units > 0d; }

        public static string Price(GameSimulation sim, CosmeticDefinition c)
        {
            return c.crystals > 0 ? "<crystal> " + L.Num(c.crystals) : "<coin> " + L.Num(sim.Cosmetics.CoinPrice(c));
        }

        /// <summary>Как получить вещь, которая не продаётся отдельно.</summary>
        public static string Source(GameSimulation sim, string id)
        {
            GameDatabase db = sim.Database;
            foreach (RewardStep s in db.levelRoad) if (Has(s.rewards, id)) return L.Get("ui.source.road", s.number);
            foreach (RewardStep s in db.dailyCalendar) if (Has(s.rewards, id)) return L.Get("ui.source.daily", s.number);
            foreach (PackDefinition p in db.packs) if (Has(p.rewards, id)) return L.Get("ui.source.pack", L.Get(p.NameKey));
            foreach (StoreItemDefinition s in db.store) if (Has(s.rewards, id)) return L.Get("ui.source.store", L.Get(s.NameKey));
            foreach (SeasonDefinition s in db.seasons)
                foreach (RewardStep step in s.road) if (Has(step.rewards, id)) return L.Get("ui.source.season", L.Get("season." + s.id));
            foreach (EggDefinition e in db.eggs) if (Has(e.rewards, id)) return L.Get("ui.source.secret");
            return L.Get("ui.source.special");
        }

        private static bool Has(List<RewardItem> rewards, string id)
        {
            for (int i = 0; i < rewards.Count; i++) if (rewards[i].id == id) return true;
            return false;
        }

        public static bool Owned(GameSimulation sim, RewardItem r)
        {
            if (r.kind == RewardKind.Cosmetic) return sim.Cosmetics.Owns(r.id);
            DecorDefinition d = r.kind == RewardKind.Decor ? sim.Database.Decor(r.id) : null;
            return d != null && sim.Decor.Owned(d) >= d.maxCount;
        }

        /// <summary>Настоящую цену сообщает магазин приложений; пока он не подключён, цена предварительная.</summary>
        public static string Price(GameSimulation sim, StoreItemDefinition s)
        {
            string real = sim.Purchases.Backend.PriceOf(s.id);
            return string.IsNullOrEmpty(real) ? s.priceCzk + " Kč" : real;
        }

        /// <summary>Когда набор можно купить: только настоящие условия.</summary>
        public static string When(GameSimulation sim, PackDefinition p)
        {
            int left = p.shopDays - sim.ShopDays;
            return left > 0 ? L.Get("ui.store.jubilee_only", left) : L.Get("ui.store.season_only", L.Get("season." + p.season));
        }
        /// <summary>Попробовать купить вещь. false — не вышло, причина уже показана.</summary>
        public static bool Buy(GameManager game, CosmeticDefinition c)
        {
            BuyResult result = game.Sim.Cosmetics.Buy(c);
            if (result == BuyResult.Ok)
            {
                game.MarkDirty();
                AudioManager.Play("reward");
                Haptics.Medium();
                return true;
            }
            Explain(game, result, c.crystals > 0, c.requiredShopLevel);
            return false;
        }

        public static void Explain(GameManager game, BuyResult result, bool crystals, int shopLevel)
        {
            if (result == BuyResult.NoMoney) game.Ui.Toasts.Hint(crystals ? "crystal" : "coin", L.Get(crystals ? "ui.need_crystals" : "ui.need_coins"));
            else if (result == BuyResult.NeedShopLevel) game.Ui.Toasts.Hint("lock", L.Get("ui.unlock_at_shop", shopLevel));
            else if (result == BuyResult.Maxed) game.Ui.Toasts.Hint("check", L.Get("ui.max"));
        }
    }

    /// <summary>Карточка одной вещи: крупная картинка, редкость, цена, примерка и покупка.</summary>
    public sealed class LookModal : Modal
    {
        private readonly UiRays _rays;
        private readonly UiShape _frame, _swatch, _badge;
        private readonly UiIcon _icon;
        private readonly GameText _name, _kind, _rarity, _hint;
        private readonly UiButton _try, _buy;
        private CosmeticDefinition _look;
        private float _time;

        public LookModal(GameManager game, UiLayer layer) : base(game, layer, "Look", 860f, 1060f, true)
        {
            _rays = RewardModal.Rays(Behind, 1500f, 12);
            _frame = Ui.Panel("Frame", Window, UiTheme.CardGold()).Place(Ui.Top, 0f, -76f, 520f, 460f);
            _swatch = Ui.Panel("Swatch", _frame.transform, UiTheme.Slot()).Stretch(26f, 26f, 26f, 26f);
            _icon = Ui.Icon("Icon", _frame.transform, "").Place(Ui.Centre, 0f, 6f, 420f, 420f);
            _icon.Shadow = 0.05f;
            _badge = Ui.Panel("Rarity", _frame.transform, UiTheme.Badge(UiTheme.Violet)).Place(Ui.Bottom, Ui.Centre, 0f, 0f, 330f, 56f);
            _rarity = Ui.Title("Text", _badge.transform, "", 29f, UiTheme.White).Stretch(10f, 0f, 10f, 0f);
            _rarity.Shrink = true;
            _name = Ui.Title("Name", Window, "", 50f, UiTheme.White).Row(40f, 580f, 40f, 66f);
            _name.Shrink = true;
            _kind = Ui.Label("Kind", Window, "", 30f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleCenter).Row(40f, 646f, 40f, 42f);
            _hint = Ui.Label("Hint", Window, "", 30f, UiTheme.Muted, TextAnchor.MiddleCenter).Row(50f, 700f, 50f, 90f);
            _hint.Wrap = true;
            _hint.Shrink = true;
            _try = Ui.TextButton("Try", Window, UiTheme.ButtonViolet(), "", 38f, () => TryOn());
            _try.Label.Shrink = true;
            _buy = Ui.TextButton("Buy", Window, UiTheme.ButtonGreen(), "", 42f, Act);
            _buy.Sound = "";
            _buy.Label.Shrink = true;
        }

        public void Open(CosmeticDefinition look)
        {
            _look = look;
            Appear();
        }

        public override void Relocalize()
        {
            if (_look == null) return;
            GameSimulation sim = Game.Sim;
            Color32 color = Art.Of(_look.rarity);
            SetTitle(L.Get("ui.look." + _look.kind.ToString().ToLowerInvariant()));
            _rays.color = new Color32(color.r, color.g, color.b, 90);
            ShapeStyle s = UiTheme.CardGold();
            s.line = color;
            s.shadow = new Color32(color.r, color.g, color.b, 90);
            _frame.Style = s;
            _badge.Style = UiTheme.Badge(Color32.Lerp(color, UiTheme.Ink, 0.3f));
            _rarity.Text = Art.NameOf(_look.rarity);
            _name.Text = L.Get(_look.NameKey);
            bool swatch = Art.IsSwatch(_look) && _look.color.Length > 0;
            Ui.Show(_swatch, swatch);
            if (swatch) _swatch.Style = Art.Swatch(_look, 40f);
            _icon.Icon = Art.Look(_look);
            bool owned = sim.Cosmetics.Owns(_look.id), selected = sim.Cosmetics.IsSelected(_look), sale = Shopping.ForSale(_look);
            _kind.Text = L.Get(selected ? "ui.look.selected" : owned ? "ui.look.owned" : "ui.look.new");
            _kind.color = owned ? UiTheme.Green : UiTheme.Hex(0xE3D7FF);
            _hint.Text = owned ? L.Get("ui.look.cosmetic_only") : sale ? L.Get(_look.requiredShopLevel > sim.Building.ShopLevel ? "ui.unlock_at_shop" : "ui.look.cosmetic_only", _look.requiredShopLevel) : Shopping.Source(sim, _look.id);
            bool canTry = Shopping.CanTry(_look) && !selected, canAct = !selected && (owned || sale);
            Ui.Show(_try, canTry);
            Ui.Show(_buy, canAct || selected);
            _try.Label.Text = L.Get("ui.look.try");
            _buy.Label.Text = selected ? L.Get("ui.look.on") : owned ? L.Get("ui.look.wear") : Shopping.Price(sim, _look);
            _buy.Shape.Style = selected ? UiTheme.ButtonGrey() : owned ? UiTheme.ButtonGreen() : _look.crystals > 0 ? UiTheme.ButtonBlue() : UiTheme.ButtonGold();
            bool both = canTry && (canAct || selected);
            _try.Place(both ? Ui.BottomLeft : Ui.Bottom, both ? 40f : 0f, 38f, both ? 370f : 560f, 126f);
            _buy.Place(both ? Ui.BottomRight : Ui.Bottom, both ? -40f : 0f, 38f, both ? 390f : 560f, 126f);
        }

        private void Act()
        {
            CosmeticsManager c = Game.Sim.Cosmetics;
            if (c.IsSelected(_look)) { _buy.Refuse(); return; }
            if (c.Owns(_look.id))
            {
                c.Select(_look.id);
                Game.MarkDirty();
                AudioManager.Play("upgrade");
            }
            else if (!Shopping.Buy(Game, _look)) { _buy.Refuse(); return; }
            else Tween.Punch(_icon.transform, 0.3f, 0.6f);
            Relocalize();
            _buy.Celebrate();
        }

        private void TryOn()
        {
            CosmeticDefinition look = _look;
            Close();
            Game.Ui.TryOn.Begin(new List<CosmeticDefinition> { look }, L.Get(look.NameKey), () => Open(look));
        }

        public override void Tick(float dt)
        {
            _time += dt;
            _rays.transform.localRotation = Quaternion.Euler(0f, 0f, _time * 14f);
            _icon.rectTransform.anchoredPosition = new Vector2(0f, 6f + Mathf.Sin(_time * 2f) * 7f);
            if (_look != null && _look.rarity == Rarity.Secret)
            {
                Color32 c = Art.Of(Rarity.Secret);
                _rays.color = new Color32(c.r, c.g, c.b, 90);
            }
        }
    }

    /// <summary>
    /// Состав набора или премиальной покупки. Всё содержимое видно до покупки, уже имеющиеся вещи отмечены,
    /// оформление можно примерить в своём магазине.
    /// </summary>
    public sealed class SetModal : Modal
    {
        private const int Columns = 4, Max = 12;
        private readonly UiRays _rays;
        private readonly UiIcon _icon;
        private readonly GameText _name, _text, _note;
        private readonly UiShape[] _slots = new UiShape[Max], _samples = new UiShape[Max];
        private readonly UiIcon[] _icons = new UiIcon[Max], _checks = new UiIcon[Max];
        private readonly GameText[] _labels = new GameText[Max];
        private readonly UiButton _try, _buy;
        private PackDefinition _pack;
        private StoreItemDefinition _item;
        private float _time;

        public SetModal(GameManager game, UiLayer layer) : base(game, layer, "Set", 940f, 1300f, true)
        {
            _rays = RewardModal.Rays(Behind, 1700f, 12);
            _icon = Ui.Icon("Icon", Window, "").Place(Ui.Top, Ui.Centre, 0f, -176f, 230f, 230f);
            _icon.Shadow = 0.05f;
            _name = Ui.Title("Name", Window, "", 52f, UiTheme.White).Row(40f, 292f, 40f, 68f);
            _name.Shrink = true;
            _text = Ui.Label("Text", Window, "", 29f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperCenter).Row(46f, 364f, 46f, 116f);
            _text.Wrap = true;
            _text.Shrink = true;
            for (int i = 0; i < Max; i++)
            {
                int index = i;
                UiButton b = Ui.Button("Item" + i, Window, UiTheme.Slot(32f), () => Look(index));
                b.Place(Ui.Top, 0f, 0f, 196f, 196f);
                b.Content.Stretch();
                _slots[i] = b.Shape;
                _samples[i] = Ui.Panel("Sample", b.Content, UiTheme.Slot(24f)).Place(Ui.Top, 0f, -12f, 152f, 110f);
                _icons[i] = Ui.Icon("Icon", b.Content, "").Place(Ui.Top, 0f, -6f, 120f, 120f);
                _labels[i] = Ui.Label("Text", b.Content, "", 24f, UiTheme.White, TextAnchor.MiddleCenter).Place(Ui.Bottom, 0f, 6f, 184f, 62f);
                _labels[i].Wrap = true;
                _labels[i].Shrink = true;
                _labels[i].LineSpacing = 1.02f;
                _checks[i] = Ui.Icon("Check", b.Content, "check").Place(Ui.TopRight, -4f, -4f, 48f, 48f);
                _checks[i].color = UiTheme.Green;
            }
            _note = Ui.Label("Note", Window, "", 27f, UiTheme.Gold, TextAnchor.MiddleCenter);
            _note.Wrap = true;
            _note.Shrink = true;
            _try = Ui.TextButton("Try", Window, UiTheme.ButtonViolet(), "", 38f, TryOn);
            _try.Label.Shrink = true;
            _buy = Ui.TextButton("Buy", Window, UiTheme.ButtonGreen(), "", 44f, Buy);
            _buy.Sound = "";
            _buy.Label.Shrink = true;
        }

        public void Open(PackDefinition pack)
        {
            _pack = pack;
            _item = null;
            Appear();
        }

        public void Open(StoreItemDefinition item)
        {
            _item = item;
            _pack = null;
            Appear();
        }

        private List<RewardItem> Rewards { get { return _pack != null ? _pack.rewards : _item.rewards; } }

        private List<CosmeticDefinition> Looks()
        {
            var list = new List<CosmeticDefinition>();
            foreach (RewardItem r in Rewards)
            {
                CosmeticDefinition c = r.kind == RewardKind.Cosmetic ? Game.Sim.Database.Cosmetic(r.id) : null;
                if (c != null && Shopping.CanTry(c)) list.Add(c);
            }
            return list;
        }

        public override void Relocalize()
        {
            if (_pack == null && _item == null) return;
            GameSimulation sim = Game.Sim;
            List<RewardItem> rewards = Rewards;
            bool owned = _pack != null ? sim.LimitedShop.Owns(_pack) : sim.Purchases.Owns(_item);
            Color32 color = _pack != null ? UiTheme.Parse(_pack.color) : UiTheme.Gold;
            _rays.color = new Color32(color.r, color.g, color.b, 100);
            SetTitle(L.Get(_pack != null ? "ui.store.set" : "ui.store.purchase"));
            _icon.Icon = _pack != null ? (_pack.season.Length > 0 ? Art.Season(_pack.season) : Art.Reward(sim.Database, rewards[0].kind, rewards[0].id)) : Art.Store(_item.id);
            _name.Text = L.Get(_pack != null ? _pack.NameKey : _item.NameKey);
            _name.Gradient(UiTheme.White, _pack != null ? UiTheme.Parse(_pack.color2) : UiTheme.Gold);
            _text.Text = _pack == null ? L.Get(_item.DescriptionKey) : _pack.season.Length > 0 ? L.Get("ui.store.season_set", L.Get("season." + _pack.season)) : L.Get("ui.store.set_about");
            int n = Mathf.Min(Max, rewards.Count), rows = (n + Columns - 1) / Columns;
            for (int i = 0; i < Max; i++)
            {
                Ui.Show(_slots[i], i < n);
                if (i >= n) continue;
                RewardItem r = rewards[i];
                _icons[i].Icon = Art.Reward(sim.Database, r.kind, r.id);
                _labels[i].Text = Art.Amount(sim, r);
                CosmeticDefinition c = r.kind == RewardKind.Cosmetic ? sim.Database.Cosmetic(r.id) : null;
                // Образец цвета — отдельной плашкой: подпись остаётся на тёмном и читается на любом полу и стенах.
                bool sample = c != null && Art.IsSwatch(c) && c.color.Length > 0 && c.kind != CosmeticKind.Frame && c.kind != CosmeticKind.Title;
                Ui.Show(_samples[i], sample);
                if (sample) _samples[i].Style = Art.Swatch(c, 24f);
                _icons[i].Place(Ui.Top, 0f, sample ? -20f : -6f, sample ? 92f : 120f, sample ? 92f : 120f);
                ShapeStyle s = UiTheme.Slot(32f);
                if (c != null) s.line = Art.Of(c.rarity);
                _slots[i].Style = s;
                Ui.Show(_checks[i], Shopping.Owned(sim, r));
                int row = i / Columns, inRow = row == rows - 1 ? n - row * Columns : Columns;
                _slots[i].rectTransform.anchoredPosition = new Vector2((i % Columns - (inRow - 1) * 0.5f) * 210f, -496f - row * 208f);
            }
            float y = 496f + rows * 208f;
            _note.Text = Note(sim, owned);
            Ui.Show(_note, _note.Text.Length > 0);
            if (_note.Text.Length > 0)
            {
                _note.Row(46f, y + 2f, 46f, 96f);
                y += 104f;
            }
            bool canTry = Looks().Count > 0;
            Ui.Show(_try, canTry);
            _try.Label.Text = L.Get("ui.look.try");
            _try.Place(Ui.BottomLeft, 40f, 36f, 400f, 128f);
            _buy.Place(canTry ? Ui.BottomRight : Ui.Bottom, canTry ? -40f : 0f, 36f, canTry ? 430f : 620f, 128f);
            PaintBuy(sim, owned);
            SetHeight(y + 186f);
        }

        private void PaintBuy(GameSimulation sim, bool owned)
        {
            if (owned) { _buy.Shape.Style = UiTheme.ButtonGrey(); _buy.Label.Text = L.Get("ui.store.owned"); return; }
            if (_pack != null)
            {
                bool open = sim.LimitedShop.IsAvailable(_pack);
                _buy.Shape.Style = open ? UiTheme.ButtonBlue() : UiTheme.ButtonGrey();
                _buy.Label.Text = open ? "<crystal> " + L.Num(_pack.crystals) : L.Get("ui.store.not_now");
                return;
            }
            bool ready = sim.Purchases.Backend.Ready;
            _buy.Shape.Style = ready ? UiTheme.ButtonGreen() : UiTheme.ButtonGrey();
            _buy.Label.Text = ready ? Shopping.Price(sim, _item) : L.Get("ui.store.soon");
        }

        private string Note(GameSimulation sim, bool owned)
        {
            if (owned) return "";
            if (_pack != null)
            {
                int parts = sim.LimitedShop.OwnedParts(_pack);
                if (!sim.LimitedShop.IsAvailable(_pack)) return Shopping.When(sim, _pack);
                if (parts > 0) return L.Get("ui.store.partly_pack");
                return _pack.season.Length > 0 ? L.Get("ui.store.returns") : "";
            }
            string note = "";
            if (sim.Purchases.PartlyOwned(_item))
            {
                // Часть набора уже куплена: предлагаем недостающее по отдельности.
                var rest = new List<string>();
                foreach (StoreItemDefinition s in sim.Database.store)
                    if (s != _item && s.permanent && s.rewards.Count + s.rights.Length > 0 && Inside(s, _item) && !sim.Purchases.Owns(s)) rest.Add(L.Get(s.NameKey));
                note = rest.Count > 0 ? L.Get("ui.store.partly", string.Join(", ", rest.ToArray())) : L.Get("ui.store.partly_pack");
            }
            if (sim.Purchases.Backend.IsTest) return note + (note.Length > 0 ? "\n" : "") + L.Get("ui.store.test");
            return sim.Purchases.Backend.Ready ? note : note + (note.Length > 0 ? "\n" : "") + L.Get("ui.store.preliminary", _item.priceCzk);
        }

        /// <summary>Покупка small целиком входит в набор big.</summary>
        private static bool Inside(StoreItemDefinition small, StoreItemDefinition big)
        {
            foreach (string right in small.rights) if (Array.IndexOf(big.rights, right) < 0) return false;
            foreach (RewardItem r in small.rewards)
            {
                bool found = false;
                foreach (RewardItem b in big.rewards) if (b.id == r.id && b.kind == r.kind) found = true;
                if (!found) return false;
            }
            return true;
        }

        private void Look(int index)
        {
            RewardItem r = Rewards[index];
            CosmeticDefinition c = r.kind == RewardKind.Cosmetic ? Game.Sim.Database.Cosmetic(r.id) : null;
            if (c != null) Game.Ui.Look.Open(c);
            else Tween.Punch(_icons[index].transform, 0.2f, 0.3f);
        }

        private void Buy()
        {
            GameSimulation sim = Game.Sim;
            if (_item != null)
            {
                if (sim.Purchases.Owns(_item)) { _buy.Refuse(); return; }
                if (!sim.Purchases.Backend.Ready)
                {
                    _buy.Refuse();
                    Game.Ui.Toasts.Show("info", L.Get("ui.store.soon"), L.Get("ui.store.soon_text"), UiTheme.Blue, 3.5f);
                    return;
                }
                StoreItemDefinition item = _item;
                Close();
                sim.Purchases.Buy(item);
                return;
            }
            BuyResult result = sim.LimitedShop.Buy(_pack);
            if (result == BuyResult.Ok)
            {
                Game.SaveNow();
                Close();
                return;
            }
            _buy.Refuse();
            if (result == BuyResult.NoMoney) Shopping.Explain(Game, result, true, 0);
            else if (result == BuyResult.NeedShopLevel) Game.Ui.Toasts.Hint("clock", Shopping.When(sim, _pack));
        }

        private void TryOn()
        {
            PackDefinition pack = _pack;
            StoreItemDefinition item = _item;
            string name = _name.Text;
            List<CosmeticDefinition> looks = Looks();
            Close();
            bool vip = item != null && Array.IndexOf(item.rights, "vip") >= 0;
            Game.Ui.TryOn.Begin(looks, name, () => { if (pack != null) Open(pack); else Open(item); }, vip);
        }

        public override void Tick(float dt)
        {
            _time += dt;
            _rays.transform.localRotation = Quaternion.Euler(0f, 0f, _time * 12f);
            _icon.transform.localScale = Vector3.one * (1f + 0.03f * Mathf.Sin(_time * 2.4f));
        }
    }

    /// <summary>Примерка: вещи уже стоят в магазине игрока, внизу — кнопка «Вернуть как было».</summary>
    public sealed class TryOnBar
    {
        private readonly GameManager _game;
        private readonly RectTransform _root;
        private readonly GameText _title, _name;
        private readonly UiButton _done;
        private Action _back;
        private SheetKind _sheet;
        private float _place;
        private CosmeticDefinition _effect;
        private bool _lounge;

        public TryOnBar(GameManager game, UiLayer layer)
        {
            _game = game;
            _root = Ui.Node("TryOn", layer.Safe);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = new Vector2(1f, 0f);
            _root.pivot = Ui.Bottom;
            _root.offsetMin = new Vector2(20f, 26f);
            _root.offsetMax = new Vector2(-20f, 206f);
            UiShape panel = Ui.Panel("Panel", _root, UiTheme.Panel(44f), true).Stretch();
            _title = Ui.Label("Title", panel.transform, "", 28f, UiTheme.Muted).Stretch(34f, 26f, 440f, 100f);
            _title.Shrink = true;
            _name = Ui.Title("Name", panel.transform, "", 42f, UiTheme.White, TextAnchor.MiddleLeft).Stretch(34f, 72f, 440f, 26f);
            _name.Shrink = true;
            _done = Ui.TextButton("Done", panel.transform, UiTheme.ButtonGreen(), "", 38f, End).Place(Ui.Right, -24f, 0f, 390f, 124f);
            _done.Label.Shrink = true;
            Ui.Show(_root, false);
        }

        public bool Active { get; private set; }

        public void Begin(List<CosmeticDefinition> looks, string name, Action back, bool lounge = false)
        {
            if (looks.Count == 0) return;
            _back = back;
            _lounge = lounge;
            _effect = null;
            foreach (CosmeticDefinition c in looks) if (c.kind == CosmeticKind.SaleEffect) _effect = c;
            Active = true;
            _sheet = _game.Ui.Opened;
            _place = _sheet != SheetKind.None ? _game.Ui.Get(_sheet).Place : 0f;
            _game.Ui.CloseSheet();
            _game.Ui.SetHudVisible(false);
            _title.Text = L.Get("ui.look.trying");
            _name.Text = name;
            _done.Label.Text = L.Get("ui.look.back");
            _game.Sim.Cosmetics.TryOn(looks);
            Ui.Show(_root, true);
            Tween.Run(_root, 2, 0.3f, Ease.OutCubic, k => Slide(1f - k));
            AudioManager.Play("upgrade");
            if (lounge) _game.World.PreviewLounge(true);
            Focus(looks);
            if (_effect != null) Tween.After(_root, 1.1f, Demo);
        }

        /// <summary>Эффект продажи показывается раз за разом, не дожидаясь настоящего покупателя.</summary>
        private void Demo()
        {
            if (!Active || _effect == null) return;
            CheckoutController checkout = _game.World.Checkout;
            SaleFx.Sold(checkout.RegisterPoint + Vector3.up * 0.25f, _effect, 5);
            SaleFx.Served(checkout.RegisterPoint + Vector3.up * 0.75f, _effect);
            AudioManager.PlayVaried("coin", 0.5f, 0.05f);
            Tween.After(_root, 1.5f, Demo);
        }
        private void Slide(float k)
        {
            _root.offsetMin = new Vector2(20f, 26f - 260f * k);
            _root.offsetMax = new Vector2(-20f, 206f - 260f * k);
        }

        /// <summary>Показать то, что меняется: Байта, кассу, вывеску или весь зал.</summary>
        private void Focus(List<CosmeticDefinition> looks)
        {
            CameraController camera = _game.Camera;
            if (looks.Count == 1)
            {
                switch (looks[0].kind)
                {
                    case CosmeticKind.ByteLook: camera.FlyWidth(Flat(_game.World.Byte.Position), 4.4f, 0.8f); return;
                    case CosmeticKind.SaleEffect:
                    case CosmeticKind.Checkout: camera.FlyWidth(Flat(_game.World.Checkout.Position), 5.6f, 0.8f); return;
                    case CosmeticKind.Sign: camera.FlyWidth(Flat(_game.World.Plan.Sign), 7.5f, 0.8f); return;
                }
            }
            camera.GoHome();
        }

        private static Vector2 Flat(Vector3 p) { return new Vector2(p.x + p.y * 0.5f, p.z + p.y * 0.5f); }

        public void End()
        {
            if (!Active) return;
            Active = false;
            _game.Sim.Cosmetics.StopTrying();
            if (_lounge) _game.World.PreviewLounge(false);
            _game.Ui.SetHudVisible(true);
            _game.Camera.GoHome();
            if (_sheet != SheetKind.None)
            {
                _game.Ui.Open(_sheet);
                _game.Ui.Get(_sheet).Place = _place;
            }
            Tween.Run(_root, 2, 0.2f, Ease.InCubic, Slide).Then(() => Ui.Show(_root, false));
            Action back = _back;
            _back = null;
            if (back != null) back();
        }
    }

    /// <summary>
    /// Карточки NOVA Games: свои, работают без интернета, открываются только по желанию игрока.
    /// Крестик виден всегда; награда — за просмотр до конца.
    /// </summary>
    public sealed class HouseAdModal : Modal
    {
        private const float Length = 7f, Stage = 800f;
        private readonly RectTransform _stage;
        private readonly UiShape _back;
        private readonly UiIcon[] _bits = new UiIcon[14];
        private readonly UiIcon _main, _second;
        private readonly GameText _title, _line, _mark, _question;
        private readonly UiShape _bubble;
        private readonly GameText _bubbleText;
        private readonly UiButton _claim;
        private readonly UiBar _bar;
        private readonly string[] _things = new string[14];
        private int _card, _shown;
        private float _time;
        private bool _taken;

        public HouseAdModal(GameManager game, UiLayer layer) : base(game, layer, "HouseAd", 920f, 1290f, true)
        {
            _mark = Ui.Label("Mark", Window, "", 26f, UiTheme.Muted, TextAnchor.MiddleCenter).Row(40f, 62f, 40f, 36f);
            _back = Ui.Panel("Stage", Window, new ShapeStyle()).Place(Ui.Top, 0f, -106f, 860f, Stage);
            _stage = _back.rectTransform;
            _stage.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            for (int i = 0; i < _bits.Length; i++) _bits[i] = Ui.Icon("Bit" + i, _stage, "star").Place(Ui.Centre, 0f, 0f, 90f, 90f);
            _second = Ui.Icon("Second", _stage, "").Place(Ui.Centre, 0f, 0f, 300f, 300f);
            _main = Ui.Icon("Main", _stage, "").Place(Ui.Centre, 0f, 0f, 380f, 380f);
            _question = Ui.Title("Question", _stage, "?", 220f, UiTheme.Gold).Place(Ui.Centre, 0f, 40f, 300f, 300f);
            _bubble = Ui.Panel("Bubble", _stage, new ShapeStyle { top = UiTheme.White, bottom = UiTheme.Hex(0xE9DFFF), line = UiTheme.Hex(0x6BE04E), radius = 34f, border = 5f }).Place(Ui.Top, 0f, -30f, 760f, 140f);
            _bubbleText = Ui.Label("Text", _bubble.transform, "", 34f, UiTheme.Hex(0x2B1660), TextAnchor.MiddleCenter).Stretch(20f, 8f, 20f, 12f);
            _bubbleText.Wrap = true;
            _bubbleText.Shrink = true;
            _title = Ui.Title("Title", _stage, "", 78f, UiTheme.White).Place(Ui.Bottom, 0f, 120f, 820f, 100f);
            _title.Shrink = true;
            _line = Ui.Title("Line", _stage, "", 40f, UiTheme.White).Place(Ui.Bottom, 0f, 34f, 800f, 84f);
            _line.Shrink = true;
            _line.Wrap = true;
            _bar = Ui.Bar("Bar", Window).Row(60f, 926f, 60f, 30f);
            _claim = Ui.TextButton("Claim", Window, UiTheme.ButtonGreen(), "", 44f, Claim).Place(Ui.Bottom, 0f, 40f, 640f, 132f);
            _claim.Sound = "";
            _claim.Label.Shrink = true;
        }

        public bool Open()
        {
            if (!Game.Sim.HouseAds.CanShow) return false;
            _card = Game.Sim.HouseAds.NextCard;
            _time = 0f;
            _shown = -1;
            _taken = false;
            Prepare();
            Appear();
            return true;
        }

        private void Prepare()
        {
            GameSimulation sim = Game.Sim;
            string[] things;
            if (_card == 3)
            {
                // Силуэты тех, кого игрок ещё не встречал.
                var list = new List<string>();
                foreach (CustomerDefinition c in sim.Database.customers) if (sim.Stats.Visits(c.id) == 0) list.Add("customer_" + c.id);
                foreach (CustomerDefinition c in sim.Database.customers) if (list.Count < _things.Length) list.Add("customer_" + c.id);
                things = list.ToArray();
            }
            else if (_card == 4) things = new[] { "look_byte_king", "decor_fountain", "look_checkout_golden", "decor_nova_star", "look_byte_wizard", "look_shelves_space", "decor_rocket", "look_sign_neon", "look_byte_galaxy", "decor_dragon_egg", "look_shelves_dragon", "decor_jukebox", "look_byte_pirate", "decor_byte_statue" };
            else things = new[] { "star" };
            for (int i = 0; i < _things.Length; i++) _things[i] = things[i * Math.Max(1, things.Length / _things.Length) % things.Length];
            ShapeStyle s = new ShapeStyle { radius = 44f, border = 5f, line = UiTheme.Hex(0xA47BFF), dots = 46f, dotColor = UiTheme.Hex(0xFFFFFF, 46) };
            s.top = _card == 1 ? UiTheme.Hex(0x38BDF8) : _card == 2 ? UiTheme.Hex(0x6D28D9) : _card == 3 ? UiTheme.Hex(0x3B0764) : _card == 4 ? UiTheme.Hex(0x9D174D) : UiTheme.Hex(0x1E1B4B);
            s.bottom = _card == 1 ? UiTheme.Hex(0x4338CA) : _card == 2 ? UiTheme.Hex(0x0F172A) : _card == 3 ? UiTheme.Hex(0x0B0618) : _card == 4 ? UiTheme.Hex(0x3B0764) : UiTheme.Hex(0x0B0618);
            _back.Style = s;
            for (int i = 0; i < _bits.Length; i++)
            {
                _bits[i].Icon = _things[i];
                _bits[i].Overlay = _card == 3 ? UiTheme.Hex(0x120A2A, 245) : UiTheme.Clear;
                _bits[i].color = UiTheme.White;
                Ui.Show(_bits[i], _card != 1 && _card != 2);
                float size = _card == 4 ? 190f : _card == 3 ? 230f : 80f;
                _bits[i].rectTransform.sizeDelta = new Vector2(size, size);
            }
            Ui.Show(_question, _card == 3);
            Ui.Show(_bubble, _card == 1);
            Ui.Show(_second, _card != 3 && _card != 4);
            Ui.Show(_main, _card != 3 && _card != 4);
            _second.Overlay = _main.Overlay = UiTheme.Clear;
            _main.color = _second.color = UiTheme.White;
            _main.transform.localRotation = _second.transform.localRotation = Quaternion.identity;
            _main.transform.localScale = _second.transform.localScale = Vector3.one;
            string look = "look_" + sim.Cosmetics.Selected(CosmeticKind.ByteLook).id;
            _main.Icon = _card == 0 ? "nova" : _card == 1 ? look : "shop";
            _second.Icon = _card == 0 ? look : "box";
        }

        public override void Relocalize()
        {
            SetTitle(L.Get("ui.house.title"));
            _mark.Text = L.Get("ui.house.mark");
            _title.Text = _card == 0 ? "NOVA GAMES" : _card == 1 ? L.Get("ui.house.byte") : _card == 2 ? "MONSTER MART" : _card == 3 ? L.Get("ui.house.guest") : "NOVA COLLECTION";
            _title.Gradient(UiTheme.White, _card == 1 ? UiTheme.Hex(0xBFF7B0) : UiTheme.Gold);
            _line.Text = _card == 0 ? "Small Studio. Big Worlds." : L.Get("ui.house.line" + _card);
            _bubbleText.Text = L.Get("ui.house.speech");
            _shown = -1;
        }

        public override void Tick(float dt)
        {
            _time += dt;
            _bar.Value = Mathf.Clamp01(_time / Length);
            int left = Mathf.Max(0, Mathf.CeilToInt(Length - _time));
            if (left != _shown)
            {
                _shown = left;
                RewardItem reward = HouseAdsManager.RewardOf(_card);
                string amount = (reward.kind == RewardKind.Coins ? "<coin> " : "<crystal> ") + Art.Amount(Game.Sim, reward);
                _claim.Label.Text = left > 0 ? L.Get("ui.house.wait", left) + "   " + amount : L.Get("ui.claim") + "   " + amount;
                _claim.Shape.Style = left > 0 ? UiTheme.ButtonGrey() : UiTheme.ButtonGreen();
                if (left == 0) _claim.Celebrate();
            }
            float t = _time;
            _title.transform.localScale = Vector3.one * Mathf.Max(0.001f, Tween.Evaluate(Ease.OutBack, Mathf.Clamp01((t - 1.4f) * 2.5f)));
            _line.color = new Color(1f, 1f, 1f, Mathf.Clamp01((t - 2.2f) * 2f));
            switch (_card)
            {
                case 0: Studio(t); break;
                case 1: Gift(t); break;
                case 2: Growth(t); break;
                case 3: Unknown(t); break;
                default: Collection(t); break;
            }
        }

        /// <summary>Звёзды слетаются в фиолетовую звезду-логотип, Байт пролетает мимо.</summary>
        private void Studio(float t)
        {
            float k = Mathf.Clamp01(t / 1.3f), e = Tween.Evaluate(Ease.InCubic, k);
            for (int i = 0; i < _bits.Length; i++)
            {
                float a = i * Mathf.PI * 2f / _bits.Length + e * 2.4f, r = Mathf.Lerp(470f, 0f, e);
                _bits[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a) * r, 110f + Mathf.Sin(a) * r);
                _bits[i].color = new Color(0.86f, 0.62f, 1f, k < 1f ? Mathf.Clamp01(t * 3f) : 0f);
            }
            float s = Tween.Evaluate(Ease.OutElastic, Mathf.Clamp01((t - 1.2f) * 0.9f));
            _main.rectTransform.anchoredPosition = new Vector2(0f, 110f);
            _main.transform.localScale = Vector3.one * Mathf.Max(0.001f, s * (1f + 0.03f * Mathf.Sin(t * 3f)));
            float fly = Mathf.Clamp01((t - 2.6f) / 3f);
            _second.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-640f, 640f, fly), 250f + Mathf.Sin(fly * 9f) * 60f);
            _second.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(fly * 9f) * -14f);
            _second.transform.localScale = Vector3.one * 0.7f;
        }

        /// <summary>Коробка вздрагивает, и из неё выскакивает Байт.</summary>
        private void Gift(float t)
        {
            float shake = t < 1.3f ? Mathf.Sin(t * 40f) * 10f * Mathf.Clamp01(t) : 0f;
            _second.rectTransform.anchoredPosition = new Vector2(0f, -120f);
            _second.transform.localRotation = Quaternion.Euler(0f, 0f, shake);
            float k = Tween.Evaluate(Ease.OutBack, Mathf.Clamp01((t - 1.3f) * 1.6f));
            _main.rectTransform.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(-120f, 90f, k) + (t > 2f ? Mathf.Sin(t * 3f) * 12f : 0f));
            _main.transform.localScale = Vector3.one * Mathf.Max(0.001f, k);
            _bubble.transform.localScale = Vector3.one * Mathf.Max(0.001f, Tween.Evaluate(Ease.OutBack, Mathf.Clamp01((t - 1.9f) * 3f)));
        }

        /// <summary>Гараж превращается в космическую империю.</summary>
        private void Growth(float t)
        {
            string[] steps = { "shop", "world_2", "world_4", "world_6", "world_8", "world_10" };
            float at = Mathf.Min(steps.Length - 1.001f, t / Length * steps.Length * 1.05f);
            int i = Mathf.Clamp((int)at, 0, steps.Length - 1);
            float f = at - i;
            _main.Icon = steps[i];
            _main.rectTransform.anchoredPosition = new Vector2(0f, 110f);
            _main.transform.localScale = Vector3.one * (1f + 0.06f * i) * Mathf.Max(0.001f, Tween.Evaluate(Ease.OutBack, Mathf.Clamp01(f * 4f)));
            _second.Icon = i > 0 ? steps[i - 1] : "";
            _second.rectTransform.anchoredPosition = new Vector2(0f, 110f);
            _second.transform.localScale = Vector3.one * (1f + f * 1.5f);
            _second.color = new Color(1f, 1f, 1f, Mathf.Clamp01(0.7f - f * 3f));
        }

        /// <summary>В темноте проходят силуэты незнакомых покупателей.</summary>
        private void Unknown(float t)
        {
            for (int i = 0; i < _bits.Length; i++)
            {
                float x = Mathf.Repeat(i * 210f - t * (i % 2 == 0 ? 130f : 90f), 1680f) - 840f;
                _bits[i].rectTransform.anchoredPosition = new Vector2(x, i % 2 == 0 ? 190f : -20f);
                Ui.Show(_bits[i], i < 12);
            }
            _question.transform.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(t * 3f));
        }

        /// <summary>Вещи из коллекции едут каруселью.</summary>
        private void Collection(float t)
        {
            for (int i = 0; i < _bits.Length; i++)
            {
                float a = i * Mathf.PI * 2f / 7f + t * (i < 7 ? 0.7f : -0.5f), depth = Mathf.Sin(a);
                _bits[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a) * 340f, (i < 7 ? 220f : -10f) - depth * 46f);
                _bits[i].transform.localScale = Vector3.one * (0.86f + 0.22f * -depth + 0.1f);
                _bits[i].color = new Color(1f, 1f, 1f, 0.72f - 0.28f * depth);
            }
        }

        private void Claim()
        {
            if (_time < Length || _taken) { _claim.Refuse(); return; }
            _taken = true;
            List<GrantedReward> given = Game.Sim.HouseAds.Finish(_card);
            Close();
            if (given == null) return;
            Game.SaveNow();
            Game.Ui.Reward.Show("nova", L.Get("ui.house.title"), "NOVA GAMES", L.Get("ui.house.thanks"), UiTheme.Neon, given, false);
        }
    }
}
