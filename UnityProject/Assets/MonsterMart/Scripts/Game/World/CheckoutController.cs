using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Касса на сцене: модель по уровню, товары под сканером, экран, ящик с деньгами, поломка и ремонт.</summary>
    public sealed class CheckoutController
    {
        private readonly GameSimulation _game;
        private readonly Prop _prop;
        private readonly ObjectPoolManager _pool;
        private readonly Flights _flights;
        private readonly Transform _items;

        private ModelInstance _item;
        private string _itemName;
        private float _shown, _drawer, _drawerOpen, _time, _flash, _smoke;
        private Spring _press;
        private FaceFrame _screen = (FaceFrame)(-1);
        private float _screenHold;
        private FaceFrame _screenEvent;
        private bool _held;

        public readonly CheckoutStation Station;
        public Vector3 Position { get; private set; }

        public CheckoutController(GameSimulation game, CheckoutStation station, Transform parent, ObjectPoolManager pool, Flights flights)
        {
            _game = game;
            Station = station;
            _pool = pool;
            _flights = flights;
            Position = PlaceNow;
            _prop = new Prop("Checkout" + station.Index, parent, Position, station.Place.Turn * 90);
            _items = new GameObject("CounterItems" + station.Index).transform;
            _items.SetParent(parent, false);
            Refresh(false);
        }

        private Vector3 PlaceNow { get { return WorldMath.At(Station.Place.Center, _game.Building.Layout.HeightAt(Station.Place.Center)); } }

        public bool Visible { get { return _game.Checkouts.IsVisible(Station); } }
        public bool CanBuild { get { return !Station.Built && Visible && _game.Building.ShopLevel >= _game.Checkouts.SlotOf(Station).requiredShopLevel; } }

        public Vector3 RegisterPoint { get { return Station.Built ? _prop.Model.Socket("register") : Position + Vector3.up; } }
        public Vector3 ScanPoint { get { return Station.Built ? _prop.Model.Socket("scan") : Position + Vector3.up; } }
        public Vector3 BadgePoint { get { return Position + Vector3.up * (Station.Built ? 1.95f : 0.55f); } }
        public Vector3 HalfSize
        {
            get
            {
                bool turned = Turns.Sideways(Station.Place.Turn);
                float height = Station.Built ? 0.85f : 0.4f;
                return turned ? new Vector3(0.62f, height, 1.3f) : new Vector3(1.3f, height, 0.62f);
            }
        }

        public void Relocate()
        {
            if (_held) return;
            Position = PlaceNow;
            _prop.Place(Position, Station.Place.Turn * 90);
        }

        /// <summary>Игрок переставляет кассу.</summary>
        public void Hold(Vector3 position, int turn, bool fits)
        {
            _held = true;
            Position = position;
            _prop.Place(position + Vector3.up * 0.16f, turn * 90);
            Flash(fits ? new Color(0.02f, 0.22f, 0.04f) : new Color(0.38f, 0.02f, 0.04f));
        }

        public void Drop()
        {
            _held = false;
            Flash(Color.clear);
            Relocate();
            _press.Speed -= 1.5f;
        }

        private void Flash(Color color) { if (_prop.Model != null) _prop.Model.SetColor(MeshKind.Lit, Materials.Add, color); }

        public void Refresh(bool animate)
        {
            string model = Station.Built ? Look() : Visible ? "build_spot" : null;
            if (model == _prop.Name) { if (!Station.Built && model != null) Dim(); return; }
            if (animate && model != null) _prop.Swap(model, 1.3f, Station.Built); else _prop.Show(model, Station.Built);
            _screen = (FaceFrame)(-1);
            _prop.Holder.localScale = Station.Built || model == null ? Vector3.one : new Vector3(1.2f, 1f, 1.14f);
            if (!Station.Built && model != null) Dim();
        }

        /// <summary>Модель кассы: ступень улучшения, а с купленным оформлением — цветная касса, с последней ступенью ещё и с голограммой.</summary>
        private string Look()
        {
            int tier = _game.Upgrades.VisualTier("checkout");
            if (_game.Cosmetics.IsStandard(CosmeticKind.Checkout)) return "checkout_" + tier;
            return ByteLooks.Painted(tier >= 3 ? "checkout_4" : "checkout_5", _game.Cosmetics.Selected(CosmeticKind.Checkout));
        }

        private void Dim()
        {
            _prop.Model.SetFloat(MeshKind.Lit, Materials.Emission, CanBuild ? 1f : 0.15f);
            _prop.Model.SetFloat(MeshKind.Glow, Materials.Emission, CanBuild ? 1f : 0.15f);
        }

        /// <summary>Реакция на нажатие.</summary>
        public void Press(bool success)
        {
            _press.Speed -= success ? 1.5f : 0.7f;
            if (success) _flash = 1f;
        }

        public void OnItemSold(SaleInfo sale)
        {
            Vector3 from = _item != null ? _item.Transform.position : ScanPoint;
            string name = ModelLibrary.ProductModel(sale.Product.Def.id);
            Vector3 bag = _prop.Model.Socket("bag") + Vector3.up * 0.05f;
            _flights.Launch(name, from, bag, 0.22f, 0.22f, 0.85f, 0.45f, null);
            HideItem();
            ShowScreen(FaceFrame.RegisterSale, 0.55f);
            _flash = 1f;
            _drawerOpen = 0.28f;
        }

        public void OnServed(SaleReceipt receipt)
        {
            HideItem();
            ShowScreen(receipt.Stars >= 5 ? FaceFrame.RegisterStar : FaceFrame.RegisterDone, 1f);
            _drawerOpen = 0.5f;
        }

        public void OnBroken()
        {
            FxSystem.Dust(Position + Vector3.up * 0.9f, 14, 0.6f);
            FxSystem.Sparkle(RegisterPoint, new Color32(255, 190, 90, 255), 14, 0.5f);
            _press.Speed -= 3f;
        }

        public void OnRepaired()
        {
            FxSystem.Sparkle(RegisterPoint, new Color32(150, 255, 130, 255), 16, 0.6f);
            _press.Speed += 2f;
        }

        private void ShowScreen(FaceFrame frame, float seconds)
        {
            _screenEvent = frame;
            _screenHold = seconds;
        }

        private void HideItem()
        {
            if (_item == null) return;
            _pool.Return(_item);
            _item = null;
            _itemName = null;
        }

        public void Tick(float dt)
        {
            _time += dt;
            if (!Station.Built)
            {
                if (!CanBuild) return;
                float pulse = 1f + Mathf.Sin(_time * 3.2f) * 0.018f;
                _prop.Holder.localScale = new Vector3(1.2f * pulse, 1f, 1.14f * pulse);
                return;
            }
            TickItem(dt);
            // Вся касса пружинит от нажатия.
            _press.Tick(0f, 340f, 17f, dt);
            float press = _press.Value;
            ModelInstance model = _prop.Model;
            model.Transform.localScale = new Vector3(1f - press * 0.35f, 1f + press, 1f - press * 0.35f);

            _drawerOpen = Mathf.Max(0f, _drawerOpen - dt);
            _drawer = Mathf.Lerp(_drawer, _drawerOpen > 0f || Station.Broken ? 1f : 0f, 1f - Mathf.Exp(-dt * 20f));
            Transform drawer = model.Bone("drawer");
            if (drawer != null) drawer.localPosition = model.RestPosition("drawer") + new Vector3(0f, 0f, -0.16f * _drawer);
            Transform register = model.Bone("register");
            if (register != null) register.localRotation = Quaternion.Euler(Station.Broken ? 9f : 0f, 0f, press * 40f + (Station.Broken ? -7f + Mathf.Sin(_time * 23f) * 1.2f : 0f));
            Transform holo = model.Bone("holo");
            if (holo != null)
            {
                holo.localRotation = Quaternion.Euler(0f, _time * 70f, 0f);
                holo.localPosition = model.RestPosition("holo") + Vector3.up * (Mathf.Sin(_time * 2.4f) * 0.035f);
            }
            _flash = Mathf.Max(0f, _flash - dt * 5f);
            float power = Station.Broken ? (Mathf.PerlinNoise(_time * 14f, 0.5f) < 0.45f ? 0.1f : 0.6f) : 1f + _flash * 1.6f;
            model.SetFloat(MeshKind.Glow, Materials.Emission, power);
            if (Station.Broken && (_smoke -= dt) <= 0f)
            {
                _smoke = Random.Range(0.35f, 0.7f);
                FxSystem.Dust(RegisterPoint + Vector3.up * 0.2f, 2, 0.15f);
                if (Random.value < 0.4f) FxSystem.Sparkle(RegisterPoint, new Color32(255, 214, 110, 255), 4, 0.25f);
            }

            _screenHold -= dt;
            FaceFrame show = Station.Broken ? FaceFrame.RobotAngry : _screenHold > 0f ? _screenEvent : _game.Combo.TurboActive ? FaceFrame.RegisterStar : FaceFrame.RegisterWait;
            if (show == _screen) return;
            _screen = show;
            PixelFace.Show(model, show);
        }

        /// <summary>Товар едет от покупателя к сканеру по мере готовности.</summary>
        private void TickItem(float dt)
        {
            CustomerAI customer = Station.Current;
            if (customer == null || Station.ItemsScanned >= customer.Basket.Count)
            {
                HideItem();
                _shown = 0f;
                return;
            }
            string name = ModelLibrary.ProductModel(customer.Basket[Station.ItemsScanned].Product.Def.id);
            if (name != _itemName)
            {
                HideItem();
                _item = _pool.TakeModel(name, _items);
                _itemName = name;
                _shown = 0f;
            }
            float progress = Station.Progress;
            _shown = progress < _shown ? progress : Mathf.Lerp(_shown, progress, 1f - Mathf.Exp(-dt * 22f));
            Vector3 a = _prop.Model.Socket("customer"), b = ScanPoint;
            _item.Transform.position = Vector3.Lerp(a, b, 0.15f + 0.85f * _shown) + Vector3.up * (0.03f + Mathf.Abs(Mathf.Sin(_shown * 9.4f)) * 0.04f);
            _item.Transform.rotation = Quaternion.Euler(0f, 200f + _shown * 60f + Station.Place.Turn * 90f, 0f);
            _item.Transform.localScale = Vector3.one * 0.92f;
        }
    }
}
