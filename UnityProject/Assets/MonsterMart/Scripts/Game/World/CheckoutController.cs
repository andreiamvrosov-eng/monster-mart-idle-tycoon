using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Касса на сцене: модель по уровню, товары под сканером, экран, ящик с деньгами.</summary>
    public sealed class CheckoutController
    {
        private readonly GameSimulation _game;
        private readonly Prop _prop;
        private readonly ObjectPoolManager _pool;
        private readonly Flights _flights;
        private readonly Transform _items;

        private ModelInstance _item;
        private string _itemName;
        private float _shown, _drawer, _drawerOpen, _time, _flash;
        private Spring _press;
        private FaceFrame _screen = (FaceFrame)(-1);
        private float _screenHold;
        private FaceFrame _screenEvent;

        public readonly Vector3 Position;

        public CheckoutController(GameSimulation game, Transform parent, ObjectPoolManager pool, Flights flights)
        {
            _game = game;
            _pool = pool;
            _flights = flights;
            Position = WorldMath.At(game.Building.Layout.CounterCenter);
            _prop = new Prop("Checkout", parent, Position, 0);
            _items = new GameObject("CounterItems").transform;
            _items.SetParent(parent, false);
            Refresh(false);
        }

        public Vector3 RegisterPoint { get { return _prop.Model.Socket("register"); } }
        public Vector3 ScanPoint { get { return _prop.Model.Socket("scan"); } }
        public Vector3 HalfSize { get { return new Vector3(1.3f, 0.85f, 0.62f); } }

        public void Refresh(bool animate)
        {
            string model = "checkout_" + _game.Upgrades.VisualTier("checkout");
            if (model == _prop.Name) return;
            if (animate) _prop.Swap(model, 1.3f); else _prop.Show(model);
            _screen = (FaceFrame)(-1);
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
            string name = "shelf_product_" + sale.Product.Def.id;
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
            TickItem(dt);
            // Вся касса пружинит от нажатия.
            _press.Tick(0f, 340f, 17f, dt);
            float press = _press.Value;
            Transform root = _prop.Model.Transform;
            root.localScale = new Vector3(1f - press * 0.35f, 1f + press, 1f - press * 0.35f);

            _drawerOpen = Mathf.Max(0f, _drawerOpen - dt);
            _drawer = Mathf.Lerp(_drawer, _drawerOpen > 0f ? 1f : 0f, 1f - Mathf.Exp(-dt * 20f));
            Transform drawer = _prop.Model.Bone("drawer");
            if (drawer != null) drawer.localPosition = _prop.Model.RestPosition("drawer") + new Vector3(0f, 0f, -0.16f * _drawer);
            Transform register = _prop.Model.Bone("register");
            if (register != null) register.localRotation = Quaternion.Euler(0f, 0f, press * 40f);
            Transform holo = _prop.Model.Bone("holo");
            if (holo != null)
            {
                holo.localRotation = Quaternion.Euler(0f, _time * 70f, 0f);
                holo.localPosition = _prop.Model.RestPosition("holo") + Vector3.up * (Mathf.Sin(_time * 2.4f) * 0.035f);
            }
            _flash = Mathf.Max(0f, _flash - dt * 5f);
            _prop.Model.SetFloat(MeshKind.Glow, Materials.Emission, 1f + _flash * 1.6f);

            _screenHold -= dt;
            FaceFrame show = _screenHold > 0f ? _screenEvent : _game.Combo.TurboActive ? FaceFrame.RegisterStar : FaceFrame.RegisterWait;
            if (show == _screen) return;
            _screen = show;
            PixelFace.Show(_prop.Model, show);
        }

        /// <summary>Товар едет от покупателя к сканеру по мере готовности.</summary>
        private void TickItem(float dt)
        {
            CustomerAI customer = _game.Checkout.Current;
            if (customer == null || _game.Checkout.ItemsScanned >= customer.Basket.Count)
            {
                HideItem();
                _shown = 0f;
                return;
            }
            string name = "shelf_product_" + customer.Basket[_game.Checkout.ItemsScanned].Product.Def.id;
            if (name != _itemName)
            {
                HideItem();
                _item = _pool.TakeModel(name, _items);
                _itemName = name;
                _shown = 0f;
            }
            float progress = _game.Checkout.Progress;
            _shown = progress < _shown ? progress : Mathf.Lerp(_shown, progress, 1f - Mathf.Exp(-dt * 22f));
            Vector3 a = _prop.Model.Socket("customer"), b = ScanPoint;
            _item.Transform.position = Vector3.Lerp(a, b, 0.15f + 0.85f * _shown) + Vector3.up * (0.03f + Mathf.Abs(Mathf.Sin(_shown * 9.4f)) * 0.04f);
            _item.Transform.rotation = Quaternion.Euler(0f, 200f + _shown * 60f, 0f);
            _item.Transform.localScale = Vector3.one * 0.92f;
        }
    }
}
