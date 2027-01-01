using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>«Стройка»: уровень магазина, полки, кассы, украшения, расстановка мебели и дорога до сотого уровня.</summary>
    public sealed class BuildSheet : Sheet
    {
        private const int Columns = 5, Ahead = 12;
        private readonly UiFlow _flow;
        private int _key = -1;

        public BuildSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Build, "ui.build.title", "hammer", 0.74f, 0f)
        {
            _flow = new UiFlow(Scroll);
            Sim.Decor.Unlocked += d => _key = -1;
        }

        public override void Relocalize()
        {
            base.Relocalize();
            _key = -1;
        }

        /// <summary>Состав списка зависит от уровня магазина и от того, что уже построено.</summary>
        private int Key()
        {
            int key = Sim.Building.ShopLevel;
            foreach (ShelfState s in Sim.Building.Shelves) if (s.Built) key += 1000;
            return key + Sim.Checkouts.BuiltCount * 100000;
        }

        public override void Refresh()
        {
            int key = Key();
            if (key != _key)
            {
                _key = key;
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
        }

        private void Fill()
        {
            _flow.Clear();
            _flow.Add("Shop", 400f, Shop);
            if (Sim.Building.ShopLevel >= 2 && !Sim.Tutorial.IsActive)
                _flow.Add("Furniture", 132f, root =>
                {
                    var card = new RowCard(root, 132f, "decor_bench_soft", 258f, () => Game.Ui.Furniture.Begin(null));
                    card.Name.Text = L.Get("ui.furniture.title");
                    card.Text.Text = L.Get("ui.furniture.about");
                    card.SetButton(ButtonLook.Violet, "", L.Get("ui.open"));
                    return null;
                });
            Shelves();
            Checkouts();
            DecorPage();
            Road();
            _flow.Layout();
        }

        // Уровень магазина ------------------------------------------------------------------

        private Action Shop(RectTransform root)
        {
            Transform t = Ui.Panel("Card", root, UiTheme.CardGold()).Stretch().transform;
            int level = Sim.Building.ShopLevel, from, to;
            Stage(level, out from, out to);
            Ui.Icon("Icon", t, "shop").Place(Ui.TopLeft, Ui.Centre, 78f, -62f, 116f, 116f);
            GameText now = Ui.Title("Now", t, L.Get(Sim.Database.ShopTitleKey(level)), 40f, UiTheme.White, TextAnchor.MiddleLeft).Row(148f, 14f, 28f, 52f);
            now.Shrink = true;
            UiBar bar = Ui.Bar("Stage", t).Row(148f, 72f, 28f, 36f);
            bar.Paint(UiTheme.Hex(0xFFE88A), UiTheme.GoldDark);
            bar.Value = to > 0 ? Mathf.InverseLerp(from, to, level) : 1f;
            GameText stage = Ui.Title("Text", bar.transform, to > 0 ? L.Get("ui.build.stage", level, to, L.Get(Sim.Database.ShopTitleKey(to))) : L.Get("ui.level", level), 24f, UiTheme.White).Stretch(8f, 0f, 8f, 0f);
            stage.Shrink = true;
            ShopLevelDefinition next = Sim.Building.NextShopLevel;
            if (next == null)
            {
                GameText full = Ui.Title("Full", t, L.Get("ui.build.full"), 34f, UiTheme.Gold).Row(30f, 150f, 30f, 200f);
                full.Wrap = true;
                return null;
            }
            GameText title = Ui.Title("Next", t, L.Get("ui.goal", next.level), 34f, UiTheme.Gold, TextAnchor.MiddleLeft).Row(28f, 124f, 28f, 46f);
            title.Shrink = true;
            GameText opens = Ui.Label("Opens", t, L.Get("ui.build.opens"), 26f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleLeft).Row(28f, 168f, 28f, 34f);
            opens.Shrink = true;
            List<string> icons = Opens(next.level);
            for (int i = 0; i < 7 && i < icons.Count; i++)
            {
                UiShape slot = Ui.Panel("Gift" + i, t, UiTheme.Slot(22f)).Place(Ui.TopLeft, 24f + i * 138f, -206f, 128f, 56f);
                slot.Place(Ui.TopLeft, 24f + i * 92f, -208f, 84f, 84f);
                Ui.Icon("Icon", slot.transform, icons[i]).Stretch(2f, 2f, 2f, 2f);
            }
            UiButton buy = null;
            buy = Ui.Button("Buy", t, UiTheme.ButtonGold(), () =>
            {
                BuyResult result = Sim.Building.UpgradeShop();
                if (result != BuyResult.Ok) { buy.Refuse(); Shopping.Explain(Game, result, false, 0); return; }
                Refresh();
            });
            buy.Place(Ui.Bottom, 0f, 18f, 620f, 82f);
            buy.Sound = "";
            GameText cost = Ui.Title("Cost", buy.Content, L.Get("ui.build.expand") + "   <coin> " + L.Num(next.cost), 40f, UiTheme.White).Stretch(10f, 0f, 10f, 0f);
            cost.Shrink = true;
            int shown = -1;
            return () =>
            {
                int ok = Sim.Building.CheckShopUpgrade() == BuyResult.Ok ? 1 : 0;
                if (ok == shown) return;
                shown = ok;
                buy.Shape.Style = ok == 1 ? UiTheme.ButtonGold() : UiTheme.ButtonGrey();
            };
        }

        /// <summary>Между какими уровнями меняется звание магазина: from — начало, to — следующее (0 — последнее).</summary>
        private void Stage(int level, out int from, out int to)
        {
            string key = Sim.Database.ShopTitleKey(level);
            from = level;
            while (from > 1 && Sim.Database.ShopTitleKey(from - 1) == key) from--;
            to = level;
            while (to <= Sim.Database.MaxShopLevel && Sim.Database.ShopTitleKey(to) == key) to++;
            if (to > Sim.Database.MaxShopLevel) to = 0;
        }

        /// <summary>Что откроется на уровне: мир, товары, сотрудники, кассы, полки, улучшения, гости, украшения.</summary>
        private List<string> Opens(int level)
        {
            var icons = new List<string>();
            foreach (WorldDefinition w in Sim.Database.worlds) if (w.requiredShopLevel == level) icons.Add(Art.World(w.number));
            foreach (ProductDefinition p in Sim.Database.products) if (p.requiredShopLevel == level) icons.Add("product_" + p.id);
            foreach (EmployeeDefinition e in Sim.Database.employees) if (e.requiredShopLevel == level) icons.Add("employee_" + e.id);
            foreach (CheckoutStation c in Sim.Checkouts.All) if (Sim.Checkouts.SlotOf(c).requiredShopLevel == level) icons.Add("checkout_1");
            foreach (ShelfState s in Sim.Building.Shelves) if (Sim.Building.SlotOf(s).requiredShopLevel == level) icons.Add("shelf_1");
            foreach (UpgradeDefinition u in Sim.Database.upgrades) if (u.requiredShopLevel == level) icons.Add(Art.Upgrade(u, 0));
            foreach (EventDefinition e in Sim.Database.events) if (e.requiredShopLevel == level && level > 1) icons.Add(Art.Event(e.id));
            foreach (CustomerDefinition c in Sim.Database.customers) if (c.requiredShopLevel == level) icons.Add("customer_" + c.id);
            foreach (DecorDefinition d in Sim.Database.decor) if (d.requiredShopLevel == level && level > 1) icons.Add("decor_" + d.id);
            if (ShopLayout.GrowsAt(level)) icons.Insert(0, "hammer");
            return icons;
        }

        // Полки и кассы ----------------------------------------------------------------------

        private void Shelves()
        {
            var built = new List<ShelfState>();
            int shown = 0, all = Sim.Building.Shelves.Count;
            foreach (ShelfState s in Sim.Building.Shelves) if (s.Built) built.Add(s);
            _flow.Heading(L.Get("ui.build.shelves") + "  <#B9A9E6>" + built.Count + "/" + all + "</>");
            foreach (ShelfState s in Sim.Building.Shelves)
            {
                if (s.Built || shown >= 3) continue;
                shown++;
                ShelfState shelf = s;
                _flow.Add("Shelf" + s.Index, 140f, root =>
                {
                    ShelfSlotDefinition def = Sim.Building.SlotOf(shelf);
                    return Slot(root, "shelf_1", L.Get("ui.build.shelf", shelf.Index + 1), def.requiredShopLevel, def.cost, () => Sim.Building.CheckShelfSlot(shelf), () => Sim.Building.BuyShelf(shelf));
                });
            }
            for (int i = 0; i < built.Count; i += Columns)
            {
                int from = i;
                _flow.Add("Built", 218f, root =>
                {
                    Action row = null;
                    for (int k = 0; k < Columns && from + k < built.Count; k++)
                    {
                        ShelfState shelf = built[from + k];
                        var tile = new Tile(root, k, Columns, 218f, "", () => Game.Ui.OpenShelf(shelf));
                        row += () =>
                        {
                            if (shelf.Product == null) return;
                            tile.Icon.Icon = "product_" + shelf.Product.Def.id;
                            tile.Name.Text = L.Get(shelf.Product.Def.NameKey);
                            tile.Paint(Art.Of(shelf.Product.Def.rarity), false, false);
                            bool empty = shelf.Stock * 4 <= shelf.Capacity;
                            tile.SetFoot(empty ? ButtonLook.Red : ButtonLook.None, shelf.Stock + "/" + shelf.Capacity);
                        };
                    }
                    return row;
                });
            }
        }

        private void Checkouts()
        {
            _flow.Heading(L.Get("ui.build.checkouts") + "  <#B9A9E6>" + Sim.Checkouts.BuiltCount + "/" + Sim.Checkouts.All.Count + "</>");
            bool offered = false;
            foreach (CheckoutStation c in Sim.Checkouts.All)
            {
                CheckoutStation station = c;
                if (!c.Built)
                {
                    if (offered) continue;
                    offered = true;
                    CheckoutSlotDefinition def = Sim.Checkouts.SlotOf(c);
                    _flow.Add("Checkout" + c.Index, 140f, root =>
                        Slot(root, "checkout_1", L.Get("ui.work.checkout", station.Index + 1), def.requiredShopLevel, def.cost, () => Sim.Checkouts.CheckBuy(station), () => Sim.Checkouts.Buy(station)));
                    continue;
                }
                _flow.Add("Checkout" + c.Index, 124f, root =>
                {
                    var card = new RowCard(root, 124f, "checkout_" + Mathf.Min(3, Sim.Upgrades.VisualTier("checkout")), 0f, null);
                    card.Name.Text = L.Get("ui.work.checkout", station.Index + 1);
                    return () =>
                    {
                        EmployeeState who = Sim.Employees.CashierOf(station.Index);
                        card.Text.Text = station.Broken ? "<#FF8BA0>" + L.Get("ui.work.broken") + "</>" : who != null ? L.Get(who.Def.NameKey) + "  ·  " + L.Get("ui.value.per_second", NumberFormatter.Decimal(station.AutoRate, 2)) : L.Get("ui.work.free");
                    };
                });
            }
        }

        /// <summary>Место, которое можно купить.</summary>
        private Action Slot(RectTransform root, string icon, string name, int required, double cost, Func<BuyResult> check, Func<BuyResult> buy)
        {
            RowCard card = null;
            card = new RowCard(root, 140f, icon, 258f, () =>
            {
                BuyResult result = buy();
                if (result == BuyResult.Ok) { Refresh(); return; }
                card.Button.Refuse();
                Shopping.Explain(Game, result, false, required);
            });
            card.Name.Text = name;
            bool locked = Sim.Building.ShopLevel < required;
            card.SetLocked(locked);
            card.Text.Text = locked ? L.Get("ui.unlock_at_shop", required) : L.Get("ui.build.free_place");
            return () => card.SetButton(check() == BuyResult.Ok ? ButtonLook.Green : ButtonLook.Grey, "", (locked ? "<lock> " : "<coin> ") + L.Num(cost));
        }

        // Украшения --------------------------------------------------------------------------

        private void DecorPage()
        {
            _flow.Heading(L.Get("ui.build.decor") + "  <#73FF57>+" + NumberFormatter.Decimal(Sim.Decor.Comfort * 100d, 1) + "%</>");
            _flow.Note(L.Get("ui.build.decor_about"));
            List<DecorDefinition> list = Sim.Database.decor;
            for (int i = 0; i < list.Count; i += 4)
            {
                int from = i;
                _flow.Add("Decor", 262f, root =>
                {
                    Action row = null;
                    for (int k = 0; k < 4 && from + k < list.Count; k++)
                    {
                        DecorDefinition d = list[from + k];
                        var tile = new Tile(root, k, 4, 262f, "decor_" + d.id, () => Game.Ui.DecorCard.Open(d));
                        tile.Name.Text = L.Get(d.NameKey);
                        row += () =>
                        {
                            int owned = Sim.Decor.Owned(d), stored = Sim.Decor.InStore(d);
                            bool locked = owned == 0 && d.requiredShopLevel > Sim.Building.ShopLevel;
                            tile.Paint(Art.Of(d.rarity), false, locked);
                            tile.Darken(locked);
                            tile.ShowMark(stored > 0 ? "box" : owned >= d.maxCount ? "check" : null, stored > 0 ? UiTheme.White : UiTheme.Green);
                            if (locked) tile.SetFoot(ButtonLook.Grey, "<shop> " + d.requiredShopLevel);
                            else if (stored > 0) tile.SetFoot(ButtonLook.Green, L.Get("ui.decor.place"));
                            else if (owned >= d.maxCount || !DecorModal.ForSale(d)) tile.SetFoot(ButtonLook.None, owned + "/" + d.maxCount);
                            else tile.SetFoot(d.crystals > 0 ? ButtonLook.Blue : ButtonLook.Gold, DecorModal.Price(Sim, d));
                        };
                    }
                    return row;
                });
            }
        }

        // Дорога магазина ---------------------------------------------------------------------

        private void Road()
        {
            int level = Sim.Building.ShopLevel, max = Sim.Database.MaxShopLevel;
            if (level >= max) return;
            _flow.Heading(L.Get("ui.build.road"));
            string title = Sim.Database.ShopTitleKey(level);
            for (int n = level + 1; n <= max; n++)
            {
                string key = Sim.Database.ShopTitleKey(n);
                bool stage = key != title;
                title = key;
                // Ближайшие уровни видны все, дальше — только новые звания магазина.
                if (n > level + Ahead && !stage) continue;
                int number = n;
                _flow.Add("Level" + n, 112f, root =>
                {
                    ShapeStyle style = stage ? UiTheme.CardGold() : UiTheme.Card();
                    Transform t = Ui.Panel("Card", root, style).Stretch().transform;
                    UiShape badge = Ui.Panel("Number", t, UiTheme.Badge(stage ? UiTheme.GoldDark : UiTheme.Violet)).Place(Ui.Left, 18f, 0f, 84f, 66f);
                    Ui.Title("Text", badge.transform, number.ToString(), 36f, UiTheme.White).Stretch(4f, 0f, 4f, 0f).Shrink = true;
                    float x = 118f;
                    if (stage)
                    {
                        GameText name = Ui.Title("Name", t, L.Get(Sim.Database.ShopTitleKey(number)), 32f, UiTheme.White, TextAnchor.MiddleLeft).Place(Ui.Left, x, 0f, 330f, 60f);
                        name.Shrink = true;
                        x += 340f;
                    }
                    List<string> icons = Opens(number);
                    for (int i = 0; i < icons.Count && x < _flow.Width - 290f; i++, x += 86f) Ui.Icon("Gift" + i, t, icons[i]).Place(Ui.Left, x, 0f, 82f, 82f);
                    GameText cost = Ui.Title("Cost", t, "<coin> " + L.Num(Sim.Database.ShopLevel(number).cost), 32f, UiTheme.Hex(0xFFF1B8), TextAnchor.MiddleRight).Place(Ui.Right, -24f, 0f, 230f, 60f);
                    cost.Shrink = true;
                    return null;
                });
            }
        }
    }

    /// <summary>Карточка украшения: уют, цена, сколько стоит в зале; здесь же его покупают и ставят.</summary>
    public sealed class DecorModal : Modal
    {
        private readonly UiShape _frame, _badge;
        private readonly UiIcon _icon;
        private readonly GameText _name, _rarity, _text, _count;
        private readonly UiButton _place, _buy;
        private DecorDefinition _decor;
        private float _time;

        public DecorModal(GameManager game, UiLayer layer) : base(game, layer, "Decor", 860f, 1010f, true)
        {
            _frame = Ui.Panel("Frame", Window, UiTheme.CardGold()).Place(Ui.Top, 0f, -76f, 480f, 420f);
            _icon = Ui.Icon("Icon", _frame.transform, "").Place(Ui.Centre, 0f, 6f, 380f, 380f);
            _icon.Shadow = 0.05f;
            _badge = Ui.Panel("Rarity", _frame.transform, UiTheme.Badge(UiTheme.Violet)).Place(Ui.Bottom, Ui.Centre, 0f, 0f, 330f, 56f);
            _rarity = Ui.Title("Text", _badge.transform, "", 29f, UiTheme.White).Stretch(10f, 0f, 10f, 0f);
            _rarity.Shrink = true;
            _name = Ui.Title("Name", Window, "", 50f, UiTheme.White).Row(40f, 540f, 40f, 66f);
            _name.Shrink = true;
            _text = Ui.Label("Text", Window, "", 30f, UiTheme.Green, TextAnchor.MiddleCenter).Row(46f, 610f, 46f, 84f);
            _text.Wrap = true;
            _text.Shrink = true;
            _count = Ui.Label("Count", Window, "", 30f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleCenter).Row(46f, 700f, 46f, 84f);
            _count.Wrap = true;
            _count.Shrink = true;
            _place = Ui.TextButton("Place", Window, UiTheme.ButtonViolet(), "", 38f, Put);
            _place.Label.Shrink = true;
            _buy = Ui.TextButton("Buy", Window, UiTheme.ButtonGreen(), "", 42f, Buy);
            _buy.Label.Shrink = true;
            _buy.Sound = "";
        }

        public static bool ForSale(DecorDefinition d) { return d.crystals > 0 || d.units > 0d; }

        public static string Price(GameSimulation sim, DecorDefinition d) { return d.crystals > 0 ? "<crystal> " + L.Num(d.crystals) : "<coin> " + L.Num(sim.Decor.CoinPrice(d)); }

        public void Open(DecorDefinition d)
        {
            _decor = d;
            Appear();
        }

        public override void Relocalize()
        {
            if (_decor == null) return;
            DecorManager decor = Game.Sim.Decor;
            int owned = decor.Owned(_decor), stored = decor.InStore(_decor), placed = decor.PlacedCount(_decor);
            Color32 color = Art.Of(_decor.rarity);
            SetTitle(L.Get("ui.decor.title"));
            ShapeStyle s = UiTheme.CardGold();
            s.line = color;
            s.shadow = new Color32(color.r, color.g, color.b, 90);
            _frame.Style = s;
            _badge.Style = UiTheme.Badge(Color32.Lerp(color, UiTheme.Ink, 0.3f));
            _rarity.Text = Art.NameOf(_decor.rarity);
            _icon.Icon = "decor_" + _decor.id;
            _name.Text = L.Get(_decor.NameKey);
            _text.Text = L.Get("ui.decor.comfort", NumberFormatter.Decimal(_decor.comfort * 100d, 1));
            bool locked = owned == 0 && _decor.requiredShopLevel > Game.Sim.Building.ShopLevel, sale = ForSale(_decor);
            _count.Text = locked ? L.Get("ui.unlock_at_shop", _decor.requiredShopLevel) : owned == 0 && !sale ? Shopping.Source(Game.Sim, _decor.id) : L.Get("ui.decor.count", owned, _decor.maxCount, placed) + (stored > 0 ? "\n<box> " + L.Get("ui.decor.stored", stored) : "");
            bool canPlace = stored > 0 || placed > 0, canBuy = sale && owned < _decor.maxCount;
            Ui.Show(_place, canPlace);
            Ui.Show(_buy, canBuy);
            _place.Label.Text = L.Get(stored > 0 ? "ui.decor.place" : "ui.decor.move");
            _place.Shape.Style = stored > 0 ? UiTheme.ButtonGreen() : UiTheme.ButtonViolet();
            _buy.Label.Text = Price(Game.Sim, _decor);
            _buy.Shape.Style = locked ? UiTheme.ButtonGrey() : _decor.crystals > 0 ? UiTheme.ButtonBlue() : UiTheme.ButtonGold();
            bool both = canPlace && canBuy;
            _place.Place(both ? Ui.BottomLeft : Ui.Bottom, both ? 40f : 0f, 38f, both ? 380f : 560f, 126f);
            _buy.Place(both ? Ui.BottomRight : Ui.Bottom, both ? -40f : 0f, 38f, both ? 380f : 560f, 126f);
        }

        /// <summary>Поставить украшение из запаса или передвинуть уже стоящее.</summary>
        private void Put()
        {
            DecorManager decor = Game.Sim.Decor;
            PlacedDecor p = null;
            if (decor.InStore(_decor) > 0)
            {
                p = decor.Place(_decor);
                if (p == null)
                {
                    _place.Refuse();
                    Game.Ui.Toasts.Hint("close", L.Get("ui.decor.no_room"));
                    return;
                }
                AudioManager.Play("build");
                Haptics.Medium();
            }
            else foreach (PlacedDecor d in decor.Placed) if (d.Def == _decor) p = d;
            if (p == null) return;
            Game.MarkDirty();
            Close();
            Game.Ui.Furniture.Begin(p);
        }

        private void Buy()
        {
            BuyResult result = Game.Sim.Decor.Buy(_decor);
            if (result != BuyResult.Ok)
            {
                _buy.Refuse();
                Shopping.Explain(Game, result, _decor.crystals > 0, _decor.requiredShopLevel);
                return;
            }
            Game.MarkDirty();
            AudioManager.Play("reward");
            Haptics.Medium();
            Tween.Punch(_icon.transform, 0.3f, 0.6f);
            Relocalize();
        }

        public override void Tick(float dt)
        {
            _time += dt;
            _icon.rectTransform.anchoredPosition = new Vector2(0f, 6f + Mathf.Sin(_time * 2f) * 7f);
        }
    }
}
