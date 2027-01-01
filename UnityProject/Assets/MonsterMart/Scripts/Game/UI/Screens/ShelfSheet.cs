using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Панель одной полки: запас, пополнение, заказ, цена, улучшение, смена товара.</summary>
    public sealed class ShelfSheet : Sheet
    {
        private const int Columns = 5;
        private const float TileHeight = 218f;
        private readonly BuyModeBar _mode;
        private readonly UiFlow _flow;
        private UpgradeCard _upgrade;
        private ShelfState _shelf;
        private int _key = -1;

        public ShelfSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Shelf, "ui.shelf.title", "shelf_1", 0.66f, 76f)
        {
            _mode = new BuyModeBar(Head, Refresh);
            _mode.Rect.Stretch(0f, 0f, 0f, 2f);
            _shelf = Sim.Building.Shelves[0];
            _flow = new UiFlow(Scroll);
        }

        /// <summary>Кнопка улучшения: на неё показывает обучение.</summary>
        public RectTransform UpgradeRect { get { return _upgrade != null && _upgrade.Rect != null ? (RectTransform)_upgrade.Buy.transform : Scroll.View; } }

        public void Target(ShelfState shelf)
        {
            _shelf = shelf;
            _key = -1;
        }

        protected override void OnShown() { _mode.Sync(); }

        public override void Relocalize()
        {
            base.Relocalize();
            _mode.Sync();
            _key = -1;
        }

        private void Fill()
        {
            _flow.Clear();
            _flow.Add("Upgrade", UpgradeCard.Height, root =>
            {
                _upgrade = new UpgradeCard(root, "Card", card =>
                {
                    if (!Sim.Building.UpgradeShelf(_shelf, BuyModeBar.Mode)) { Game.Ui.Toasts.Hint("coin", L.Get("ui.need_coins")); return false; }
                    Game.OnUpgraded(card);
                    Refresh();
                    return true;
                });
                _upgrade.Rect.Stretch();
                UpgradeCard mine = _upgrade;
                return () => UpgradesSheet.FillShelf(Sim, mine, _shelf);
            });
            _flow.Add("Main", 300f, Main);
            _flow.Heading(L.Get("ui.shelf.choose"));
            // Сначала новинки: они дороже. В конце — ближайшие закрытые товары.
            var list = new List<ProductStock>();
            List<ProductStock> all = Sim.Inventory.Products;
            for (int i = all.Count - 1; i >= 0; i--) if (Sim.Inventory.IsUnlocked(all[i])) list.Add(all[i]);
            for (int i = 0, locked = 0; i < all.Count && locked < 3; i++) if (!Sim.Inventory.IsUnlocked(all[i])) { list.Add(all[i]); locked++; }
            for (int i = 0; i < list.Count; i += Columns)
            {
                int from = i;
                _flow.Add("Row" + i / Columns, TileHeight, root =>
                {
                    Action row = null;
                    for (int k = 0; k < Columns && from + k < list.Count; k++) row += Choice(root, k, list[from + k]);
                    return row;
                });
            }
            _flow.Layout();
        }

        private Action Choice(RectTransform root, int column, ProductStock p)
        {
            var tile = new Tile(root, column, Columns, TileHeight, "product_" + p.Def.id, () => Choose(p));
            tile.Name.Text = L.Get(p.Def.NameKey);
            return () =>
            {
                bool open = Sim.Inventory.IsUnlocked(p), selected = _shelf.Product == p;
                int shelves = 0;
                foreach (ShelfState s in Sim.Building.Shelves) if (s.Built && s.Product == p) shelves++;
                tile.Paint(Art.Of(p.Def.rarity), selected, !open);
                tile.Darken(!open);
                tile.ShowMark(selected ? "check" : null, UiTheme.Green);
                if (!open) tile.SetFoot(ButtonLook.Grey, "<shop> " + p.Def.requiredShopLevel);
                else tile.SetFoot(shelves == 0 ? ButtonLook.Violet : ButtonLook.None, "<box> " + p.Stored);
            };
        }

        private Action Main(RectTransform root)
        {
            Transform t = Ui.Panel("Main", root, UiTheme.Card()).Stretch().transform;
            UiButton slot = Ui.Button("Slot", t, UiTheme.Slot(), () => Game.Ui.Product.Open(_shelf.Product));
            slot.Place(Ui.TopLeft, 16f, -16f, 150f, 150f);
            slot.Content.Stretch();
            UiIcon icon = Ui.Icon("Icon", slot.Content, "").Stretch(2f, 2f, 2f, 2f);
            UiShape info = Ui.Panel("Info", slot.Content, UiTheme.Badge(UiTheme.Violet)).Place(Ui.TopRight, Ui.Centre, -16f, -16f, 44f, 44f);
            Ui.Icon("Icon", info.transform, "info").Place(Ui.Centre, 0f, 0f, 30f, 30f);
            UiBar stock = Ui.Bar("Stock", t).Row(186f, 20f, 20f, 48f);
            GameText stockText = Ui.Title("Text", stock.transform, "", 30f, UiTheme.White).Stretch();
            GameText stored = Ui.Label("Stored", t, "", 28f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleLeft).Row(190f, 74f, 20f, 38f);
            stored.Shrink = true;
            var price = new PriceControl(t, Sim);
            price.Root.Place(Ui.BottomLeft, 16f, 18f, 452f, 92f);
            UiButton fill = null;
            fill = Ui.TextButton("Fill", t, UiTheme.ButtonBlue(), L.Get("ui.shelf.fill"), 34f, () =>
            {
                if (Sim.Building.Restock(_shelf) == 0)
                {
                    fill.Refuse();
                    Game.Ui.Toasts.Hint("box", L.Get(_shelf.Missing == 0 ? "ui.shelf.is_full" : "ui.shelf.no_stock"));
                }
                Refresh();
            });
            fill.Sound = "";
            fill.Place(Ui.BottomRight, -16f, 14f, 246f, 104f);
            fill.Label.Shrink = true;
            UiButton order = null;
            order = Ui.Button("Order", t, UiTheme.ButtonGreen(), () => Order(order));
            order.Sound = "";
            order.Place(Ui.BottomRight, -274f, 14f, 226f, 104f);
            GameText top = Ui.Label("Top", order.Content, "", 24f, UiTheme.White, TextAnchor.MiddleCenter).Row(2f, 6f, 2f, 32f);
            top.Shrink = true;
            GameText cost = Ui.Title("Cost", order.Content, "", 34f, UiTheme.White).Row(2f, 36f, 2f, 48f);
            cost.Shrink = true;
            int look = -1;
            return () =>
            {
                ProductStock p = _shelf.Product;
                icon.Icon = "product_" + p.Def.id;
                stock.Value = _shelf.Capacity > 0 ? _shelf.Stock / (float)_shelf.Capacity : 0f;
                stockText.Text = L.Get("ui.goods.on_shelf", _shelf.Stock, _shelf.Capacity);
                int incoming = Sim.Inventory.IncomingOf(p);
                stored.Text = "<box> " + L.Get("ui.goods.stored", p.Stored) + (incoming > 0 ? "   <truck> +" + incoming : "");
                price.Show(p);
                int batch = Sim.Config.storage.orderBatch, possible = Sim.Inventory.AffordableUnits(p, batch), units = possible > 0 ? possible : batch;
                top.Text = L.Get("ui.goods.order", units);
                cost.Text = "<coin> " + L.Num(Sim.Inventory.OrderCost(p, units));
                int now = (_shelf.Missing > 0 && p.Stored > 0 ? 1 : 0) + (possible > 0 ? 2 : 0);
                if (now == look) return;
                look = now;
                fill.Shape.Style = (now & 1) != 0 ? UiTheme.ButtonBlue() : UiTheme.ButtonGrey();
                order.Shape.Style = (now & 2) != 0 ? UiTheme.ButtonGreen() : UiTheme.ButtonGrey();
            };
        }

        private void Order(UiButton button)
        {
            int batch = Sim.Config.storage.orderBatch, possible = Sim.Inventory.AffordableUnits(_shelf.Product, batch);
            OrderResult result = Sim.Inventory.TryOrder(_shelf.Product, possible > 0 ? possible : batch);
            if (result == OrderResult.Ok) { AudioManager.Play("upgrade", 0.55f, 1.15f); button.Celebrate(); }
            else { button.Refuse(); Game.ExplainOrder(result); }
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
            Refresh();
        }

        public override void Refresh()
        {
            if (!_shelf.Built || _shelf.Product == null) return;
            Title = L.Get(_shelf.Product.Def.NameKey);
            int key = Sim.Inventory.UnlockedCount;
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
    }
}
