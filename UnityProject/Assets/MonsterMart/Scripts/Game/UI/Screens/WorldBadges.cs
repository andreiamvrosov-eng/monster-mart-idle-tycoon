using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Значки над предметами магазина: запас на полках, стрелки улучшений, желания покупателей.</summary>
    public sealed class WorldBadges
    {
        private sealed class ShelfBadge
        {
            public ShelfController Shelf;
            public RectTransform Root, Plate;
            public UiShape PlateShape;
            public UiIcon Product;
            public UiBar Stock;
            public GameText Count;
            public UiButton Action, Upgrade;
            public UiRing Ring;
            public GameText Price;
            public int Shown = int.MinValue, Mode = -1;
            public float Pop;
            public bool CanUpgrade;
        }

        /// <summary>Над кассой: цена нового места, ключ при поломке, рука, если некому пробивать.</summary>
        private sealed class CheckoutBadge
        {
            public CheckoutController Checkout;
            public RectTransform Root;
            public UiShape Plate;
            public GameText Price;
            public UiButton Repair;
            public UiRing Ring;
            public UiIcon Hand;
            public int Shown = -1, Mode = -1;
            public float Pop;
        }
        private enum Thought { None, Wish, Basket, Sad }

        private sealed class Bubble
        {
            public RectTransform Root;
            public UiShape Plate;
            public UiIcon Icon;
            public GameText Text;
            public CanvasGroup Group;
            public Thought Thought;
            public ProductStock Product;
            public int Quantity;
            public float Alpha;
        }

        private readonly GameManager _game;
        private readonly GameSimulation _sim;
        private readonly UiLayer _layer;
        private readonly RectTransform _root;
        private readonly List<ShelfBadge> _shelves = new List<ShelfBadge>();
        private readonly List<CheckoutBadge> _checkouts = new List<CheckoutBadge>();
        private readonly List<ShelfBadge> _offers = new List<ShelfBadge>();
        private readonly List<BigNumber> _prices = new List<BigNumber>();
        private readonly Dictionary<CustomerView, Bubble> _used = new Dictionary<CustomerView, Bubble>();
        private readonly Stack<Bubble> _free = new Stack<Bubble>();
        private readonly List<CustomerView> _gone = new List<CustomerView>();
        private float _time, _scan, _scale = 1f;

        public WorldBadges(GameManager game, UiLayer layer)
        {
            _game = game;
            _sim = game.Sim;
            _layer = layer;
            _root = Ui.Node("Badges", layer.Full).Stretch();
            foreach (CheckoutController c in game.World.Checkouts) _checkouts.Add(Create(c));
            foreach (ShelfController s in game.World.Shelves) _shelves.Add(Create(s));
        }

        public void SetVisible(bool visible) { Ui.Show(_root, visible); }

        private ShelfBadge Create(ShelfController shelf)
        {
            var b = new ShelfBadge { Shelf = shelf };
            b.Root = Ui.Node("Shelf" + shelf.State.Index, _root).Place(Ui.BottomLeft, Ui.Bottom, 0f, 0f, 200f, 90f);
            b.PlateShape = Ui.Panel("Plate", b.Root, UiTheme.Radius(UiTheme.Pill(), 28f));
            b.Plate = b.PlateShape.Place(Ui.Bottom, 0f, 0f, 168f, 54f).rectTransform;
            b.Product = Ui.Icon("Product", b.Plate, "").Place(Ui.Left, Ui.Centre, 24f, 3f, 66f, 66f);
            b.Stock = Ui.Bar("Stock", b.Plate).Stretch(54f, 15f, 14f, 15f);
            b.Count = Ui.Title("Count", b.Plate, "", 26f, UiTheme.White).Stretch(54f, 0f, 14f, 2f);
            b.Price = Ui.Title("Price", b.Plate, "", 32f, UiTheme.White).Stretch(8f, 0f, 8f, 3f);
            b.Action = Ui.IconButton("Action", b.Root, UiTheme.Round(UiTheme.ButtonGreen(), 96f), "box", 66f, () => _game.TapShelf(shelf, false));
            b.Action.Place(Ui.Bottom, 0f, 60f, 96f, 96f);
            b.Action.Sound = "";
            b.Ring = Ui.Ring("Ring", b.Root).Place(Ui.Bottom, 0f, 60f, 92f, 92f);
            b.Ring.Thickness = 10f;
            b.Ring.color = UiTheme.Teal;
            Ui.Icon("Drone", b.Ring.transform, "drone").Place(Ui.Centre, 0f, 0f, 74f, 74f);
            b.Upgrade = Ui.IconButton("Upgrade", b.Root, UiTheme.Round(UiTheme.ButtonGold(), 72f), "up", 40f, () => _game.QuickUpgrade(shelf.State));
            b.Upgrade.Place(Ui.Bottom, Ui.Centre, 122f, 34f, 72f, 72f);
            b.Upgrade.Sound = "";
            return b;
        }

        private CheckoutBadge Create(CheckoutController checkout)
        {
            var b = new CheckoutBadge { Checkout = checkout };
            b.Root = Ui.Node("Checkout" + checkout.Station.Index, _root).Place(Ui.BottomLeft, Ui.Bottom, 0f, 0f, 200f, 90f);
            b.Plate = Ui.Panel("Plate", b.Root, UiTheme.Radius(UiTheme.Pill(), 28f)).Place(Ui.Bottom, 0f, 0f, 168f, 54f);
            b.Price = Ui.Title("Price", b.Plate.transform, "", 32f, UiTheme.White).Stretch(8f, 0f, 8f, 3f);
            b.Repair = Ui.IconButton("Repair", b.Root, UiTheme.Round(UiTheme.ButtonRed(), 104f), "wrench", 60f, () => _game.TapRegister(checkout.Station));
            b.Repair.Place(Ui.Bottom, 0f, 0f, 104f, 104f);
            b.Repair.Sound = "";
            b.Ring = Ui.Ring("Ring", b.Repair.transform).Place(Ui.Centre, 0f, 4f, 128f, 128f);
            b.Ring.Thickness = 11f;
            b.Ring.color = UiTheme.Green;
            b.Ring.Back = UiTheme.Hex(0x160B33, 150);
            b.Hand = Ui.Icon("Hand", b.Root, "hand").Place(Ui.Bottom, 0f, 0f, 92f, 92f);
            b.Hand.Shadow = 0.06f;
            return b;
        }

        public RectTransform UpgradeRect(int shelf) { return (RectTransform)_shelves[shelf].Upgrade.transform; }
        public RectTransform ActionRect(int shelf) { return (RectTransform)_shelves[shelf].Action.transform; }

        private Vector2 At(Vector3 world) { return _layer.FromScreen(_game.Camera.ToScreen(world)); }

        public void Tick(float dt)
        {
            _time += dt;
            bool calm = _game.Ui.Opened == SheetKind.None && !_game.InIntro && !_game.World.Events.Giant.RoofClosed;
            // Чем дальше камера, тем мельче значки: в большом магазине они не должны закрывать товары.
            Vector3 home = new Vector3(_game.World.Plan.Home.x, 0f, _game.World.Plan.Home.y);
            float metre = Vector2.Distance(At(home), At(home + _game.Camera.Camera.transform.right));
            _scale = Mathf.Clamp(metre / 112f, 0.5f, 1f);
            _scan -= dt;
            if (_scan <= 0f) { _scan = 0.4f; FindUpgrades(); }
            foreach (ShelfBadge b in _shelves) TickShelf(b, dt, calm);
            foreach (CheckoutBadge b in _checkouts) TickCheckout(b, dt, calm);
            TickBubbles(dt);
        }

        /// <summary>Стрелки улучшения — только у трёх самых дешёвых товаров, иначе в большом зале рябит в глазах.</summary>
        private void FindUpgrades()
        {
            _offers.Clear();
            _prices.Clear();
            bool tutorial = _sim.Tutorial.IsActive;
            foreach (ShelfBadge b in _shelves)
            {
                b.CanUpgrade = false;
                ShelfState s = b.Shelf.State;
                if (!s.Built || s.Product == null || (tutorial && _sim.Tutorial.Target != TutorialTarget.ShelfUpgrade)) continue;
                bool known = false;
                foreach (ShelfBadge o in _offers) known |= o.Shelf.State.Product == s.Product;
                if (known) continue;
                UpgradeQuote q = _sim.Building.QuoteShelf(s, BuyMode.One);
                if (!q.Affordable || q.MaxedOut) continue;
                int at = 0;
                while (at < _prices.Count && _prices[at] <= q.Cost) at++;
                _prices.Insert(at, q.Cost);
                _offers.Insert(at, b);
            }
            for (int i = 0; i < _offers.Count && i < 3; i++) _offers[i].CanUpgrade = true;
        }

        private void TickCheckout(CheckoutBadge b, float dt, bool calm)
        {
            CheckoutStation s = b.Checkout.Station;
            // 1 — место продаётся, 2 — касса сломана, 3 — есть покупатель, но нет кассира.
            int mode = 0;
            if (calm && !_game.Ui.Busy)
            {
                if (!s.Built) mode = b.Checkout.CanBuild ? 1 : 0;
                else if (s.Broken) mode = 2;
                else if (s.Cashier == null && s.Current != null && _sim.Checkouts.BuiltCount > 1) mode = 3;
            }
            if (mode != b.Mode)
            {
                b.Mode = mode;
                b.Shown = -1;
                b.Pop = 0f;
                Ui.Show(b.Root, mode != 0);
                Ui.Show(b.Plate, mode == 1);
                Ui.Show(b.Repair, mode == 2);
                Ui.Show(b.Hand, mode == 3);
            }
            if (mode == 0) return;
            b.Pop = Mathf.MoveTowards(b.Pop, 1f, dt * 5f);
            b.Root.anchoredPosition = At(b.Checkout.BadgePoint);
            b.Root.localScale = Vector3.one * (mode == 1 ? _scale : Mathf.Max(0.66f, _scale) * Tween.Evaluate(Ease.OutBack, b.Pop));
            if (mode == 1)
            {
                CheckoutSlotDefinition slot = _sim.Checkouts.SlotOf(s);
                bool ok = _sim.Wallet.CanAfford(BigNumber.FromDouble(slot.cost));
                if (b.Shown != (ok ? 1 : 0))
                {
                    b.Shown = ok ? 1 : 0;
                    b.Price.Text = "<coin> " + L.Num(slot.cost);
                    b.Plate.Style = ok ? PricePlate() : UiTheme.Radius(UiTheme.Pill(), 28f);
                }
                b.Plate.transform.localScale = Vector3.one * (ok ? 1f + 0.05f * Mathf.Sin(_time * 5f) : 1f);
            }
            else if (mode == 2)
            {
                b.Ring.Value = s.Repair01;
                b.Repair.Content.localRotation = Quaternion.Euler(0f, 0f, 9f * Mathf.Sin(_time * 9f));
            }
            else b.Hand.rectTransform.anchoredPosition = new Vector2(0f, Mathf.Abs(Mathf.Sin(_time * 4.4f)) * 22f);
        }
        private void TickShelf(ShelfBadge b, float dt, bool calm)
        {
            ShelfState s = b.Shelf.State;
            bool sheet = _game.Ui.Opened == SheetKind.Shelf || _game.Ui.Opened == SheetKind.Upgrades;
            bool visible = (calm || (sheet && s.Built)) && !_game.InIntro && (s.Built || b.Shelf.CanBuild) && !_game.Ui.Busy;
            Ui.Show(b.Root, visible);
            if (!visible) return;
            b.Root.anchoredPosition = At(b.Shelf.BadgePoint);
            b.Root.localScale = Vector3.one * _scale;
            if (!s.Built)
            {
                ShelfSlotDefinition slot = _sim.Building.SlotOf(s);
                SetMode(b, 0);
                bool ok = _sim.Wallet.CanAfford(BigNumber.FromDouble(slot.cost));
                if (b.Shown != (ok ? 1 : 0))
                {
                    b.Shown = ok ? 1 : 0;
                    b.Price.Text = "<coin> " + L.Num(slot.cost);
                    b.PlateShape.Style = ok ? PricePlate() : UiTheme.Radius(UiTheme.Pill(), 28f);
                }
                b.Plate.localScale = Vector3.one * (ok ? 1f + 0.05f * Mathf.Sin(_time * 5f) : 1f);
                return;
            }

            int stored = s.Product != null ? s.Product.Stored : 0;
            DeliveryOrder order = Incoming(s.Product);
            // 1 — просто запас, 2 — пора пополнить, 3 — товар едет, 4 — товара нет совсем.
            int mode = 1;
            if (stored > 0 && (s.Stock == 0 || s.Missing * 5 >= s.Capacity * 2)) mode = 2;
            else if (stored == 0 && s.Stock * 4 <= s.Capacity) mode = order != null ? 3 : 4;
            SetMode(b, mode);
            int key = s.Stock * 1000 + s.Capacity;
            if (b.Shown != key)
            {
                b.Shown = key;
                b.Product.Icon = "product_" + s.Product.Def.id;
                b.Count.Text = s.Stock + "/" + s.Capacity;
                float fill = s.Capacity > 0 ? s.Stock / (float)s.Capacity : 0f;
                b.Stock.Value = fill;
                if (fill > 0.4f) b.Stock.Paint(UiTheme.Hex(0x9DFF85), UiTheme.GreenDark);
                else if (fill > 0.15f) b.Stock.Paint(UiTheme.Hex(0xFFE88A), UiTheme.GoldDark);
                else b.Stock.Paint(UiTheme.Hex(0xFF9AAC), UiTheme.Red);
            }
            if (mode == 2 || mode == 4)
            {
                float urgent = s.Stock == 0 ? 1f : 0.45f;
                b.Pop = Mathf.MoveTowards(b.Pop, 1f, dt * 5f);
                float k = Tween.Evaluate(Ease.OutBack, b.Pop) * (1f + 0.07f * urgent * Mathf.Sin(_time * 7f));
                b.Action.Content.localScale = Vector3.one * k;
                ((RectTransform)b.Action.transform).anchoredPosition = new Vector2(0f, 60f + Mathf.Abs(Mathf.Sin(_time * 3.4f)) * 9f * urgent);
            }
            if (mode == 3) b.Ring.Value = order != null ? order.Progress01 : 0f;

            Ui.Show(b.Upgrade, b.CanUpgrade);
            if (b.CanUpgrade) b.Upgrade.Content.localScale = Vector3.one * (1f + 0.09f * Mathf.Sin(_time * 6f));
        }

        private static ShapeStyle PricePlate()
        {
            ShapeStyle s = UiTheme.ButtonGreen();
            s.radius = 28f;
            s.edgeHeight = 6f;
            return s;
        }

        private void SetMode(ShelfBadge b, int mode)
        {
            if (b.Mode == mode) return;
            bool wasPrice = b.Mode == 0;
            b.Mode = mode;
            b.Shown = int.MinValue;
            b.Pop = 0f;
            bool price = mode == 0;
            Ui.Show(b.Price, price);
            Ui.Show(b.Product, !price);
            Ui.Show(b.Stock, !price);
            Ui.Show(b.Count, !price);
            Ui.Show(b.Action, mode == 2 || mode == 4);
            Ui.Show(b.Ring, mode == 3);
            if (price) Ui.Show(b.Upgrade, false);
            if (wasPrice) { b.PlateShape.Style = UiTheme.Radius(UiTheme.Pill(), 28f); b.Plate.localScale = Vector3.one; }
            if (mode == 2) { b.Action.Shape.Style = UiTheme.Round(UiTheme.ButtonGreen(), 96f); b.Action.IconView.Icon = "box"; }
            if (mode == 4) { b.Action.Shape.Style = UiTheme.Round(UiTheme.ButtonRed(), 96f); b.Action.IconView.Icon = "truck"; }
        }

        private DeliveryOrder Incoming(ProductStock product)
        {
            foreach (DeliveryOrder o in _sim.Inventory.Orders) if (o.Product == product) return o;
            return null;
        }

        // Облачка покупателей ------------------------------------------------------------

        private void TickBubbles(float dt)
        {
            bool visible = _game.Ui.Opened == SheetKind.None && !_game.Ui.Busy;
            foreach (KeyValuePair<CustomerView, Bubble> pair in _used) if (pair.Key.AI == null) _gone.Add(pair.Key);
            foreach (CustomerView v in _gone)
            {
                Release(_used[v]);
                _used.Remove(v);
            }
            _gone.Clear();
            List<CustomerView> customers = _game.World.Customers;
            for (int i = 0; i < customers.Count; i++)
            {
                CustomerView view = customers[i];
                ProductStock product;
                int count;
                Thought thought = Describe(view.AI, out product, out count);
                Bubble b;
                if (!_used.TryGetValue(view, out b))
                {
                    if (thought == Thought.None) continue;
                    b = Take();
                    _used[view] = b;
                }
                bool show = visible && thought != Thought.None;
                b.Alpha = Mathf.MoveTowards(b.Alpha, show ? 1f : 0f, dt * 7f);
                b.Group.alpha = b.Alpha;
                if (b.Alpha <= 0f)
                {
                    if (thought == Thought.None) { Release(b); _used.Remove(view); }
                    continue;
                }
                // Строки собираются только при смене содержимого, а не каждый кадр.
                if (thought != Thought.None && (b.Thought != thought || b.Product != product || b.Quantity != count))
                {
                    b.Thought = thought;
                    b.Product = product;
                    b.Quantity = count;
                    bool wide = count > 1 || thought == Thought.Basket;
                    b.Icon.Icon = thought == Thought.Wish ? "product_" + product.Def.id : thought == Thought.Basket ? "basket" : "sad";
                    b.Text.Text = wide ? "×" + count : "";
                    b.Plate.rectTransform.sizeDelta = new Vector2(wide ? 112f : 74f, 74f);
                    ((RectTransform)b.Icon.transform).anchoredPosition = new Vector2(wide ? -22f : 0f, 1f);
                }
                b.Root.anchoredPosition = At(view.Head + Vector3.up * 0.12f);
                float pop = Tween.Evaluate(Ease.OutBack, b.Alpha);
                pop *= Mathf.Max(0.62f, _scale);
                b.Root.localScale = new Vector3(pop, pop, 1f);
            }
        }

        /// <summary>Что показать над покупателем: желаемый товар, остаток корзины или недовольство.</summary>
        private Thought Describe(CustomerAI ai, out ProductStock product, out int count)
        {
            product = null;
            count = 0;
            if (ai == null) return Thought.None;
            switch (ai.State)
            {
                case CustomerState.WalkingToShelf:
                    // В большом зале желания видны только у тех, кто уже подошёл к полке.
                    if (_scale < 0.8f) return Thought.None;
                    goto case CustomerState.Browsing;
                case CustomerState.WaitingForSpot:
                case CustomerState.Browsing:
                    WishItem wish = ai.CurrentWish;
                    if (wish == null) return Thought.None;
                    product = wish.Product;
                    count = wish.Quantity - wish.Taken;
                    return Thought.Wish;
                case CustomerState.AtCheckout:
                    if (ai.Station == null) return Thought.None;
                    count = ai.Basket.Count - ai.Station.ItemsScanned;
                    return count > 0 ? Thought.Basket : Thought.None;
                case CustomerState.InQueue:
                    return ai.Patience01 < 0.35f ? Thought.Sad : Thought.None;
                default:
                    return Thought.None;
            }
        }

        private Bubble Take()
        {
            Bubble b;
            if (_free.Count > 0) b = _free.Pop();
            else
            {
                b = new Bubble();
                b.Root = Ui.Node("Bubble", _root).Place(Ui.BottomLeft, Ui.Bottom, 0f, 0f, 90f, 90f);
                b.Group = Ui.Group(b.Root);
                b.Group.blocksRaycasts = false;
                b.Plate = Ui.Panel("Plate", b.Root, new ShapeStyle { top = UiTheme.Hex(0xFFFFFF, 245), bottom = UiTheme.Hex(0xE2D6FF, 245), line = UiTheme.Hex(0x7C55E8), radius = 26f, border = 4f, shadow = new Color32(8, 3, 22, 110), shadowBlur = 10f, shadowDrop = 4f });
                b.Plate.Place(Ui.Bottom, 0f, 8f, 74f, 74f);
                b.Icon = Ui.Icon("Icon", b.Plate.transform, "").Place(Ui.Centre, 0f, 1f, 64f, 64f);
                b.Text = Ui.Label("Text", b.Plate.transform, "", 34f, UiTheme.Hex(0x3A1F86), TextAnchor.MiddleCenter);
                b.Text.Weight = 0;
                b.Text.Place(Ui.Right, -8f, 0f, 50f, 60f);
            }
            b.Thought = Thought.None;
            b.Alpha = 0f;
            Ui.Show(b.Root, true);
            return b;
        }

        private void Release(Bubble b)
        {
            Ui.Show(b.Root, false);
            _free.Push(b);
        }
    }
}
