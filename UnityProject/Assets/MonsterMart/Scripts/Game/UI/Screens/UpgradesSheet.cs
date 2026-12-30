using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>«Улучшения»: полки по товарам и оборудование магазина.</summary>
    public sealed class UpgradesSheet : Sheet
    {
        private sealed class Row
        {
            public UpgradeCard Card;
            public ProductStock Product;
            public UpgradeDefinition Def;
        }

        private readonly List<Row> _rows = new List<Row>();
        private readonly BuyModeBar _mode;

        public UpgradesSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Upgrades, "ui.upgrades.title", "arrow", 0.63f, 76f)
        {
            _mode = new BuyModeBar(Head, Refresh);
            _mode.Rect.Stretch(0f, 0f, 0f, 2f);
            foreach (ProductStock p in Sim.Inventory.Products)
            {
                ProductStock product = p;
                _rows.Add(new Row { Product = p, Card = new UpgradeCard(Scroll.Content, "Shelf_" + p.Def.id, card => BuyShelf(product, card)) });
            }
            foreach (UpgradeDefinition d in Sim.Database.upgrades)
            {
                UpgradeDefinition def = d;
                _rows.Add(new Row { Def = d, Card = new UpgradeCard(Scroll.Content, "Upgrade_" + d.id, card => Buy(def, card)) });
            }
        }

        private bool BuyShelf(ProductStock product, UpgradeCard card)
        {
            ShelfState shelf = ShelfWith(product);
            if (shelf == null || !Sim.Building.UpgradeShelf(shelf, BuyModeBar.Mode)) { Explain(); return false; }
            Game.OnUpgraded(card);
            Refresh();
            return true;
        }

        private bool Buy(UpgradeDefinition def, UpgradeCard card)
        {
            if (!Sim.Upgrades.TryPurchase(def, BuyModeBar.Mode)) { Explain(); return false; }
            Game.OnUpgraded(card);
            Refresh();
            return true;
        }

        private void Explain() { Game.Ui.Toasts.Hint("coin", L.Get("ui.need_coins")); }

        private ShelfState ShelfWith(ProductStock product)
        {
            foreach (ShelfState s in Sim.Building.Shelves) if (s.Built && s.Product == product) return s;
            return null;
        }

        protected override void OnShown() { _mode.Sync(); }

        public override void Relocalize()
        {
            base.Relocalize();
            _mode.Sync();
        }

        public override void Refresh()
        {
            float y = 4f;
            foreach (Row r in _rows)
            {
                bool visible;
                if (r.Product != null) visible = RefreshShelf(r);
                else { RefreshUpgrade(r); visible = true; }
                Ui.Show(r.Card.Shape, visible);
                if (!visible) continue;
                r.Card.Rect.Row(8f, y, 8f, UpgradeCard.Height);
                y += UpgradeCard.Height + CardGap;
            }
            Scroll.SetHeight(y);
        }

        private bool RefreshShelf(Row r)
        {
            ShelfState shelf = ShelfWith(r.Product);
            if (shelf == null) return false;
            FillShelf(Sim, r.Card, shelf);
            return true;
        }

        /// <summary>Карточка уровня товара и его полки; используется и на панели полки.</summary>
        public static void FillShelf(GameSimulation sim, UpgradeCard card, ShelfState shelf)
        {
            ProductStock p = shelf.Product;
            UpgradeQuote q = sim.Building.QuoteShelf(shelf, BuyModeBar.Mode);
            int next = p.Level + Math.Max(1, q.Levels);
            BigNumber now = sim.Economy.ShelfPrice(p, p.Level), after = sim.Economy.ShelfPrice(p, Math.Min(next, sim.Config.shelves.maxLevel));
            string effect = L.Get("ui.effect.price") + "\n" + (q.MaxedOut ? "<#FFFFFF>" + L.Num(now) + "$</>" : Change(L.Num(now) + "$", L.Num(after) + "$"));
            int from, to, tier;
            Look(sim.Config.shelves.visualTiers, p.Level, out from, out to, out tier);
            card.ShowLevel("shelf_" + shelf.VisualTier, L.Get("ui.shelf_of", L.Get(p.Def.NameKey)), p.Level, effect, from, shelf.VisualTier > tier ? 0 : to, "shelf_" + Math.Min(3, tier + 1));
            card.ShowPrice(q, null);
        }

        private void RefreshUpgrade(Row r)
        {
            UpgradeDefinition d = r.Def;
            if (!Sim.Upgrades.IsUnlocked(d))
            {
                r.Card.ShowLocked(IconOf(d, 0), L.Get(d.NameKey), L.Get("ui.unlock_at_shop", d.requiredShopLevel));
                return;
            }
            int level = Sim.Upgrades.Level(d.id);
            UpgradeQuote q = Sim.Upgrades.Quote(d, BuyModeBar.Mode);
            int next = Math.Min(d.maxLevel, level + Math.Max(1, q.Levels));
            string now = Value(d, level), effect = L.Get(d.DescriptionKey) + "\n" + (q.MaxedOut ? "<#FFFFFF>" + now + "</>" : Change(now, Value(d, next)));
            int from, to, tier;
            Look(d.visualTiers, level, out from, out to, out tier);
            r.Card.ShowLevel(IconOf(d, tier), L.Get(d.NameKey), level, effect, from, to, IconOf(d, tier + 1));
            r.Card.ShowPrice(q, null);
        }

        private static string Change(string from, string to) { return "<#FFFFFF>" + from + "</> <next> <#73FF57>" + to + "</>"; }

        /// <summary>На каком уровне сменится вид: from — начало ступени, to — следующая (0 — больше нет).</summary>
        private static void Look(int[] tiers, int level, out int from, out int to, out int tier)
        {
            from = 0;
            to = 0;
            tier = 0;
            for (int i = 0; i < tiers.Length; i++)
            {
                if (level >= tiers[i]) { from = tiers[i]; tier = i + 1; continue; }
                to = tiers[i];
                return;
            }
        }

        private static string Value(UpgradeDefinition d, int level)
        {
            double v = d.EffectAt(level);
            switch (d.effect)
            {
                case UpgradeEffect.StorageCapacity: return L.Get("ui.value.units", (int)Math.Round(v));
                case UpgradeEffect.TurboDuration: return L.Get("ui.value.seconds", NumberFormatter.Decimal(v, 0));
                case UpgradeEffect.ExtraItemChance: return NumberFormatter.Percent(v);
                default: return "+" + NumberFormatter.Percent(v - 1d);
            }
        }

        private static string IconOf(UpgradeDefinition d, int tier)
        {
            switch (d.id)
            {
                case "checkout": return "checkout_" + Math.Min(3, tier);
                case "tap_power": return "hand";
                case "signboard": return "sign";
                case "lighting": return "lamp";
                case "storage": return "storage";
                case "delivery": return "drone";
                case "baskets": return "basket";
                case "combo": return "flame";
                case "turbo": return "bolt";
                default: return "star";
            }
        }
    }
}
