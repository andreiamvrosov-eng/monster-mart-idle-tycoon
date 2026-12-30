using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Панель одной полки: запас, пополнение, заказ, цена, улучшение, смена товара.</summary>
    public sealed class ShelfSheet : Sheet
    {
        private readonly UiShape _main, _choice;
        private readonly UiIcon _icon;
        private readonly GameText _stockText, _stored, _fillText, _orderTop, _orderCost, _choiceTitle;
        private readonly UiBar _stock;
        private readonly UiButton _fill, _order;
        private readonly PriceControl _price;
        private readonly UpgradeCard _upgrade;
        private readonly BuyModeBar _mode;
        private readonly List<UiButton> _products = new List<UiButton>();
        private readonly List<UiIcon> _productLocks = new List<UiIcon>();
        private ShelfState _shelf;
        private int _look = -1;

        public ShelfSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Shelf, "ui.shelf.title", "shelf_1", 0.63f, 76f)
        {
            _mode = new BuyModeBar(Head, Refresh);
            _mode.Rect.Stretch(0f, 0f, 0f, 2f);
            _shelf = Sim.Building.Shelves[0];

            _upgrade = new UpgradeCard(Scroll.Content, "ShelfUpgrade", card =>
            {
                if (!Sim.Building.UpgradeShelf(_shelf, BuyModeBar.Mode)) { Game.Ui.Toasts.Hint("coin", L.Get("ui.need_coins")); return false; }
                Game.OnUpgraded(card);
                Refresh();
                return true;
            });
            _upgrade.Rect.Row(8f, 4f, 8f, UpgradeCard.Height);

            _main = Ui.Panel("Main", Scroll.Content, UiTheme.Card()).Row(8f, 4f + UpgradeCard.Height + CardGap, 8f, 300f);
            Transform t = _main.transform;
            UiShape slot = Ui.Panel("Slot", t, UiTheme.Slot()).Place(Ui.TopLeft, 16f, -16f, 150f, 150f);
            _icon = Ui.Icon("Icon", slot.transform, "").Stretch(2f, 2f, 2f, 2f);
            _stock = Ui.Bar("Stock", t).Row(186f, 20f, 20f, 48f);
            _stockText = Ui.Title("Text", _stock.transform, "", 30f, UiTheme.White).Stretch();
            _stored = Ui.Label("Stored", t, "", 28f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleLeft).Row(190f, 74f, 20f, 38f);
            _stored.Shrink = true;
            _price = new PriceControl(t, Sim);
            _price.Root.Place(Ui.BottomLeft, 16f, 18f, 452f, 92f);
            _fill = Ui.TextButton("Fill", t, UiTheme.ButtonBlue(), "", 34f, () =>
            {
                if (Sim.Building.Restock(_shelf) == 0)
                {
                    _fill.Refuse();
                    Game.Ui.Toasts.Hint("box", L.Get(_shelf.Missing == 0 ? "ui.shelf.is_full" : "ui.shelf.no_stock"));
                }
                Refresh();
            });
            _fill.Sound = "";
            _fill.Place(Ui.BottomRight, -16f, 14f, 246f, 104f);
            _fillText = _fill.Label;
            _fillText.Shrink = true;
            _order = Ui.Button("Order", t, UiTheme.ButtonGreen(), Order);
            _order.Sound = "";
            _order.Place(Ui.BottomRight, -274f, 14f, 226f, 104f);
            _orderTop = Ui.Label("Top", _order.Content, "", 24f, UiTheme.White, TextAnchor.MiddleCenter).Row(2f, 6f, 2f, 32f);
            _orderTop.Shrink = true;
            _orderCost = Ui.Title("Cost", _order.Content, "", 34f, UiTheme.White).Row(2f, 36f, 2f, 48f);
            _orderCost.Shrink = true;
            float y = 4f + UpgradeCard.Height + CardGap + 300f + CardGap;

            _choice = Ui.Panel("Choice", Scroll.Content, UiTheme.Card()).Row(8f, y, 8f, 250f);
            _choiceTitle = Ui.Title("Title", _choice.transform, "", 31f, UiTheme.White, TextAnchor.MiddleLeft).Row(24f, 12f, 24f, 44f);
            for (int i = 0; i < Sim.Inventory.Products.Count; i++)
            {
                ProductStock p = Sim.Inventory.Products[i];
                UiButton b = Ui.IconButton("Product_" + p.Def.id, _choice.transform, UiTheme.Slot(), "product_" + p.Def.id, 148f, () => Choose(p));
                var rt = (RectTransform)b.transform;
                rt.anchorMin = new Vector2(i / 5f, 0f);
                rt.anchorMax = new Vector2((i + 1) / 5f, 0f);
                rt.pivot = Ui.Bottom;
                rt.offsetMin = new Vector2(12f, 18f);
                rt.offsetMax = new Vector2(-12f, 182f);
                _products.Add(b);
                _productLocks.Add(Ui.Icon("Lock", b.Content, "lock").Place(Ui.Centre, 0f, 0f, 56f, 56f));
            }
            Scroll.SetHeight(y + 254f);
        }

        public RectTransform UpgradeRect { get { return (RectTransform)_upgrade.Buy.transform; } }

        public void Target(ShelfState shelf)
        {
            _shelf = shelf;
            _look = -1;
        }

        private void Order()
        {
            int batch = Sim.Config.storage.orderBatch, possible = Sim.Inventory.AffordableUnits(_shelf.Product, batch);
            OrderResult result = Sim.Inventory.TryOrder(_shelf.Product, possible > 0 ? possible : batch);
            if (result == OrderResult.Ok) { AudioManager.Play("upgrade", 0.55f, 1.15f); _order.Celebrate(); }
            else { _order.Refuse(); Game.ExplainOrder(result); }
            Refresh();
        }

        private void Choose(ProductStock product)
        {
            if (product == _shelf.Product) return;
            if (!Sim.Inventory.IsUnlocked(product)) { Game.Ui.Toasts.Hint("lock", L.Get("ui.need_shop", product.Def.requiredShopLevel)); return; }
            // Прежний товар возвращается на склад, поэтому игрок ничего не теряет.
            if (!Sim.Building.AssignProduct(_shelf, product)) return;
            AudioManager.Play("restock");
            Sim.Building.Restock(_shelf);
            _look = -1;
            Refresh();
        }

        protected override void OnShown() { _mode.Sync(); }

        public override void Relocalize()
        {
            base.Relocalize();
            _mode.Sync();
            _choiceTitle.Text = L.Get("ui.shelf.choose");
            _fillText.Text = L.Get("ui.shelf.fill");
        }

        public override void Refresh()
        {
            if (!_shelf.Built || _shelf.Product == null) return;
            ProductStock p = _shelf.Product;
            Title = L.Get(p.Def.NameKey);
            _icon.Icon = "product_" + p.Def.id;
            _stock.Value = _shelf.Capacity > 0 ? _shelf.Stock / (float)_shelf.Capacity : 0f;
            _stockText.Text = L.Get("ui.goods.on_shelf", _shelf.Stock, _shelf.Capacity);
            int incoming = Sim.Inventory.IncomingOf(p);
            _stored.Text = "<box> " + L.Get("ui.goods.stored", p.Stored) + (incoming > 0 ? "   <truck> +" + incoming : "");
            _price.Show(p);
            int batch = Sim.Config.storage.orderBatch, possible = Sim.Inventory.AffordableUnits(p, batch), units = possible > 0 ? possible : batch;
            _orderTop.Text = L.Get("ui.goods.order", units);
            _orderCost.Text = "<coin> " + L.Num(Sim.Inventory.OrderCost(p, units));
            bool canFill = _shelf.Missing > 0 && p.Stored > 0, canOrder = possible > 0;
            int look = (canFill ? 1 : 0) + (canOrder ? 2 : 0) + p.Def.number * 8 + Sim.Building.ShopLevel * 128;
            if (look != _look)
            {
                _look = look;
                _fill.Shape.Style = canFill ? UiTheme.ButtonBlue() : UiTheme.ButtonGrey();
                _order.Shape.Style = canOrder ? UiTheme.ButtonGreen() : UiTheme.ButtonGrey();
                for (int i = 0; i < _products.Count; i++)
                {
                    ProductStock item = Sim.Inventory.Products[i];
                    bool open = Sim.Inventory.IsUnlocked(item), selected = item == p;
                    ShapeStyle style = UiTheme.Slot();
                    if (selected) { style.line = UiTheme.Green; style.border = 6f; style.top = UiTheme.Hex(0x3E6B45); style.bottom = UiTheme.Hex(0x274A3A); }
                    _products[i].Shape.Style = style;
                    _products[i].IconView.Overlay = open ? UiTheme.Clear : UiTheme.Hex(0x160B33, 235);
                    Ui.Show(_productLocks[i], !open);
                }
            }
            UpgradesSheet.FillShelf(Sim, _upgrade, _shelf);
        }
    }
}
