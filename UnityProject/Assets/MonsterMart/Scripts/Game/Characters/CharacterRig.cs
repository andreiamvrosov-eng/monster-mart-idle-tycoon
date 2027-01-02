using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    public enum Pose { Idle, Browse, Carry, Cheer, Angry, Work, Wave, Sleep, Sweep, Fix, Think, Tada }
    /// <summary>
    /// Процедурная анимация персонажа: походка, дыхание, моргание, жесты. Каждый вид движется по-своему —
    /// зомби шаркает, скелет частит, слизень прыгает, призрак плывёт, робот катится, голем топает, паук перебирает лапами.
    /// </summary>
    public sealed class CharacterRig
    {
        private enum Gait { Shuffle, Brisk, Hop, Float, Roll, Tentacles, Hover, Waddle, Stomp, Crawl, Flap, HandStand }
        /// <summary>Общий снимок: все, кто в кадре, бросают дела, поворачиваются к камере и позируют.</summary>
        public static bool Posing;
        private const float ToCamera = 225f;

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
        /// <summary>0..1: инструмент в руках (швабра, ключ, колба) достаётся только на время работы.</summary>
        public float Tool;
        /// <summary>Сбой: персонаж дрожит и «рассыпается».</summary>
        public float Glitch;
        private readonly Gait _gait;
        private readonly Transform _hips, _body, _head, _armR, _armL, _handR, _handL, _legR, _legL, _jaw, _hat, _scarf, _tip, _cap, _capEnd, _antenna, _wheel, _brain, _crown, _lidR, _lidL, _pupilR, _pupilL, _earR, _earL, _jet, _wingR, _wingL, _tail, _tail2, _cape, _orbit, _spin, _flame, _toolBone;
        private readonly Transform[] _tentacles, _legs;
        private readonly Vector3 _hipsRest, _bodyRest;
        private readonly bool _hasScreen;
        private readonly float _seed;

        private float _time, _phase, _walk, _blinkAt, _blink, _yaw, _targetYaw;
        private float _armRx, _armRz, _armLx, _armLz, _handX, _handLx, _bodyX, _bodyZ, _headX, _headY, _headZ, _hop, _lid;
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
            _wingR = Model.Bone("wingR"); _wingL = Model.Bone("wingL");
            _tail = Model.Bone("tail"); _tail2 = Model.Bone("tail2"); _cape = Model.Bone("cape");
            _orbit = Model.Bone("orbit"); _spin = Model.Bone("spin"); _flame = Model.Bone("flame"); _toolBone = Model.Bone("tool");
            _hipsRest = Model.RestPosition("hips");
            _bodyRest = Model.RestPosition("body");
            string look = kind;
            int variant = kind.IndexOfAny(ModelLibrary.Marks);
            if (variant > 0) look = kind.Substring(0, variant);
            Family = look;
            _gait = GaitOf(look);
            if (Model.Bone("leg0") != null)
            {
                int n = 0;
                while (Model.Bone("leg" + n) != null) n++;
                var legs = new Transform[n];
                for (int i = 0; i < n; i++) legs[i] = Model.Bone("leg" + i);
                if (_gait == Gait.Crawl) _legs = legs; else _tentacles = legs;
            }
            _hasScreen = Model.RendererOf(MeshKind.Screen) != null;
            _robotFace = _hasScreen && look != "byte";
            _leftHold = Model.Asset.SocketBone("hold") == "handL";
            _seed = Random.value * 10f;
            _time = _seed;
            _blinkAt = Random.Range(1f, 4f);
        }

        /// <summary>Модель без учёта перекраски.</summary>
        public readonly string Family;
        private readonly bool _robotFace;
        /// <summary>Корзина в левой руке: правая занята тростью, посохом или планшетом.</summary>
        private readonly bool _leftHold;
        private static Gait GaitOf(string look)
        {
            switch (look)
            {
                case "zombie":
                case "sand_monster": return Gait.Shuffle;
                case "slime":
                case "electric_slime":
                case "slime_king":
                case "magnet_monster":
                case "giant_register": return Gait.Hop;
                case "little_ghost":
                case "witch":
                case "vampire":
                case "fire_monster":
                case "portal_king":
                case "lightning_lord":
                case "planet_eater":
                case "infinity_guardian":
                case "dimension_lord":
                case "living_black_hole":
                case "reality_glitch":
                case "space_whale":
                case "intergalactic_emperor":
                case "dr_flask":
                case "phasik":
                case "madam_veil": return Gait.Float;
                case "robot":
                case "bip":
                case "unknown_404": return Gait.Roll;
                case "octavia": return Gait.Tentacles;
                case "byte": return Gait.Hover;
                case "mushroom_man":
                case "snowman":
                case "living_fridge":
                case "golden_monster":
                case "space_tourist":
                case "bobo":
                case "bubble": return Gait.Waddle;
                case "stone_monster":
                case "ice_monster":
                case "dragon":
                case "ancient_dragon":
                case "huge_robot":
                case "electric_titan":
                case "diamond_golem":
                case "crystal_titan": return Gait.Stomp;
                case "mech_spider": return Gait.Crawl;
                case "bat":
                case "zhuzha": return Gait.Flap;
                case "upside_down": return Gait.HandStand;
                default: return Gait.Brisk;
            }
        }

        public Transform Transform { get { return Model.Transform; } }

        /// <summary>Насколько персонаж парит над полом: для тени.</summary>
        public float Lift { get { return _gait == Gait.Flap ? 0.7f : _gait == Gait.Float ? 0.25f : 0f; } }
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
            Tool = Glitch = 0f;
            _walk = _hop = _faceHold = 0f;
            _jolt.Reset(0f);
            _face = _robotFace ? FaceFrame.RobotNormal : FaceFrame.Normal;
            Model.SetColor(MeshKind.Lit, Materials.Tint, Color.white);
            Model.SetColor(MeshKind.Lit, Materials.Add, Color.clear);
        }

        private static float To(float value, float target, float k) { return value + (target - value) * k; }

        private static void Rot(Transform t, float x, float y, float z)
        {
            if (t != null) t.localRotation = Quaternion.Euler(x, y, z);
        }

        public void Tick(float dt)
        {
            Pose pose = Pose;
            float speed = Speed, wanted = _targetYaw, squint = Squint;
            Vector2 look = Look;
            if (Posing)
            {
                // Кто с коробкой, тот её и показывает.
                if (pose != Pose.Carry) pose = Pose.Tada;
                wanted = ToCamera + (_seed - 5f) * 3.2f;
                speed = squint = 0f;
                look = new Vector2(0f, 14f);
            }
            _time += dt;
            _walk = To(_walk, speed > 0.05f ? 1f : 0f, 1f - Mathf.Exp(-dt * 10f));
            float cadence = _gait == Gait.Shuffle ? 5.2f : _gait == Gait.Hop ? 5.6f : _gait == Gait.Stomp ? 4.0f : _gait == Gait.Waddle ? 5.8f : 5f;
            _phase += dt * speed * cadence;
            float turn = Mathf.DeltaAngle(_yaw, wanted);
            _yaw += turn * (1f - Mathf.Exp(-dt * 9f));
            Transform.localRotation = Quaternion.Euler(0f, _yaw, 0f);

            // Пружина для толчков и касаний.
            _jolt.Tick(0f, 190f, 13f, dt);
            float jolt = _jolt.Value;

            float t = _time, s = Mathf.Sin(_phase), c = Mathf.Cos(_phase), breath = Mathf.Sin(t * 1.9f);
            float armRx = -4f + breath * 2f, armLx = -4f - breath * 2f, armRz = 7f + breath, armLz = -7f - breath, handX = -8f, handLx = pose == Pose.Cheer ? -8f : -10f;
            float bodyX = 0f, bodyZ = 0f, headX = 0f, headY = look.x, headZ = Mathf.Sin(t * 0.7f) * 2f, hop = 0f, lid = squint;
            headX -= look.y;

            switch (pose)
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
                case Pose.Tada:
                {
                    // «Та-дам!» У каждого по-своему: прыжок с поднятыми руками, рука на поясе, наклон. Руки в стороны: за большой головой их не видно.
                    int style = (int)(_seed * 7f) % 3;
                    float beat = Mathf.Sin(t * 9f) * 9f;
                    armRx = armLx = -14f;
                    armRz = 134f + beat;
                    armLz = style == 1 ? -46f : -134f + beat;
                    handX = 0f;
                    handLx = style == 1 ? -74f : 0f;
                    hop = style == 0 ? 0.08f + Mathf.Abs(Mathf.Sin(t * 7f)) * 0.24f : 0f;
                    headX = -7f;
                    headZ = style == 0 ? 0f : style == 1 ? -11f : 11f;
                    bodyX = -3f;
                    bodyZ = style == 2 ? 7f : style == 1 ? -5f : 0f;
                    lid = 0f;
                    break;
                }
                case Pose.Carry:
                    // Несёт коробку перед собой двумя руками.
                    armRx = -62f + s * 3f * _walk; armLx = -62f - s * 3f * _walk;
                    armRz = -7f; armLz = 7f;
                    handX = -20f;
                    bodyX = -4f;
                    headX = -3f;
                    break;
                case Pose.Sweep:
                {
                    // Широкие взмахи шваброй из стороны в сторону.
                    float mop = Mathf.Sin(t * 6.5f);
                    armRx = -52f + mop * 8f; armLx = -58f - mop * 8f;
                    armRz = 4f + mop * 20f; armLz = -4f + mop * 20f;
                    handX = -16f;
                    bodyX = 9f;
                    bodyZ = mop * 5f;
                    headX = 12f;
                    headY = mop * 14f;
                    break;
                }
                case Pose.Fix:
                {
                    // Чинит: резкие удары ключом, вторая рука держит корпус.
                    float hit = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 8f)), 3f);
                    armRx = -118f + hit * 74f;
                    armRz = 8f;
                    armLx = -58f;
                    handX = -10f;
                    bodyX = 8f + hit * 6f;
                    headX = 11f + hit * 6f;
                    break;
                }
                case Pose.Think:
                    // Рука у подбородка, голова покачивается.
                    armRx = -128f + Mathf.Sin(t * 2.1f) * 4f;
                    armRz = -16f;
                    handX = -46f;
                    armLx = -30f;
                    armLz = 10f;
                    headX = 6f + Mathf.Sin(t * 1.7f) * 4f;
                    headZ = 9f;
                    break;
                case Pose.Sleep:
                    headX = 17f + Mathf.Sin(t * 1.3f) * 4f;
                    headZ = 6f;
                    bodyX = 5f;
                    lid = 1f;
                    armRx = armLx = -8f;
                    break;
            }
            if (Holding && pose != Pose.Cheer && pose != Pose.Wave && pose != Pose.Browse && pose != Pose.Tada)
            {
                float arm = -46f + s * 4f * _walk;
                if (_leftHold) { armLx = arm; armLz = -3f; handLx = -34f; }
                else { armRx = arm; armRz = 3f; handX = -34f; }
            }
            bool freeR = !Holding || _leftHold, freeL = !Holding || !_leftHold;
            float k = 1f - Mathf.Exp(-dt * 13f);
            _armRx = To(_armRx, armRx, k); _armRz = To(_armRz, armRz, k);
            _armLx = To(_armLx, armLx, k); _armLz = To(_armLz, armLz, k);
            _handX = To(_handX, handX, k);
            _handLx = To(_handLx, handLx, k);
            _bodyX = To(_bodyX, bodyX, k); _bodyZ = To(_bodyZ, bodyZ, k);
            _headX = To(_headX, headX, k); _headY = To(_headY, headY, k); _headZ = To(_headZ, headZ, k);
            _hop = To(_hop, hop, pose == Pose.Cheer || pose == Pose.Tada ? 1f : k);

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
                    if (freeR) addR = -48f * _walk - c * 7f * _walk;
                    break;
                case Gait.Brisk:
                    legR = s * swing * 1.25f; legL = -s * swing * 1.25f;
                    lift = Mathf.Abs(c) * 0.035f * _walk;
                    roll = s * 2.5f * _walk;
                    lean = 4f * _walk;
                    addL = s * 30f * _walk;
                    if (freeR) addR = -s * 30f * _walk;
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
                    if (freeR) addR = -18f + Mathf.Sin(t * 3.1f) * 16f;
                    addL = -18f - Mathf.Sin(t * 3.1f + 1f) * 16f;
                    break;
                case Gait.Roll:
                    if (_wheel != null) _wheel.localRotation *= Quaternion.Euler(speed * dt * 440f, 0f, 0f);
                    lean = 7f * _walk + Mathf.Sin(t * 2.2f) * 1.6f;
                    roll = Mathf.Sin(t * 1.6f) * 1.6f;
                    lift = Mathf.Sin(_phase * 2f) * 0.008f * _walk;
                    break;
                case Gait.Waddle:
                    // Вразвалку, как пингвин.
                    legR = s * swing * 0.8f; legL = -s * swing * 0.8f;
                    lift = Mathf.Abs(c) * 0.030f * _walk;
                    roll = s * 9f * _walk;
                    lean = 3f * _walk;
                    squash += Mathf.Sin(t * 2.2f) * 0.008f;
                    addL = s * 14f * _walk;
                    if (freeR) addR = -s * 14f * _walk;
                    break;
                case Gait.Stomp:
                {
                    // Тяжёлые шаги: тело проседает в момент удара ноги о пол.
                    legR = s * swing * 1.05f; legL = -s * swing * 1.05f;
                    float drop = Mathf.Pow(Mathf.Abs(s), 6f);
                    lift = (Mathf.Abs(c) * 0.055f) * _walk;
                    squash -= drop * 0.035f * _walk;
                    roll = s * 4.5f * _walk;
                    lean = 6f * _walk;
                    addL = s * 24f * _walk;
                    if (freeR) addR = -s * 24f * _walk;
                    break;
                }
                case Gait.Crawl:
                    lift = Mathf.Abs(Mathf.Sin(_phase * 2f)) * 0.02f * _walk + Mathf.Sin(t * 2.4f) * 0.012f;
                    lean = 3f * _walk;
                    if (_legs != null)
                        for (int i = 0; i < _legs.Length; i++)
                        {
                            float w = _phase * 1.6f + (i % 2 == 0 ? 0f : Mathf.PI) + i * 0.5f;
                            Rot(_legs[i], Mathf.Sin(w) * 22f * _walk, 0f, Mathf.Max(0f, Mathf.Cos(w)) * (i < _legs.Length / 2 ? 14f : -14f) * _walk);
                        }
                    break;
                case Gait.Flap:
                    lift = 0.10f + Mathf.Sin(t * 9f) * 0.045f;
                    lean = 12f * _walk;
                    roll = Mathf.Sin(t * 2.1f) * 4f;
                    break;
                case Gait.HandStand:
                    // Ходит на руках: руки-«ноги» переставляются, ноги болтаются в воздухе.
                    addR = s * 26f * _walk; addL = -s * 26f * _walk;
                    legR = Mathf.Sin(t * 2.6f) * 10f; legL = -Mathf.Sin(t * 2.6f + 0.6f) * 10f;
                    lift = Mathf.Abs(c) * 0.03f * _walk;
                    roll = s * 4f * _walk;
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

            if (Glitch > 0f)
            {
                float g = Mathf.PerlinNoise(t * 17f, _seed);
                roll += (g - 0.5f) * 26f * Glitch;
                squash += (Mathf.PerlinNoise(t * 23f, _seed + 3f) - 0.5f) * 0.35f * Glitch;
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
            if (!freeL) addL = 0f;
            Rot(_armL, _armLx + addL, 0f, _armLz);
            Rot(_handR, _handX, 0f, 0f);
            Rot(_handL, _handLx + addL * 0.15f, 0f, 0f);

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
            if (_wingR != null)
            {
                float beat = _gait == Gait.Flap ? Mathf.Sin(t * 17f) * 42f : Mathf.Sin(t * 2.4f) * 7f + (_walk * 0.6f + _hop * 4f) * Mathf.Sin(t * 11f) * 16f;
                Rot(_wingR, 0f, 0f, beat);
                Rot(_wingL, 0f, 0f, -beat);
            }
            Rot(_tail, sway * 4f, Mathf.Sin(t * 2.7f + _seed) * (12f + 10f * _walk), 0f);
            Rot(_tail2, 0f, Mathf.Sin(t * 2.7f + _seed - 0.8f) * (16f + 10f * _walk), 0f);
            Rot(_cape, 10f + sway * 4f + 22f * _walk + Mathf.Max(0f, jolt) * 40f, 0f, drag * 0.5f);
            if (_orbit != null) _orbit.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.9f) * 9f, t * 48f, 0f);
            if (_spin != null) _spin.localRotation = Quaternion.Euler(0f, 0f, t * 70f);
            if (_flame != null)
            {
                float f = 1f + Mathf.Sin(t * 13f + _seed) * 0.10f + Mathf.Sin(t * 21f) * 0.06f;
                _flame.localScale = new Vector3(2f - f, f, 2f - f);
            }
            if (_toolBone != null) _toolBone.localScale = Vector3.one * Mathf.Max(0.001f, Tool);
            float chat = pose == Pose.Cheer || _faceHold > 0f ? Mathf.Abs(Mathf.Sin(t * 14f)) * 13f : Mathf.Max(0f, Mathf.Sin(t * 0.9f + _seed) - 0.93f) * 90f;
            Rot(_jaw, chat, 0f, 0f);

            TickEyes(dt, lid, look);
        }

        private void TickEyes(float dt, float lid, Vector2 look)
        {
            _blinkAt -= dt;
            if (_blinkAt <= 0f) { _blink = 0.17f; _blinkAt = Random.Range(1.6f, 4.8f); }
            _blink = Mathf.Max(0f, _blink - dt);
            float close = _blink > 0f ? Mathf.Sin(_blink / 0.17f * Mathf.PI) : 0f;
            _lid = To(_lid, lid, 1f - Mathf.Exp(-dt * 14f));
            float angle = Mathf.Max(close, _lid) * 74f;
            Rot(_lidR, angle, 0f, 0f);
            Rot(_lidL, angle, 0f, 0f);
            float px = Mathf.Clamp(look.x * 0.35f + Mathf.Sin(_time * 0.6f + _seed) * 6f, -15f, 15f), py = Mathf.Clamp(-look.y * 0.35f, -10f, 10f);
            Rot(_pupilR, py, px, 0f);
            Rot(_pupilL, py, px, 0f);
            if (!_hasScreen) return;
            bool robot = _robotFace;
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
