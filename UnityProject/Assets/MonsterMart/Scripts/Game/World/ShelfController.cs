using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Полка на сцене: модель по уровню, товары, пополнение, место под новую полку.</summary>
    public sealed class ShelfController
    {
        private readonly GameSimulation _game;
        private readonly Prop _prop;
        private readonly ProductCluster _goods;
        private readonly Flights _flights;
        private readonly string _junk;
        private int _shownTier = -1;
        private float _pulse;

        public readonly ShelfState State;
        public readonly Vector3 Position;

        public ShelfController(GameSimulation game, ShelfState state, Transform parent, Flights flights)
        {
            _game = game;
            _flights = flights;
            State = state;
            Position = WorldMath.At(state.Place.Center);
            _junk = state.Index == 1 ? "junk_a" : "junk_b";
            int yaw = Mathf.RoundToInt(WorldMath.YawOf(state.Place.Facing));
            _prop = new Prop("Shelf" + state.Index, parent, Position, yaw);
            _goods = new ProductCluster(_prop.Holder);
            Refresh(false);
        }

        /// <summary>Место уже можно купить (не занято хламом).</summary>
        public bool CanBuild { get { return !State.Built && _game.Building.ShopLevel >= _game.Building.SlotOf(State).requiredShopLevel; } }

        public float Height { get { return _prop.Model != null ? _prop.Model.Asset.Bounds.max.y : 0.4f; } }

        /// <summary>Точка над полкой для значков.</summary>
        public Vector3 BadgePoint { get { return Position + Vector3.up * (State.Built ? Height + 0.12f : CanBuild ? 0.55f : 1.1f); } }

        /// <summary>Середина передней стороны полки: сюда указывает подсказка.</summary>
        public Vector3 FrontPoint { get { return Position + new Vector3(State.Place.Facing.x, 0f, State.Place.Facing.z) * 0.35f + Vector3.up * 0.8f; } }

        public Vector3 HalfSize
        {
            get
            {
                bool turned = Mathf.Abs(State.Place.Facing.x) > 0.5f;
                float w = State.Place.Width * 0.5f + 0.08f, d = State.Place.Depth * 0.5f + 0.12f;
                return new Vector3(turned ? d : w, (State.Built ? Height : 0.9f) * 0.5f, turned ? w : d);
            }
        }

        private int VisibleItems
        {
            get { return State.Stock <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(State.Stock * ProductCluster.Slots / (float)Mathf.Max(ProductCluster.Slots, State.Capacity)), 1, ProductCluster.Slots); }
        }

        public void Refresh(bool animate)
        {
            string model = State.Built ? "shelf_" + State.VisualTier : CanBuild ? "build_spot" : _junk;
            if (model != _prop.Name)
            {
                bool shadow = model != "build_spot";
                if (animate) _prop.Swap(model, State.Built ? 1.1f : 0.8f, shadow);
                else _prop.Show(model, shadow);
            }
            if (!State.Built)
            {
                _goods.SetProduct(null);
                return;
            }
            if (_shownTier != State.VisualTier)
            {
                _shownTier = State.VisualTier;
                _goods.Attach(_prop.Model);
            }
            _goods.SetProduct(State.Product != null ? State.Product.Def.id : null);
            if (_goods.Count != VisibleItems) _goods.SetCount(VisibleItems, animate);
        }

        /// <summary>Коробка прилетает со склада, товары выпрыгивают на полку.</summary>
        public void PlayRestock(int units, Vector3 from)
        {
            Vector3 to = FrontPoint;
            float time = 0.24f + Vector3.Distance(from, to) * 0.028f;
            _goods.SetCount(VisibleItems, true, time);
            _flights.Launch("box", from, to, time, 0.9f, 0.55f, 0.72f, () =>
            {
                FxSystem.Dust(to, 5, 0.25f);
                FxSystem.Sparkle(to + Vector3.up * 0.2f, new Color32(255, 240, 190, 255), 6, 0.6f);
                AudioManager.Play("restock", 0.8f);
                Bump();
            });
        }

        public void Bump()
        {
            Transform t = _prop.Model.Transform;
            Tween.Run(t, 1, 0.32f, Ease.Linear, k =>
            {
                float w = Mathf.Sin(k * Mathf.PI * 2.5f) * (1f - k) * 0.055f;
                t.localScale = new Vector3(1f + w * 0.5f, 1f - w, 1f + w * 0.5f);
            });
        }

        /// <summary>Покупатель взял товар: возвращает место, откуда он исчез.</summary>
        public Vector3 TakeOne()
        {
            Vector3 at = _goods.LastItem;
            _goods.SetCount(VisibleItems, true);
            return at;
        }

        public void Tick(float dt)
        {
            _goods.Tick(dt);
            if (State.Built || !CanBuild) return;
            _pulse += dt;
            float k = 1f + Mathf.Sin(_pulse * 3.2f) * 0.018f;
            _prop.Holder.localScale = new Vector3(k, 1f, k);
        }

        /// <summary>Сбросить пульсацию места, когда на нём построили полку.</summary>
        public void Settle() { _prop.Holder.localScale = Vector3.one; }

        /// <summary>Подсветка: игрок обучается или полка пуста.</summary>
        public void Flash(Color color)
        {
            if (_prop.Model != null) _prop.Model.SetColor(MeshKind.Lit, Materials.Add, color);
        }
    }
}
