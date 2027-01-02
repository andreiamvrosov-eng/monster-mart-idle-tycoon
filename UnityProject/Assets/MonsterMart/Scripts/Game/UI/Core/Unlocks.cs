using System.Collections.Generic;
using MonsterMart.Core;

namespace MonsterMart.Game
{
    /// <summary>
    /// Что откроет уровень магазина: мир, великан, сотрудники, товары, события, гости, места и украшения.
    /// Один список для стройки, праздничного окна и подсказки о ближайшей цели.
    /// </summary>
    public static class Unlocks
    {
        public struct Item
        {
            public string Icon, Name;
        }

        private static readonly List<List<Item>> s_Groups = new List<List<Item>>();

        /// <summary>Всё, что открывается на уровне. Сначала самое заманчивое, виды новинок чередуются.</summary>
        public static List<Item> At(GameSimulation sim, int level)
        {
            GameDatabase db = sim.Database;
            s_Groups.Clear();
            List<Item> worlds = Group(), giant = Group(), staff = Group(), products = Group(), size = Group(), events = Group(), guests = Group(), places = Group(), upgrades = Group(), decor = Group();
            foreach (WorldDefinition w in db.worlds) if (w.requiredShopLevel == level && w.number > 1) Add(worlds, Art.World(w.number), w.NameKey);
            foreach (EventDefinition e in db.events) if (e.requiredShopLevel == level && level > 1) Add(e.id == EventManager.GiantId ? giant : events, Art.Event(e.id), e.NameKey);
            foreach (EmployeeDefinition e in db.employees) if (e.requiredShopLevel == level) Add(staff, "employee_" + e.id, "ui.role." + e.role.ToString().ToLowerInvariant());
            foreach (ProductDefinition p in db.products) if (p.requiredShopLevel == level) Add(products, "product_" + p.id, p.NameKey);
            if (ShopLayout.GrowsAt(level)) Add(size, "hammer", "ui.new_size");
            foreach (CustomerDefinition c in db.customers) if (c.requiredShopLevel == level) Add(guests, "customer_" + c.id, c.NameKey);
            foreach (CheckoutStation c in sim.Checkouts.All) if (sim.Checkouts.SlotOf(c).requiredShopLevel == level) Add(places, "checkout_1", "ui.new_checkout");
            foreach (ShelfState s in sim.Building.Shelves) if (sim.Building.SlotOf(s).requiredShopLevel == level) Add(places, "shelf_1", "ui.new_place");
            foreach (UpgradeDefinition u in db.upgrades) if (u.requiredShopLevel == level) Add(upgrades, Art.Upgrade(u, 0), u.NameKey);
            foreach (DecorDefinition d in db.decor) if (d.requiredShopLevel == level && level > 1) Add(decor, "decor_" + d.id, d.NameKey);

            var all = new List<Item>();
            bool more = true;
            for (int i = 0; more; i++)
            {
                more = false;
                foreach (List<Item> group in s_Groups)
                {
                    if (i >= group.Count) continue;
                    all.Add(group[i]);
                    more = true;
                }
            }
            return all;
        }

        private static List<Item> Group()
        {
            var group = new List<Item>();
            s_Groups.Add(group);
            return group;
        }

        private static void Add(List<Item> group, string icon, string key)
        {
            string name = L.Get(key);
            // Две одинаковые новинки подряд (два места под полки, два грузчика) показываются одной картинкой.
            foreach (Item item in group) if (item.Icon == icon && item.Name == name) return;
            group.Add(new Item { Icon = icon, Name = name });
        }
    }
}
