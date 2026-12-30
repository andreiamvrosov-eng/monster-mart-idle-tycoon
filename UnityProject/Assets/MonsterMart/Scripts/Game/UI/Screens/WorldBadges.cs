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
        private readonly Dictionary<CustomerView, Bubble> _used = new Dictionary<CustomerView, Bubble>();
        private readonly Stack<Bubble> _free = new Stack<Bubble>();
        private readonly List<CustomerView> _gone = new List<CustomerView>();
        private float _time;

        public WorldBadges(GameManager game, UiLayer layer)
        {
            _game = game;
            _sim = game.Sim;
            _layer = layer;
            _root = Ui.Node("Badges", layer.Full).Stretch();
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

        public RectTransform UpgradeRect(int shelf) { return (RectTransform)_shelves[shelf].Upgrade.transform; }
        public RectTransform ActionRect(int shelf) { return (RectTransform)_shelves[shelf].Action.transform; }

        private Vector2 At(Vector3 world) { return _layer.FromScreen(_game.Camera.ToScreen(world)); }

        public void Tick(float dt)
        {
            _time += dt;
            bool calm = _game.Ui.Opened == SheetKind.None && !_game.InIntro;
            foreach (ShelfBadge b in _shelves) TickShelf(b, dt, calm);
            TickBubbles(dt);
        }

        private void TickShelf(ShelfBadge b, float dt, bool calm)
        {
            ShelfState s = b.Shelf.State;
            bool sheet = _game.Ui.Opened == SheetKind.Shelf || _game.Ui.Opened == SheetKind.Upgrades;
            bool visible = (calm || (sheet && s.Built)) && !_game.InIntro && (s.Built || b.Shelf.CanBuild) && !_game.Ui.PhotoMode;
            Ui.Show(b.Root, visible);
            if (!visible) return;
            b.Root.anchoredPosition = At(b.Shelf.BadgePoint);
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

            bool upgrade = false;
            if (!_sim.Tutorial.IsActive || _sim.Tutorial.Target == TutorialTarget.ShelfUpgrade)
            {
                UpgradeQuote q = _sim.Building.QuoteShelf(s, BuyMode.One);
                upgrade = q.Affordable && !q.MaxedOut;
            }
            Ui.Show(b.Upgrade, upgrade);
            if (upgrade) b.Upgrade.Content.localScale = Vector3.one * (1f + 0.09f * Mathf.Sin(_time * 6f));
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
            bool visible = _game.Ui.Opened == SheetKind.None && !_game.Ui.PhotoMode;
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
                case CustomerState.WaitingForSpot:
                case CustomerState.Browsing:
                    WishItem wish = ai.CurrentWish;
                    if (wish == null) return Thought.None;
                    product = wish.Product;
                    count = wish.Quantity - wish.Taken;
                    return Thought.Wish;
                case CustomerState.AtCheckout:
                    count = ai.Basket.Count - _sim.Checkout.ItemsScanned;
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
