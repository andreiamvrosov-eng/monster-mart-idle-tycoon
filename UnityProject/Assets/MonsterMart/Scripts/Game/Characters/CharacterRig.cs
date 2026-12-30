using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    public enum Pose { Idle, Browse, Carry, Cheer, Angry, Work, Wave, Sleep }

    /// <summary>
    /// Процедурная анимация персонажа: походка, дыхание, моргание, жесты. Каждый вид движется по-своему —
    /// зомби шаркает, скелет частит, слизень прыгает, призрак плывёт, робот катится.
    /// </summary>
    public sealed class CharacterRig
    {
        private enum Gait { Shuffle, Brisk, Hop, Float, Roll, Tentacles, Hover }

        public readonly ModelInstance Model;
        public readonly string Kind;
        public Pose Pose = Pose.Idle;
        /// <summary>Скорость движения, м/с. 0 — стоит.</summary>
        public float Speed;
        /// <summary>Куда смотрит голова относительно тела: x — вбок, y — вверх, градусы.</summary>
        public Vector2 Look;
        /// <summary>0..1: насколько прикрыты глаза (усталость, недовольство).</summary>
        public float Squint;
        public bool Holding;

        private readonly Gait _gait;
        private readonly Transform _hips, _body, _head, _armR, _armL, _handR, _handL, _legR, _legL, _jaw, _hat, _scarf, _tip, _cap, _capEnd, _antenna, _wheel, _brain, _crown, _lidR, _lidL, _pupilR, _pupilL, _earR, _earL, _jet;
        private readonly Transform[] _tentacles;
        private readonly Vector3 _hipsRest, _bodyRest;
        private readonly bool _hasScreen;
        private readonly float _seed;

        private float _time, _phase, _walk, _blinkAt, _blink, _yaw, _targetYaw;
        private float _armRx, _armRz, _armLx, _armLz, _handX, _bodyX, _bodyZ, _headX, _headY, _headZ, _hop, _lid;
        private Spring _jolt;
        private FaceFrame _face, _faceShown = (FaceFrame)(-1);
        private float _faceHold;

        public CharacterRig(string kind, Transform parent)
        {
            Kind = kind;
            Model = ModelLibrary.Spawn(kind, parent);
            _hips = Model.Bone("hips");
            _body = Model.Bone("body");
            _head = Model.Bone("head");
            _armR = Model.Bone("armR"); _armL = Model.Bone("armL");
            _handR = Model.Bone("handR"); _handL = Model.Bone("handL");
            _legR = Model.Bone("legR"); _legL = Model.Bone("legL");
            _jaw = Model.Bone("jaw"); _hat = Model.Bone("hat"); _scarf = Model.Bone("scarf");
            _tip = Model.Bone("tip"); _cap = Model.Bone("cap"); _capEnd = Model.Bone("capEnd");
            _antenna = Model.Bone("antenna"); _wheel = Model.Bone("wheel");
            _brain = Model.Bone("brain"); _crown = Model.Bone("crown");
            _lidR = Model.Bone("lidR"); _lidL = Model.Bone("lidL");
            _pupilR = Model.Bone("pupilR"); _pupilL = Model.Bone("pupilL");
            _earR = Model.Bone("earR"); _earL = Model.Bone("earL"); _jet = Model.Bone("jet");
            _hipsRest = Model.RestPosition("hips");
            _bodyRest = Model.RestPosition("body");
            if (Model.Bone("leg0") != null)
            {
                _tentacles = new Transform[5];
                for (int i = 0; i < 5; i++) _tentacles[i] = Model.Bone("leg" + i);
            }
            _hasScreen = Model.RendererOf(MeshKind.Screen) != null;
            switch (kind)
            {
                case "zombie": _gait = Gait.Shuffle; break;
                case "slime": _gait = Gait.Hop; break;
                case "little_ghost": _gait = Gait.Float; break;
                case "robot": _gait = Gait.Roll; break;
                case "octavia": _gait = Gait.Tentacles; break;
                case "byte": _gait = Gait.Hover; break;
                default: _gait = Gait.Brisk; break;
            }
            _seed = Random.value * 10f;
            _time = _seed;
            _blinkAt = Random.Range(1f, 4f);
        }

        public Transform Transform { get { return Model.Transform; } }

        /// <summary>Высота макушки: туда ставятся подсказки.</summary>
        public Vector3 Top { get { return Model.Socket("top"); } }

        public void FaceDirection(float x, float z, bool instant = false)
        {
            if (x * x + z * z < 0.0001f) return;
            _targetYaw = Mathf.Atan2(x, z) * Mathf.Rad2Deg;
            if (instant) _yaw = _targetYaw;
        }

        /// <summary>Подпрыгнуть от толчка, касания или радости.</summary>
        public void Bump(float force) { _jolt.Speed += force; }

        /// <summary>Выражение экрана: лицо Байта или робота.</summary>
        public void SetFace(FaceFrame frame, float hold)
        {
            _face = frame;
            _faceHold = hold;
        }

        public void Reset()
        {
            Pose = Pose.Idle;
            Speed = 0f;
            Look = Vector2.zero;
            Squint = 0f;
            Holding = false;
            _walk = _hop = _faceHold = 0f;
            _jolt.Reset(0f);
            _face = Kind == "robot" ? FaceFrame.RobotNormal : FaceFrame.Normal;
        }

        private static float To(float value, float target, float k) { return value + (target - value) * k; }

        private static void Rot(Transform t, float x, float y, float z)
        {
            if (t != null) t.localRotation = Quaternion.Euler(x, y, z);
        }

        public void Tick(float dt)
        {
            _time += dt;
            _walk = To(_walk, Speed > 0.05f ? 1f : 0f, 1f - Mathf.Exp(-dt * 10f));
            float cadence = _gait == Gait.Shuffle ? 5.2f : _gait == Gait.Hop ? 5.6f : _gait == Gait.Brisk ? 5.0f : 5f;
            _phase += dt * Speed * cadence;
            float turn = Mathf.DeltaAngle(_yaw, _targetYaw);
            _yaw += turn * (1f - Mathf.Exp(-dt * 9f));
            Transform.localRotation = Quaternion.Euler(0f, _yaw, 0f);

            // Пружина для толчков и касаний.
            _jolt.Tick(0f, 190f, 13f, dt);
            float jolt = _jolt.Value;

            float t = _time, s = Mathf.Sin(_phase), c = Mathf.Cos(_phase), breath = Mathf.Sin(t * 1.9f);
            float armRx = -4f + breath * 2f, armLx = -4f - breath * 2f, armRz = 7f + breath, armLz = -7f - breath, handX = -8f;
            float bodyX = 0f, bodyZ = 0f, headX = 0f, headY = Look.x, headZ = Mathf.Sin(t * 0.7f) * 2f, hop = 0f, lid = Squint;
            headX -= Look.y;

            switch (Pose)
            {
                case Pose.Browse:
                {
                    // Рассматривает товар: голова ходит по полкам, рука тянется к выбранному.
                    float reach = Mathf.Clamp01(Mathf.Sin(t * 2.2f) * 1.6f + 0.2f);
                    armRx = -35f - 62f * reach;
                    handX = -10f - 12f * reach;
                    bodyX = 5f * reach;
                    headX = -4f + Mathf.Sin(t * 1.3f) * 9f;
                    headY = Mathf.Sin(t * 0.9f) * 14f;
                    headZ = Mathf.Sin(t * 0.8f) * 5f;
                    break;
                }
                case Pose.Cheer:
                    armRx = -168f + Mathf.Sin(t * 16f) * 10f;
                    armLx = -168f - Mathf.Sin(t * 16f) * 10f;
                    armRz = 16f;
                    armLz = -16f;
                    handX = -8f;
                    hop = Mathf.Abs(Mathf.Sin(t * 8.5f)) * 0.17f;
                    headX = -12f;
                    headZ = Mathf.Sin(t * 8.5f) * 7f;
                    lid = 0f;
                    break;
                case Pose.Angry:
                    armRx = 26f; armLx = 26f; armRz = 20f; armLz = -20f;
                    bodyX = 9f;
                    bodyZ = Mathf.Sin(t * 26f) * 2f;
                    headX = 9f;
                    headY = Mathf.Sin(t * 13f) * 9f;
                    lid = 0.42f;
                    break;
                case Pose.Work:
                {
                    // Сканирует: рука проносит товар над считывателем.
                    float sweep = Mathf.Sin(t * 7.5f);
                    armRx = -56f + sweep * 20f;
                    armRz = 6f + sweep * 14f;
                    armLx = -44f - sweep * 9f;
                    handX = -24f;
                    headX = 12f;
                    headY = sweep * 9f;
                    bodyZ = sweep * 2.4f;
                    break;
                }
                case Pose.Wave:
                    armRx = -160f;
                    armRz = 22f + Mathf.Sin(t * 13f) * 20f;
                    handX = 0f;
                    headZ = Mathf.Sin(t * 6f) * 6f;
                    headX = -6f;
                    break;
                case Pose.Sleep:
                    headX = 17f + Mathf.Sin(t * 1.3f) * 4f;
                    headZ = 6f;
                    bodyX = 5f;
                    lid = 1f;
                    armRx = armLx = -8f;
                    break;
            }
            if (Holding && Pose != Pose.Cheer && Pose != Pose.Wave && Pose != Pose.Browse)
            {
                armRx = -46f + s * 4f * _walk;
                handX = -34f;
                armRz = 3f;
            }

            float k = 1f - Mathf.Exp(-dt * 13f);
            _armRx = To(_armRx, armRx, k); _armRz = To(_armRz, armRz, k);
            _armLx = To(_armLx, armLx, k); _armLz = To(_armLz, armLz, k);
            _handX = To(_handX, handX, k);
            _bodyX = To(_bodyX, bodyX, k); _bodyZ = To(_bodyZ, bodyZ, k);
            _headX = To(_headX, headX, k); _headY = To(_headY, headY, k); _headZ = To(_headZ, headZ, k);
            _hop = To(_hop, hop, Pose == Pose.Cheer ? 1f : k);

            float swing = _walk * 26f, lift = 0f, roll = 0f, lean = 0f, squash = breath * 0.010f + jolt;
            float legR = 0f, legL = 0f, addR = 0f, addL = 0f;
            switch (_gait)
            {
                case Gait.Shuffle:
                    // Руки вперёд, шаркающая походка вразвалку.
                    legR = s * swing; legL = -s * swing;
                    lift = Mathf.Abs(c) * 0.022f * _walk;
                    roll = s * 5.5f * _walk;
                    lean = 5f * _walk;
                    addL = -52f * _walk + c * 7f * _walk;
                    if (!Holding) addR = -48f * _walk - c * 7f * _walk;
                    break;
                case Gait.Brisk:
                    legR = s * swing * 1.25f; legL = -s * swing * 1.25f;
                    lift = Mathf.Abs(c) * 0.035f * _walk;
                    roll = s * 2.5f * _walk;
                    lean = 4f * _walk;
                    addL = s * 30f * _walk;
                    if (!Holding) addR = -s * 30f * _walk;
                    break;
                case Gait.Hop:
                {
                    float jump = Mathf.Max(0f, Mathf.Sin(_phase));
                    lift = jump * 0.15f * _walk;
                    squash += (Mathf.Sin(_phase) * 0.13f - 0.02f) * _walk + Mathf.Sin(t * 2.6f) * 0.022f;
                    lean = 6f * _walk;
                    roll = Mathf.Sin(t * 1.4f) * 2f;
                    break;
                }
                case Gait.Float:
                    lift = 0.03f + Mathf.Sin(t * 2.3f) * 0.045f;
                    lean = 11f * _walk;
                    roll = Mathf.Sin(t * 1.7f) * 3f;
                    addR = Holding ? 0f : -18f + Mathf.Sin(t * 3.1f) * 16f;
                    addL = -18f - Mathf.Sin(t * 3.1f + 1f) * 16f;
                    break;
                case Gait.Roll:
                    if (_wheel != null) _wheel.localRotation *= Quaternion.Euler(Speed * dt * 440f, 0f, 0f);
                    lean = 7f * _walk + Mathf.Sin(t * 2.2f) * 1.6f;
                    roll = Mathf.Sin(t * 1.6f) * 1.6f;
                    lift = Mathf.Sin(_phase * 2f) * 0.008f * _walk;
                    break;
                case Gait.Tentacles:
                    lift = Mathf.Sin(t * 2.1f) * 0.014f;
                    roll = Mathf.Sin(t * 1.5f) * 2f;
                    for (int i = 0; i < _tentacles.Length; i++)
                    {
                        float w = t * 2.6f + i * 1.3f;
                        Rot(_tentacles[i], Mathf.Sin(w) * 8f, 0f, Mathf.Cos(w * 0.8f) * 8f);
                    }
                    break;
                case Gait.Hover:
                    lift = Mathf.Sin(t * 2.5f) * 0.045f;
                    lean = 14f * _walk;
                    roll = Mathf.Sin(t * 1.8f) * 4f;
                    if (_jet != null)
                    {
                        float f = 1f + Mathf.Sin(t * 31f) * 0.14f + _walk * 0.35f;
                        _jet.localScale = new Vector3(1f, f, 1f);
                    }
                    Rot(_earR, Mathf.Sin(t * 3f) * 9f, 0f, 0f);
                    Rot(_earL, -Mathf.Sin(t * 3f) * 9f, 0f, 0f);
                    break;
            }

            float height = lift + _hop + Mathf.Max(0f, jolt) * 0.25f;
            float tall = Mathf.Clamp(1f + squash, 0.72f, 1.35f), wide = 1f / Mathf.Sqrt(tall);
            Transform pelvis = _hips != null ? _hips : _body;
            pelvis.localPosition = (_hips != null ? _hipsRest : _bodyRest) + Vector3.up * height;
            _body.localScale = new Vector3(wide, tall, wide);
            Rot(_body, _bodyX + lean, 0f, _bodyZ + roll);
            Rot(_head, _headX - lean * 0.6f, _headY, _headZ - roll * 0.6f);
            Rot(_legR, legR, 0f, 0f);
            Rot(_legL, legL, 0f, 0f);
            Rot(_armR, _armRx + addR, 0f, _armRz);
            Rot(_armL, _armLx + addL, 0f, _armLz);
            Rot(_handR, _handX, 0f, 0f);
            Rot(_handL, Pose == Pose.Cheer ? -8f : -10f + addL * 0.15f, 0f, 0f);

            // Мелочи, из-за которых персонаж кажется живым.
            float sway = Mathf.Sin(t * 3.3f + _seed), drag = s * 9f * _walk;
            if (_hat != null) { Rot(_hat, sway * 2f, 0f, drag * 0.6f); _hat.localPosition = Model.RestPosition("hat") + Vector3.up * (Mathf.Abs(s) * 0.018f * _walk + _hop * 0.35f + Mathf.Max(0f, jolt) * 0.3f); }
            Rot(_scarf, sway * 5f + 14f * _walk, 0f, drag);
            if (_brain != null) { float j = 1f + Mathf.Sin(t * 5f) * 0.018f + jolt * 0.6f; _brain.localScale = new Vector3(1f, j, 1f); Rot(_brain, 0f, 0f, drag * 0.35f); }
            Rot(_tip, -lean * 0.8f + sway * 7f, 0f, -roll * 2f + Mathf.Cos(t * 2.7f) * 7f);
            Rot(_cap, sway * 3f, 0f, Mathf.Cos(t * 1.9f) * 3f);
            Rot(_capEnd, 0f, 0f, sway * 15f);
            Rot(_antenna, sway * 7f + 10f * _walk, 0f, Mathf.Cos(t * 4.1f) * 6f + jolt * 60f);
            Rot(_crown, sway * 2f, 0f, Mathf.Cos(t * 2.1f) * 3f);
            float chat = Pose == Pose.Cheer || _faceHold > 0f ? Mathf.Abs(Mathf.Sin(t * 14f)) * 13f : Mathf.Max(0f, Mathf.Sin(t * 0.9f + _seed) - 0.93f) * 90f;
            Rot(_jaw, chat, 0f, 0f);

            TickEyes(dt, lid);
        }

        private void TickEyes(float dt, float lid)
        {
            _blinkAt -= dt;
            if (_blinkAt <= 0f) { _blink = 0.17f; _blinkAt = Random.Range(1.6f, 4.8f); }
            _blink = Mathf.Max(0f, _blink - dt);
            float close = _blink > 0f ? Mathf.Sin(_blink / 0.17f * Mathf.PI) : 0f;
            _lid = To(_lid, lid, 1f - Mathf.Exp(-dt * 14f));
            float angle = Mathf.Max(close, _lid) * 74f;
            Rot(_lidR, angle, 0f, 0f);
            Rot(_lidL, angle, 0f, 0f);
            float px = Mathf.Clamp(Look.x * 0.35f + Mathf.Sin(_time * 0.6f + _seed) * 6f, -15f, 15f), py = Mathf.Clamp(-Look.y * 0.35f, -10f, 10f);
            Rot(_pupilR, py, px, 0f);
            Rot(_pupilL, py, px, 0f);
            if (!_hasScreen) return;
            bool robot = Kind == "robot";
            _faceHold -= dt;
            FaceFrame normal = robot ? FaceFrame.RobotNormal : FaceFrame.Normal, blink = robot ? FaceFrame.RobotBlink : FaceFrame.Blink;
            FaceFrame show = _faceHold > 0f ? _face : normal;
            if (show == normal && !robot)
            {
                float glance = Mathf.Sin(_time * 0.6f + _seed);
                if (glance > 0.8f) show = FaceFrame.LookRight; else if (glance < -0.8f) show = FaceFrame.LookLeft;
            }
            bool open = show == normal || show == FaceFrame.LookLeft || show == FaceFrame.LookRight || show == FaceFrame.Talk || show == FaceFrame.Surprised;
            if (_blink > 0f && open) show = blink;
            if (show == _faceShown) return;
            _faceShown = show;
            PixelFace.Show(Model, show);
        }
    }
}
