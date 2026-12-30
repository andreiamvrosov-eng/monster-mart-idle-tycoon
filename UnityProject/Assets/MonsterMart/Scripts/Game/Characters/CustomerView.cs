using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Покупатель на сцене: следует за логикой, показывает настроение, носит корзину.</summary>
    public sealed class CustomerView
    {
        private const int MaxShown = 3;

        private readonly ObjectPoolManager _pool;
        private readonly Transform _root;
        private readonly ModelInstance[] _goods = new ModelInstance[MaxShown];

        private CharacterRig _rig;
        private ModelInstance _basket;
        private Vector3 _position, _lastPosition;
        private float _speed, _angry, _joy, _basketSwing, _appear, _footstep;
        private int _shownGoods;
        private bool _basketOnHead;

        public CustomerAI AI { get; private set; }
        public CharacterRig Rig { get { return _rig; } }
        public Vector3 Position { get { return _position; } }
        public Vector3 Head { get { return _rig.Top; } }

        public CustomerView(ObjectPoolManager pool, Transform root)
        {
            _pool = pool;
            _root = root;
        }

        public void Bind(CustomerAI ai)
        {
            AI = ai;
            _rig = _pool.TakeCharacter(ai.Def.id, _root);
            _basketOnHead = ai.Def.id == "slime";
            _position = _lastPosition = WorldMath.At(ai.Position);
            _rig.Transform.localPosition = _position;
            _rig.FaceDirection(ai.Facing.x, ai.Facing.z, true);
            _speed = _angry = _joy = _basketSwing = _appear = 0f;
            _shownGoods = 0;
        }

        public void Release()
        {
            ClearBasket();
            _pool.Return(_rig);
            _rig = null;
            AI = null;
        }

        /// <summary>Точка, куда прилетает взятый товар.</summary>
        public Transform BasketTarget { get { return _basket != null ? _basket.Transform : _rig.Transform; } }

        public void ShowBasket()
        {
            if (_basket != null) return;
            _basket = _pool.TakeModel("basket", _root);
            Transform t = _basket.Transform;
            Tween.Run(t, 1, 0.25f, Ease.OutBack, k => t.localScale = Vector3.one * (0.4f + 0.6f * k));
            _rig.Holding = !_basketOnHead;
            PlaceBasket(0f);
        }

        /// <summary>Показать в корзине последний взятый товар.</summary>
        public void AddGoods(string product)
        {
            if (_basket == null || _shownGoods >= MaxShown) return;
            ModelInstance item = _pool.TakeModel("shelf_product_" + product, _basket.Transform);
            int i = _shownGoods++;
            _goods[i] = item;
            item.Transform.localPosition = new Vector3((i - 1) * 0.075f, 0.035f + (i == 1 ? 0.02f : 0f), i == 1 ? 0.03f : -0.02f);
            item.Transform.localRotation = Quaternion.Euler(0f, i * 40f, (i - 1) * -9f);
            Transform t = item.Transform;
            Tween.Run(t, 1, 0.22f, Ease.OutBack, k => t.localScale = Vector3.one * (0.62f * k));
        }

        private void ClearBasket()
        {
            for (int i = 0; i < _shownGoods; i++)
            {
                Tween.Kill(_goods[i].Transform, 1);
                _pool.Return(_goods[i]);
                _goods[i] = null;
            }
            _shownGoods = 0;
            if (_basket == null) return;
            Tween.Kill(_basket.Transform, 1);
            _pool.Return(_basket);
            _basket = null;
            if (_rig != null) _rig.Holding = false;
        }

        public void React(CustomerReaction reaction)
        {
            Vector3 at = Head + Vector3.up * 0.18f;
            string voice = "voice_" + AI.Def.id;
            switch (reaction)
            {
                case CustomerReaction.FoundFavorite:
                    FxSystem.Emote(at, FxSprite.Heart, 3);
                    _rig.Bump(3.4f);
                    AudioManager.PlayRare(voice, 0.25f, 0.55f);
                    Face(FaceFrame.RobotHappy, 1.2f);
                    break;
                case CustomerReaction.Happy:
                    FxSystem.Emote(at, FxSprite.Smile);
                    _joy = 1f;
                    Face(FaceFrame.RobotHappy, 1.6f);
                    AudioManager.PlayRare(voice, 0.4f, 0.5f);
                    break;
                case CustomerReaction.TooExpensive:
                    FxSystem.Emote(at, FxSprite.Alert);
                    _angry = 1f;
                    Face(FaceFrame.RobotAngry, 1f);
                    break;
                case CustomerReaction.EmptyShelf:
                case CustomerReaction.NothingToBuy:
                    FxSystem.Emote(at, FxSprite.Question);
                    break;
                case CustomerReaction.LongQueue:
                    FxSystem.Emote(at, FxSprite.Clock);
                    _angry = 0.8f;
                    break;
                case CustomerReaction.Angry:
                    FxSystem.Emote(at, FxSprite.Sad);
                    _angry = 2.2f;
                    Face(FaceFrame.RobotAngry, 2.4f);
                    AudioManager.PlayRare("angry", 0.6f, 0.5f);
                    break;
            }
        }

        private void Face(FaceFrame frame, float seconds)
        {
            if (AI.Def.id == "robot") _rig.SetFace(frame, seconds);
        }

        /// <summary>Игрок коснулся покупателя.</summary>
        public void Poke()
        {
            _rig.Bump(3.2f);
            Face(FaceFrame.RobotHappy, 1f);
            AudioManager.PlayRare("voice_" + AI.Def.id, 0.2f, 0.6f);
        }

        public void Tick(float dt, GroundMarks marks)
        {
            Vector3 target = WorldMath.At(AI.Position + AI.Avoidance);
            _position = Vector3.Lerp(_position, target, 1f - Mathf.Exp(-dt * 16f));
            float moved = dt > 0f ? (_position - _lastPosition).magnitude / dt : 0f;
            _lastPosition = _position;
            _speed = Mathf.Lerp(_speed, AI.IsMoving ? Mathf.Max(moved, 0.3f) : moved < 0.12f ? 0f : moved, 1f - Mathf.Exp(-dt * 12f));
            _rig.Transform.localPosition = _position;
            _rig.Speed = _speed < 0.08f ? 0f : _speed;
            _rig.FaceDirection(AI.Facing.x, AI.Facing.z);

            _appear = Mathf.Min(1f, _appear + dt * 3f);
            float gone = AI.State == CustomerState.Leaving ? Mathf.Clamp01((8f - Mathf.Abs(AI.Position.z - 2.6f)) * 1.2f) : 1f;
            _rig.Transform.localScale = Vector3.one * Mathf.Max(0.02f, Mathf.Min(_appear, gone));

            _angry = Mathf.Max(0f, _angry - dt);
            _joy = Mathf.Max(0f, _joy - dt);
            float patience = AI.Patience01;
            _rig.Squint = AI.State == CustomerState.InQueue && patience < 0.5f ? 0.35f : 0f;
            _rig.Pose = PoseNow(patience);
            _rig.Look = AI.State == CustomerState.Browsing ? new Vector2(0f, 8f) : Vector2.zero;
            _rig.Tick(dt);

            if (_basket != null && AI.WasServed) ClearBasket();
            if (_basket != null) PlaceBasket(dt);
            if (_rig.Speed > 0.4f)
            {
                _footstep -= dt * _rig.Speed;
                if (_footstep <= 0f)
                {
                    _footstep = 0.75f;
                    if (_position.x > 0f) AudioManager.PlayRare("step", 0.13f, 0.12f);
                }
            }
            float height = _rig.Kind == "little_ghost" ? 0.25f : 0f;
            marks.Shadow(_position, _rig.Kind == "slime" ? 0.50f : 0.42f, height);
        }

        private Pose PoseNow(float patience)
        {
            if (AI.State == CustomerState.Celebrating) return AI.Stars >= 4 ? Pose.Cheer : Pose.Idle;
            if (_angry > 0f && _rig.Speed < 0.1f) return Pose.Angry;
            if (_joy > 0f && _rig.Speed < 0.1f) return Pose.Cheer;
            if (AI.State == CustomerState.Browsing) return Pose.Browse;
            if (AI.State == CustomerState.InQueue && patience < 0.3f) return Pose.Angry;
            return Pose.Idle;
        }

        private void PlaceBasket(float dt)
        {
            Vector3 hold = _rig.Model.Socket("hold");
            _basketSwing = Mathf.Lerp(_basketSwing, Mathf.Sin(Time.time * 7f) * Mathf.Min(1f, _rig.Speed) * 7f, 1f - Mathf.Exp(-dt * 10f));
            Quaternion facing = _rig.Transform.rotation;
            _basket.Transform.rotation = facing * Quaternion.Euler(_basketSwing, 90f, 0f);
            _basket.Transform.position = hold - Vector3.up * (_basketOnHead ? 0.02f : 0.21f);
        }
    }
}
