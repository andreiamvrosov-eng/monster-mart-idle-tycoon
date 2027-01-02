using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Что игрок выбрал касанием в мире.</summary>
    public enum WorldTarget { None, Checkout, CheckoutSpot, Shelf, BuildSpot, Storage, Byte, Customer, Employee, Coin, Litter, Pickup, Decor, Decoration }

    /// <summary>
    /// Вид магазина: здание, вывеска, лампы, дверь, полки, кассы, склад, украшения, персонажи, события и свет.
    /// Только показывает состояние ядра и реагирует на его события — правил игры здесь нет.
    /// </summary>
    public sealed class ShopView
    {
        private readonly GameSimulation _game;
        private readonly Transform _root, _actors, _shell;
        private readonly Prop _room, _sign, _door, _lounge;
        private readonly HiddenButton _secret;
        private readonly List<Prop> _lamps = new List<Prop>();
        private readonly List<CustomerView> _customers = new List<CustomerView>();
        private readonly Stack<CustomerView> _freeViews = new Stack<CustomerView>();
        private readonly GroundMarks _marks;
        private readonly FxSystem _fx;
        private GameObject _building;
        private string _buildingKey;
        private float _time, _doorOpen, _doorWant, _lamp = 1f, _flicker, _turbo, _signJump, _flash, _goldDust;
        private float _catAt = 90f, _catShown;
        private ModelInstance _cat;
        private bool _doorSound, _previewLounge;
        private GameObject _sticker;
        private string _stickerId;
        private float _crown;
        public readonly WorldLighting Lighting = new WorldLighting();
        public readonly ObjectPoolManager Pool;
        public readonly Flights Flights;
        public readonly List<ShelfController> Shelves = new List<ShelfController>();
        public readonly List<CheckoutController> Checkouts = new List<CheckoutController>();
        public readonly List<EmployeeView> Staff = new List<EmployeeView>();
        public readonly StorageView Storage;
        public readonly StreetView Street;
        public readonly ByteAssistant Byte;
        public readonly FloorCoinView Coins;
        public readonly LitterView Litter;
        public readonly DecorView Decor;
        public readonly EventView Events;

        public ShopPlan Plan { get; private set; }

        public ShopView(GameSimulation game, GameSettings settings, Transform parent)
        {
            _game = game;
            _root = new GameObject("World").transform;
            _root.SetParent(parent, false);
            _shell = new GameObject("Shell").transform;
            _shell.SetParent(_root, false);
            _actors = new GameObject("Actors").transform;
            _actors.SetParent(_root, false);
            Plan = new ShopPlan(game.Building.Layout);
            Pool = new ObjectPoolManager(_root);
            Flights = new Flights(_root, Pool);
            _marks = new GroundMarks(_root);
            _fx = new FxSystem(_root);
            Street = new StreetView(game, settings, Pool, _root);
            _secret = new HiddenButton(game, _root);
            _room = new Prop("Room", _shell, Vector3.zero, 0);
            _sign = new Prop("Sign", _root, Plan.Sign, 0);
            _door = new Prop("Door", _root, new Vector3(0f, 0f, game.Building.Layout.DoorCenter), 270);
            _lounge = new Prop("VipLounge", _root, Plan.Lounge, 0);
            foreach (ShelfState shelf in game.Building.Shelves) Shelves.Add(new ShelfController(game, shelf, _root, Flights));
            foreach (CheckoutStation station in game.Checkouts.All) Checkouts.Add(new CheckoutController(game, station, _root, Pool, Flights));
            Storage = new StorageView(game, _root, Pool);
            Decor = new DecorView(game, _root);
            var order = new Dictionary<EmployeeRole, int>();
            foreach (EmployeeState e in game.Employees.All)
            {
                int n;
                order.TryGetValue(e.Def.role, out n);
                order[e.Def.role] = n + 1;
                Staff.Add(new EmployeeView(game, e, n, Pool, _actors));
            }
            Byte = new ByteAssistant(game, settings, _actors);
            Coins = new FloorCoinView(game, _root, Pool);
            Litter = new LitterView(game, _root, Pool);
            Events = new EventView(game, _root, Pool, Flights, Storage);
            RefreshRoom(false);
            RefreshEquipment(false);
            Subscribe();
            foreach (CustomerAI c in game.Customers.Active) AddCustomer(c);
        }

        public Transform Root { get { return _root; } }
        public List<CustomerView> Customers { get { return _customers; } }

        /// <summary>Главная касса: за неё игрок берётся первой.</summary>
        public CheckoutController Checkout
        {
            get
            {
                CheckoutStation focus = _game.Checkouts.Focus;
                return Checkouts[focus != null ? focus.Index : 0];
            }
        }

        public CheckoutController ControllerOf(CheckoutStation station) { return Checkouts[station.Index]; }
        public ShelfController ControllerOf(ShelfState shelf) { return Shelves[shelf.Index]; }

        public EmployeeView ViewOf(EmployeeState e)
        {
            for (int i = 0; i < Staff.Count; i++) if (Staff[i].State == e) return Staff[i];
            return null;
        }

        /// <summary>Настройка «Тени».</summary>
        public void SetShadows(bool on) { _marks.ShadowsOn = on; }

        /// <summary>Свет ламп: 0 — выключены (вступление), 1 — обычный.</summary>
        public float LampPower { get { return _lamp; } set { _lamp = value; } }

        /// <summary>Короткое мигание ламп: 0 — нет.</summary>
        public void Flicker(float seconds) { _flicker = seconds; }

        private void Subscribe()
        {
            _game.Customers.Spawned += AddCustomer;
            _game.Street.SteppedOut += guest => Street.Traffic.StepOut(ViewOf(guest));
            _game.Customers.Despawned += RemoveCustomer;
            _game.Customers.Reacted += (c, r) => { CustomerView v = ViewOf(c); if (v != null) v.React(r); };
            _game.Customers.Picked += OnPicked;
            _game.Checkouts.ItemSold += sale => ControllerOf(sale.Station).OnItemSold(sale);
            _game.Checkouts.CustomerServed += receipt => ControllerOf(receipt.Station).OnServed(receipt);
            _game.Checkouts.Tapped += (station, ok) => ControllerOf(station).Press(ok);
            _game.Checkouts.StationBroken += station => ControllerOf(station).OnBroken();
            _game.Checkouts.StationRepaired += (station, mine) => ControllerOf(station).OnRepaired();
            _game.Checkouts.StationBuilt += station =>
            {
                CheckoutController view = ControllerOf(station);
                view.Refresh(true);
                FxSystem.Confetti(view.Position + Vector3.up * 1.4f, 34);
            };
            _game.Building.ShelfRestocked += (shelf, units) =>
            {
                ShelfController view = ControllerOf(shelf);
                if (StaffNear(shelf)) view.PlayStocked(); else view.PlayRestock(units, Storage.Top);
            };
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
            _game.Building.LayoutChanged += Relocate;
            _game.Upgrades.Purchased += (def, before) => RefreshEquipment(true);
            _game.Inventory.Delivered += Storage.OnDelivered;
            _game.Employees.Hired += e => ViewOf(e).Appear(true);
            _game.Employees.Upgraded += e => ViewOf(e).Celebrate(1.2f);
            _game.Cosmetics.Changed += kind =>
            {
                if (kind == CosmeticKind.Floor || kind == CosmeticKind.Wall) RefreshRoom(false);
                else RefreshEquipment(true);
            };
            _game.Purchases.Bought += (item, rewards) => RefreshExtras(true);
            _game.Worlds.Travelled += (world, first) => { RefreshRoom(false); RefreshEquipment(false); };
            _game.Prestige.Performed += cores => { RefreshRoom(false); RefreshEquipment(false); };
        }

        /// <summary>Товар выложил сотрудник, стоящий рядом, а не игрок.</summary>
        private bool StaffNear(ShelfState shelf)
        {
            foreach (EmployeeState e in _game.Employees.All)
            {
                WorkerAI w = e.Worker;
                if (w != null && w.Shelf == shelf && w.State == WorkerState.Working && (w.Task == WorkerTask.Stock || w.Task == WorkerTask.Teleport)) return true;
            }
            return false;
        }

        private void AddCustomer(CustomerAI ai)
        {
            CustomerView view = _freeViews.Count > 0 ? _freeViews.Pop() : new CustomerView(_game, Pool, _actors);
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

        private void OnPicked(CustomerAI ai, ShelfState shelf, ProductStock product)
        {
            CustomerView view = ViewOf(ai);
            if (view == null) return;
            Vector3 from = ControllerOf(shelf).TakeOne();
            view.ShowBasket();
            string id = product.Def.id;
            Flights.LaunchTo(ModelLibrary.ProductModel(id), from, view.BasketTarget, Vector3.up * 0.1f, 0.34f, 0.35f, 1f, 0.6f, () =>
            {
                if (view.AI == ai) view.AddGoods(id);
            });
            AudioManager.PlayRare("pop", 0.08f, 0.45f);
        }

        // ---------- здание ----------

        /// <summary>Здание, дверь, двор и места под полки — по уровню магазина, миру и выбранной отделке.</summary>
        private void RefreshRoom(bool animate)
        {
            int level = _game.Building.ShopLevel;
            Plan = new ShopPlan(_game.Building.Layout);
            Events.Plan = Plan;
            Street.Fit(Plan);
            string key = RoomStyle.KeyOf(_game);
            bool changed = key != _buildingKey;
            _buildingKey = key;
            string door = level <= 1 ? "door_0" : level <= 3 ? "door_1" : "door_2";
            if (changed)
            {
                if (_building != null) Object.Destroy(_building);
                _building = null;
                if (RoomStyle.IsBaked(_game)) _room.Show("room_" + Mathf.Clamp(level, 1, 4), false);
                else
                {
                    _room.Show(null);
                    _building = RoomBuilder.Build(_game.Building.Layout, RoomStyle.Of(_game), _shell);
                }
            }
            if (animate)
            {
                float w = Plan.Width, d = Plan.Depth;
                int nx = Mathf.Max(3, Mathf.RoundToInt(w / 2.6f)), nz = Mathf.Max(3, Mathf.RoundToInt(d / 2.6f));
                if (changed)
                {
                    // Старое здание исчезает в облаке пыли, новое вырастает на его месте.
                    for (int i = 0; i < nx * nz; i++) FxSystem.Dust(new Vector3((i % nx + 0.4f) * w / nx, 0.2f, (i / nx + 0.4f) * d / nz), 5, 1.2f);
                    Tween.Run(_shell, 1, 0.7f, Ease.OutBack, k => _shell.localScale = new Vector3(1f, Mathf.LerpUnclamped(0.05f, 1f, k), 1f));
                }
                FxSystem.Confetti(new Vector3(w * 0.5f, 3f, d * 0.5f), changed ? 80 : 40);
                _door.Swap(door, 0.8f);
                _flash = 1f;
            }
            else _door.Show(door);
            _sign.Place(Plan.Sign, 0);
            _sign.Holder.localScale = Vector3.one * Mathf.Clamp(1f + (Plan.Width - 7f) * 0.05f, 1f, 1.4f);
            PlaceLamps();
            RefreshExtras(false);
            Relocate();
            foreach (ShelfController s in Shelves) s.Refresh(animate);
            foreach (CheckoutController c in Checkouts) c.Refresh(animate);
        }

        /// <summary>Планировка изменилась: всё встаёт на свои места.</summary>
        private void Relocate()
        {
            foreach (ShelfController s in Shelves) s.Relocate();
            foreach (CheckoutController c in Checkouts) c.Relocate();
            Storage.Relocate();
            Litter.Relocate();
            Decor.Refresh(false);
        }

        private void PlaceLamps()
        {
            while (_lamps.Count > Plan.Lamps.Count)
            {
                Prop last = _lamps[_lamps.Count - 1];
                last.Show(null);
                Object.Destroy(last.Holder.gameObject);
                _lamps.RemoveAt(_lamps.Count - 1);
            }
            for (int i = 0; i < Plan.Lamps.Count; i++)
            {
                ShopPlan.LampSpot spot = Plan.Lamps[i];
                if (i < _lamps.Count) _lamps[i].Place(spot.Position, spot.Yaw);
                else _lamps.Add(new Prop("Lamp" + i, _root, spot.Position, spot.Yaw));
            }
            ShowLamps(false);
        }

        private void ShowLamps(bool animate)
        {
            string lamp = "lamp_" + _game.Upgrades.VisualTier("lighting");
            for (int i = 0; i < _lamps.Count; i++)
            {
                // В гараже горят только две старые лампы, остальные добавляет первое улучшение света.
                string model = lamp == "lamp_0" && (i == 1 || i == 3) ? null : lamp;
                bool sparkle = animate && model != null && _lamps[i].Name != model;
                _lamps[i].Show(model, false);
                if (sparkle) FxSystem.Sparkle(_lamps[i].Model.Socket("light"), new Color32(255, 226, 150, 255), 8, 0.3f);
            }
        }

        /// <summary>Вывеска, лампы, кассы, склад, полки — по ступеням улучшений и купленному оформлению.</summary>
        private void RefreshEquipment(bool animate)
        {
            string sign = "sign_" + _game.Upgrades.VisualTier("signboard");
            if (!_game.Cosmetics.IsStandard(CosmeticKind.Sign)) sign = ByteLooks.Painted("sign_3", _game.Cosmetics.Selected(CosmeticKind.Sign));
            if (animate) _sign.Swap(sign, 1.6f, false); else _sign.Show(sign, false);
            ShowLamps(animate);
            foreach (CheckoutController c in Checkouts) c.Refresh(animate);
            Storage.Refresh(animate);
            foreach (EmployeeView e in Staff) e.SetPerch(Storage.Height);
            foreach (ShelfController s in Shelves) s.Refresh(animate);
            RefreshExtras(animate);
        }

        /// <summary>VIP-зона во дворе и наклейка на полу у входа.</summary>
        private void RefreshExtras(bool animate)
        {
            _lounge.Place(Plan.Lounge, 0);
            string lounge = _previewLounge || _game.Vip.IsActive ? "vip_lounge" : null;
            if (animate && lounge != null && _lounge.Name == null)
            {
                _lounge.Swap(lounge, 2f);
                FxSystem.Confetti(Plan.Lounge + Vector3.up * 1.6f, 50);
            }
            else _lounge.Show(lounge);

            CosmeticDefinition sticker = _game.Cosmetics.Selected(CosmeticKind.Sticker);
            string id = sticker == null || _game.Cosmetics.IsStandard(CosmeticKind.Sticker) ? null : sticker.id;
            if (id != _stickerId)
            {
                _stickerId = id;
                if (_sticker != null) Object.Destroy(_sticker);
                _sticker = id == null ? null : CreateSticker(id);
                if (_sticker != null && animate) FxSystem.Sparkle(_sticker.transform.position + Vector3.up * 0.2f, new Color32(255, 212, 71, 255), 18, 0.8f);
            }
            if (_sticker != null) _sticker.transform.localPosition = new Vector3(1.75f, 0.009f, _game.Building.Layout.DoorCenter);
        }

        /// <summary>Показать VIP-зону до покупки: примерка.</summary>
        public void PreviewLounge(bool on)
        {
            _previewLounge = on;
            RefreshExtras(on);
        }

        /// <summary>Круглая наклейка на полу, повёрнутая надписью к игроку.</summary>
        private GameObject CreateSticker(string id)
        {
            var texture = Resources.Load<Texture2D>("Textures/World/" + id);
            if (texture == null) return null;
            texture.wrapMode = TextureWrapMode.Clamp;
            Material material = Materials.Create("Shaders/MMDecal");
            material.SetTexture(Materials.MainTex, texture);
            material.renderQueue = 2899;   // под тенями покупателей
            var go = new GameObject("Sticker");
            go.transform.SetParent(_root, false);
            const float R = 0.62f;
            Vector3 right = new Vector3(R, 0f, -R), up = new Vector3(R, 0f, R);
            var mesh = new Mesh { name = id };
            mesh.SetVertices(new[] { -right - up, up - right, right + up, right - up });
            var white = new Color32(255, 255, 255, 255);
            mesh.SetColors(new[] { white, white, white, white });
            mesh.SetUVs(0, new[] { new Vector4(0f, 0f), new Vector4(0f, 1f), new Vector4(1f, 1f), new Vector4(1f, 0f) });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0, true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            ModelInstance.Setup(r);
            return go;
        }

        /// <summary>Подпрыгивание букв вывески — праздник.</summary>
        public void CelebrateSign() { _signJump = 1.4f; }

        // ---------- касания ----------

        /// <summary>Что находится под лучом. act — сразу собрать монету, убрать мусор или «оживить» предмет.</summary>
        public WorldTarget Pick(Ray ray, bool act, out object found)
        {
            found = null;
            if (act)
            {
                if (Events.Touch(ray)) return WorldTarget.Pickup;
                if (Coins.Touch(ray)) return WorldTarget.Coin;
                if (TouchCat(ray)) return WorldTarget.Decoration;
            }
            // Кнопка спрятана вплотную к кассе, поэтому проверяется раньше неё: иначе касание пробило бы товар.
            if (_secret.Hit(ray))
            {
                if (act) _secret.Press();
                return WorldTarget.Decoration;
            }
            if (Byte.Visible && WorldMath.Hit(ray, Byte.Position + Vector3.up * 0.38f, new Vector3(0.38f, 0.45f, 0.38f)) >= 0f) return WorldTarget.Byte;

            WorldTarget best = WorldTarget.None;
            float near = float.MaxValue, d;
            foreach (CheckoutController c in Checkouts)
            {
                if (!c.Visible || (!c.Station.Built && !c.CanBuild)) continue;
                d = WorldMath.Hit(ray, c.Position + Vector3.up * c.HalfSize.y, c.HalfSize);
                if (d < 0f || d >= near) continue;
                near = d;
                best = c.Station.Built ? WorldTarget.Checkout : WorldTarget.CheckoutSpot;
                found = c;
            }
            foreach (CustomerView c in _customers)
            {
                d = WorldMath.Hit(ray, c.Position + Vector3.up * 0.7f, new Vector3(0.28f, 0.7f, 0.28f));
                if (d < 0f || d >= near) continue;
                near = d;
                // Покупатель у кассы — тоже касса: так проще попасть пальцем.
                CheckoutStation station = c.AI.Station;
                bool atCounter = station != null && station.Current == c.AI;
                best = atCounter ? WorldTarget.Checkout : WorldTarget.Customer;
                found = atCounter ? (object)ControllerOf(station) : c;
            }
            foreach (EmployeeView e in Staff)
            {
                if (!e.Present) continue;
                d = WorldMath.Hit(ray, e.Position + Vector3.up * 0.7f, new Vector3(0.35f, 0.75f, 0.35f));
                if (d < 0f || d >= near) continue;
                near = d;
                best = WorldTarget.Employee;
                found = e;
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
            if (d >= 0f && d < near) { near = d; best = WorldTarget.Storage; found = null; }
            DecorView.Item item;
            d = Decor.Hit(ray, out item);
            if (d >= 0f && d < near) { best = WorldTarget.Decor; found = item; }
            // Соринка лежит на полу: до неё дотягиваются, если перед ней ничего не стоит.
            if ((best == WorldTarget.None || best == WorldTarget.Customer || best == WorldTarget.Employee) && act && Litter.Touch(ray)) return WorldTarget.Litter;
            if (best != WorldTarget.None) return best;
            if (act && _lounge.Model != null && WorldMath.Hit(ray, _lounge.Holder.position + Vector3.up * 0.7f, new Vector3(1.7f, 0.9f, 1.3f)) >= 0f)
            {
                _crown = 1f;
                FxSystem.Sparkle(_lounge.Holder.position + new Vector3(0.1f, 1.9f, 1.1f), new Color32(255, 212, 71, 255), 14, 0.5f);
                AudioManager.PlayVaried("star", 0.5f, 0.08f);
                return WorldTarget.Decoration;
            }
            return act && Street.Touch(ray) ? WorldTarget.Decoration : WorldTarget.None;
        }

        // ---------- каждый кадр ----------

        public void Tick(float dt, Transform camera)
        {
            _time += dt;
            _marks.Begin();
            bool floating = _game.Events.Is(EventManager.Gravity);
            for (int i = 0; i < _customers.Count; i++) _customers[i].Tick(dt, _marks);
            for (int i = 0; i < Staff.Count; i++) Staff[i].Tick(dt, _marks);
            Byte.Tick(dt, _marks);
            Coins.Tick(dt, _marks);
            Litter.Tick(dt);
            Decor.Tick(dt);
            foreach (ShelfController s in Shelves)
            {
                s.FloatGoods(floating);
                s.Tick(dt);
            }
            foreach (CheckoutController c in Checkouts) c.Tick(dt);
            Storage.Tick(dt);
            Street.Tick(dt);
            _secret.Tick(Checkouts[0], dt);
            Events.Tick(dt, _marks);
            Flights.Tick(dt);
            TickCat(dt);
            TickDoor(dt);
            TickSign(dt);
            TickLounge(dt);
            TickLight(dt, camera);
            _marks.End();
            _fx.Tick(dt, camera);
        }

        /// <summary>Космический кот иногда выглядывает из-за стены: кто заметит, получит награду.</summary>
        private void TickCat(float dt)
        {
            if (_game.Tutorial.IsActive || _game.Building.ShopLevel < 4) return;
            _catAt -= dt;
            if (_catAt <= 0f && _cat == null && ModelLibrary.Exists("space_cat"))
            {
                _cat = Pool.TakeModel("space_cat", _root);
                _catShown = 0f;
                _catAt = Random.Range(150f, 280f);
            }
            if (_cat == null) return;
            _catShown += dt;
            float up = Mathf.Clamp01(Mathf.Min(_catShown * 1.4f, (13f - _catShown) * 1.4f));
            _cat.Transform.position = new Vector3(Plan.Right + 0.35f, RoomBuilder.WallHeight - 1.35f + 0.85f * up, Plan.Depth * 0.42f);
            _cat.Transform.rotation = Quaternion.Euler(0f, 235f + Mathf.Sin(_time * 1.2f) * 12f, Mathf.Sin(_time * 2f) * 4f);
            if (_catShown < 13f) return;
            HideCat();
        }

        /// <summary>Корона над VIP-зоной плавает и поворачивается, от касания — подпрыгивает.</summary>
        private void TickLounge(float dt)
        {
            if (_lounge.Model == null) return;
            _crown = Mathf.Max(0f, _crown - dt * 1.3f);
            Transform crown = _lounge.Model.Bone("crown");
            crown.localPosition = _lounge.Model.RestPosition("crown") + Vector3.up * (Mathf.Sin(_time * 1.7f) * 0.03f + Mathf.Sin(_crown * Mathf.PI) * 0.3f);
            crown.localRotation = Quaternion.Euler(0f, _time * 35f + _crown * _crown * 360f, 0f);
        }

        private void HideCat()
        {
            Pool.Return(_cat);
            _cat = null;
        }

        private bool TouchCat(Ray ray)
        {
            if (_cat == null || WorldMath.Hit(ray, _cat.Transform.position + Vector3.up * 0.9f, new Vector3(0.5f, 0.6f, 0.5f)) < 0f) return false;
            FxSystem.Sparkle(_cat.Transform.position + Vector3.up, new Color32(170, 190, 255, 255), 20, 0.6f);
            AudioManager.Play("voice_space_cat", 0.8f);
            HideCat();
            _game.Eggs.FindSpaceCat();
            return true;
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
            for (int i = 0; i < Staff.Count && !open; i++)
            {
                if (!Staff[i].Present) continue;
                Vector3 p = Staff[i].Position;
                open = Mathf.Abs(p.x) < 1f && Mathf.Abs(p.z - z) < 1f;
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

        private static readonly Color Warm = new Color(1f, 0.64f, 0.26f), Gold = new Color(1f, 0.78f, 0.25f), Violet = new Color(0.62f, 0.38f, 1f), Teal = new Color(0.25f, 0.85f, 0.95f), Lime = new Color(0.45f, 1f, 0.35f), TurboTint = new Color(1.20f, 0.97f, 0.68f);

        /// <summary>Цвет двух главных ламп: ступень улучшения, купленное освещение, праздничные события.</summary>
        private void LampColors(int tier, out Color a, out Color b, out float power)
        {
            power = 1f;
            a = b = tier == 2 ? Color.Lerp(Warm, Teal, 0.25f) : Warm;
            if (_game.Events.Is(EventManager.NightSale) || _game.Events.Is(EventManager.Festival))
            {
                a = Color.HSVToRGB(Mathf.Repeat(_time * 0.22f, 1f), 0.75f, 1f);
                b = Color.HSVToRGB(Mathf.Repeat(_time * 0.22f + 0.45f, 1f), 0.75f, 1f);
                power = 1.15f;
                return;
            }
            if (_game.Cosmetics.IsStandard(CosmeticKind.Lighting)) return;
            CosmeticDefinition look = _game.Cosmetics.Selected(CosmeticKind.Lighting);
            a = UiTheme.Parse(look.color);
            b = UiTheme.Parse(look.color2);
            if (look.style == "disco")
            {
                a = Color.HSVToRGB(Mathf.Repeat(_time * 0.12f, 1f), 0.7f, 1f);
                b = Color.HSVToRGB(Mathf.Repeat(_time * 0.12f + 0.4f, 1f), 0.7f, 1f);
            }
            else if (look.id == "light_fire") power = 0.9f + 0.2f * Mathf.PerlinNoise(_time * 5f, 0.7f);
        }

        private void TickLight(float dt, Transform camera)
        {
            _turbo = Mathf.MoveTowards(_turbo, _game.Combo.TurboActive ? 1f : 0f, dt * 1.8f);
            _flash = Mathf.Max(0f, _flash - dt * 1.6f);
            _flicker = Mathf.Max(0f, _flicker - dt);
            int tier = _game.Upgrades.VisualTier("lighting"), sign = _game.Upgrades.VisualTier("signboard"), counter = _game.Upgrades.VisualTier("checkout");
            float shake = _flicker > 0f && Mathf.PerlinNoise(_time * 22f, 0.3f) < 0.45f ? 0.12f : 1f;
            float old = tier == 0 ? 0.92f + 0.08f * Mathf.PerlinNoise(_time * 3f, 1.7f) : 1f;
            Color first, second;
            float level;
            LampColors(tier, out first, out second, out level);
            // В большом зале лампы освещают больше пола: та же сила сделала бы его белым.
            float hall = Mathf.Lerp(1f, 0.74f, Mathf.InverseLerp(7f, 14f, Plan.Width));
            float lamp = _lamp * shake * old, power = (1.14f + 0.05f * tier) * lamp * level * hall * WorldLook.LampsOf(_game.Worlds.Current);
            float boost = 1f + _turbo * (0.45f + 0.12f * Mathf.Sin(_time * 7f)) + _flash * 0.8f;
            Lighting.SetLight(0, Plan.LightA, Plan.LightRadius, Color.Lerp(first, Gold, _turbo * 0.8f), power * boost);
            Lighting.SetLight(1, Plan.LightB, Plan.LightRadius, Color.Lerp(second, Gold, _turbo * 0.8f), power * boost);
            Lighting.SetLight(2, Plan.Sign + new Vector3(0f, 0.4f, -1f), 4.6f + (Plan.Width - 7f) * 0.25f, sign >= 2 ? Lime : Violet, (sign == 0 ? 0.10f : 0.34f) * (0.4f + 0.6f * _lamp));
            CheckoutController checkout = Checkout;
            Lighting.SetLight(3, checkout.Position + new Vector3(0f, 1.25f, 0.7f), 2.8f, counter >= 2 ? Teal : Violet, (0.22f + 0.10f * counter) * (0.3f + 0.7f * _lamp) + _turbo * 0.4f);
            Lighting.SetLight(4, Street.LampLight, 5.5f, Warm, 0.55f);
            Vector3 glow = Byte.Visible ? Byte.Position + new Vector3(-0.1f, 0.35f, -0.35f) : new Vector3(0f, -5f, 0f);
            Lighting.SetLight(5, glow, 1.7f, _turbo > 0.4f ? Gold : Lime, Byte.Visible ? 0.45f : 0f);

            WorldPalette air = WorldLook.Of(_game.Worlds.Current);
            if (Events.Mood > 0f) air = WorldPalette.Lerp(air, Events.Palette, Events.Mood);
            Lighting.sky = air.Sky;
            Lighting.ground = air.Ground;
            Lighting.key = air.Key;
            Lighting.rim = air.Rim;
            Lighting.background = air.Back;
            Lighting.fogCentre = Plan.FogCentre;
            Lighting.fogStart = Plan.FogStart;
            Lighting.fogEnd = Plan.FogEnd;
            float ambient = Mathf.Lerp(0.34f, 0.92f + 0.03f * tier, _lamp * (0.6f + 0.4f * shake));
            Lighting.exposure = ambient * (1f + 0.25f * _flash);
            Lighting.tint = Color.Lerp(Color.white, TurboTint, _turbo * (0.88f + 0.12f * Mathf.Sin(_time * 7f)));
            if (_turbo > 0.5f && (_goldDust -= dt) <= 0f)
            {
                _goldDust = 0.05f;
                FxSystem.GoldDust(new Vector3(Random.Range(0.4f, Plan.Width - 0.4f), 0.15f, Random.Range(0.3f, Plan.Depth - 0.6f)));
            }
            Lighting.Apply(camera.forward);
            for (int i = 0; i < _lamps.Count; i++)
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
