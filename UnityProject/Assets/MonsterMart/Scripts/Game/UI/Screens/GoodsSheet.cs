using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Регулятор цены товара с подсказкой о спросе. Используется в «Товарах» и на панели полки.</summary>
    public sealed class PriceControl
    {
        private readonly GameSimulation _sim;
        private readonly UiButton _minus, _plus;
        private readonly GameText _value, _demand;
        private ProductStock _product;

        public readonly RectTransform Root;

        public PriceControl(Transform parent, GameSimulation sim)
        {
            _sim = sim;
            Root = Ui.Node("Price", parent);
            UiShape slot = Ui.Panel("Slot", Root, UiTheme.Slot(30f)).Stretch();
            _minus = Ui.IconButton("Minus", slot.transform, UiTheme.Round(UiTheme.ButtonViolet(), 72f), "minus", 34f, () => Step(-1));
            _minus.Place(Ui.Left, 8f, 0f, 72f, 72f);
            _plus = Ui.IconButton("Plus", slot.transform, UiTheme.Round(UiTheme.ButtonViolet(), 72f), "plus", 34f, () => Step(1));
            _plus.Place(Ui.Right, -8f, 0f, 72f, 72f);
            _minus.Repeat = () => Step(-1);
            _plus.Repeat = () => Step(1);
            _value = Ui.Title("Value", slot.transform, "", 32f, UiTheme.White).Row(84f, 8f, 84f, 42f);
            _value.Shrink = true;
            _demand = Ui.Label("Demand", slot.transform, "", 24f, UiTheme.Green, TextAnchor.MiddleCenter).Row(84f, 50f, 84f, 30f);
            _demand.Shrink = true;
        }

        public void Show(ProductStock product)
        {
            _product = product;
            double f = product.PriceFactor;
            _value.Text = "<coin> " + L.Num(_sim.Economy.ShelfPrice(product, product.Level)) + " <#B9A9E6>" + NumberFormatter.Percent(f) + "</>";
            // Спрос считается для покупателя со средним кошельком.
            double accept = _sim.Economy.AcceptChance(f, 1f);
            string key;
            Color32 color;
            if (f <= 0.8) { key = "ui.demand.best"; color = UiTheme.Teal; }
            else if (accept >= 0.9) { key = "ui.demand.high"; color = UiTheme.Green; }
            else if (accept >= 0.6) { key = "ui.demand.normal"; color = UiTheme.Gold; }
            else if (accept >= 0.3) { key = "ui.demand.low"; color = UiTheme.GoldDark; }
            else { key = "ui.demand.none"; color = UiTheme.Hex(0xFF8BA0); }
            _demand.Text = L.Get(key);
            _demand.Solid(color);
        }

        private bool Step(int direction)
        {
            if (_product == null) return false;
            double before = _product.PriceFactor;
            _sim.Inventory.SetPriceFactor(_product, before + direction * _sim.Config.pricing.priceStep);
            Show(_product);
            if (Math.Abs(before - _product.PriceFactor) < 1e-6)
            {
                (direction > 0 ? _plus : _minus).Refuse();
                return false;
            }
            AudioManager.Play("tap", 0.5f, 1f + (float)(_product.PriceFactor - 1d) * 0.3f);
            return true;
        }
    }

    /// <summary>«Товары»: склад, закупка, цены. Сначала то, что стоит на полках.</summary>
    public sealed class GoodsSheet : Sheet
    {
        private const float CardHeight = 262f;
        private readonly UiFlow _flow;
        private readonly UiBar _bar;
        private readonly GameText _barText;
        private int _key = -1;

        public GoodsSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Goods, "ui.goods.title", "box", 0.66f, 58f)
        {
            Ui.Icon("Icon", Head, "storage").Place(Ui.Left, 0f, 2f, 78f, 78f);
            _bar = Ui.Bar("Storage", Head).Row(86f, 7f, 0f, 44f);
            _bar.Paint(UiTheme.Hex(0x8FE3FF), UiTheme.BlueDark);
            _barText = Ui.Title("Text", _bar.transform, "", 28f, UiTheme.White).Stretch();
            _flow = new UiFlow(Scroll);
        }

        public override void Relocalize()
        {
            base.Relocalize();
            _key = -1;
        }

        /// <summary>Список собирается заново, когда открылся товар или полки поменяли содержимое.</summary>
        private int Key()
        {
            int key = Sim.Inventory.UnlockedCount;
            foreach (ShelfState s in Sim.Building.Shelves) if (s.Built && s.Product != null) key = key * 31 + s.Product.Def.number;
            return key & 0x7FFFFFFF;
        }

        private void Fill()
        {
            _flow.Clear();
            var selling = new HashSet<ProductStock>();
            foreach (ShelfState s in Sim.Building.Shelves) if (s.Built && s.Product != null) selling.Add(s.Product);
            List<ProductStock> all = Sim.Inventory.Products;
            bool sections = Sim.Inventory.UnlockedCount > selling.Count;
            if (sections) _flow.Heading(L.Get("ui.goods.selling"));
            foreach (ProductStock p in all) if (selling.Contains(p)) Add(p);
            if (sections)
            {
                _flow.Heading(L.Get("ui.goods.other"));
                // Новинки — первыми: их чаще всего и ищут.
                for (int i = all.Count - 1; i >= 0; i--) if (Sim.Inventory.IsUnlocked(all[i]) && !selling.Contains(all[i])) Add(all[i]);
            }
            int locked = 0;
            foreach (ProductStock p in all)
            {
                if (Sim.Inventory.IsUnlocked(p) || locked >= 4) continue;
                if (locked++ == 0) _flow.Heading(L.Get("ui.goods.soon"));
                ProductStock product = p;
                _flow.Add("Goods_" + p.Def.id, 130f, root =>
                {
                    var card = new RowCard(root, 130f, "product_" + product.Def.id, 0f, null);
                    card.SetLocked(true);
                    card.Name.Text = L.Get(product.Def.NameKey);
                    card.Text.Text = "<lock> " + L.Get("ui.unlock_at_shop", product.Def.requiredShopLevel);
                    return null;
                });
            }
            _flow.Layout();
        }

        private void Add(ProductStock p) { _flow.Add("Goods_" + p.Def.id, CardHeight, root => Card(root, p)); }

        /// <summary>Обычно партия, но если не хватает места или денег — столько, сколько получится.</summary>
        private int UnitsToOrder(ProductStock p)
        {
            int batch = Sim.Config.storage.orderBatch, possible = Sim.Inventory.AffordableUnits(p, batch);
            return possible > 0 ? possible : batch;
        }

        private bool Buy(ProductStock p, UiButton button, bool first)
        {
            OrderResult result = Sim.Inventory.TryOrder(p, UnitsToOrder(p));
            if (result == OrderResult.Ok)
            {
                AudioManager.Play("upgrade", 0.55f, 1.15f);
                Haptics.Medium();
                button.Celebrate();
                Refresh();
                return true;
            }
            if (!first) return false;
            button.Refuse();
            Game.ExplainOrder(result);
            return false;
        }

        /// <summary>Прокрутить к товару, который закончился.</summary>
        public void Focus(ProductStock product)
        {
            UiFlow.Block b = _flow.Find("Goods_" + product.Def.id);
            if (b != null) _flow.ScrollTo(b);
        }

        public override void Refresh()
        {
            InventoryManager inv = Sim.Inventory;
            int used = inv.StoredTotal, way = inv.IncomingTotal;
            _bar.Value = inv.Capacity > 0 ? (used + way) / (float)inv.Capacity : 0f;
            _barText.Text = way > 0 ? L.Get("ui.goods.storage_way", used, inv.Capacity, way) : L.Get("ui.goods.storage", used, inv.Capacity);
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

        private Action Card(RectTransform root, ProductStock p)
        {
            Transform t = Ui.Panel("Card", root, UiTheme.Card()).Stretch().transform;
            ShapeStyle slotStyle = UiTheme.Slot();
            slotStyle.line = Art.Of(p.Def.rarity);
            UiButton slot = Ui.Button("Slot", t, slotStyle, () => Game.Ui.Product.Open(p));
            slot.Place(Ui.TopLeft, 16f, -16f, 150f, 150f);
            slot.Content.Stretch();
            UiIcon icon = Ui.Icon("Icon", slot.Content, "product_" + p.Def.id).Stretch(2f, 2f, 2f, 2f);
            icon.Shadow = 0.05f;
            UiShape info = Ui.Panel("Info", slot.Content, UiTheme.Badge(UiTheme.Violet)).Place(Ui.TopRight, Ui.Centre, -16f, -16f, 44f, 44f);
            Ui.Icon("Icon", info.transform, "info").Place(Ui.Centre, 0f, 0f, 30f, 30f);
            GameText name = Ui.Title("Name", t, L.Get(p.Def.NameKey), 34f, UiTheme.White, TextAnchor.MiddleLeft).Row(186f, 14f, 290f, 44f);
            name.Shrink = true;
            GameText stock = Ui.Label("Stock", t, "", 28f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleLeft).Row(186f, 62f, 290f, 40f);
            stock.Shrink = true;
            var price = new PriceControl(t, Sim);
            price.Root.Row(180f, 112f, 296f, 92f);
            UiBar wayBar = Ui.Bar("Way", t).Row(186f, 216f, 296f, 30f);
            wayBar.Paint(UiTheme.Hex(0x8CF5F0), UiTheme.Hex(0x1AA8B4));
            GameText way = Ui.Title("Text", wayBar.transform, "", 24f, UiTheme.White).Stretch();
            way.Shrink = true;
            // Кто любит этот товар: подсказка, что закупать. Незнакомые гости видны силуэтом.
            int fans = Mathf.Min(3, p.Def.lovedBy.Length);
            var fanIcons = new UiIcon[fans];
            for (int i = 0; i < fans; i++)
                fanIcons[i] = Ui.Icon("Fan" + i, t, "customer_" + p.Def.lovedBy[i]).Place(Ui.TopLeft, 16f + i * 52f + (150f - fans * 52f) * 0.5f, -186f, 58f, 58f);
            UiButton order = null;
            order = Ui.Button("Order", t, UiTheme.ButtonGreen(), () => Buy(p, order, true));
            order.Place(Ui.Right, -16f, 16f, 264f, 146f);
            order.Sound = "";
            order.Repeat = () => Buy(p, order, false);
            GameText top = Ui.Label("Top", order.Content, "", 27f, UiTheme.White, TextAnchor.MiddleCenter).Row(4f, 14f, 4f, 40f);
            top.Shrink = true;
            GameText cost = Ui.Title("Cost", order.Content, "", 42f, UiTheme.White).Row(2f, 56f, 2f, 58f);
            cost.Shrink = true;
            int shown = -1;
            return () =>
            {
                int onShelves = 0, room = 0;
                foreach (ShelfState s in Sim.Building.Shelves)
                    if (s.Built && s.Product == p) { onShelves += s.Stock; room += s.Capacity; }
                string shelf = room > 0 ? L.Get("ui.goods.on_shelf", onShelves, room) : "<#FFB3C0>" + L.Get("ui.goods.no_shelf") + "</>";
                stock.Text = "<box> " + L.Get("ui.goods.stored", p.Stored) + "   " + shelf;
                price.Show(p);
                for (int i = 0; i < fanIcons.Length; i++) fanIcons[i].Overlay = Sim.Stats.Visits(p.Def.lovedBy[i]) > 0 ? UiTheme.Clear : UiTheme.Hex(0x160B33, 235);

                DeliveryOrder first = null;
                int incoming = 0;
                foreach (DeliveryOrder o in Sim.Inventory.Orders)
                {
                    if (o.Product != p) continue;
                    incoming += o.Units;
                    if (first == null || o.TimeLeft < first.TimeLeft) first = o;
                }
                Ui.Show(wayBar, first != null);
                if (first != null)
                {
                    wayBar.Value = first.Progress01;
                    way.Text = L.Get("ui.goods.on_way", incoming, NumberFormatter.Time(Math.Ceiling(first.TimeLeft)));
                }

                int units = UnitsToOrder(p), ready = Sim.Inventory.CheckOrder(p, units) == OrderResult.Ok ? 1 : 0;
                top.Text = L.Get("ui.goods.order", units);
                cost.Text = "<coin> " + L.Num(Sim.Inventory.OrderCost(p, units));
                if (ready == shown) return;
                shown = ready;
                order.Shape.Style = ready == 1 ? UiTheme.ButtonGreen() : UiTheme.ButtonGrey();
            };
        }
    }
}
