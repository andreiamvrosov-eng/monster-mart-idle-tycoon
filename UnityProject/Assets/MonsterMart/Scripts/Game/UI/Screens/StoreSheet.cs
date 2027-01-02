using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Магазин: короткая витрина. В каждом разделе видно только несколько подходящих вещей, всё остальное
    /// открывает кнопка «Показать все». Состав и цена видны заранее, подарки и реклама — только по желанию
    /// игрока, коды — в самом низу.
    /// </summary>
    public sealed class StoreSheet : Sheet
    {
        private const int Columns = 4;
        private const float TileHeight = 268f;
        /// <summary>Сколько наборов видно, пока список свёрнут.</summary>
        private const int FewSets = 3;
        private static readonly string[] Icons = { "star", "crown", "crystal", "byte", "bucket", "ticket", "gift", "key" };
        private static readonly CosmeticKind[] Decoration =
        {
            CosmeticKind.Floor, CosmeticKind.Wall, CosmeticKind.Lighting, CosmeticKind.Sign, CosmeticKind.Checkout, CosmeticKind.Furniture,
            CosmeticKind.SaleEffect, CosmeticKind.Frame, CosmeticKind.Title, CosmeticKind.Cart, CosmeticKind.Sticker
        };

        private readonly UiFlow _flow;
        private readonly UiStrip _strip;
        private readonly UiFlow.Block[] _pages = new UiFlow.Block[Icons.Length];
        private readonly bool[] _all = new bool[Icons.Length];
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
            for (int i = 0; i < _all.Length; i++) _all[i] = false;
            _dirty = true;
        }

        private void Fill()
        {
            _dirty = false;
            _flow.Clear();
            News();
            Vip();
            Crystals();
            ByteLooks();
            DecorationPage();
            Limited();
            Free();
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

        private bool Whole(StorePage page) { return _all[(int)page]; }

        /// <summary>Кнопка под коротким разделом: показать всё или свернуть обратно.</summary>
        private void More(StorePage page, int count)
        {
            bool whole = Whole(page);
            _flow.Add("More" + page, 92f, root =>
            {
                UiButton b = Ui.TextButton("Button", root, UiTheme.Radius(UiTheme.ButtonGrey(), 30f), whole ? L.Get("ui.store.less") : L.Get("ui.store.all", count), 33f, () => Toggle(page));
                ((RectTransform)b.transform).Stretch(150f, 2f, 150f, 2f);
                b.Label.Shrink = true;
                return null;
            });
        }

        private void Toggle(StorePage page)
        {
            bool whole = _all[(int)page] = !_all[(int)page];
            float at = Scroll.Position;
            Fill();
            _hold = 0.4f;
            // Развёрнутый раздел продолжается с того же места, свёрнутый показывается сначала.
            if (whole) { Scroll.JumpTo(at); _flow.Tick(true); }
            else _flow.JumpTo(_pages[(int)page]);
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

        private void Item(string id)
        {
            StoreItemDefinition s = Sim.Database.StoreItem(id);
            if (s != null) Item(s);
        }

        private List<CosmeticDefinition> OfKind(CosmeticKind kind)
        {
            var list = new List<CosmeticDefinition>();
            foreach (CosmeticDefinition c in Sim.Database.cosmetics) if (c.kind == kind) list.Add(c);
            return list;
        }

        private void Looks(List<CosmeticDefinition> list)
        {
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

        /// <summary>Чем ближе вещь к покупке, тем меньше число: сначала доступные сейчас, от дешёвых к дорогим.</summary>
        private double Distance(CosmeticDefinition c)
        {
            double d = c.crystals > 0 ? c.crystals : c.units * 0.01d;
            if (c.requiredShopLevel > Sim.Building.ShopLevel) d += 1e5d + c.requiredShopLevel;
            if (!Shopping.ForSale(c)) d += 1e6d;
            if (Sim.Cosmetics.Owns(c.id)) d += 1e7d;
            return d;
        }

        private List<CosmeticDefinition> Nearest(List<CosmeticDefinition> from, int count)
        {
            var list = new List<CosmeticDefinition>(from);
            list.Sort((a, b) => { int by = Distance(a).CompareTo(Distance(b)); return by != 0 ? by : string.CompareOrdinal(a.id, b.id); });
            if (list.Count > count) list.RemoveRange(count, list.Count - count);
            return list;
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
            long day = Sim.Clock.Day;
            SeasonDefinition season = Sim.Seasons.Current;
            PackDefinition pack = null;
            var packs = new List<PackDefinition>();
            foreach (PackDefinition p in Sim.Database.packs)
            {
                if (Sim.LimitedShop.Owns(p)) continue;
                if (p.season.Length == 0) packs.Add(p);
                else if (pack == null && season != null && p.season == season.id) pack = p;
            }
            if (pack == null && packs.Count > 0) pack = packs[(int)(Math.Abs(day) % packs.Count)];
            bool any = pack != null;
            if (any) PackShow(pack);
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

        /// <summary>Золотая карточка VIP с главными преимуществами (все — по касанию), под ней множители и наборы.</summary>
        private void Vip()
        {
            Page(StorePage.Vip);
            StoreItemDefinition vip = Sim.Database.StoreItem("vip_permanent");
            string[] icons = { "coins", "star", "look_byte_vip", "decor_golden_cart" };
            int[] perks = { 1, 2, 6, 8 };
            _flow.Add("Vip", 474f, root =>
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
                    cell.anchorMin = new Vector2(i * 0.25f, 1f);
                    cell.anchorMax = new Vector2(i * 0.25f + 0.25f, 1f);
                    cell.pivot = Ui.Top;
                    cell.offsetMin = new Vector2(i == 0 ? 22f : 7f, -336f);
                    cell.offsetMax = new Vector2(i == 3 ? -22f : -7f, -184f);
                    Ui.Icon("Icon", cell, icons[i]).Place(Ui.Top, 0f, -4f, 92f, 92f);
                    GameText label = Ui.Label("Text", cell, L.Get("ui.store.perk" + perks[i]), 24f, UiTheme.White, TextAnchor.MiddleCenter).Row(6f, 92f, 6f, 56f);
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
            var items = new List<StoreItemDefinition>();
            foreach (StoreItemDefinition s in Sim.Database.store)
                if (s != vip && (s.section == StoreSection.Permanent || s.section == StoreSection.Bundles)) items.Add(s);
            Purchases("Boosts", items, 286f, s => L.Get(s.NameKey), 27f);
            _flow.Note(L.Get("ui.store.multiply"));
            if (!Sim.Purchases.Backend.Ready) _flow.Note(L.Get("ui.store.soon_text"));
            else if (Sim.Purchases.Backend.IsTest) _flow.Note(L.Get("ui.store.test"), 27f, UiTheme.Gold);
        }

        /// <summary>Покупки за деньги одним рядом плиток.</summary>
        private void Purchases(string name, List<StoreItemDefinition> list, float height, Func<StoreItemDefinition, string> title, float size)
        {
            _flow.Add(name, height, root =>
            {
                Action all = null;
                for (int i = 0; i < list.Count; i++)
                {
                    StoreItemDefinition s = list[i];
                    var tile = new Tile(root, i, list.Count, height, Art.Store(s.id), () => Game.Ui.Set.Open(s));
                    tile.Name.Text = title(s);
                    tile.Name.Size = size;
                    tile.Paint(s.section == StoreSection.Crystals ? UiTheme.Blue : UiTheme.Gold, false, false);
                    all += () => tile.SetFoot(Sim.Purchases.Owns(s) ? ButtonLook.Done : ItemLive(s) ? ButtonLook.Green : ButtonLook.Grey, ItemPrice(s));
                }
                return all;
            });
        }

        private void Crystals()
        {
            Page(StorePage.Crystals);
            var list = new List<StoreItemDefinition>();
            foreach (StoreItemDefinition s in Sim.Database.store) if (s.section == StoreSection.Crystals) list.Add(s);
            Purchases("Crystals", list, 290f, s => "<crystal> " + L.Num(s.rewards[0].amount), 34f);
            _flow.Note(L.Get("ui.store.crystals_free"));
        }

        private void ByteLooks()
        {
            Page(StorePage.ByteLooks);
            List<CosmeticDefinition> all = OfKind(CosmeticKind.ByteLook);
            if (Whole(StorePage.ByteLooks))
            {
                Item("cyber_byte");
                Looks(all);
            }
            else Looks(Nearest(all, Columns));
            More(StorePage.ByteLooks, all.Count);
        }

        private void DecorationPage()
        {
            Page(StorePage.Decoration);
            int count = 0;
            foreach (CosmeticKind kind in Decoration) count += OfKind(kind).Count;
            if (Whole(StorePage.Decoration))
            {
                Item("golden_checkout");
                Item("neon_furniture");
                Item("galaxy_decoration");
                Item("vip_design");
                foreach (CosmeticKind kind in Decoration)
                {
                    SubHeading(L.Get("ui.store.kind." + kind.ToString().ToLowerInvariant()));
                    Looks(OfKind(kind));
                }
                _flow.Note(L.Get("ui.look.cosmetic_only"));
            }
            else
            {
                // По одной ближайшей вещи разных видов; каждый день первым идёт другой вид.
                var few = new List<CosmeticDefinition>();
                int from = (int)(Math.Abs(Sim.Clock.Day) % Decoration.Length);
                for (int i = 0; i < Decoration.Length; i++) few.AddRange(Nearest(OfKind(Decoration[(from + i) % Decoration.Length]), 1));
                few.RemoveAll(c => Sim.Cosmetics.Owns(c.id) || !Shopping.ForSale(c) || c.requiredShopLevel > Sim.Building.ShopLevel + 5);
                if (few.Count > Columns) few.RemoveRange(Columns, few.Count - Columns);
                if (few.Count > 0) Looks(few);
                else _flow.Note(L.Get("ui.store.all_owned"));
            }
            More(StorePage.Decoration, count);
        }

        private void Limited()
        {
            Page(StorePage.Limited);
            bool whole = Whole(StorePage.Limited);
            if (whole) _flow.Note(L.Get("ui.store.limited_about"));
            var packs = new List<PackDefinition>();
            foreach (PackDefinition pack in Sim.Database.packs)
                if (whole || packs.Count < FewSets && !Sim.LimitedShop.Owns(pack) && Sim.LimitedShop.IsAvailable(pack)) packs.Add(pack);
            foreach (PackDefinition pack in packs)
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
                        card.Text.Text = owned || open ? inside : Shopping.When(Sim, p);
                        if (owned) card.SetButton(ButtonLook.Done, "", "");
                        else card.SetButton(open ? ButtonLook.Blue : ButtonLook.Grey, "", PackPrice(p));
                    };
                });
            }
            if (packs.Count == 0) _flow.Note(L.Get("ui.store.all_owned"));
            More(StorePage.Limited, Sim.Database.packs.Count);
        }

        private static ShapeStyle Tinted(Color32 a, Color32 b)
        {
            ShapeStyle s = UiTheme.Slot();
            s.top = Color32.Lerp(a, UiTheme.Ink, 0.35f);
            s.bottom = Color32.Lerp(b, UiTheme.Ink, 0.55f);
            s.line = Color32.Lerp(a, UiTheme.White, 0.2f);
            return s;
        }

        /// <summary>Подарок плиткой: зелёная кнопка — можно забрать, серая — время или остаток.</summary>
        private Action Gift(RectTransform root, int column, string icon, string name, Func<bool> ready, Func<string> foot, Action click)
        {
            var tile = new Tile(root, column, 3, 286f, icon, click);
            tile.Name.Text = name;
            tile.Name.Size = 28f;
            return () =>
            {
                bool on = ready();
                tile.Paint(on ? UiTheme.Green : UiTheme.Violet, false, false);
                tile.SetFoot(on ? ButtonLook.Green : ButtonLook.Grey, foot());
            };
        }

        private static string Clock(double seconds) { return NumberFormatter.Time(Math.Ceiling(seconds)); }

        private void Free()
        {
            Page(StorePage.Free);
            _flow.Add("Gifts", 286f, root =>
                Gift(root, 0, "gift", L.Get("ui.daily.title"), () => Sim.Daily.CanClaim,
                    () => Sim.Daily.CanClaim || Sim.Daily.NeedsInternet ? L.Get("ui.open") : Clock(Sim.Daily.SecondsLeft), () => Game.Ui.Daily.Open())
                + Gift(root, 1, "road", L.Get("ui.road.title"), () => Sim.LevelRoad.Ready > 0,
                    () => Sim.LevelRoad.Ready > 0 ? L.Get("ui.store.rewards", Sim.LevelRoad.Ready) : L.Get("ui.open"), () => Game.Ui.Road.Open())
                + Gift(root, 2, "nova", L.Get("ui.house.title"), () => Sim.HouseAds.CanShow,
                    () => Sim.HouseAds.CanShow ? L.Get("ui.store.watch") : Sim.HouseAds.LeftToday <= 0 ? "0" : Clock(Sim.HouseAds.SecondsLeft), () =>
                    {
                        if (!Game.Ui.HouseAd.Open()) Game.Ui.Toasts.Hint("clock", Sim.HouseAds.LeftToday <= 0 ? L.Get("ui.store.tomorrow") : L.Get("ui.store.next_in", Clock(Sim.HouseAds.SecondsLeft)));
                    }));
            if (Sim.Ads.Backend.Ready) Ads();
        }

        /// <summary>Награды за ролики. Пока реклама не подключена, раздела нет: кнопка, которая ничего не делает, только мешает.</summary>
        private void Ads()
        {
            SubHeading(L.Get("ui.store.page.ads"));
            AdOffer[] offers = { AdOffer.Coins, AdOffer.Crystals, AdOffer.MoneyBoost, AdOffer.ExperienceBoost, AdOffer.FreeDelivery, AdOffer.StaffBoost };
            for (int i = 0; i < offers.Length; i += 3)
            {
                int from = i;
                _flow.Add("Ads", 286f, root =>
                {
                    Action all = null;
                    for (int k = 0; k < 3; k++) all += AdTile(root, k, offers[from + k]);
                    return all;
                });
            }
            _flow.Note(L.Get("ui.store.ads_about"));
        }

        private Action AdTile(RectTransform root, int column, AdOffer offer)
        {
            RewardItem reward = RewardedAdsManager.RewardOf(offer);
            var tile = new Tile(root, column, 3, 286f, Art.Reward(Sim.Database, reward.kind, reward.id), () => Watch(offer));
            tile.Name.Size = 27f;
            bool plain = reward.kind == RewardKind.Coins || reward.kind == RewardKind.Crystals;
            return () =>
            {
                tile.Name.Text = plain ? Art.Amount(Sim, reward) : Art.Name(Sim.Database, reward.kind, reward.id) + "\n" + Art.Amount(Sim, reward);
                bool can = Sim.Ads.CanShow(offer);
                tile.Paint(can ? UiTheme.Green : UiTheme.Violet, false, false);
                tile.SetFoot(can ? ButtonLook.Green : ButtonLook.Grey, L.Get("ui.store.watch") + "  " + Sim.Ads.LeftToday(offer));
            };
        }

        private void Watch(AdOffer offer)
        {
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
