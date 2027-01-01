using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Магазин: одна длинная витрина с разделами. Состав каждого набора и цена видны заранее,
    /// подарки и реклама — только по желанию игрока, коды — в самом низу.
    /// </summary>
    public sealed class StoreSheet : Sheet
    {
        private const int Columns = 4;
        private const float TileHeight = 268f;
        private static readonly string[] Icons = { "star", "crown", "coins", "chest", "crystal", "byte", "bucket", "register", "ticket", "gift", "advert", "key" };
        private static readonly CosmeticKind[] Decoration =
        {
            CosmeticKind.Floor, CosmeticKind.Wall, CosmeticKind.Lighting, CosmeticKind.Sign, CosmeticKind.Furniture,
            CosmeticKind.SaleEffect, CosmeticKind.Frame, CosmeticKind.Title, CosmeticKind.Cart, CosmeticKind.Sticker
        };

        private readonly UiFlow _flow;
        private readonly UiStrip _strip;
        private readonly UiFlow.Block[] _pages = new UiFlow.Block[Icons.Length];
        private float _hold, _slow;
        private bool _dirty;

        public StoreSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Store, "ui.store.title", "bag", 0.86f, 96f)
        {
            _flow = new UiFlow(Scroll);
            _strip = new UiStrip(Head, Icons, 84f, i => { _hold = 0.5f; _flow.ScrollTo(_pages[i]); });
            _strip.View.Stretch(0f, 0f, 0f, 0f);
            Sim.Cosmetics.Unlocked += c => _dirty = true;
            Sim.Purchases.Bought += (item, list) => _dirty = true;
            Sim.LimitedShop.Bought += (pack, list) => _dirty = true;
        }

        /// <summary>Сразу показать нужный раздел.</summary>
        public void Go(StorePage page)
        {
            _hold = 0.4f;
            _strip.Select((int)page);
            _flow.JumpTo(_pages[(int)page]);
        }

        public override void Relocalize()
        {
            base.Relocalize();
            if (!Visible) return;
            Fill();
        }

        protected override void OnShown()
        {
            _strip.Select(0);
            _hold = 0.3f;
        }

        private void Fill()
        {
            _dirty = false;
            _flow.Clear();
            News();
            Vip();
            Multipliers();
            Bundles();
            Crystals();
            ByteLooks();
            DecorationPage();
            CheckoutPage();
            Limited();
            Free();
            Ads();
            Codes();
            _flow.Layout();
        }

        public override void Refresh()
        {
            if (_dirty)
            {
                float at = Scroll.Position;
                Fill();
                Scroll.JumpTo(at);
            }
            _flow.Tick(true);
        }

        public override void Tick(float dt)
        {
            base.Tick(dt);
            _flow.Tick(false);
            _slow -= dt;
            if (_slow <= 0f)
            {
                _slow = 0.5f;
                _strip.SetDot((int)StorePage.Free, Sim.Daily.CanClaim || Sim.LevelRoad.Ready > 0 || Sim.HouseAds.CanShow);
            }
            _hold -= dt;
            if (_hold > 0f) return;
            int page = 0;
            float at = Scroll.Position + 130f;
            for (int i = 0; i < _pages.Length; i++) if (_pages[i].Top <= at) page = i;
            if (Scroll.AtEnd) page = _pages.Length - 1;
            _strip.Select(page);
        }

        // Общие части -----------------------------------------------------------------------

        private void Page(StorePage page)
        {
            string icon = Icons[(int)page], title = L.Get("ui.store.page." + page.ToString().ToLowerInvariant());
            _pages[(int)page] = _flow.Add("Page" + page, 84f, root =>
            {
                Ui.Icon("Icon", root, icon).Place(Ui.Left, Ui.Centre, 46f, -4f, 84f, 84f);
                GameText t = Ui.Title("Text", root, title, 42f, UiTheme.White, TextAnchor.MiddleLeft).Stretch(98f, 8f, 14f, 0f);
                t.Gradient(UiTheme.White, UiTheme.Gold);
                t.Shrink = true;
                return null;
            });
        }

        private void SubHeading(string text)
        {
            _flow.Heading(text, UiTheme.Hex(0xD9C4FF));
        }

        /// <summary>Широкая витрина: цвета набора, большая картинка, содержимое и цена.</summary>
        private void Showcase(string name, string text, string icon, Color32 a, Color32 b, IList<RewardItem> rewards, Func<string> price, Func<bool> live, Action click)
        {
            _flow.Add("Showcase", 330f, root =>
            {
                Color32 dark = UiTheme.Hex(0x170C36);
                var style = new ShapeStyle { top = Color32.Lerp(a, dark, 0.35f), bottom = Color32.Lerp(b, dark, 0.62f), line = Color32.Lerp(a, UiTheme.White, 0.35f), radius = 36f, border = 5f, shadow = new Color32(a.r, a.g, a.b, 70), shadowBlur = 18f, dots = 44f, dotColor = new Color32(255, 255, 255, 16) };
                UiButton card = Ui.Button("Card", root, style, click);
                ((RectTransform)card.transform).Stretch();
                card.Content.Stretch();
                UiRays rays = RewardModal.Rays(card.Content, 420f, 10);
                rays.Place(Ui.Left, Ui.Centre, 156f, 8f, 420f, 420f);
                rays.color = new Color32(255, 255, 255, 34);
                UiIcon main = Ui.Icon("Icon", card.Content, icon).Place(Ui.Left, Ui.Centre, 156f, 8f, 250f, 250f);
                main.Shadow = 0.05f;
                GameText title = Ui.Title("Name", card.Content, name, 42f, UiTheme.White, TextAnchor.MiddleLeft).Row(306f, 16f, 24f, 56f);
                title.Shrink = true;
                GameText line = Ui.Label("Text", card.Content, text, 27f, UiTheme.Hex(0xEDE4FF), TextAnchor.UpperLeft).Row(306f, 74f, 24f, 70f);
                line.Wrap = true;
                line.Shrink = true;
                RectTransform strip = Ui.Node("Rewards", card.Content).Row(306f, 150f, 300f, 156f);
                new RewardStrip(strip, 3, 116f, 142f, 0f).Show(Sim, rewards);
                UiShape button = Ui.Panel("Price", card.Content, UiTheme.ButtonBlue()).Place(Ui.BottomRight, -20f, 32f, 262f, 106f);
                GameText cost = Ui.Title("Text", button.transform, "", 40f, UiTheme.White).Stretch(8f, 0f, 8f, 11f);
                cost.Shrink = true;
                cost.Wrap = true;
                int shown = -1;
                return () =>
                {
                    cost.Text = price();
                    int now = live() ? 1 : 0;
                    if (now == shown) return;
                    shown = now;
                    button.Style = now == 1 ? UiTheme.ButtonBlue() : UiTheme.ButtonGrey();
                };
            });
        }

        private void PackShow(PackDefinition p)
        {
            Showcase(L.Get(p.NameKey), p.season.Length > 0 ? L.Get("ui.store.season_set", L.Get("season." + p.season)) : L.Get("ui.store.set_about"),
                p.season.Length > 0 ? Art.Season(p.season) : Art.Reward(Sim.Database, p.rewards[0].kind, p.rewards[0].id), UiTheme.Parse(p.color), UiTheme.Parse(p.color2), p.rewards,
                () => PackPrice(p), () => !Sim.LimitedShop.Owns(p) && Sim.LimitedShop.IsAvailable(p), () => Game.Ui.Set.Open(p));
        }

        private string PackPrice(PackDefinition p)
        {
            return Sim.LimitedShop.Owns(p) ? L.Get("ui.store.owned") : Sim.LimitedShop.IsAvailable(p) ? "<crystal> " + L.Num(p.crystals) : L.Get("ui.store.not_now");
        }

        private string ItemPrice(StoreItemDefinition s)
        {
            return Sim.Purchases.Owns(s) ? L.Get("ui.store.owned") : Sim.Purchases.Backend.Ready ? Shopping.Price(Sim, s) : L.Get("ui.store.soon");
        }

        private bool ItemLive(StoreItemDefinition s) { return !Sim.Purchases.Owns(s) && Sim.Purchases.Backend.Ready; }

        /// <summary>Премиальная покупка строкой: название, что внутри, цена.</summary>
        private void Item(StoreItemDefinition s)
        {
            _flow.Add("Item_" + s.id, 172f, root =>
            {
                var card = new RowCard(root, 172f, Art.Store(s.id), 250f, () => Game.Ui.Set.Open(s));
                card.Name.Text = L.Get(s.NameKey);
                card.Text.Text = L.Get(s.DescriptionKey);
                return () =>
                {
                    if (Sim.Purchases.Owns(s)) card.SetButton(ButtonLook.Done, "", "");
                    else card.SetButton(ItemLive(s) ? ButtonLook.Green : ButtonLook.Grey, "", ItemPrice(s));
                };
            });
        }

        private void ItemsOf(StoreSection section)
        {
            foreach (StoreItemDefinition s in Sim.Database.store) if (s.section == section) Item(s);
        }

        private void Item(string id)
        {
            StoreItemDefinition s = Sim.Database.StoreItem(id);
            if (s != null) Item(s);
        }

        /// <summary>Сетка вещей одного вида.</summary>
        private void Looks(CosmeticKind kind)
        {
            var list = new List<CosmeticDefinition>();
            foreach (CosmeticDefinition c in Sim.Database.cosmetics) if (c.kind == kind) list.Add(c);
            for (int i = 0; i < list.Count; i += Columns)
            {
                int from = i;
                _flow.Add("Looks", TileHeight, root =>
                {
                    Action all = null;
                    for (int k = 0; k < Columns && from + k < list.Count; k++) all += LookTile(root, k, list[from + k]);
                    return all;
                });
            }
        }

        private Action LookTile(RectTransform root, int column, CosmeticDefinition c)
        {
            var tile = new Tile(root, column, Columns, TileHeight, Art.Look(c), () => Game.Ui.Look.Open(c));
            tile.Name.Text = L.Get(c.NameKey);
            if (Art.IsSwatch(c) && c.color.Length > 0)
            {
                tile.Slot.Style = Art.Swatch(c, 24f);
                // Символ поверх образца маленький: главное здесь — цвет.
                tile.Icon.Place(Ui.Centre, 0f, 0f, 92f, 92f);
                Ui.Show(tile.Icon, c.kind != CosmeticKind.Floor && c.kind != CosmeticKind.Wall);
            }
            return () =>
            {
                bool owned = Sim.Cosmetics.Owns(c.id), selected = Sim.Cosmetics.IsSelected(c), sale = Shopping.ForSale(c), later = c.requiredShopLevel > Sim.Building.ShopLevel;
                tile.Paint(Art.Of(c.rarity), selected, false);
                tile.ShowMark(selected ? "check" : !owned && !sale ? "lock" : null, selected ? UiTheme.Green : UiTheme.White);
                if (selected) tile.SetFoot(ButtonLook.Done, L.Get("ui.look.on"));
                else if (owned) tile.SetFoot(ButtonLook.Green, L.Get("ui.look.wear"));
                else if (!sale) tile.SetFoot(ButtonLook.None, L.Get("ui.look.prize"));
                else if (later) tile.SetFoot(ButtonLook.Grey, "<shop> " + c.requiredShopLevel);
                else tile.SetFoot(c.crystals > 0 ? ButtonLook.Blue : ButtonLook.Gold, Shopping.Price(Sim, c));
            };
        }

        // Разделы ----------------------------------------------------------------------------

        private void News()
        {
            Page(StorePage.News);
            bool any = false;
            long day = Sim.Clock.Day;
            SeasonDefinition season = Sim.Seasons.Current;
            var packs = new List<PackDefinition>();
            foreach (PackDefinition p in Sim.Database.packs)
            {
                if (Sim.LimitedShop.Owns(p)) continue;
                if (p.season.Length == 0) packs.Add(p);
                else if (season != null && p.season == season.id) { PackShow(p); any = true; }
            }
            if (packs.Count > 0) { PackShow(packs[(int)(Math.Abs(day) % packs.Count)]); any = true; }
            var looks = new List<CosmeticDefinition>();
            foreach (CosmeticDefinition c in Sim.Database.cosmetics)
                if (Shopping.ForSale(c) && c.crystals > 0 && c.kind == CosmeticKind.ByteLook && !Sim.Cosmetics.Owns(c.id)) looks.Add(c);
            if (looks.Count > 0)
            {
                CosmeticDefinition c = looks[(int)(Math.Abs(day * 7 + 3) % looks.Count)];
                Color32 color = Art.Of(c.rarity);
                Showcase(L.Get(c.NameKey), L.Get("ui.look.cosmetic_only"), Art.Look(c), color, UiTheme.VioletDark, new RewardItem[0],
                    () => Sim.Cosmetics.Owns(c.id) ? L.Get("ui.store.owned") : Shopping.Price(Sim, c), () => !Sim.Cosmetics.Owns(c.id), () => Game.Ui.Look.Open(c));
                any = true;
            }
            if (!any) _flow.Note(L.Get("ui.store.all_owned"));
        }

        /// <summary>Большая золотая карточка VIP: каждое преимущество — отдельной картинкой.</summary>
        private void Vip()
        {
            Page(StorePage.Vip);
            StoreItemDefinition vip = Sim.Database.StoreItem("vip_permanent");
            string[] icons = { "coins", "star", "crown", "logo", "look_sign_vip", "look_byte_vip", "coin", "decor_golden_cart" };
            _flow.Add("Vip", 640f, root =>
            {
                UiButton card = Ui.Button("Card", root, new ShapeStyle { top = UiTheme.Hex(0x8A5A12), bottom = UiTheme.Hex(0x2B1547), line = UiTheme.Gold, radius = 40f, border = 6f, shadow = UiTheme.Hex(0xFFD447, 90), shadowBlur = 26f, dots = 50f, dotColor = UiTheme.Hex(0xFFE9A0, 22) }, () => Game.Ui.Set.Open(vip));
                ((RectTransform)card.transform).Stretch();
                Transform t = card.Content.Stretch();
                UiRays rays = RewardModal.Rays(card.Content, 460f, 12);
                rays.Place(Ui.TopLeft, Ui.Centre, 124f, -92f, 460f, 460f);
                rays.color = UiTheme.Hex(0xFFE27A, 60);
                Ui.Icon("Crown", t, "crown").Place(Ui.TopLeft, Ui.Centre, 124f, -92f, 190f, 190f).Shadow = 0.05f;
                GameText name = Ui.Title("Name", t, L.Get(vip.NameKey), 58f, UiTheme.White, TextAnchor.MiddleLeft).Row(232f, 28f, 24f, 72f);
                name.Gradient(UiTheme.White, UiTheme.Gold);
                name.Shrink = true;
                Ui.Label("Forever", t, L.Get("ui.store.once"), 28f, UiTheme.Hex(0xFFE9A0)).Row(234f, 102f, 24f, 62f).Wrap = true;
                for (int i = 0; i < icons.Length; i++)
                {
                    RectTransform cell = Ui.Panel("Perk" + i, t, UiTheme.Radius(UiTheme.Slot(), 24f)).rectTransform;
                    cell.anchorMin = new Vector2((i % 4) * 0.25f, 1f);
                    cell.anchorMax = new Vector2((i % 4) * 0.25f + 0.25f, 1f);
                    cell.pivot = Ui.Top;
                    float y = -184f - i / 4 * 164f;
                    cell.offsetMin = new Vector2(i % 4 == 0 ? 22f : 7f, y - 152f);
                    cell.offsetMax = new Vector2(i % 4 == 3 ? -22f : -7f, y);
                    Ui.Icon("Icon", cell, icons[i]).Place(Ui.Top, 0f, -4f, 92f, 92f);
                    GameText label = Ui.Label("Text", cell, L.Get("ui.store.perk" + (i + 1)), 24f, UiTheme.White, TextAnchor.MiddleCenter).Row(6f, 92f, 6f, 56f);
                    label.Wrap = true;
                    label.Shrink = true;
                    label.LineSpacing = 1f;
                }
                UiShape button = Ui.Panel("Price", t, UiTheme.ButtonGreen()).Place(Ui.Bottom, 0f, 18f, 520f, 104f);
                GameText cost = Ui.Title("Text", button.transform, "", 44f, UiTheme.White).Stretch(8f, 0f, 8f, 11f);
                cost.Shrink = true;
                int shown = -1;
                return () =>
                {
                    cost.Text = ItemPrice(vip);
                    int now = ItemLive(vip) ? 1 : 0;
                    if (now == shown) return;
                    shown = now;
                    button.Style = now == 1 ? UiTheme.ButtonGreen() : UiTheme.ButtonGrey();
                };
            });
            if (!Sim.Purchases.Backend.Ready) _flow.Note(L.Get("ui.store.soon_text"));
            else if (Sim.Purchases.Backend.IsTest) _flow.Note(L.Get("ui.store.test"), 27f, UiTheme.Gold);
        }

        private void Multipliers()
        {
            Page(StorePage.Multipliers);
            Item("double_money_permanent");
            Item("double_xp_permanent");
            _flow.Note(L.Get("ui.store.multiply"));
            _flow.Add("Totals", 104f, root =>
            {
                UiButton b = Ui.Button("Button", root, UiTheme.Card(), () => Game.Ui.Bonus.Open());
                ((RectTransform)b.transform).Stretch();
                b.Content.Stretch();
                Ui.Icon("Icon", b.Content, "info").Place(Ui.Left, Ui.Centre, 58f, 0f, 58f, 58f);
                GameText t = Ui.Title("Text", b.Content, "", 34f, UiTheme.White, TextAnchor.MiddleLeft).Stretch(110f, 0f, 90f, 0f);
                t.Shrink = true;
                Ui.Icon("Next", b.Content, "next").Place(Ui.Right, Ui.Centre, -48f, 0f, 44f, 44f);
                return () => t.Text = L.Get("ui.store.total", NumberFormatter.Multiplier(Sim.Multipliers.Total(BonusKind.Money)), NumberFormatter.Multiplier(Sim.Multipliers.Total(BonusKind.Experience)));
            });
        }

        private void Bundles()
        {
            Page(StorePage.Bundles);
            foreach (StoreItemDefinition s in Sim.Database.store)
            {
                if (s.section != StoreSection.Bundles) continue;
                StoreItemDefinition item = s;
                Showcase(L.Get(item.NameKey), L.Get(item.DescriptionKey), Art.Store(item.id), UiTheme.Hex(0xFFB020), UiTheme.Hex(0x8B2FC9), item.rewards,
                    () => ItemPrice(item), () => ItemLive(item), () => Game.Ui.Set.Open(item));
            }
        }

        private void Crystals()
        {
            Page(StorePage.Crystals);
            var list = new List<StoreItemDefinition>();
            foreach (StoreItemDefinition s in Sim.Database.store) if (s.section == StoreSection.Crystals) list.Add(s);
            _flow.Add("Crystals", 306f, root =>
            {
                Action all = null;
                for (int i = 0; i < list.Count; i++)
                {
                    StoreItemDefinition s = list[i];
                    var tile = new Tile(root, i, list.Count, 306f, Art.Store(s.id), () => Game.Ui.Set.Open(s));
                    tile.Name.Text = "<crystal> " + L.Num(s.rewards[0].amount);
                    tile.Name.Size = 34f;
                    tile.Paint(UiTheme.Blue, false, false);
                    all += () => tile.SetFoot(ItemLive(s) ? ButtonLook.Green : ButtonLook.Grey, ItemPrice(s));
                }
                return all;
            });
            _flow.Note(L.Get("ui.store.crystals_free"));
        }

        private void ByteLooks()
        {
            Page(StorePage.ByteLooks);
            Item("cyber_byte");
            Looks(CosmeticKind.ByteLook);
        }

        private void DecorationPage()
        {
            Page(StorePage.Decoration);
            Item("neon_furniture");
            Item("galaxy_decoration");
            Item("vip_design");
            foreach (CosmeticKind kind in Decoration)
            {
                SubHeading(L.Get("ui.store.kind." + kind.ToString().ToLowerInvariant()));
                Looks(kind);
            }
        }

        private void CheckoutPage()
        {
            Page(StorePage.Checkouts);
            Item("golden_checkout");
            Looks(CosmeticKind.Checkout);
            _flow.Note(L.Get("ui.look.cosmetic_only"));
        }

        private void Limited()
        {
            Page(StorePage.Limited);
            _flow.Note(L.Get("ui.store.limited_about"));
            foreach (PackDefinition pack in Sim.Database.packs)
            {
                PackDefinition p = pack;
                _flow.Add("Pack_" + p.id, 178f, root =>
                {
                    string icon = p.season.Length > 0 ? Art.Season(p.season) : Art.Reward(Sim.Database, p.rewards[0].kind, p.rewards[0].id);
                    var card = new RowCard(root, 178f, icon, 250f, () => Game.Ui.Set.Open(p));
                    card.Name.Text = L.Get(p.NameKey);
                    card.Slot.Style = Tinted(UiTheme.Parse(p.color), UiTheme.Parse(p.color2));
                    var names = new List<string>();
                    foreach (RewardItem r in p.rewards) names.Add(Art.Amount(Sim, r));
                    string inside = string.Join(", ", names.ToArray());
                    return () =>
                    {
                        bool owned = Sim.LimitedShop.Owns(p), open = Sim.LimitedShop.IsAvailable(p);
                        card.Text.Text = owned || open ? inside : L.Get("ui.store.season_only", L.Get("season." + p.season));
                        if (owned) card.SetButton(ButtonLook.Done, "", "");
                        else card.SetButton(open ? ButtonLook.Blue : ButtonLook.Grey, "", PackPrice(p));
                    };
                });
            }
        }

        private static ShapeStyle Tinted(Color32 a, Color32 b)
        {
            ShapeStyle s = UiTheme.Slot();
            s.top = Color32.Lerp(a, UiTheme.Ink, 0.35f);
            s.bottom = Color32.Lerp(b, UiTheme.Ink, 0.55f);
            s.line = Color32.Lerp(a, UiTheme.White, 0.2f);
            return s;
        }

        private void Gift(string icon, string name, Func<string> text, Func<bool> ready, Func<string> action, Action click)
        {
            _flow.Add("Gift", 158f, root =>
            {
                var card = new RowCard(root, 158f, icon, 270f, click);
                card.Name.Text = name;
                return () =>
                {
                    card.Text.Text = text();
                    card.SetButton(ready() ? ButtonLook.Green : ButtonLook.Violet, "", action());
                };
            });
        }

        private void Free()
        {
            Page(StorePage.Free);
            Gift("gift", L.Get("ui.daily.title"), () => Sim.Daily.CanClaim ? L.Get("ui.store.gift_ready") : Sim.Daily.NeedsInternet ? L.Get("ui.daily.offline") : L.Get("ui.daily.wait", NumberFormatter.Time(Math.Ceiling(Sim.Daily.SecondsLeft))),
                () => Sim.Daily.CanClaim, () => L.Get("ui.open"), () => Game.Ui.Daily.Open());
            Gift("road", L.Get("ui.road.title"), () => L.Get("ui.store.rewards", Sim.LevelRoad.Ready), () => Sim.LevelRoad.Ready > 0, () => L.Get("ui.open"), () => Game.Ui.Road.Open());
            Gift("nova", L.Get("ui.house.title"), () => Sim.HouseAds.LeftToday <= 0 ? L.Get("ui.store.tomorrow") : Sim.HouseAds.SecondsLeft > 0d ? L.Get("ui.store.next_in", NumberFormatter.Time(Math.Ceiling(Sim.HouseAds.SecondsLeft))) : L.Get("ui.store.left", Sim.HouseAds.LeftToday),
                () => Sim.HouseAds.CanShow, () => L.Get("ui.store.watch"), () =>
                {
                    if (!Game.Ui.HouseAd.Open()) Game.Ui.Toasts.Hint("clock", Sim.HouseAds.LeftToday <= 0 ? L.Get("ui.store.tomorrow") : L.Get("ui.store.next_in", NumberFormatter.Time(Math.Ceiling(Sim.HouseAds.SecondsLeft))));
                });
            _flow.Note(L.Get("ui.store.house_about"));
        }

        private void Ads()
        {
            Page(StorePage.Ads);
            _flow.Note(L.Get("ui.store.ads_about"));
            foreach (AdOffer o in new[] { AdOffer.Coins, AdOffer.Crystals, AdOffer.MoneyBoost, AdOffer.ExperienceBoost, AdOffer.FreeDelivery, AdOffer.StaffBoost })
            {
                AdOffer offer = o;
                RewardItem reward = RewardedAdsManager.RewardOf(offer);
                _flow.Add("Ad" + offer, 146f, root =>
                {
                    var card = new RowCard(root, 146f, Art.Reward(Sim.Database, reward.kind, reward.id), 250f, () => Watch(offer));
                    bool plain = reward.kind == RewardKind.Coins || reward.kind == RewardKind.Crystals;
                    return () =>
                    {
                        card.Name.Text = plain ? Art.Amount(Sim, reward) + " " + Art.Name(Sim.Database, reward.kind, reward.id).ToLowerInvariant() : Art.Name(Sim.Database, reward.kind, reward.id);
                        string left = L.Get("ui.store.left", Sim.Ads.LeftToday(offer));
                        card.Text.Text = plain ? left : Art.Amount(Sim, reward) + "\n" + left;
                        bool ready = Sim.Ads.Backend.Ready;
                        card.SetButton(ready && Sim.Ads.CanShow(offer) ? ButtonLook.Green : ButtonLook.Grey, "", L.Get(ready ? "ui.store.watch" : "ui.store.soon"));
                    };
                });
            }
        }

        private void Watch(AdOffer offer)
        {
            if (!Sim.Ads.Backend.Ready) { Game.Ui.Toasts.Show("advert", L.Get("ui.store.soon"), L.Get("ui.store.ads_soon"), UiTheme.Blue, 3.5f); return; }
            if (!Sim.Network.IsOnline) { Game.Ui.Toasts.Hint("wifi_off", L.Get("ui.store.ads_offline")); return; }
            if (Sim.Ads.LeftToday(offer) <= 0) { Game.Ui.Toasts.Hint("clock", L.Get("ui.store.tomorrow")); return; }
            Sim.Ads.Show(offer, done => { if (!done) Game.Ui.Toasts.Hint("advert", L.Get("ui.ads.not_watched")); });
        }

        private void Codes()
        {
            Page(StorePage.Codes);
            _flow.Add("Codes", 128f, root =>
            {
                var card = new RowCard(root, 128f, "key", 250f, () => Game.Ui.Codes.Open());
                card.Name.Text = L.Get("ui.codes.title");
                card.Text.Text = L.Get("ui.codes.hint");
                card.SetButton(ButtonLook.Violet, "", L.Get("ui.codes.enter"));
                return null;
            });
        }
    }
}
