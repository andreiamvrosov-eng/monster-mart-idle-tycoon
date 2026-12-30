using System;
using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Что игрок выбрал касанием в мире.</summary>
    public enum WorldTarget { None, Checkout, Shelf, BuildSpot, Storage, Byte, Customer, Employee, Coin, Decoration }

    /// <summary>
    /// Вид магазина: комната, вывеска, лампы, дверь, полки, касса, склад, персонажи и свет.
    /// Только показывает состояние ядра и реагирует на его события — правил игры здесь нет.
    /// </summary>
    public sealed class ShopView
    {
        private static readonly Vector3[] LampSpots = { new Vector3(1.55f, 2.56f, 7f), new Vector3(5.05f, 2.56f, 7f), new Vector3(7f, 2.56f, 4.85f), new Vector3(7f, 2.56f, 1.75f) };

        private readonly GameSimulation _game;
        private readonly Transform _root, _actors;
        private readonly Prop _room, _sign, _door;
        private readonly Prop[] _lamps = new Prop[4];
        private readonly List<CustomerView> _customers = new List<CustomerView>();
        private readonly Stack<CustomerView> _freeViews = new Stack<CustomerView>();
        private readonly GroundMarks _marks;
        private readonly FxSystem _fx;
        private float _time, _doorOpen, _doorWant, _lamp = 1f, _flicker, _turbo, _signJump, _flash, _goldDust;
        private bool _doorSound;

        public readonly WorldLighting Lighting = new WorldLighting();
        public readonly ObjectPoolManager Pool;
        public readonly Flights Flights;
        public readonly List<ShelfController> Shelves = new List<ShelfController>();
        public readonly CheckoutController Checkout;
        public readonly StorageView Storage;
        public readonly StreetView Street;
        public readonly EmployeeView Cashier;
        public readonly ByteAssistant Byte;
        public readonly FloorCoinView Coins;

        public ShopView(GameSimulation game, GameSettings settings, Transform parent)
        {
            _game = game;
            _root = new GameObject("World").transform;
            _root.SetParent(parent, false);
            _actors = new GameObject("Actors").transform;
            _actors.SetParent(_root, false);
            Pool = new ObjectPoolManager(_root);
            Flights = new Flights(_root, Pool);
            _marks = new GroundMarks(_root);
            _fx = new FxSystem(_root);
            Street = new StreetView(_root);
            _room = new Prop("Room", _root, Vector3.zero, 0);
            _sign = new Prop("Sign", _root, new Vector3(3.5f, 3f, 7f), 0);
            _door = new Prop("Door", _root, new Vector3(0f, 0f, game.Building.Layout.DoorCenter), 270);
            for (int i = 0; i < _lamps.Length; i++) _lamps[i] = new Prop("Lamp" + i, _root, LampSpots[i], i < 2 ? 0 : 90);
            foreach (ShelfState shelf in game.Building.Shelves) Shelves.Add(new ShelfController(game, shelf, _root, Flights));
            Checkout = new CheckoutController(game, _root, Pool, Flights);
            Storage = new StorageView(game, _root, Pool);
            Cashier = new EmployeeView(game, game.Employees.All[0], _actors);
            Byte = new ByteAssistant(game, settings, _actors);
            Coins = new FloorCoinView(game, _root, Pool);
            RefreshRoom(false);
            RefreshEquipment(false);
            Subscribe();
            foreach (CustomerAI c in game.Customers.Active) AddCustomer(c);
        }

        public Transform Root { get { return _root; } }
        public List<CustomerView> Customers { get { return _customers; } }

        /// <summary>Настройка «Тени».</summary>
        public void SetShadows(bool on) { _marks.ShadowsOn = on; }

        /// <summary>Свет ламп: 0 — выключены (вступление), 1 — обычный.</summary>
        public float LampPower { get { return _lamp; } set { _lamp = value; } }

        /// <summary>Короткое мигание ламп: 0 — нет.</summary>
        public void Flicker(float seconds) { _flicker = seconds; }

        private void Subscribe()
        {
            _game.Customers.Spawned += AddCustomer;
            _game.Customers.Despawned += RemoveCustomer;
            _game.Customers.Reacted += (c, r) => { CustomerView v = ViewOf(c); if (v != null) v.React(r); };
            _game.Customers.Picked += OnPicked;
            _game.Checkout.ItemSold += Checkout.OnItemSold;
            _game.Checkout.CustomerServed += Checkout.OnServed;
            _game.Checkout.Tapped += Checkout.Press;
            _game.Building.ShelfRestocked += (shelf, units) => ControllerOf(shelf).PlayRestock(units, Storage.Top);
            _game.Building.ShelfUpgraded += (shelf, before) =>
            {
                foreach (ShelfController s in Shelves) if (s.State.Product == shelf.Product) s.Refresh(true);
                ShelfController view = ControllerOf(shelf);
                view.Bump();
                FxSystem.Sparkle(view.FrontPoint, new Color32(255, 232, 150, 255), 14, 0.9f);
            };
            _game.Building.ShelfBuilt += shelf =>
            {
                ShelfController view = ControllerOf(shelf);
                view.Settle();
                view.Refresh(true);
                FxSystem.Confetti(view.Position + Vector3.up * 1.4f, 30);
            };
            _game.Building.ShelfProductChanged += shelf => ControllerOf(shelf).Refresh(true);
            _game.Building.ShopLevelChanged += level => RefreshRoom(true);
            _game.Upgrades.Purchased += (def, before) => RefreshEquipment(true);
            _game.Inventory.Delivered += Storage.OnDelivered;
            _game.Employees.Hired += e => Cashier.Appear(true);
            _game.Employees.Upgraded += e => Cashier.Celebrate(1.2f);
        }

        private void AddCustomer(CustomerAI ai)
        {
            CustomerView view = _freeViews.Count > 0 ? _freeViews.Pop() : new CustomerView(Pool, _actors);
            view.Bind(ai);
            _customers.Add(view);
        }

        private void RemoveCustomer(CustomerAI ai)
        {
            CustomerView view = ViewOf(ai);
            if (view == null) return;
            _customers.Remove(view);
            view.Release();
            _freeViews.Push(view);
        }

        public CustomerView ViewOf(CustomerAI ai)
        {
            for (int i = 0; i < _customers.Count; i++) if (_customers[i].AI == ai) return _customers[i];
            return null;
        }

        public ShelfController ControllerOf(ShelfState shelf) { return Shelves[shelf.Index]; }

        private void OnPicked(CustomerAI ai, ShelfState shelf, ProductStock product)
        {
            CustomerView view = ViewOf(ai);
            if (view == null) return;
            Vector3 from = ControllerOf(shelf).TakeOne();
            view.ShowBasket();
            string id = product.Def.id;
            Flights.LaunchTo("shelf_product_" + id, from, view.BasketTarget, Vector3.up * 0.1f, 0.34f, 0.35f, 1f, 0.6f, () =>
            {
                if (view.AI == ai) view.AddGoods(id);
            });
            AudioManager.PlayRare("pop", 0.08f, 0.45f);
        }

        /// <summary>Комната, дверь и места под полки по уровню магазина.</summary>
        private void RefreshRoom(bool animate)
        {
            int level = _game.Building.ShopLevel;
            string room = "room_" + Mathf.Clamp(level, 1, 5);
            string door = level <= 1 ? "door_0" : level <= 3 ? "door_1" : "door_2";
            if (animate)
            {
                // Старая комната исчезает в облаке пыли, новая вырастает на её месте.
                for (int i = 0; i < 9; i++) FxSystem.Dust(new Vector3(1f + i % 3 * 2.4f, 0.2f, 1f + i / 3 * 2.4f), 7, 1.2f);
                FxSystem.Confetti(new Vector3(3.5f, 3f, 3.5f), 80);
                _room.Show(room, false);
                Transform t = _room.Model.Transform;
                Tween.Run(t, 1, 0.7f, Ease.OutBack, k => t.localScale = new Vector3(1f, Mathf.LerpUnclamped(0.05f, 1f, k), 1f));
                _door.Swap(door, 0.8f);
                _flash = 1f;
            }
            else
            {
                _room.Show(room, false);
                _door.Show(door);
            }
            foreach (ShelfController s in Shelves) s.Refresh(animate);
        }

        /// <summary>Вывеска, лампы, касса, склад, полки — по ступеням улучшений.</summary>
        private void RefreshEquipment(bool animate)
        {
            string sign = "sign_" + _game.Upgrades.VisualTier("signboard"), lamp = "lamp_" + _game.Upgrades.VisualTier("lighting");
            if (animate) _sign.Swap(sign, 1.6f, false); else _sign.Show(sign, false);
            for (int i = 0; i < _lamps.Length; i++)
            {
                // В гараже горят только две старые лампы, остальные добавляет первое улучшение света.
                string model = lamp == "lamp_0" && (i == 1 || i == 3) ? null : lamp;
                if (animate && model != null && _lamps[i].Name != model) { _lamps[i].Show(model, false); FxSystem.Sparkle(_lamps[i].Model.Socket("light"), new Color32(255, 226, 150, 255), 8, 0.3f); }
                else _lamps[i].Show(model, false);
            }
            Checkout.Refresh(animate);
            Storage.Refresh(animate);
            foreach (ShelfController s in Shelves) s.Refresh(animate);
        }

        /// <summary>Подпрыгивание букв вывески — праздник.</summary>
        public void CelebrateSign() { _signJump = 1.4f; }

        /// <summary>Что находится под лучом. act — сразу собрать монету или «оживить» предмет улицы.</summary>
        public WorldTarget Pick(Ray ray, bool act, out object found)
        {
            found = null;
            if (act && Coins.Touch(ray)) return WorldTarget.Coin;
            if (Byte.Visible && WorldMath.Hit(ray, Byte.Position + Vector3.up * 0.38f, new Vector3(0.38f, 0.45f, 0.38f)) >= 0f) return WorldTarget.Byte;

            WorldTarget best = WorldTarget.None;
            float near = float.MaxValue, d = WorldMath.Hit(ray, Checkout.Position + Vector3.up * Checkout.HalfSize.y, Checkout.HalfSize);
            if (d >= 0f) { best = WorldTarget.Checkout; near = d; }
            foreach (CustomerView c in _customers)
            {
                d = WorldMath.Hit(ray, c.Position + Vector3.up * 0.7f, new Vector3(0.28f, 0.7f, 0.28f));
                if (d < 0f || d >= near) continue;
                near = d;
                // Покупатель у кассы — тоже касса: так проще попасть пальцем.
                best = c.AI == _game.Checkout.Current ? WorldTarget.Checkout : WorldTarget.Customer;
                found = c;
            }
            if (Cashier.Present)
            {
                d = WorldMath.Hit(ray, Cashier.Position + Vector3.up * 0.7f, new Vector3(0.35f, 0.75f, 0.35f));
                if (d >= 0f && d < near) { near = d; best = WorldTarget.Employee; found = null; }
            }
            foreach (ShelfController s in Shelves)
            {
                if (!s.State.Built && !s.CanBuild) continue;
                d = WorldMath.Hit(ray, s.Position + Vector3.up * s.HalfSize.y, s.HalfSize);
                if (d < 0f || d >= near) continue;
                near = d;
                best = s.State.Built ? WorldTarget.Shelf : WorldTarget.BuildSpot;
                found = s;
            }
            d = WorldMath.Hit(ray, Storage.Position + Vector3.up * Storage.HalfSize.y, Storage.HalfSize);
            if (d >= 0f && d < near) { best = WorldTarget.Storage; found = null; }
            if (best != WorldTarget.None) return best;
            return act && Street.Touch(ray) ? WorldTarget.Decoration : WorldTarget.None;
        }

        public void Tick(float dt, Transform camera)
        {
            _time += dt;
            _marks.Begin();
            for (int i = 0; i < _customers.Count; i++) _customers[i].Tick(dt, _marks);
            Cashier.Tick(dt, _marks);
            Byte.Tick(dt, _marks);
            Coins.Tick(dt, _marks);
            foreach (ShelfController s in Shelves) s.Tick(dt);
            Checkout.Tick(dt);
            Storage.Tick(dt);
            Street.Tick(dt);
            Flights.Tick(dt);
            TickDoor(dt);
            TickSign(dt);
            TickLight(dt, camera);
            _marks.End();
            _fx.Tick(dt, camera);
        }

        private void TickDoor(float dt)
        {
            bool open = false;
            float z = _game.Building.Layout.DoorCenter;
            for (int i = 0; i < _customers.Count && !open; i++)
            {
                Vector3 p = _customers[i].Position;
                open = Mathf.Abs(p.x) < 1.35f && Mathf.Abs(p.z - z) < 1.1f;
            }
            if (open && !_doorSound) AudioManager.PlayRare("door", 1.2f, 0.45f);
            _doorSound = open;
            _doorWant = open ? 1f : 0f;
            _doorOpen = Mathf.Lerp(_doorOpen, _doorWant, 1f - Mathf.Exp(-dt * 9f));
            Transform l = _door.Model.Bone("doorL"), r = _door.Model.Bone("doorR"), board = _door.Model.Bone("board");
            l.localRotation = Quaternion.Euler(0f, 82f * _doorOpen, 0f);
            r.localRotation = Quaternion.Euler(0f, -82f * _doorOpen, 0f);
            if (_door.Name == "door_0" && board != null) board.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_time * 2f) * 2.5f + Mathf.Sin(_time * 9f) * 5f * _doorOpen);
        }

        private static readonly string[] SignLetters = { "c0", "c1", "c2", "c3", "c4", "c5", "c6", "c7", "c8", "c9", "c10" };

        private void TickSign(float dt)
        {
            _signJump = Mathf.Max(0f, _signJump - dt);
            ModelInstance m = _sign.Model;
            for (int i = 0; i < SignLetters.Length; i++)
            {
                Transform t = m.Bone(SignLetters[i]);
                if (t == null) break;
                float jump = 0f, turn = 0f;
                if (_signJump > 0f)
                {
                    float k = Mathf.Clamp01((1.4f - _signJump) * 2.4f - i * 0.12f);
                    jump = Mathf.Sin(k * Mathf.PI) * 0.16f;
                    turn = Mathf.Sin(k * Mathf.PI * 2f) * 10f;
                }
                else jump = Mathf.Max(0f, Mathf.Sin(_time * 1.1f - i * 0.35f) - 0.94f) * 0.6f;
                t.localPosition = m.RestPosition(SignLetters[i]) + Vector3.up * jump;
                t.localRotation = Quaternion.Euler(0f, 0f, turn);
            }
            Transform mark = m.Bone("mark");
            if (mark != null) mark.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_time * 1.6f) * 5f);
            Transform a = m.Bone("b0"), b = m.Bone("b1");
            if (a != null && b != null)
            {
                // Лампочки по рамке перемигиваются.
                bool even = Mathf.Repeat(_time * (_turbo > 0.5f ? 5f : 1.6f), 1f) < 0.5f;
                a.localScale = Vector3.one * (even ? 1f : 0.001f);
                b.localScale = Vector3.one * (even ? 0.001f : 1f);
            }
        }

        private static readonly Color Warm = new Color(1f, 0.80f, 0.50f), Gold = new Color(1f, 0.78f, 0.25f), Violet = new Color(0.62f, 0.38f, 1f), Teal = new Color(0.25f, 0.85f, 0.95f), Lime = new Color(0.45f, 1f, 0.35f), TurboTint = new Color(1.20f, 0.97f, 0.68f);

        private void TickLight(float dt, Transform camera)
        {
            _turbo = Mathf.MoveTowards(_turbo, _game.Combo.TurboActive ? 1f : 0f, dt * 1.8f);
            _flash = Mathf.Max(0f, _flash - dt * 1.6f);
            _flicker = Mathf.Max(0f, _flicker - dt);
            int tier = _game.Upgrades.VisualTier("lighting"), sign = _game.Upgrades.VisualTier("signboard"), counter = _game.Upgrades.VisualTier("checkout");
            float shake = _flicker > 0f && Mathf.PerlinNoise(_time * 22f, 0.3f) < 0.45f ? 0.12f : 1f;
            float old = tier == 0 ? 0.92f + 0.08f * Mathf.PerlinNoise(_time * 3f, 1.7f) : 1f;
            float lamp = _lamp * shake * old, power = (0.62f + 0.10f * tier) * lamp;
            Color main = Color.Lerp(tier == 2 ? Color.Lerp(Warm, Teal, 0.25f) : Warm, Gold, _turbo * 0.8f);
            float boost = 1f + _turbo * (0.45f + 0.12f * Mathf.Sin(_time * 7f)) + _flash * 0.8f;
            Lighting.SetLight(0, new Vector3(3.0f, 2.25f, 5.6f), 5.6f, main, power * boost);
            Lighting.SetLight(1, new Vector3(5.7f, 2.25f, 3.1f), 5.6f, main, power * boost);
            Lighting.SetLight(2, new Vector3(3.5f, 3.4f, 6.0f), 4.6f, sign >= 2 ? Lime : Violet, (sign == 0 ? 0.10f : 0.34f) * (0.4f + 0.6f * _lamp));
            Lighting.SetLight(3, Checkout.Position + new Vector3(0f, 1.25f, 0.7f), 2.8f, counter >= 2 ? Teal : Violet, (0.22f + 0.10f * counter) * (0.3f + 0.7f * _lamp) + _turbo * 0.4f);
            Lighting.SetLight(4, Street.LampLight, 5.5f, Warm, 0.55f);
            Vector3 glow = Byte.Visible ? Byte.Position + new Vector3(-0.1f, 0.35f, -0.35f) : new Vector3(0f, -5f, 0f);
            Lighting.SetLight(5, glow, 1.7f, _turbo > 0.4f ? Gold : Lime, Byte.Visible ? 0.45f : 0f);
            float ambient = Mathf.Lerp(0.34f, 0.92f + 0.03f * tier, _lamp * (0.6f + 0.4f * shake));
            Lighting.exposure = ambient * (1f + 0.25f * _flash);
            Lighting.tint = Color.Lerp(Color.white, TurboTint, _turbo * (0.88f + 0.12f * Mathf.Sin(_time * 7f)));
            if (_turbo > 0.5f && (_goldDust -= dt) <= 0f)
            {
                _goldDust = 0.05f;
                FxSystem.GoldDust(new Vector3(UnityEngine.Random.Range(0.4f, 6.6f), 0.15f, UnityEngine.Random.Range(0.3f, 6.4f)));
            }
            Lighting.Apply(camera.forward);
            for (int i = 0; i < _lamps.Length; i++)
            {
                ModelInstance m = _lamps[i].Model;
                if (m == null) continue;
                m.SetFloat(MeshKind.Glow, Materials.Emission, Mathf.Lerp(0.02f, 1f, lamp));
                m.SetFloat(MeshKind.Lit, Materials.Emission, Mathf.Lerp(0.12f, 1f, lamp));
                Transform swing = m.Bone("swing");
                if (swing != null) swing.localRotation = Quaternion.Euler(Mathf.Sin(_time * 1.3f + i) * 2.2f, 0f, Mathf.Cos(_time * 1.1f + i * 2f) * 2.2f);
            }
        }
    }
}
