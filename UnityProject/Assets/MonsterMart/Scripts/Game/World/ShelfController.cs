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
        private string _attached;
        private float _pulse, _float, _floatWant;
        private bool _held;

        public readonly ShelfState State;
        public Vector3 Position { get; private set; }

        public ShelfController(GameSimulation game, ShelfState state, Transform parent, Flights flights)
        {
            _game = game;
            _flights = flights;
            State = state;
            // Хлам лежит только в гараже, на первых двух местах.
            _junk = state.Index == 1 ? "junk_a" : state.Index == 2 ? "junk_b" : null;
            Position = PlaceNow;
            _prop = new Prop("Shelf" + state.Index, parent, Position, YawNow);
            _goods = new ProductCluster(_prop.Holder);
            Refresh(false);
        }

        private Vector3 PlaceNow { get { return WorldMath.At(State.Place.Center, _game.Building.Layout.HeightAt(State.Place.Center)); } }
        private int YawNow { get { return Mathf.RoundToInt(WorldMath.YawOf(State.Place.Facing)); } }

        /// <summary>Место существует в нынешнем здании.</summary>
        public bool Visible { get { return _game.Building.IsVisible(State); } }

        /// <summary>Место уже можно купить (не занято хламом).</summary>
        public bool CanBuild { get { return !State.Built && Visible && _game.Building.ShopLevel >= _game.Building.SlotOf(State).requiredShopLevel; } }

        /// <summary>Место видно, но откроется позже.</summary>
        public bool Locked { get { return !State.Built && Visible && !CanBuild; } }

        /// <summary>Планировка изменилась: встать на своё место.</summary>
        public void Relocate()
        {
            if (_held) return;
            Position = PlaceNow;
            _prop.Place(Position, YawNow);
        }

        /// <summary>Игрок держит полку в руках: показать её над выбранным местом.</summary>
        public void Hold(Vector3 position, int turn, bool fits)
        {
            _held = true;
            Position = position;
            _prop.Place(position + Vector3.up * 0.16f, 180 + turn * 90);
            Flash(fits ? new Color(0.02f, 0.22f, 0.04f) : new Color(0.38f, 0.02f, 0.04f));
        }

        public void Drop()
        {
            _held = false;
            Flash(Color.clear);
            Relocate();
            Bump();
        }

        /// <summary>Гравитация сломалась: товары плавают над полкой.</summary>
        public void FloatGoods(bool on) { _floatWant = on ? 1f : 0f; }
        public float Height { get { return _prop.Model != null ? _prop.Model.Asset.Bounds.max.y : 0.4f; } }

        /// <summary>Точка над полкой для значков.</summary>
        public Vector3 BadgePoint { get { return Position + Vector3.up * (State.Built ? Height + 0.12f : CanBuild ? 0.55f : 1.1f); } }

        /// <summary>Середина передней стороны полки: сюда указывает подсказка.</summary>
        public Vector3 FrontPoint { get { return Position + new Vector3(State.Place.Facing.x, 0f, State.Place.Facing.z) * 0.35f + Vector3.up * 0.8f; } }

        public Vector3 HalfSize
        {
            get
            {
                // Размер для касания чуть больше самой полки.
                bool turned = Mathf.Abs(State.Place.Facing.x) > 0.5f;
                float w = ShelfPlace.Width * 0.5f + 0.08f, d = ShelfPlace.Depth * 0.5f + 0.12f;
                return new Vector3(turned ? d : w, (State.Built ? Height : 0.9f) * 0.5f, turned ? w : d);
            }
        }

        private int VisibleItems
        {
            get { return State.Stock <= 0 ? 0 : Mathf.Clamp(Mathf.CeilToInt(State.Stock * ProductCluster.Slots / (float)Mathf.Max(ProductCluster.Slots, State.Capacity)), 1, ProductCluster.Slots); }
        }

        public void Refresh(bool animate)
        {
            bool garage = _junk != null && _game.Building.ShopLevel < 3;
            string model = State.Built ? Look() : !Visible ? null : CanBuild || !garage ? "build_spot" : _junk;
            if (model != _prop.Name)
            {
                bool shadow = model != "build_spot";
                if (animate && model != null) _prop.Swap(model, State.Built ? 1.1f : 0.8f, shadow);
                else _prop.Show(model, shadow);
            }
            if (!State.Built)
            {
                _goods.SetProduct(null);
                _attached = null;
                if (model == "build_spot")
                {
                    // Место, которое откроется позже, едва светится.
                    _prop.Model.SetFloat(MeshKind.Lit, Materials.Emission, CanBuild ? 1f : 0.15f);
                    _prop.Model.SetFloat(MeshKind.Glow, Materials.Emission, CanBuild ? 1f : 0.15f);
                }
                return;
            }
            if (_attached != model)
            {
                _attached = model;
                _goods.Attach(_prop.Model);
            }
            _goods.SetProduct(State.Product != null ? State.Product.Def.id : null);
            if (_goods.Count != VisibleItems) _goods.SetCount(VisibleItems, animate);
        }

        /// <summary>Модель полки: ступень улучшения или купленное оформление.</summary>
        private string Look()
        {
            CosmeticDefinition look = _game.Cosmetics.Selected(CosmeticKind.Furniture);
            string special = "shelf_look_" + look.id;
            return !_game.Cosmetics.IsStandard(CosmeticKind.Furniture) && ModelLibrary.Exists(special) ? special : "shelf_" + State.VisualTier;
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

        /// <summary>Сотрудник принёс товар пешком: без полёта коробки.</summary>
        public void PlayStocked()
        {
            _goods.SetCount(VisibleItems, true);
            FxSystem.Dust(FrontPoint, 3, 0.2f);
            AudioManager.PlayRare("restock", 0.5f, 0.35f);
            Bump();
        }

        /// <summary>Великан или чёрная дыра забрали товар: место, откуда он исчез.</summary>
        public Vector3 GoodsPoint { get { return _goods.LastItem; } }

        public void Bump()
        {
            if (_prop.Model == null) return;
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
            _pulse += dt;
            if (_float > 0f || _floatWant > 0f)
            {
                _float = Mathf.MoveTowards(_float, _floatWant, dt * 0.8f);
                _goods.Float(_float, _pulse);
            }
            if (State.Built || !CanBuild) return;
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
