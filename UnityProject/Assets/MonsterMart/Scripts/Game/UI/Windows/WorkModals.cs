using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Рабочее место: касса для кассира, полка для грузчика и телепортера.</summary>
    public sealed class WorkplaceModal : ListModal
    {
        private EmployeeState _worker;

        public WorkplaceModal(GameManager game, UiLayer layer) : base(game, layer, "Workplace", "ui.work.title", 900f, 1300f, null, 0f, 0f) { }

        public void Open(EmployeeState worker)
        {
            _worker = worker;
            Open();
        }

        public static bool Has(EmployeeState e) { return e.Hired && (e.Def.role == EmployeeRole.Cashier || EmployeeManager.CanChooseShelf(e)); }

        /// <summary>Где сейчас работает сотрудник.</summary>
        public static string Describe(GameSimulation sim, EmployeeState e)
        {
            if (e.Def.role == EmployeeRole.Cashier) return e.Place < 0 ? L.Get("ui.work.none") : L.Get("ui.work.checkout", e.Place + 1);
            return e.Place < 0 ? L.Get("ui.work.auto") : L.Get("ui.build.shelf", e.Place + 1);
        }

        protected override void Fill()
        {
            Flow.Note(L.Get(_worker.Def.role == EmployeeRole.Cashier ? "ui.work.about_cashier" : "ui.work.about_shelf", L.Get(_worker.Def.NameKey)), 28f, UiTheme.Hex(0xE3D7FF), TextAnchor.UpperCenter);
            if (_worker.Def.role == EmployeeRole.Cashier)
            {
                foreach (CheckoutStation s in Sim.Checkouts.All)
                {
                    if (!s.Built) continue;
                    CheckoutStation station = s;
                    Row(station.Index, "checkout_" + Mathf.Min(3, Sim.Upgrades.VisualTier("checkout")), L.Get("ui.work.checkout", station.Index + 1), () =>
                    {
                        EmployeeState who = Sim.Employees.CashierOf(station.Index);
                        return who != null ? L.Get(who.Def.NameKey) : L.Get("ui.work.free");
                    });
                }
                return;
            }
            Row(-1, "loop", L.Get("ui.work.auto"), () => L.Get("ui.work.auto_text"));
            foreach (ShelfState s in Sim.Building.Shelves)
            {
                if (!s.Built || s.Product == null) continue;
                ShelfState shelf = s;
                Row(shelf.Index, "product_" + shelf.Product.Def.id, L.Get("ui.build.shelf", shelf.Index + 1), () => L.Get(shelf.Product.Def.NameKey));
            }
        }

        private void Row(int place, string icon, string name, Func<string> text)
        {
            Flow.Add("Place", 138f, root =>
            {
                var card = new RowCard(root, 138f, icon, 260f, () => Choose(place));
                card.Name.Text = name;
                return () =>
                {
                    card.Text.Text = text();
                    if (_worker.Place == place) card.SetButton(ButtonLook.Done, "", "");
                    else card.SetButton(ButtonLook.Green, "", L.Get("ui.work.assign"));
                };
            });
        }

        private void Choose(int place)
        {
            if (!Sim.Employees.Assign(_worker, place)) return;
            Game.MarkDirty();
            AudioManager.Play("upgrade");
            Haptics.Light();
            Flow.Tick(true);
        }
    }

    /// <summary>
    /// Расстановка мебели: предмет поднимается под пальцем и встаёт по сетке. Туда, где он закроет проход, поставить его нельзя.
    /// Пока открыта расстановка, магазин стоит на паузе.
    /// </summary>
    public sealed class FurnitureEditor
    {
        private const float Step = 0.25f;
        private readonly GameManager _game;
        private readonly RectTransform _root;
        private readonly GameText _title, _hint;
        private readonly UiButton _turnButton, _store, _reset, _done;
        private ShelfController _shelf;
        private CheckoutController _checkout;
        private DecorView.Item _decor;
        private Vec2 _center, _saved;
        private Vector3 _offset;
        private int _turn;
        private bool _dragging, _moved;

        public FurnitureEditor(GameManager game, UiLayer layer)
        {
            _game = game;
            _root = Ui.Node("Furniture", layer.Safe);
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = new Vector2(1f, 0f);
            _root.pivot = Ui.Bottom;
            _root.offsetMin = new Vector2(16f, 22f);
            _root.offsetMax = new Vector2(-16f, 322f);
            UiShape panel = Ui.Panel("Panel", _root, UiTheme.Panel(48f), true).Stretch();
            _title = Ui.Title("Title", panel.transform, "", 40f, UiTheme.White).Row(30f, 14f, 30f, 52f);
            _title.Shrink = true;
            _hint = Ui.Label("Hint", panel.transform, "", 28f, UiTheme.Hex(0xE3D7FF), TextAnchor.MiddleCenter).Row(30f, 66f, 30f, 74f);
            _hint.Wrap = true;
            _hint.Shrink = true;
            _turnButton = Button(panel.transform, 0, UiTheme.ButtonBlue(), "rotate", Rotate);
            _store = Button(panel.transform, 1, UiTheme.ButtonViolet(), "box", Store);
            _reset = Button(panel.transform, 2, UiTheme.ButtonGrey(), "reset", AskReset);
            _done = Button(panel.transform, 3, UiTheme.ButtonGreen(), "check", End);
            Ui.Show(_root, false);
        }

        private static UiButton Button(Transform parent, int column, ShapeStyle style, string icon, Action click)
        {
            UiButton b = Ui.Button("Tool" + column, parent, style, click);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = new Vector2(column * 0.25f, 0f);
            rt.anchorMax = new Vector2(column * 0.25f + 0.25f, 0f);
            rt.pivot = Ui.Bottom;
            rt.offsetMin = new Vector2(column == 0 ? 24f : 8f, 20f);
            rt.offsetMax = new Vector2(column == 3 ? -24f : -8f, 144f);
            Ui.Icon("Icon", b.Content, icon).Place(Ui.Top, 0f, -8f, 58f, 58f);
            b.Label = Ui.Title("Label", b.Content, "", 26f, UiTheme.White).Place(Ui.Bottom, 0f, 4f, 220f, 40f);
            b.Label.Shrink = true;
            return b;
        }

        public bool Active { get; private set; }
        private bool Holding { get { return _shelf != null || _checkout != null || _decor != null; } }

        public void Begin(PlacedDecor selected)
        {
            if (Active) return;
            Active = true;
            _game.Sim.Paused = true;
            _game.Ui.CloseSheet();
            _game.Ui.SetHudVisible(false);
            _title.Text = L.Get("ui.furniture.title");
            _turnButton.Label.Text = L.Get("ui.furniture.turn");
            _store.Label.Text = L.Get("ui.furniture.store");
            _reset.Label.Text = L.Get("ui.furniture.reset");
            _done.Label.Text = L.Get("ui.furniture.done");
            Ui.Show(_root, true);
            Tween.Run(_root, 2, 0.3f, Ease.OutCubic, k => Slide(1f - k));
            _game.Camera.GoHome();
            if (selected != null) Take(null, null, _game.World.Decor.Of(selected));
            else Paint("ui.furniture.hint");
        }

        private void Slide(float k)
        {
            _root.offsetMin = new Vector2(16f, 22f - 360f * k);
            _root.offsetMax = new Vector2(-16f, 322f - 360f * k);
        }

        public void End()
        {
            if (!Active) return;
            Release();
            Active = false;
            _game.Sim.Paused = false;
            _game.Ui.SetHudVisible(true);
            _game.MarkDirty();
            Tween.Run(_root, 2, 0.2f, Ease.InCubic, Slide).Then(() => Ui.Show(_root, false));
        }

        private void Paint(string hint)
        {
            _hint.Text = L.Get(hint);
            _turnButton.Shape.Style = Holding ? UiTheme.ButtonBlue() : UiTheme.ButtonGrey();
            _store.Shape.Style = _decor != null ? UiTheme.ButtonViolet() : UiTheme.ButtonGrey();
        }

        // Касания --------------------------------------------------------------------------

        /// <summary>Палец опустился. true — взят предмет, иначе двигается камера.</summary>
        public bool Press(Vector2 screen)
        {
            ShelfController shelf = null;
            CheckoutController checkout = null;
            DecorView.Item decor;
            Ray ray = _game.Camera.Camera.ScreenPointToRay(screen);
            ShopView world = _game.World;
            float best = world.Decor.Hit(ray, out decor);
            foreach (ShelfController s in world.Shelves)
            {
                if (!s.Visible) continue;
                Vector3 half = s.HalfSize;
                float d = WorldMath.Hit(ray, s.Position + Vector3.up * half.y, half);
                if (d < 0f || (best >= 0f && d >= best)) continue;
                best = d;
                shelf = s;
                decor = null;
            }
            foreach (CheckoutController c in world.Checkouts)
            {
                if (!c.Visible) continue;
                Vector3 half = c.HalfSize;
                float d = WorldMath.Hit(ray, c.Position + Vector3.up * half.y, half);
                if (d < 0f || (best >= 0f && d >= best)) continue;
                best = d;
                checkout = c;
                shelf = null;
                decor = null;
            }
            if (best < 0f)
            {
                Release();
                Paint("ui.furniture.hint");
                return false;
            }
            bool same = (shelf != null && shelf == _shelf) || (checkout != null && checkout == _checkout) || (decor != null && decor == _decor);
            if (!same) Take(shelf, checkout, decor);
            float height = _game.Building().HeightAt(_center);
            Vector3 ground = _game.Camera.ToGround(screen, height);
            _offset = new Vector3(_center.x - ground.x, 0f, _center.z - ground.z);
            _dragging = true;
            _moved = false;
            return true;
        }

        private void Take(ShelfController shelf, CheckoutController checkout, DecorView.Item decor)
        {
            Release();
            _shelf = shelf;
            _checkout = checkout;
            _decor = decor;
            if (!Holding) return;
            _center = _saved = shelf != null ? shelf.State.Place.Center : checkout != null ? checkout.Station.Place.Center : decor.Decor.Center;
            _turn = shelf != null ? shelf.State.Place.Turn : checkout != null ? checkout.Station.Place.Turn : decor.Decor.Turn;
            AudioManager.PlayVaried("pop", 0.7f, 0.1f);
            Haptics.Light();
            Show();
            Paint("ui.furniture.move");
        }

        public void Drag(Vector2 screen)
        {
            if (!_dragging) return;
            Vector3 g = _game.Camera.ToGround(screen, _game.Building().HeightAt(_center)) + _offset;
            var to = new Vec2(Mathf.Round(g.x / Step) * Step, Mathf.Round(g.z / Step) * Step);
            if (to.x == _center.x && to.z == _center.z) return;
            _center = to;
            _moved = true;
            Show();
        }

        public void Lift()
        {
            if (!_dragging) return;
            _dragging = false;
            if (_moved) Apply(_center, _turn);
        }

        private FloorRect Body(Vec2 center, int turn)
        {
            if (_shelf != null) return new ShelfPlace(center.x, center.z, turn).Body;
            if (_checkout != null) return new CheckoutPlace(center.x, center.z, turn).Body;
            return FloorRect.Around(center, _decor.Decor.Def.width, _decor.Decor.Def.depth, turn);
        }

        private PlaceResult Check(Vec2 center, int turn)
        {
            return _game.Sim.Building.Check(Body(center, turn), _shelf != null ? _shelf.State : null, _checkout != null ? _checkout.Station : null, _decor != null ? _decor.Decor : null);
        }

        private void Show()
        {
            bool fits = Check(_center, _turn) == PlaceResult.Ok;
            Vector3 at = WorldMath.At(_center, _game.Building().HeightAt(_center));
            if (_shelf != null) _shelf.Hold(at, _turn, fits);
            else if (_checkout != null) _checkout.Hold(at, _turn, fits);
            else if (_decor != null) _game.World.Decor.Hold(_decor, at, _turn, fits);
        }

        private PlaceResult Move(Vec2 center, int turn)
        {
            BuildingManager b = _game.Sim.Building;
            return _shelf != null ? b.TryMove(_shelf.State, center, turn) : _checkout != null ? b.TryMove(_checkout.Station, center, turn) : b.TryMove(_decor.Decor, center, turn);
        }

        private void Apply(Vec2 center, int turn)
        {
            PlaceResult result = Move(center, turn);
            if (result == PlaceResult.Ok)
            {
                _center = _saved = center;
                _turn = turn;
                AudioManager.PlayVaried("box", 0.8f, 0.08f);
                Haptics.Light();
                FxSystem.Dust(WorldMath.At(center, _game.Building().HeightAt(center)), 10, 0.8f);
            }
            else
            {
                _center = _saved;
                AudioManager.Play("error", 0.7f);
                Haptics.Medium();
                _game.Ui.Toasts.Hint("close", L.Get(result == PlaceResult.Overlap ? "ui.furniture.overlap" : result == PlaceResult.Outside ? "ui.furniture.outside" : "ui.furniture.blocks"));
            }
            Show();
        }

        private void Release()
        {
            _dragging = false;
            if (_shelf != null) _shelf.Drop();
            if (_checkout != null) _checkout.Drop();
            if (_decor != null) _game.World.Decor.Drop(_decor);
            _shelf = null;
            _checkout = null;
            _decor = null;
        }

        // Кнопки ----------------------------------------------------------------------------

        private void Rotate()
        {
            if (!Holding) { _turnButton.Refuse(); return; }
            int turn = (_turn + 1) % 4;
            // Повёрнутому предмету может не хватить места: ищем ближайшую точку, где он встаёт.
            for (int ring = 0; ring <= 6; ring++)
                for (int x = -ring; x <= ring; x++)
                    for (int z = -ring; z <= ring; z++)
                    {
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) != ring) continue;
                        var at = new Vec2(_center.x + x * Step, _center.z + z * Step);
                        if (Check(at, turn) != PlaceResult.Ok) continue;
                        if (Move(at, turn) != PlaceResult.Ok) continue;
                        _center = _saved = at;
                        _turn = turn;
                        AudioManager.PlayVaried("restock", 0.7f, 0.1f);
                        Show();
                        return;
                    }
            _turnButton.Refuse();
            _game.Ui.Toasts.Hint("close", L.Get("ui.furniture.blocks"));
        }

        private void Store()
        {
            if (_decor == null) { _store.Refuse(); return; }
            PlacedDecor d = _decor.Decor;
            Release();
            _game.Sim.Decor.Store(d);
            AudioManager.Play("pop");
            Paint("ui.furniture.hint");
        }

        private void AskReset()
        {
            _game.Ui.Confirm.Ask("reset", L.Get("ui.furniture.reset"), L.Get("ui.furniture.reset_text"), L.Get("ui.furniture.reset"), false, 0f, () =>
            {
                Release();
                _game.Sim.Building.ResetFurniture();
                AudioManager.Play("build");
                Paint("ui.furniture.hint");
            });
        }
    }

    internal static class EditorHelp
    {
        /// <summary>Действующая планировка магазина.</summary>
        public static ShopLayout Building(this GameManager game) { return game.Sim.Building.Layout; }
    }
}
