using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>«Стройка»: уровень магазина и места под полки.</summary>
    public sealed class BuildSheet : Sheet
    {
        private const float ShopHeight = 372f, SlotHeight = 166f;

        private sealed class Slot
        {
            public ShelfState Shelf;
            public UiShape Shape;
            public UiIcon Icon, Done;
            public GameText Name, Text, Cost;
            public UiButton Buy;
            public int Look = -1;
        }

        private readonly UiShape _shop;
        private readonly GameText _now, _next, _opens, _cost, _top, _full;
        private readonly UiButton _buy;
        private readonly RectTransform _path, _offer;
        private readonly UiShape[] _nodes;
        private readonly GameText[] _nodeTexts;
        private readonly UiBar _pathBar;
        private readonly UiIcon[] _gifts = new UiIcon[4];
        private readonly GameText _slotsTitle;
        private readonly List<Slot> _slots = new List<Slot>();
        private int _look = -1, _pathLevel = -1;

        public BuildSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Build, "ui.build.title", "hammer", 0.63f, 0f)
        {
            _shop = Ui.Panel("Shop", Scroll.Content, UiTheme.CardGold()).Row(8f, 4f, 8f, ShopHeight);
            Transform t = _shop.transform;
            _path = Ui.Node("Path", t).Row(70f, 18f, 70f, 70f);
            int count = Sim.Database.MaxShopLevel;
            _pathBar = Ui.Bar("Line", _path).Row(0f, 25f, 0f, 20f);
            _pathBar.Paint(UiTheme.Hex(0xFFE88A), UiTheme.GoldDark);
            _nodes = new UiShape[count];
            _nodeTexts = new GameText[count];
            for (int i = 0; i < count; i++)
            {
                _nodes[i] = Ui.Panel("Node" + (i + 1), _path, UiTheme.Badge(UiTheme.Violet)).Place(new Vector2(i / (float)(count - 1), 0.5f), Ui.Centre, 0f, 0f, 62f, 62f);
                _nodeTexts[i] = Ui.Title("Text", _nodes[i].transform, (i + 1).ToString(), 34f, UiTheme.White).Stretch();
            }
            _now = Ui.Label("Now", t, "", 27f, UiTheme.Muted, TextAnchor.MiddleLeft).Row(28f, 96f, 28f, 38f);
            _now.Shrink = true;
            _offer = Ui.Node("Offer", t).Stretch();
            _next = Ui.Title("Next", _offer, "", 40f, UiTheme.White, TextAnchor.MiddleLeft).Row(28f, 134f, 28f, 54f);
            _next.Shrink = true;
            _opens = Ui.Label("Opens", _offer, "", 26f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleLeft).Row(28f, 190f, 28f, 36f);
            _opens.Shrink = true;
            for (int i = 0; i < _gifts.Length; i++)
            {
                UiShape slot = Ui.Panel("Gift" + i, _offer, UiTheme.Slot(24f)).Place(Ui.BottomLeft, 26f + i * 130f, 20f, 118f, 118f);
                _gifts[i] = Ui.Icon("Icon", slot.transform, "").Stretch(2f, 2f, 2f, 2f);
            }
            _buy = Ui.Button("Buy", _offer, UiTheme.ButtonGold(), () => { if (!Buy()) _buy.Refuse(); });
            _buy.Place(Ui.BottomRight, -22f, 20f, 372f, 122f);
            _buy.Sound = "";
            _top = Ui.Title("Top", _buy.Content, "", 31f, UiTheme.White).Row(4f, 8f, 4f, 42f);
            _top.Shrink = true;
            _cost = Ui.Title("Cost", _buy.Content, "", 42f, UiTheme.White).Row(2f, 48f, 2f, 56f);
            _cost.Shrink = true;
            _full = Ui.Title("Full", t, "", 34f, UiTheme.Gold).Row(30f, 170f, 30f, 150f);
            _full.Wrap = true;

            float y = 4f + ShopHeight + 18f;
            _slotsTitle = Ui.Title("SlotsTitle", Scroll.Content, "", 36f, UiTheme.White, TextAnchor.MiddleLeft).Row(24f, y, 24f, 50f);
            y += 60f;
            foreach (ShelfState s in Sim.Building.Shelves)
            {
                Slot slot = Create(s);
                slot.Shape.Row(8f, y, 8f, SlotHeight);
                y += SlotHeight + CardGap;
                _slots.Add(slot);
            }
            Scroll.SetHeight(y);
        }

        private Slot Create(ShelfState shelf)
        {
            var s = new Slot { Shelf = shelf, Shape = Ui.Panel("Slot" + shelf.Index, Scroll.Content, UiTheme.Card()) };
            Transform t = s.Shape.transform;
            UiShape place = Ui.Panel("Place", t, UiTheme.Slot()).Place(Ui.Left, 16f, 0f, 134f, 134f);
            s.Icon = Ui.Icon("Icon", place.transform, "shelf_1").Stretch(4f, 4f, 4f, 4f);
            s.Name = Ui.Title("Name", t, "", 33f, UiTheme.White, TextAnchor.MiddleLeft).Row(172f, 24f, 300f, 46f);
            s.Text = Ui.Label("Text", t, "", 27f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperLeft).Row(172f, 74f, 300f, 74f);
            s.Text.Wrap = true;
            s.Text.Shrink = true;
            s.Buy = Ui.Button("Buy", t, UiTheme.ButtonGreen(), () => { if (!Build(s)) s.Buy.Refuse(); });
            s.Buy.Place(Ui.Right, -16f, 0f, 258f, 108f);
            s.Buy.Sound = "";
            s.Cost = Ui.Title("Cost", s.Buy.Content, "", 40f, UiTheme.White).Stretch(4f, 0f, 4f, 0f);
            s.Cost.Shrink = true;
            s.Done = Ui.Icon("Done", t, "check").Place(Ui.Right, Ui.Centre, -84f, 0f, 74f, 74f);
            s.Done.color = UiTheme.Green;
            return s;
        }

        private bool Buy()
        {
            BuyResult result = Sim.Building.UpgradeShop();
            if (result != BuyResult.Ok)
            {
                Game.Ui.Toasts.Hint("coin", L.Get("ui.need_coins"));
                return false;
            }
            Refresh();
            return true;
        }

        private bool Build(Slot s)
        {
            BuyResult result = Sim.Building.BuyShelf(s.Shelf);
            if (result != BuyResult.Ok)
            {
                if (result == BuyResult.NeedShopLevel) Game.Ui.Toasts.Hint("lock", L.Get("ui.need_shop", Sim.Building.SlotOf(s.Shelf).requiredShopLevel));
                else Game.Ui.Toasts.Hint("coin", L.Get("ui.need_coins"));
                return false;
            }
            Refresh();
            return true;
        }

        public override void Relocalize()
        {
            base.Relocalize();
            _slotsTitle.Text = L.Get("ui.build.shelves");
            _look = _pathLevel = -1;
        }

        public override void Refresh()
        {
            int level = Sim.Building.ShopLevel, count = _nodes.Length;
            if (_pathLevel != level)
            {
                _pathLevel = level;
                _pathBar.Value = count > 1 ? (level - 1) / (float)(count - 1) : 1f;
                for (int i = 0; i < count; i++)
                {
                    bool done = i < level, current = i == level - 1;
                    _nodes[i].Style = UiTheme.Badge(current ? UiTheme.GreenDark : done ? UiTheme.GoldDark : UiTheme.Hex(0x4C4070));
                    _nodes[i].transform.localScale = Vector3.one * (current ? 1.18f : 1f);
                }
                _now.Text = L.Get("ui.build.now", level, L.Get(Sim.Database.ShopTitleKey(level)));
            }
            ShopLevelDefinition next = Sim.Building.NextShopLevel;
            Ui.Show(_offer, next != null);
            Ui.Show(_full, next == null);
            if (next == null) _full.Text = L.Get("ui.build.full");
            else
            {
                bool ok = Sim.Building.CheckShopUpgrade() == BuyResult.Ok;
                int look = next.level * 2 + (ok ? 1 : 0);
                if (look != _look)
                {
                    _look = look;
                    _next.Text = L.Get("ui.build.next", next.level, L.Get(Sim.Database.ShopTitleKey(next.level)));
                    _opens.Text = L.Get("ui.build.opens");
                    _top.Text = L.Get("ui.build.expand");
                    _cost.Text = "<coin> " + L.Num(next.cost);
                    _buy.Shape.Style = ok ? UiTheme.ButtonGold() : UiTheme.ButtonGrey();
                    ShowGifts(next.level);
                }
            }
            foreach (Slot s in _slots) RefreshSlot(s);
        }

        /// <summary>Что появится на следующем уровне: товар, покупатель, место под полку, улучшение.</summary>
        private void ShowGifts(int level)
        {
            var icons = new List<string>();
            foreach (ProductDefinition p in Sim.Database.products) if (p.requiredShopLevel == level) icons.Add("product_" + p.id);
            foreach (CustomerDefinition c in Sim.Database.customers) if (c.requiredShopLevel == level) icons.Add("customer_" + c.id);
            foreach (ShelfState s in Sim.Building.Shelves) if (Sim.Building.SlotOf(s).requiredShopLevel == level) icons.Add("shelf_1");
            foreach (UpgradeDefinition u in Sim.Database.upgrades) if (u.requiredShopLevel == level) { icons.Add(u.id == "delivery" ? "drone" : u.id == "turbo" ? "bolt" : "arrow"); break; }
            for (int i = 0; i < _gifts.Length; i++)
            {
                bool on = i < icons.Count;
                Ui.Show(_gifts[i].transform.parent, on);
                if (on) _gifts[i].Icon = icons[i];
            }
        }

        private void RefreshSlot(Slot s)
        {
            ShelfSlotDefinition def = Sim.Building.SlotOf(s.Shelf);
            BuyResult check = Sim.Building.CheckShelfSlot(s.Shelf);
            // 0 — построено, 1 — мало уровня, 2 — мало монет, 3 — можно купить.
            int look = s.Shelf.Built ? 0 : check == BuyResult.NeedShopLevel ? 1 : check == BuyResult.Ok ? 3 : 2;
            s.Name.Text = L.Get("ui.build.shelf", s.Shelf.Index + 1);
            s.Text.Text = look == 0 ? L.Get("ui.build.sells", L.Get(s.Shelf.Product.Def.NameKey)) : look == 1 ? L.Get("ui.unlock_at_shop", def.requiredShopLevel) : L.Get("ui.build.free_place");
            if (look == s.Look) return;
            s.Look = look;
            s.Shape.Style = look == 1 ? UiTheme.CardLocked() : UiTheme.Card();
            s.Icon.Icon = look == 0 ? "shelf_" + s.Shelf.VisualTier : "shelf_1";
            s.Icon.Overlay = look == 1 ? UiTheme.Hex(0x160B33, 235) : UiTheme.Clear;
            Ui.Show(s.Done, look == 0);
            Ui.Show(s.Buy, look != 0);
            s.Cost.Text = look == 1 ? "<lock> " + L.Num(def.cost) : "<coin> " + L.Num(def.cost);
            s.Buy.Shape.Style = look == 3 ? UiTheme.ButtonGreen() : UiTheme.ButtonGrey();
        }
    }
}
