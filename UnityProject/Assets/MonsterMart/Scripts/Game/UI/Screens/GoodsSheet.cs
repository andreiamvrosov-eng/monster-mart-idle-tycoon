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

    /// <summary>«Товары»: склад, закупка, цены.</summary>
    public sealed class GoodsSheet : Sheet
    {
        private const float CardHeight = 262f;

        private sealed class Card
        {
            public ProductStock Product;
            public UiShape Shape, Slot;
            public UiIcon Icon, Lock;
            public GameText Name, Stock, Reason, OrderTop, OrderCost, Way;
            public UiButton Order;
            public PriceControl Price;
            public UiBar WayBar;
            public UiIcon[] Fans;
            public RectTransform Open;
            public bool Locked;
            public bool Ready;
        }

        private readonly List<Card> _cards = new List<Card>();
        private readonly UiBar _bar;
        private readonly GameText _barText;

        public GoodsSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Goods, "ui.goods.title", "box", 0.63f, 58f)
        {
            Ui.Icon("Icon", Head, "storage").Place(Ui.Left, 0f, 2f, 78f, 78f);
            _bar = Ui.Bar("Storage", Head).Row(86f, 7f, 0f, 44f);
            _bar.Paint(UiTheme.Hex(0x8FE3FF), UiTheme.BlueDark);
            _barText = Ui.Title("Text", _bar.transform, "", 28f, UiTheme.White).Stretch();
            float y = 4f;
            foreach (ProductStock p in Sim.Inventory.Products)
            {
                Card card = Create(p);
                card.Shape.Row(8f, y, 8f, CardHeight);
                y += CardHeight + CardGap;
                _cards.Add(card);
            }
            Scroll.SetHeight(y);
        }

        private Card Create(ProductStock p)
        {
            var c = new Card { Product = p, Shape = Ui.Panel("Card_" + p.Def.id, Scroll.Content, UiTheme.Card()) };
            Transform t = c.Shape.transform;
            c.Slot = Ui.Panel("Slot", t, UiTheme.Slot()).Place(Ui.TopLeft, 16f, -16f, 150f, 150f);
            c.Icon = Ui.Icon("Icon", c.Slot.transform, "product_" + p.Def.id).Stretch(2f, 2f, 2f, 2f);
            c.Icon.Shadow = 0.05f;
            c.Lock = Ui.Icon("Lock", c.Slot.transform, "lock").Place(Ui.Centre, 0f, 0f, 62f, 62f);
            c.Name = Ui.Title("Name", t, "", 34f, UiTheme.White, TextAnchor.MiddleLeft).Row(186f, 14f, 290f, 44f);
            c.Name.Shrink = true;
            c.Reason = Ui.Label("Reason", t, "", 28f, UiTheme.Muted, TextAnchor.UpperLeft).Row(186f, 66f, 30f, 80f);
            c.Reason.Wrap = true;
            c.Open = Ui.Node("Open", t).Stretch();
            c.Stock = Ui.Label("Stock", c.Open, "", 28f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleLeft).Row(186f, 62f, 290f, 40f);
            c.Stock.Shrink = true;
            c.Price = new PriceControl(c.Open, Sim);
            c.Price.Root.Row(180f, 112f, 296f, 92f);
            c.Way = Ui.Title("WayText", c.Open, "", 24f, UiTheme.White);
            c.WayBar = Ui.Bar("Way", c.Open).Row(186f, 216f, 296f, 30f);
            c.WayBar.Paint(UiTheme.Hex(0x8CF5F0), UiTheme.Hex(0x1AA8B4));
            c.Way.transform.SetParent(c.WayBar.transform, false);
            c.Way.Stretch();
            c.Way.Shrink = true;
            // Кто любит этот товар: подсказка, что закупать.
            c.Fans = new UiIcon[Mathf.Min(4, p.Def.lovedBy.Length)];
            for (int i = 0; i < c.Fans.Length; i++)
                c.Fans[i] = Ui.Icon("Fan" + i, c.Open, "customer_" + p.Def.lovedBy[i]).Place(Ui.TopLeft, 16f + i * 52f + (150f - c.Fans.Length * 52f) * 0.5f, -186f, 58f, 58f);
            c.Order = Ui.Button("Order", c.Open, UiTheme.ButtonGreen(), () => Buy(c, true));
            c.Order.Place(Ui.Right, -16f, 16f, 264f, 146f);
            c.Order.Sound = "";
            c.Order.Repeat = () => Buy(c, false);
            c.OrderTop = Ui.Label("Top", c.Order.Content, "", 27f, UiTheme.White, TextAnchor.MiddleCenter).Row(4f, 14f, 4f, 40f);
            c.OrderTop.Shrink = true;
            c.OrderCost = Ui.Title("Cost", c.Order.Content, "", 42f, UiTheme.White).Row(2f, 56f, 2f, 58f);
            c.OrderCost.Shrink = true;
            c.Ready = true;
            return c;
        }

        private bool Buy(Card c, bool first)
        {
            int units = UnitsToOrder(c.Product);
            OrderResult result = Sim.Inventory.TryOrder(c.Product, units);
            if (result == OrderResult.Ok)
            {
                AudioManager.Play("upgrade", 0.55f, 1.15f);
                Haptics.Medium();
                c.Order.Celebrate();
                Refresh();
                return true;
            }
            if (!first) return false;
            c.Order.Refuse();
            Game.ExplainOrder(result);
            return false;
        }

        /// <summary>Обычно партия, но если не хватает места или денег — столько, сколько получится.</summary>
        private int UnitsToOrder(ProductStock p)
        {
            int batch = Sim.Config.storage.orderBatch, possible = Sim.Inventory.AffordableUnits(p, batch);
            return possible > 0 ? possible : batch;
        }

        /// <summary>Прокрутить к товару, который закончился.</summary>
        public void Focus(ProductStock product)
        {
            for (int i = 0; i < _cards.Count; i++) if (_cards[i].Product == product) Scroll.ScrollTo(i * (CardHeight + CardGap));
        }

        public override void Refresh()
        {
            InventoryManager inv = Sim.Inventory;
            int used = inv.StoredTotal, way = inv.IncomingTotal;
            _bar.Value = inv.Capacity > 0 ? (used + way) / (float)inv.Capacity : 0f;
            _barText.Text = way > 0 ? L.Get("ui.goods.storage_way", used, inv.Capacity, way) : L.Get("ui.goods.storage", used, inv.Capacity);
            foreach (Card c in _cards) RefreshCard(c);
        }

        private void RefreshCard(Card c)
        {
            ProductStock p = c.Product;
            bool locked = !Sim.Inventory.IsUnlocked(p);
            if (locked != c.Locked || c.Name.Text.Length == 0)
            {
                c.Locked = locked;
                c.Shape.Style = locked ? UiTheme.CardLocked() : UiTheme.Card();
                c.Icon.Overlay = locked ? UiTheme.Hex(0x160B33, 235) : UiTheme.Clear;
                Ui.Show(c.Lock, locked);
                Ui.Show(c.Open, !locked);
                Ui.Show(c.Reason, locked);
            }
            c.Name.Text = L.Get(p.Def.NameKey);
            if (locked)
            {
                c.Reason.Text = L.Get("ui.unlock_at_shop", p.Def.requiredShopLevel);
                return;
            }
            int onShelves = 0, room = 0;
            foreach (ShelfState s in Sim.Building.Shelves)
                if (s.Built && s.Product == p) { onShelves += s.Stock; room += s.Capacity; }
            string shelf = room > 0 ? L.Get("ui.goods.on_shelf", onShelves, room) : "<#FFB3C0>" + L.Get("ui.goods.no_shelf") + "</>";
            c.Stock.Text = "<box> " + L.Get("ui.goods.stored", p.Stored) + "   " + shelf;
            c.Price.Show(p);

            DeliveryOrder order = null;
            int incoming = 0;
            foreach (DeliveryOrder o in Sim.Inventory.Orders)
            {
                if (o.Product != p) continue;
                incoming += o.Units;
                if (order == null || o.TimeLeft < order.TimeLeft) order = o;
            }
            Ui.Show(c.WayBar, order != null);
            if (order != null)
            {
                c.WayBar.Value = order.Progress01;
                c.Way.Text = L.Get("ui.goods.on_way", incoming, NumberFormatter.Time(Math.Ceiling(order.TimeLeft)));
            }

            int units = UnitsToOrder(p);
            bool ready = Sim.Inventory.CheckOrder(p, units) == OrderResult.Ok;
            c.OrderTop.Text = L.Get("ui.goods.order", units);
            c.OrderCost.Text = "<coin> " + L.Num(Sim.Inventory.OrderCost(p, units));
            if (ready == c.Ready) return;
            c.Ready = ready;
            c.Order.Shape.Style = ready ? UiTheme.ButtonGreen() : UiTheme.ButtonGrey();
        }
    }
}
