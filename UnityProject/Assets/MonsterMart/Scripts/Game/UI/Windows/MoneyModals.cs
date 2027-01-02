using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>«С возвращением, босс!»: сколько магазин заработал без игрока. Доход не пропадёт, даже если окно закрыть.</summary>
    public sealed class OfflineModal : Modal
    {
        private const int Rows = 4, Chips = 6;
        private readonly UiRays _rays;
        private readonly UiIcon _byte;
        private readonly GameText _speech, _profit, _limit;
        private readonly GameText[] _names = new GameText[Rows], _values = new GameText[Rows];
        private readonly UiShape[] _chips = new UiShape[Chips];
        private readonly GameText[] _chipTexts = new GameText[Chips];
        private readonly UiButton _claim, _double;
        private float _time;
        private bool _taken, _ad;
        private int _bonuses;

        public OfflineModal(GameManager game, UiLayer layer) : base(game, layer, "Offline", 920f, 1290f, true)
        {
            _rays = RewardModal.Rays(Behind, 1700f, 12);
            _rays.color = UiTheme.Hex(0xFFD447, 80);
            _byte = Ui.Icon("Byte", Window, "look_byte_classic").Place(Ui.TopLeft, 30f, -66f, 220f, 220f);
            UiShape bubble = Ui.Panel("Bubble", Window, new ShapeStyle { top = UiTheme.White, bottom = UiTheme.Hex(0xE9DFFF), line = UiTheme.Hex(0x6BE04E), radius = 34f, border = 5f }).Row(262f, 92f, 40f, 150f);
            _speech = Ui.Label("Text", bubble.transform, "", 33f, UiTheme.Hex(0x2B1660), TextAnchor.MiddleCenter).Stretch(22f, 10f, 22f, 12f);
            _speech.Wrap = true;
            _speech.Shrink = true;
            UiShape sum = Ui.Panel("Sum", Window, UiTheme.CardGold()).Row(40f, 296f, 40f, 170f);
            Ui.Icon("Coins", sum.transform, "coins").Place(Ui.Left, 18f, 0f, 146f, 146f);
            _profit = Ui.Title("Profit", sum.transform, "", 86f, UiTheme.White).Stretch(176f, 6f, 30f, 10f);
            _profit.Gradient(UiTheme.White, UiTheme.Gold);
            _profit.Shrink = true;
            string[] icons = { "clock", "truck", "users", "box" };
            for (int i = 0; i < Rows; i++)
            {
                UiShape row = Ui.Panel("Row" + i, Window, i % 2 == 0 ? UiTheme.Slot(22f) : new ShapeStyle { radius = 22f }).Row(40f, 486f + i * 78f, 40f, 72f);
                Ui.Icon("Icon", row.transform, icons[i]).Place(Ui.Left, 16f, 0f, 54f, 54f);
                _names[i] = Ui.Label("Name", row.transform, "", 31f, UiTheme.Hex(0xE3D7FF)).Stretch(86f, 0f, 260f, 0f);
                _names[i].Shrink = true;
                _values[i] = Ui.Title("Value", row.transform, "", 36f, UiTheme.White, TextAnchor.MiddleRight).Place(Ui.Right, -22f, 0f, 240f, 60f);
                _values[i].Shrink = true;
            }
            for (int i = 0; i < Chips; i++)
            {
                _chips[i] = Ui.Panel("Chip" + i, Window, UiTheme.Radius(UiTheme.Slot(), 28f)).Place(Ui.Top, 0f, 0f, 270f, 58f);
                _chipTexts[i] = Ui.Title("Text", _chips[i].transform, "", 27f, UiTheme.Gold).Stretch(8f, 0f, 8f, 0f);
                _chipTexts[i].Shrink = true;
            }
            _limit = Ui.Label("Limit", Window, "", 26f, UiTheme.Muted, TextAnchor.MiddleCenter).Row(40f, 946f, 40f, 66f);
            _limit.Wrap = true;
            _limit.Shrink = true;
            _double = Ui.TextButton("Double", Window, UiTheme.ButtonGold(), "", 38f, WatchAd).Place(Ui.Bottom, 0f, 172f, 760f, 118f);
            _double.Sound = "";
            _double.Label.Shrink = true;
            _claim = Ui.TextButton("Claim", Window, UiTheme.ButtonGreen(), "", 46f, () => Take(false)).Place(Ui.Bottom, 0f, 36f, 760f, 124f);
            _claim.Sound = "";
            _claim.Label.Shrink = true;
        }

        public bool Open()
        {
            if (Game.Sim.Offline.Pending == null) return false;
            _taken = false;
            _time = 0f;
            Appear();
            return true;
        }

        public override void Relocalize()
        {
            OfflineReport r = Game.Sim.Offline.Pending;
            if (r == null) return;
            SetTitle(L.Get("ui.offline.title"));
            _byte.Icon = "look_" + Game.Sim.Cosmetics.Selected(CosmeticKind.ByteLook).id;
            _speech.Text = L.Get("byte.offline");
            _values[0].Text = Long(r.AbsentSeconds);
            _values[1].Text = Long(r.PaidSeconds);
            _values[2].Text = L.Num(r.Customers);
            _values[3].Text = L.Num(r.Goods);
            _names[0].Text = L.Get("ui.offline.absent");
            _names[1].Text = L.Get("ui.offline.paid");
            _names[2].Text = L.Get("ui.offline.customers");
            _names[3].Text = L.Get("ui.offline.goods");
            _limit.Text = L.Get("ui.offline.about", NumberFormatter.Percent(Game.Sim.Config.offline.share), L.Num(Game.Sim.Config.offline.maxSeconds / 3600d));
            _claim.Label.Text = L.Get("ui.offline.claim");
            _double.Label.Text = L.Get("ui.offline.double");
            int n = 0;
            foreach (MultiplierManager.Entry e in Game.Sim.Multipliers.Entries)
            {
                if (e.Kind != BonusKind.Money || e.Id == "boost" || e.Id == "admin" || n >= Chips) continue;
                _chipTexts[n++].Text = L.Get("bonus." + e.Id) + " ×" + NumberFormatter.Decimal(e.Value, 2);
            }
            for (int i = 0; i < Chips; i++)
            {
                Ui.Show(_chips[i], i < n);
                if (i >= n) continue;
                int row = i / 3, inRow = Mathf.Min(3, n - row * 3);
                _chips[i].rectTransform.anchoredPosition = new Vector2((i % 3 - (inRow - 1) * 0.5f) * 280f, -812f - row * 64f);
            }
            _bonuses = n;
            Arrange(CanDouble);
            PaintProfit(1f);
        }

        /// <summary>Удвоить можно, только если есть интернет и готовый ролик.</summary>
        private bool CanDouble { get { return Game.Sim.Network.IsOnline && Game.Sim.Ads.CanShow(AdOffer.OfflineDouble); } }

        /// <summary>Окно ровно такой высоты, чтобы внутри не оставалось пустого места.</summary>
        private void Arrange(bool ad)
        {
            _ad = ad;
            float y = 812f + (_bonuses + 2) / 3 * 64f;
            _limit.Row(40f, y, 40f, 66f);
            Ui.Show(_double, ad);
            SetHeight(y + 66f + (ad ? 136f : 0f) + 184f);
        }
        /// <summary>«6 ч 20 мин»: в этом окне важны часы, а не секунды.</summary>
        private static string Long(double seconds)
        {
            long m = (long)(seconds / 60d);
            if (m >= 1440) return L.Get("ui.time.days", m / 1440, m / 60 % 24);
            return m >= 60 ? L.Get("ui.time.hours", m / 60, m % 60) : L.Get("ui.time.minutes", Math.Max(1, m));
        }

        private void PaintProfit(float k)
        {
            OfflineReport r = Game.Sim.Offline.Pending;
            if (r != null) _profit.Text = "<coin> +" + L.Num(k >= 1f ? r.Profit : (r.Profit * k).Round());
        }

        public override void Tick(float dt)
        {
            if (_time < 0.9f)
            {
                _time += dt;
                PaintProfit(Tween.Evaluate(Ease.OutCubic, Mathf.Clamp01(_time / 0.9f)));
            }
            _rays.transform.localRotation = Quaternion.Euler(0f, 0f, Time.unscaledTime * 12f);
            _byte.rectTransform.anchoredPosition = new Vector2(30f, -66f + Mathf.Sin(Time.unscaledTime * 2.2f) * 8f);
            bool ad = CanDouble;
            if (ad != _ad) Arrange(ad);
        }

        private void WatchAd()
        {
            Game.Sim.Ads.Show(AdOffer.OfflineDouble, watched =>
            {
                if (watched) Take(true);
                else Game.Ui.Toasts.Hint("advert", L.Get("ui.ads.not_watched"));
            });
        }

        private void Take(bool doubled)
        {
            if (_taken) return;
            _taken = true;
            BigNumber sum = Game.Sim.Offline.Claim(doubled);
            Game.MarkDirty();
            AudioManager.Play("reward");
            Haptics.Heavy();
            if (sum.IsPositive) Game.Ui.Flight.Launch("coin", _profit.transform.TransformPoint(_profit.rectTransform.rect.center), Game.Ui.Hud.CoinTarget, 14, 62f, Game.Ui.Hud.PulseCoins);
            Close();
        }
    }

    /// <summary>Перерождение: что сбросится, что останется, сколько ядер даст, и постоянные улучшения за ядра.</summary>
    public sealed class PrestigeModal : ListModal
    {
        private readonly GameText _cores, _count;

        public PrestigeModal(GameManager game, UiLayer layer) : base(game, layer, "Prestige", "ui.prestige.title", 980f, 1660f, null, 112f, 0f)
        {
            UiShape plate = Ui.Panel("Plate", Head, UiTheme.Card()).Stretch();
            Ui.Icon("Core", plate.transform, "core").Place(Ui.Left, 16f, 0f, 96f, 96f);
            _cores = Ui.Title("Cores", plate.transform, "", 46f, UiTheme.White, TextAnchor.MiddleLeft).Stretch(126f, 0f, 400f, 0f);
            _cores.Shrink = true;
            _count = Ui.Label("Count", plate.transform, "", 29f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleRight).Place(Ui.Right, -24f, 0f, 380f, 80f);
            _count.Wrap = true;
            _count.Shrink = true;
        }

        protected override void Fill()
        {
            Flow.Note(L.Get("ui.prestige.about"), 30f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperCenter);
            Flow.Add("Offer", 250f, root =>
            {
                UiShape card = Ui.Panel("Card", root, UiTheme.CardGold()).Stretch();
                GameText gain = Ui.Title("Gain", card.transform, "", 60f, UiTheme.White).Row(20f, 14f, 20f, 82f);
                gain.Gradient(UiTheme.White, UiTheme.Neon);
                gain.Shrink = true;
                GameText hint = Ui.Label("Hint", card.transform, "", 27f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleCenter).Row(24f, 94f, 24f, 40f);
                hint.Shrink = true;
                UiButton go = Ui.TextButton("Go", card.transform, UiTheme.ButtonGold(), L.Get("ui.prestige.go"), 42f, Ask).Place(Ui.Bottom, 0f, 14f, 560f, 104f);
                go.Sound = "";
                go.Label.Shrink = true;
                UiBar bar = Ui.Bar("Bar", card.transform).Place(Ui.Bottom, 0f, 40f, 640f, 48f);
                GameText text = Ui.Title("Text", bar.transform, "", 27f, UiTheme.White).Stretch(8f, 0f, 8f, 0f);
                return () =>
                {
                    PrestigeManager p = Sim.Prestige;
                    long cores = p.PotentialCores;
                    bool can = p.CanPerform;
                    gain.Text = "+" + L.Num(cores) + " <core>";
                    int level = Sim.Building.ShopLevel, need = Sim.Config.prestige.requiredShopLevel;
                    hint.Text = can ? L.Get("ui.prestige.earned", L.Num(Sim.Stats.RunEarned)) : p.IsOpen ? L.Get("ui.prestige.more") : L.Get("ui.prestige.locked", need);
                    Ui.Show(go, can);
                    Ui.Show(bar, !can);
                    bar.Value = Mathf.Min(1f, level / (float)need);
                    text.Text = Mathf.Min(level, need) + " / " + need;
                };
            });
            Flow.Add("Lists", 470f, root =>
            {
                List(root, 0, "ui.prestige.lost", "ui.prestige.lost_list", UiTheme.Hex(0xFF7A8F));
                List(root, 1, "ui.prestige.kept", "ui.prestige.kept_list", UiTheme.Green);
                return null;
            });
            Flow.Heading(L.Get("ui.prestige.upgrades"));
            foreach (PrestigeUpgradeDefinition definition in Sim.Database.prestige)
            {
                PrestigeUpgradeDefinition d = definition;
                Flow.Add("Upgrade", 172f, root =>
                {
                    RowCard card = null;
                    card = new RowCard(root, 172f, IconOf(d.id), 240f, () => Buy(d, card));
                    card.Name.Text = L.Get("prestige." + d.id);
                    return () =>
                    {
                        PrestigeManager p = Sim.Prestige;
                        int level = p.Level(d.id);
                        bool max = level >= d.maxLevel;
                        string now = "×" + NumberFormatter.Decimal(p.FactorAt(d.id, level), 2);
                        card.Text.Text = L.Get("ui.level_short", level) + "   " + now + (max ? "" : " <next> <#73FF57>×" + NumberFormatter.Decimal(p.FactorAt(d.id, level + 1), 2) + "</>");
                        if (max) card.SetButton(ButtonLook.Done, "", "");
                        else card.SetButton(Sim.Wallet.PrestigeCores >= p.CostOf(d) ? ButtonLook.Green : ButtonLook.Grey, L.Get("ui.buy"), "<core> " + L.Num(p.CostOf(d)));
                    };
                });
            }
        }

        private static void List(RectTransform root, int column, string title, string items, Color32 color)
        {
            UiShape card = Ui.Panel("List" + column, root, UiTheme.Card());
            RectTransform rt = card.rectTransform;
            rt.anchorMin = new Vector2(column * 0.5f, 0f);
            rt.anchorMax = new Vector2(column * 0.5f + 0.5f, 1f);
            rt.offsetMin = new Vector2(column == 0 ? 0f : 7f, 0f);
            rt.offsetMax = new Vector2(column == 0 ? -7f : 0f, 0f);
            GameText t = Ui.Title("Title", card.transform, L.Get(title), 34f, color).Row(14f, 12f, 14f, 50f);
            t.Shrink = true;
            GameText list = Ui.Label("Items", card.transform, L.Get(items), 28f, UiTheme.White, TextAnchor.UpperLeft).Stretch(24f, 74f, 16f, 14f);
            list.Wrap = true;
            list.Shrink = true;
            list.LineSpacing = 1.32f;
        }

        private static string IconOf(string id)
        {
            switch (id)
            {
                case "profit": return "coins";
                case "staff": return "employee_octavia";
                case "storage": return "storage";
                case "customers": return "customer_zombie";
                default: return "cog";
            }
        }

        protected override void Refresh()
        {
            _cores.Text = L.Get("ui.prestige.cores", L.Num(Sim.Wallet.PrestigeCores));
            _count.Text = L.Get("ui.prestige.count", Sim.Prestige.Count);
        }

        private void Buy(PrestigeUpgradeDefinition d, RowCard card)
        {
            if (!Sim.Prestige.Buy(d))
            {
                card.Button.Refuse();
                Game.Ui.Toasts.Hint("core", L.Get("ui.prestige.need_cores"));
                return;
            }
            Game.MarkDirty();
            card.Button.Celebrate();
            AudioManager.Play("upgrade");
            Haptics.Light();
        }

        private void Ask()
        {
            if (!Sim.Prestige.CanPerform) return;
            Game.Ui.Confirm.Ask("core", L.Get("ui.prestige.title"), L.Get("ui.prestige.confirm", L.Num(Sim.Prestige.PotentialCores)), L.Get("ui.prestige.go"), true, 4f, () =>
            {
                long cores = Sim.Prestige.PotentialCores;
                Game.Ui.CloseSheet();
                if (!Sim.Prestige.Perform()) return;
                Game.SaveNow();
                Close();
                var list = new List<GrantedReward> { new GrantedReward { Kind = RewardKind.Cores, Amount = cores, Id = "" } };
                Game.Ui.Reward.Show("core", L.Get("ui.prestige.title"), L.Get("ui.prestige.done"), L.Get("ui.prestige.done_text"), UiTheme.Neon, list, false);
            });
        }
    }

    /// <summary>Все действующие множители денег и опыта в одном месте.</summary>
    public sealed class BonusModal : ListModal
    {
        private static readonly RewardKind[] Boosts = { RewardKind.MoneyBoost, RewardKind.ExperienceBoost, RewardKind.StaffBoost, RewardKind.FreeDelivery };
        private readonly GameText _money, _xp;
        private int _signature;

        public BonusModal(GameManager game, UiLayer layer) : base(game, layer, "Bonuses", "ui.bonus.title", 940f, 1500f, null, 170f, 116f)
        {
            _money = Total(0, "coins", UiTheme.Gold);
            _xp = Total(1, "star", UiTheme.Neon);
            UiButton shop = Ui.TextButton("Shop", Foot, UiTheme.ButtonGold(), "", 38f, () => { Close(); Game.Ui.OpenStore(StorePage.Free); }).Stretch(60f, 0f, 60f, 0f);
            _shop = shop.Label;
            _shop.Shrink = true;
        }

        private readonly GameText _shop;

        private GameText Total(int column, string icon, Color32 color)
        {
            ShapeStyle s = UiTheme.Card();
            s.line = color;
            UiShape card = Ui.Panel("Total" + column, Head, s);
            RectTransform rt = card.rectTransform;
            rt.anchorMin = new Vector2(column * 0.5f, 0f);
            rt.anchorMax = new Vector2(column * 0.5f + 0.5f, 1f);
            rt.offsetMin = new Vector2(column == 0 ? 0f : 7f, 0f);
            rt.offsetMax = new Vector2(column == 0 ? -7f : 0f, 0f);
            Ui.Icon("Icon", card.transform, icon).Place(Ui.Left, 14f, 0f, 124f, 124f);
            GameText t = Ui.Title("Value", card.transform, "", 60f, UiTheme.White).Stretch(144f, 6f, 16f, 6f);
            t.Gradient(UiTheme.White, color);
            t.Shrink = true;
            return t;
        }

        private static string IconOf(string id)
        {
            switch (id)
            {
                case "vip": return "crown";
                case "double_money": return "coins";
                case "double_xp": return "star";
                case "worlds": return "planet";
                case "collection": return "album";
                case "prestige": return "core";
                default: return "bolt";
            }
        }

        protected override void Fill()
        {
            Flow.Heading(L.Get("ui.bonus.permanent"));
            int n = 0;
            foreach (string id in new[] { "vip", "double_money", "double_xp", "prestige", "worlds", "collection" })
            {
                double money = 1d, xp = 1d;
                foreach (MultiplierManager.Entry e in Sim.Multipliers.Entries)
                {
                    if (e.Id != id) continue;
                    if (e.Kind == BonusKind.Money) money = e.Value; else xp = e.Value;
                }
                if (money == 1d && xp == 1d) continue;
                n++;
                string key = id;
                Flow.Add("Bonus", 118f, root =>
                {
                    var card = new RowCard(root, 118f, IconOf(key), 0f, null);
                    card.Name.Text = L.Get("bonus." + key);
                    card.Text.Text = (money != 1d ? "<coin> ×" + NumberFormatter.Decimal(money, 2) + "    " : "") + (xp != 1d ? "<star> ×" + NumberFormatter.Decimal(xp, 2) : "");
                    card.Text.Size = 31f;
                    card.Text.color = UiTheme.White;
                    return null;
                });
            }
            if (n == 0) Flow.Note(L.Get("ui.bonus.none"), 29f, UiTheme.Muted, TextAnchor.UpperCenter);
            Flow.Heading(L.Get("ui.bonus.temporary"));
            foreach (RewardKind kind in Boosts)
            {
                RewardKind k = kind;
                Flow.Add("Boost", 138f, root =>
                {
                    var card = new RowCard(root, 138f, Art.Reward(Sim.Database, k, ""), 190f, null);
                    card.Name.Text = L.Get("reward." + k.ToString().ToLowerInvariant());
                    card.Text.Text = L.Get("reward." + k.ToString().ToLowerInvariant() + ".about");
                    GameText left = Ui.Title("Left", card.Shape.transform, "", 40f, UiTheme.White, TextAnchor.MiddleCenter).Place(Ui.Right, -14f, 0f, 190f, 80f);
                    left.Shrink = true;
                    return () =>
                    {
                        double s = Sim.Boosts.Left(k);
                        left.Text = s > 0d ? NumberFormatter.Time(s) : L.Get("ui.bonus.off");
                        left.color = s > 0d ? UiTheme.Green : UiTheme.Muted;
                        card.Icon.Grey = s > 0d ? 0f : 0.9f;
                    };
                });
            }
            Flow.Heading(L.Get("ui.bonus.game"));
            Flow.Add("Combo", 138f, root =>
            {
                var card = new RowCard(root, 138f, "flame", 190f, null);
                card.Name.Text = L.Get("ui.bonus.combo");
                card.Text.Text = L.Get("ui.bonus.combo_about");
                GameText value = Ui.Title("Value", card.Shape.transform, "", 44f, UiTheme.White).Place(Ui.Right, -14f, 0f, 190f, 80f);
                return () => value.Text = "×" + NumberFormatter.Decimal(Sim.Combo.Multiplier, 1);
            });
            Flow.Add("Turbo", 138f, root =>
            {
                var card = new RowCard(root, 138f, "bolt", 190f, null);
                card.Name.Text = "TURBO";
                card.Text.Text = L.Get("ui.bonus.turbo_about");
                GameText value = Ui.Title("Value", card.Shape.transform, "", 40f, UiTheme.White).Place(Ui.Right, -14f, 0f, 190f, 80f);
                value.Shrink = true;
                return () => value.Text = Sim.Combo.TurboActive ? NumberFormatter.Time(Sim.Combo.TurboLeft) : NumberFormatter.Percent(Math.Floor(Sim.Combo.Charge01 * 100d) / 100d);
            });
            Flow.Add("Lucky", 172f, root =>
            {
                var card = new RowCard(root, 172f, "coin", 190f, null);
                card.Name.Text = L.Get("ui.bonus.lucky");
                ClickerConfig cfg = Sim.Config.clicker;
                card.Text.Text = L.Get("ui.bonus.lucky_about", NumberFormatter.Percent(cfg.luckyChance), cfg.luckyPity);
                Ui.Title("Value", card.Shape.transform, "×" + NumberFormatter.Decimal(cfg.luckyProfit, 0), 44f, UiTheme.White).Place(Ui.Right, -14f, 0f, 190f, 80f);
                return null;
            });
            Flow.Note(L.Get("ui.bonus.rule"));
        }

        protected override void Refresh()
        {
            _money.Text = "×" + NumberFormatter.Decimal(Sim.Multipliers.Total(BonusKind.Money), 2);
            _xp.Text = "×" + NumberFormatter.Decimal(Sim.Multipliers.Total(BonusKind.Experience), 2);
            _shop.Text = L.Get("ui.bonus.free");
            int signature = Sim.Multipliers.Entries.Count;
            if (signature == _signature) return;
            _signature = signature;
            Refill(false);
        }
    }

    /// <summary>Сведения о товаре: описание, цены, кто его любит, сколько продано и сколько выручено.</summary>
    public sealed class ProductModal : Modal
    {
        private const int Rows = 8;
        private static readonly string[] Keys = { "ui.product.buy", "ui.product.sell", "ui.product.capacity", "ui.product.delivery", "ui.product.popularity", "ui.product.stored", "ui.product.sold", "ui.product.revenue" };
        private static readonly string[] Icons = { "tag", "coin", "box", "truck", "heart_flat", "storage", "basket", "coins" };
        private readonly UiShape _frame, _badge;
        private readonly UiIcon _icon;
        private readonly GameText _name, _text, _rarity, _loves;
        private readonly GameText[] _values = new GameText[Rows], _names = new GameText[Rows];
        private readonly UiShape[] _fans = new UiShape[5];
        private readonly UiIcon[] _faces = new UiIcon[5];
        private readonly UiButton _back;
        private ProductStock _product;
        private float _refresh;

        public ProductModal(GameManager game, UiLayer layer) : base(game, layer, "Product", 900f, 1390f, true)
        {
            _frame = Ui.Panel("Frame", Window, UiTheme.CardGold()).Place(Ui.TopLeft, 36f, -76f, 290f, 320f);
            _icon = Ui.Icon("Icon", _frame.transform, "").Stretch(12f, 6f, 12f, 58f);
            _icon.Shadow = 0.05f;
            _badge = Ui.Panel("Rarity", _frame.transform, UiTheme.Badge(UiTheme.Violet)).Place(Ui.Bottom, 0f, 10f, 260f, 48f);
            _rarity = Ui.Title("Text", _badge.transform, "", 25f, UiTheme.White).Stretch(8f, 0f, 8f, 0f);
            _rarity.Shrink = true;
            _name = Ui.Title("Name", Window, "", 42f, UiTheme.White, TextAnchor.UpperLeft).Row(350f, 84f, 36f, 100f);
            _name.Wrap = true;
            _name.Shrink = true;
            _text = Ui.Label("Text", Window, "", 29f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperLeft).Row(352f, 188f, 36f, 210f);
            _text.Wrap = true;
            _text.Shrink = true;
            for (int i = 0; i < Rows; i++)
            {
                UiShape row = Ui.Panel("Row" + i, Window, i % 2 == 0 ? UiTheme.Slot(20f) : new ShapeStyle { radius = 20f }).Row(36f, 420f + i * 68f, 36f, 64f);
                Ui.Icon("Icon", row.transform, Icons[i]).Place(Ui.Left, 16f, 0f, 48f, 48f);
                _names[i] = Ui.Label("Name", row.transform, "", 29f, UiTheme.Hex(0xE3D7FF)).Stretch(80f, 0f, 300f, 0f);
                _names[i].Shrink = true;
                _values[i] = Ui.Title("Value", row.transform, "", 32f, UiTheme.White, TextAnchor.MiddleRight).Place(Ui.Right, -20f, 0f, 280f, 56f);
                _values[i].Shrink = true;
            }
            _loves = Ui.Label("Loves", Window, "", 29f, UiTheme.Muted, TextAnchor.MiddleCenter).Row(40f, 974f, 40f, 40f);
            for (int i = 0; i < _fans.Length; i++)
            {
                _fans[i] = Ui.Panel("Fan" + i, Window, UiTheme.Slot(26f)).Place(Ui.Top, 0f, -1020f, 146f, 146f);
                _faces[i] = Ui.Icon("Icon", _fans[i].transform, "").Stretch(4f, 4f, 4f, 4f);
            }
            _back = Ui.TextButton("Return", Window, UiTheme.ButtonViolet(), "", 32f, Return).Place(Ui.Bottom, 0f, 34f, 700f, 104f);
            _back.Sound = "";
            _back.Label.Shrink = true;
        }

        public void Open(ProductStock product)
        {
            _product = product;
            Appear();
        }

        public override void Relocalize()
        {
            if (_product == null) return;
            ProductDefinition d = _product.Def;
            SetTitle(L.Get("ui.product.title"));
            Color32 color = Art.Of(d.rarity);
            ShapeStyle s = UiTheme.CardGold();
            s.line = color;
            s.shadow = new Color32(color.r, color.g, color.b, 80);
            _frame.Style = s;
            _badge.Style = UiTheme.Badge(Color32.Lerp(color, UiTheme.Ink, 0.3f));
            _rarity.Text = Art.NameOf(d.rarity);
            _icon.Icon = "product_" + d.id;
            _name.Text = L.Get(d.NameKey);
            _text.Text = L.Get(d.DescriptionKey);
            for (int i = 0; i < Rows; i++) _names[i].Text = L.Get(Keys[i]);
            int n = 0;
            foreach (string id in d.lovedBy)
            {
                if (n >= _fans.Length) break;
                CustomerDefinition c = Game.Sim.Database.Customer(id);
                if (c == null) continue;
                _faces[n].Icon = "customer_" + id;
                _faces[n].Overlay = Game.Sim.Stats.Visits(id) > 0 ? UiTheme.Clear : UiTheme.Hex(0x160B33, 240);
                n++;
            }
            _loves.Text = n > 0 ? L.Get("ui.product.fans") : "";
            for (int i = 0; i < _fans.Length; i++)
            {
                Ui.Show(_fans[i], i < n);
                _fans[i].rectTransform.anchoredPosition = new Vector2((i - (n - 1) * 0.5f) * 158f, -1020f);
            }
            Refresh();
        }

        private void Refresh()
        {
            GameSimulation sim = Game.Sim;
            ProductDefinition d = _product.Def;
            ShelfState shelf = null;
            foreach (ShelfState s in sim.Building.Shelves) if (s.Built && s.Product == _product && (shelf == null || s.Level > shelf.Level)) shelf = s;
            _values[0].Text = "<coin> " + L.Num(d.purchasePrice);
            _values[1].Text = "<coin> " + L.Num(sim.Economy.ShelfPrice(_product, shelf != null ? shelf.Level : 1));
            _values[2].Text = L.Get("ui.value.units", d.shelfCapacity);
            _values[3].Text = NumberFormatter.Time(sim.Inventory.DeliveryTime(_product));
            _values[4].Text = L.Get(d.popularity < 0.85f ? "ui.grade.low" : d.popularity < 1.1f ? "ui.grade.normal" : d.popularity < 1.35f ? "ui.grade.high" : "ui.grade.top");
            _values[5].Text = L.Num(_product.Stored);
            _values[6].Text = L.Num(_product.SoldTotal);
            _values[7].Text = "<coin> " + L.Num(_product.RevenueTotal);
            bool any = _product.Stored > 0;
            Ui.Show(_back, any);
            if (any) _back.Label.Text = L.Get("ui.product.return", L.Num(_product.Stored), L.Num(sim.Inventory.ReturnPrice(_product) * _product.Stored));
        }

        private void Return()
        {
            if (Game.Sim.Inventory.ReturnToSupplier(_product, _product.Stored) <= 0) { _back.Refuse(); return; }
            Game.MarkDirty();
            AudioManager.Play("coin");
            Game.Ui.Flight.Launch("coin", _back.transform.position, Game.Ui.Hud.CoinTarget, 6, 54f, Game.Ui.Hud.PulseCoins);
            Refresh();
        }

        public override void Tick(float dt)
        {
            _refresh -= dt;
            if (_refresh > 0f || _product == null) return;
            _refresh = 0.4f;
            Refresh();
        }
    }
}
