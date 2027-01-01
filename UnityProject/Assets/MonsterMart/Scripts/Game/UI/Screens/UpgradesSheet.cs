using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>«Улучшения»: полки по товарам и всё оборудование магазина, собранные по разделам.</summary>
    public sealed class UpgradesSheet : Sheet
    {
        private static readonly string[] Categories =
        {
            "shelves", "checkout", "speed", "storage", "delivery", "basket", "staff", "automation",
            "turbo", "reputation", "decor", "lighting", "technology", "parking", "teleport", "shop"
        };

        private readonly UiFlow _flow;
        private readonly UiStrip _strip;
        private readonly BuyModeBar _mode;
        private readonly UiFlow.Block[] _pages = new UiFlow.Block[Categories.Length];
        private float _hold;
        private int _key = -1;

        public UpgradesSheet(GameManager game, UiLayer layer) : base(game, layer, SheetKind.Upgrades, "ui.upgrades.title", "arrow", 0.74f, 164f)
        {
            _mode = new BuyModeBar(Head, Refresh);
            _mode.Rect.Row(0f, 0f, 0f, 74f);
            _flow = new UiFlow(Scroll);
            var icons = new string[Categories.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = Art.Upgrade(Categories[i]);
            _strip = new UiStrip(Head, icons, 74f, i => { _hold = 0.5f; _flow.ScrollTo(_pages[i]); });
            _strip.View.Row(0f, 82f, 0f, 82f);
        }

        protected override void OnShown()
        {
            _mode.Sync();
            _strip.Select(0);
            _hold = 0.3f;
        }

        public override void Relocalize()
        {
            base.Relocalize();
            _mode.Sync();
            _key = -1;
        }

        /// <summary>Состав списка меняется, когда на полках появляется новый товар.</summary>
        private int Key()
        {
            int key = 17;
            foreach (ShelfState s in Sim.Building.Shelves) if (s.Built && s.Product != null) key = key * 31 + s.Product.Def.number;
            return key & 0x7FFFFFFF;
        }

        private void Fill()
        {
            _flow.Clear();
            for (int i = 0; i < Categories.Length; i++)
            {
                string category = Categories[i];
                _pages[i] = _flow.Heading(L.Get("ui.upgrades." + category));
                if (category == "shelves")
                {
                    var seen = new HashSet<ProductStock>();
                    foreach (ShelfState s in Sim.Building.Shelves)
                    {
                        if (!s.Built || s.Product == null || !seen.Add(s.Product)) continue;
                        ProductStock product = s.Product;
                        _flow.Add("Shelf_" + product.Def.id, UpgradeCard.Height, root =>
                        {
                            var card = new UpgradeCard(root, "Card", c => BuyShelf(product, c));
                            card.Rect.Stretch();
                            return () => { ShelfState shelf = ShelfWith(product); if (shelf != null) FillShelf(Sim, card, shelf); };
                        });
                    }
                    continue;
                }
                if (category == "shop") { Shop(); continue; }
                foreach (UpgradeDefinition d in Sim.Database.upgrades)
                {
                    if (d.category != category) continue;
                    UpgradeDefinition def = d;
                    _flow.Add("Upgrade_" + d.id, UpgradeCard.Height, root =>
                    {
                        var card = new UpgradeCard(root, "Card", c => Buy(def, c));
                        card.Rect.Stretch();
                        return () => Show(card, def);
                    });
                }
            }
            _flow.Layout();
        }

        /// <summary>Уровень самого магазина покупается в «Стройке».</summary>
        private void Shop()
        {
            _flow.Add("Shop", 150f, root =>
            {
                var card = new RowCard(root, 150f, "shop", 258f, () => Game.Ui.Open(SheetKind.Build));
                return () =>
                {
                    int level = Sim.Building.ShopLevel;
                    ShopLevelDefinition next = Sim.Building.NextShopLevel;
                    card.Name.Text = L.Get(Sim.Database.ShopTitleKey(level));
                    card.Text.Text = L.Get("ui.level", level);
                    if (next == null) card.SetButton(ButtonLook.Done, "", "");
                    else card.SetButton(Sim.Building.CheckShopUpgrade() == BuyResult.Ok ? ButtonLook.Gold : ButtonLook.Grey, L.Get("ui.build.expand"), "<coin> " + L.Num(next.cost));
                };
            });
        }

        private bool BuyShelf(ProductStock product, UpgradeCard card)
        {
            ShelfState shelf = ShelfWith(product);
            if (shelf == null || !Sim.Building.UpgradeShelf(shelf, BuyModeBar.Mode)) { Explain(); return false; }
            Game.OnUpgraded(card);
            _flow.Tick(true);
            return true;
        }

        private bool Buy(UpgradeDefinition def, UpgradeCard card)
        {
            if (!Sim.Upgrades.TryPurchase(def, BuyModeBar.Mode)) { Explain(); return false; }
            Game.OnUpgraded(card);
            _flow.Tick(true);
            return true;
        }

        private void Explain() { Game.Ui.Toasts.Hint("coin", L.Get("ui.need_coins")); }

        private ShelfState ShelfWith(ProductStock product)
        {
            foreach (ShelfState s in Sim.Building.Shelves) if (s.Built && s.Product == product) return s;
            return null;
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
            _hold -= dt;
            if (_hold > 0f) return;
            int page = 0;
            float top = Scroll.Position + 110f;
            for (int i = 0; i < _pages.Length; i++) if (_pages[i] != null && _pages[i].Top <= top) page = i;
            if (Scroll.AtEnd) page = _pages.Length - 1;
            _strip.Select(page);
        }

        /// <summary>Карточка уровня товара и его полки; используется и на панели полки.</summary>
        public static void FillShelf(GameSimulation sim, UpgradeCard card, ShelfState shelf)
        {
            ProductStock p = shelf.Product;
            UpgradeQuote q = sim.Building.QuoteShelf(shelf, BuyModeBar.Mode);
            int next = p.Level + Math.Max(1, q.Levels);
            BigNumber now = sim.Economy.ShelfPrice(p, p.Level), after = sim.Economy.ShelfPrice(p, Math.Min(next, sim.Config.shelves.maxLevel));
            string effect = L.Get("ui.effect.price") + "\n" + (q.MaxedOut ? "<coin> <#FFFFFF>" + L.Num(now) + "</>" : "<coin> " + Change(L.Num(now), L.Num(after)));
            int from, to, tier;
            Look(sim.Config.shelves.visualTiers, p.Level, out from, out to, out tier);
            card.ShowLevel("product_" + p.Def.id, L.Get("ui.shelf_of", L.Get(p.Def.NameKey)), p.Level, effect, from, shelf.VisualTier > tier ? 0 : to, "shelf_" + Math.Min(3, tier + 1));
            card.ShowPrice(q, null);
        }

        private void Show(UpgradeCard card, UpgradeDefinition d)
        {
            if (!Sim.Upgrades.IsUnlocked(d))
            {
                card.ShowLocked(Art.Upgrade(d, 0), L.Get(d.NameKey), L.Get("ui.unlock_at_shop", d.requiredShopLevel));
                return;
            }
            int level = Sim.Upgrades.Level(d.id);
            UpgradeQuote q = Sim.Upgrades.Quote(d, BuyModeBar.Mode);
            int next = Math.Min(d.maxLevel, level + Math.Max(1, q.Levels));
            string now = Value(d, level), effect = L.Get(d.DescriptionKey) + "\n" + (q.MaxedOut ? "<#FFFFFF>" + now + "</>" : Change(now, Value(d, next)));
            int from, to, tier;
            Look(d.visualTiers, level, out from, out to, out tier);
            card.ShowLevel(Art.Upgrade(d, tier), L.Get(d.NameKey), level, effect, from, to, Art.Upgrade(d, tier + 1));
            card.ShowPrice(q, null);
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
                case UpgradeEffect.ExtraItemChance:
                case UpgradeEffect.BulkScan: return NumberFormatter.Percent(v);
                case UpgradeEffect.Comfort: return "+" + NumberFormatter.Decimal(v * 100d, 1) + "%";
                case UpgradeEffect.ExtraCustomers: return "+" + NumberFormatter.Decimal(v, 0);
                case UpgradeEffect.SelfCheckout: return L.Get("ui.value.per_second", NumberFormatter.Decimal(v, 2));
                default: return "+" + NumberFormatter.Percent(v - 1d);
            }
        }
    }
}
