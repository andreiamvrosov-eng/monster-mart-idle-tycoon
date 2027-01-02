using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Гигантский покупатель. Земля дрожит, крыша раскрывается, великан заглядывает внутрь, огромной рукой
    /// берёт товары с полок и высыпает на кассу гору монет.
    /// </summary>
    public sealed class GiantView
    {
        private const float Size = 5.6f, HandSize = 1.2f;

        private readonly GameSimulation _game;
        private readonly Transform _root;
        private CharacterRig _rig;
        private ModelInstance _hand, _arm;
        private GameObject _roofLeft, _roofRight;
        private GiantVisit _visit;
        private Vector3 _hold, _far, _handAt, _handFrom;
        private GiantPhase _phase;
        private float _roofIn, _open, _grip, _step, _time, _coins, _sink;
        private int _grab;

        public ShopPlan Plan;

        /// <summary>Тяжёлый шаг великана: камера вздрагивает.</summary>
        public System.Action<float> Stomped;

        public GiantView(GameSimulation game, Transform root)
        {
            _game = game;
            _root = new GameObject("Giant").transform;
            _root.SetParent(root, false);
        }

        public bool Active { get { return _rig != null; } }

        /// <summary>Что должно попасть в кадр: великан в полный рост и зал. От огромного зала хватает середины.</summary>
        public Vector3[] View
        {
            get
            {
                float k = Mathf.Min(1f, 21f / (Plan.Width + Plan.Depth)), x = Plan.Width * 0.5f, z = Plan.Depth * 0.5f;
                Vector3 side = new Vector3(0.7f, 0f, -0.7f) * 2.9f;
                return new[]
                {
                    new Vector3(x - x * k, 0f, z - z * k), new Vector3(x + x * k, 0f, z - z * k), new Vector3(x - x * k, 1f, z + z * k),
                    _hold + Vector3.up * (1.22f * Size), _hold + Vector3.up * Size + side, _hold + Vector3.up * Size - side
                };
            }
        }

        /// <summary>Крыша закрыта: зала не видно, подписи над полками сейчас лишние.</summary>
        public bool RoofClosed { get { return _rig != null && _roofIn > 0.25f && _open < 0.4f; } }
        public Vector3 Head { get { return _rig != null ? _rig.Top : Vector3.up * 6f; } }

        private void Begin(GiantVisit visit)
        {
            _visit = visit;
            string model = CharacterModels.Of(visit.Guest);
            _rig = new CharacterRig(model, _root);
            _rig.Transform.localScale = Vector3.one * Size;
            _hold = new Vector3(Plan.Right + 2.1f, -0.1f, Plan.Back + 4.1f);
            _far = _hold + new Vector3(8.5f, 0f, 8.5f);
            _rig.Transform.position = _far;
            _rig.FaceDirection(-1f, -1f, true);
            string color = ColorUtility.ToHtmlStringRGB(_rig.Model.Asset.HandColor(UiTheme.Parse(visit.Guest.color)));
            _hand = ModelLibrary.Spawn("giant_hand@" + color + "@" + color, _root);
            _arm = ModelLibrary.Spawn("giant_arm@" + color + "@" + color, _root);
            _handAt = Rest;
            _roofLeft = Roof(true);
            _roofRight = Roof(false);
            _roofIn = _open = _grip = _time = 0f;
            _grab = -1;
            _phase = GiantPhase.Arrive;
        }

        private void End()
        {
            _visit = null;
            if (_rig == null) return;
            Object.Destroy(_rig.Model.Root);
            Object.Destroy(_hand.Root);
            Object.Destroy(_arm.Root);
            Object.Destroy(_roofLeft);
            Object.Destroy(_roofRight);
            _rig = null;
        }

        private Vector3 Shoulder { get { return _rig.Transform.position + new Vector3(-0.6f, 0.78f * Size, -0.9f); } }
        private Vector3 Rest { get { return _rig.Transform.position + new Vector3(-1.9f, 0.62f * Size, -1.2f); } }

        /// <summary>Половина крыши: крепится у края и раскрывается, как створка.</summary>
        private GameObject Roof(bool left)
        {
            var kit = new MeshKit();
            float w = Plan.Width * 0.5f, d = Plan.Depth, side = left ? 1f : -1f;
            Color tile = UiTheme.Hex(0x6D45E0), dark = UiTheme.Hex(0x4B2FA8), rim = UiTheme.Hex(0xFFD447);
            kit.Paint(dark, 0.3f);
            kit.Box(new Vector3(side * w * 0.5f, 0f, d * 0.5f), new Vector3(w, 0.12f, d), 0.03f, 1f);
            int rows = Mathf.RoundToInt(d / 0.8f), columns = Mathf.RoundToInt(w / 0.8f);
            for (int i = 0; i < rows; i++)
                for (int k = 0; k < columns; k++)
                {
                    kit.Paint((i + k) % 2 == 0 ? tile : Color.Lerp(tile, dark, 0.35f), 0.45f);
                    kit.Box(new Vector3(side * (k + 0.5f) * w / columns, 0.09f, (i + 0.5f) * d / rows), new Vector3(w / columns - 0.05f, 0.08f, d / rows - 0.05f), 0.03f);
                }
            kit.Paint(rim, 0.8f, 0.05f);
            kit.Box(new Vector3(side * (w - 0.05f), 0.05f, d * 0.5f), new Vector3(0.10f, 0.22f, d + 0.06f), 0.03f, 1f);
            GameObject roof = kit.Spawn(left ? "RoofLeft" : "RoofRight", _root, MeshKind.Lit);
            roof.transform.position = new Vector3(left ? 0f : Plan.Width, RoomBuilder.WallHeight + 0.16f, 0f);
            roof.transform.localScale = new Vector3(0.001f, 1f, 1f);
            return roof;
        }

        public void Tick(float dt, GroundMarks marks)
        {
            GiantVisit visit = _game.Events.Giant;
            if (visit == null)
            {
                if (_rig != null) End();
                return;
            }
            if (visit != _visit)
            {
                End();
                Begin(visit);
            }
            _time += dt;
            if (visit.Phase != _phase)
            {
                _phase = visit.Phase;
                _handFrom = _handAt;
            }
            if (visit.Phase == GiantPhase.Take && visit.Grab != _grab)
            {
                _grab = visit.Grab;
                _handFrom = _handAt;
            }
            float k = visit.Phase01;
            switch (visit.Phase)
            {
                case GiantPhase.Arrive: Arrive(k, dt); break;
                case GiantPhase.Look: Look(k); break;
                case GiantPhase.Take: Take(visit, k); break;
                case GiantPhase.Pay: Pay(k, dt); break;
                case GiantPhase.Leave: Leave(k, dt); break;
            }
            _rig.Transform.position += Vector3.down * _sink;
            _rig.Tick(dt);
            _roofLeft.transform.localScale = _roofRight.transform.localScale = new Vector3(Mathf.Max(0.001f, _roofIn), 1f, 1f);
            _roofLeft.transform.localRotation = Quaternion.Euler(0f, 0f, 112f * _open);
            _roofRight.transform.localRotation = Quaternion.Euler(0f, 0f, -112f * _open);
            bool roof = _roofIn > 0.01f;
            _roofLeft.SetActive(roof);
            _roofRight.SetActive(roof);
            PlaceHand();
            marks.Shadow(_rig.Transform.position, 2.6f, 0f);
        }

        private void Steps(float dt, float strength)
        {
            _step -= dt;
            if (_step > 0f) return;
            _step = 0.62f;
            AudioManager.Play("giant_step", 0.5f + 0.5f * strength);
            if (Stomped != null) Stomped(0.10f * strength);
            FxSystem.Dust(_rig.Transform.position + Vector3.up * 0.2f, 9, 1.4f);
            Haptics.Medium();
        }

        private void Arrive(float k, float dt)
        {
            // Сначала над залом смыкается крыша, потом слышны шаги, и крыша распахивается.
            // В первую встречу он просто подходит и заглядывает через стену: магазин работает как обычно.
            bool peek = _visit.Teaser;
            _roofIn = peek ? 0f : Mathf.Clamp01(k / 0.22f);
            float walk = Mathf.Clamp01((k - 0.10f) / 0.60f);
            _rig.Transform.position = Vector3.Lerp(_far, _hold, walk);
            _rig.Speed = walk > 0f && walk < 1f ? 1.4f : 0f;
            if (_rig.Speed > 0f) Steps(dt, 0.4f + 0.6f * walk);
            else if (walk <= 0f) _step = 0f;
            float open = peek ? 0f : Mathf.Clamp01((k - 0.72f) / 0.28f);
            if (open > 0f && _open <= 0f)
            {
                AudioManager.Play("roof");
                if (Stomped != null) Stomped(0.16f);
                FxSystem.Dust(new Vector3(Plan.Width * 0.5f, 3.2f, Plan.Depth * 0.5f), 26, 2.6f);
            }
            _open = Tween.Evaluate(Ease.OutBounce, open);
            _rig.Pose = Pose.Idle;
            _handAt = Rest;
            _grip = 0f;
        }

        private void Look(float k)
        {
            bool peek = _visit.Teaser;
            _open = peek ? 0f : 1f;
            _roofIn = _open;
            _rig.Speed = 0f;
            _rig.Transform.position = _hold;
            _rig.Pose = peek ? (k > 0.45f ? Pose.Wave : Pose.Idle) : k > 0.7f ? Pose.Cheer : Pose.Idle;
            _rig.Look = new Vector2(Mathf.Sin(k * 9f) * 26f, -24f);
            _rig.SetFace(FaceFrame.RobotHappy, 0.4f);
            _handAt = Rest;
        }

        private void Take(GiantVisit visit, float k)
        {
            _rig.Transform.position = _hold;
            _rig.Look = new Vector2(0f, -26f);
            _rig.Pose = Pose.Idle;
            Vector3 shelf = visit.Target != null ? WorldMath.At(visit.Target.Place.Center, _game.Building.Layout.HeightAt(visit.Target.Place.Center)) : new Vector3(Plan.Width * 0.5f, 0f, Plan.Depth * 0.5f);
            Vector3 above = shelf + new Vector3(0.2f, 3.6f, 0.2f), at = shelf + new Vector3(0.1f, 1.75f, 0.1f);
            if (k < 0.32f) _handAt = Vector3.Lerp(_handFrom, above, Smooth(k / 0.32f));
            else if (k < 0.48f) _handAt = Vector3.Lerp(above, at, Smooth((k - 0.32f) / 0.16f));
            else if (k < 0.56f) _handAt = at + new Vector3(Mathf.Sin(_time * 40f), 0f, Mathf.Cos(_time * 37f)) * 0.03f;
            else _handAt = Vector3.Lerp(at, Rest + Vector3.up * 1.2f, Smooth((k - 0.56f) / 0.44f));
            _grip = Mathf.MoveTowards(_grip, k > 0.44f ? 1f : 0f, Time.deltaTime * 5f);
        }

        private void Pay(float k, float dt)
        {
            _rig.Transform.position = _hold;
            _rig.Pose = k > 0.75f ? Pose.Cheer : Pose.Idle;
            _rig.Look = new Vector2(0f, -20f);
            CheckoutStation station = _game.Checkouts.All[0];
            Vector3 at = WorldMath.At(station.Place.Center) + new Vector3(0.2f, 3.7f, 0.5f);
            _handAt = k < 0.3f ? Vector3.Lerp(_handFrom, at, Smooth(k / 0.3f)) : k < 0.8f ? at + Vector3.up * (Mathf.Sin(_time * 13f) * 0.10f) : Vector3.Lerp(at, Rest, Smooth((k - 0.8f) / 0.2f));
            _grip = Mathf.MoveTowards(_grip, k > 0.3f ? 0.15f : 1f, dt * 4f);
            _coins -= dt;
            if (k < 0.3f || k > 0.8f || _coins > 0f) return;
            _coins = 0.07f;
            FxSystem.CoinRain(_handAt + new Vector3(Random.Range(-0.7f, 0.7f), -0.4f, Random.Range(-0.7f, 0.7f)));
            FxSystem.CoinRain(_handAt + new Vector3(Random.Range(-0.7f, 0.7f), -0.4f, Random.Range(-0.7f, 0.7f)));
            AudioManager.PlayRare("coin", 0.05f, 0.5f);
        }

        private void Leave(float k, float dt)
        {
            _open = 1f - Tween.Evaluate(Ease.InOut, Mathf.Clamp01(k / 0.35f));
            _roofIn = _visit.Teaser ? 0f : 1f - Mathf.Clamp01((k - 0.5f) / 0.3f);
            float walk = Mathf.Clamp01((k - 0.15f) / 0.85f);
            _rig.Transform.position = Vector3.Lerp(_hold, _far, walk);
            _rig.Speed = 1.4f;
            _rig.Look = Vector2.zero;
            _rig.Pose = k < 0.3f ? Pose.Wave : Pose.Idle;
            if (k > 0.2f) _rig.FaceDirection(1f, 1f);
            Steps(dt, 1f - walk);
            _handAt = Vector3.Lerp(_handFrom, Rest, Smooth(Mathf.Clamp01(k * 4f)));
        }

        private static float Smooth(float k)
        {
            k = Mathf.Clamp01(k);
            return k * k * (3f - 2f * k);
        }

        private void PlaceHand()
        {
            bool show = _phase == GiantPhase.Take || _phase == GiantPhase.Pay;
            _hand.Root.SetActive(show);
            _arm.Root.SetActive(show);
            if (!show) return;
            Vector3 from = Shoulder, wrist = _handAt + new Vector3(0.35f, 0.55f, 0.35f), along = wrist - from;
            float length = along.magnitude;
            _hand.Transform.position = _handAt;
            _hand.Transform.rotation = Quaternion.Euler(0f, 225f, 0f) * Quaternion.Euler(18f, 0f, 0f);
            _hand.Transform.localScale = Vector3.one * HandSize;
            for (int i = 0; i < 5; i++)
            {
                Transform f = _hand.Bone("f" + i);
                if (f != null) f.localRotation = Quaternion.Euler((i == 4 ? -1f : 1f) * Mathf.Lerp(-16f, 46f, _grip), 0f, 0f);
            }
            _arm.Transform.position = from;
            _arm.Transform.rotation = length > 0.01f ? Quaternion.LookRotation(along) : Quaternion.identity;
            _arm.Transform.localScale = new Vector3(1f, 1f, length);
        }
    }
}
