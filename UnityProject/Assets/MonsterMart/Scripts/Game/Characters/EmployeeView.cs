using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Сотрудник на сцене. Кассир стоит за своей кассой, менеджер сидит на складе и следит за заказами,
    /// остальные ходят по залу: носят коробки, моют пол, чинят, встречают гостей.
    /// </summary>
    public sealed class EmployeeView
    {
        private readonly GameSimulation _game;
        private readonly ObjectPoolManager _pool;
        private readonly Transform _root;
        private readonly int _order;
        private CharacterRig _rig;
        private ModelInstance _box;
        private Vector3 _position, _last;
        private float _cheer, _idle, _spark, _drop, _dropTime, _speed, _tool, _step;
        private int _blinks;
        private bool _riot;

        public readonly EmployeeState State;

        public EmployeeView(GameSimulation game, EmployeeState state, int order, ObjectPoolManager pool, Transform root)
        {
            _game = game;
            State = state;
            _order = order;
            _pool = pool;
            _root = root;
            if (state.Hired) Appear(false);
        }

        public bool Present { get { return _rig != null; } }
        public Vector3 Position { get { return _position; } }
        public Vector3 Head { get { return _rig != null ? _rig.Top : _position + Vector3.up * 1.5f; } }
        public CharacterRig Rig { get { return _rig; } }

        private EmployeeRole Role { get { return State.Def.role; } }

        /// <summary>Модель с учётом цвета формы: у коллег одной профессии она разная.</summary>
        public static string ModelOf(EmployeeDefinition def)
        {
            string model = def.model.Length > 0 ? def.model : def.id;
            if (!ModelLibrary.Exists(model)) model = "octavia";
            // Осьминоги, совы, гонцы и учёные отличаются цветом целиком, остальные — только цветом формы.
            return def.hue == 0f ? model : model + (WholeColour(def.role) ? "#" : "~") + Mathf.RoundToInt(def.hue);
        }

        private static bool WholeColour(EmployeeRole role)
        {
            return role == EmployeeRole.Cashier || role == EmployeeRole.Manager || role == EmployeeRole.Courier || role == EmployeeRole.Scientist;
        }

        /// <summary>Где сотрудник должен быть сейчас.</summary>
        private Vector3 Goal(out Vec2 facing)
        {
            ShopLayout layout = _game.Building.Layout;
            if (State.Worker != null)
            {
                facing = State.Worker.Facing;
                float y = layout.HeightAt(State.Worker.Position) + (State.Worker.Flies && Role == EmployeeRole.Drone ? 1.15f : 0f);
                return WorldMath.At(State.Worker.Position, y);
            }
            if (Role == EmployeeRole.Manager)
            {
                // Первая сова сидит на складе, вторая — на верхнем крае стены рядом.
                facing = new Vec2(-0.7f, -0.7f);
                Vec2 s = layout.Storage.Center;
                return _order == 0 ? new Vector3(s.x - 0.12f, _perch, s.z - 0.10f) : new Vector3(s.x - 1.9f, RoomBuilder.WallHeight + 0.12f, layout.Depth + 0.08f);
            }
            CheckoutStation station = Station;
            if (station != null)
            {
                bool turnedToGuest = station.Current != null || _cheer > 0f;
                facing = Turns.Rotate(turnedToGuest ? new Vec2(-1f, 0.45f) : new Vec2(-1f, -0.15f), station.Place.Turn);
                return WorldMath.At(station.Place.Cashier, layout.HeightAt(station.Place.Cashier));
            }
            // Кассир без кассы ждёт у стены.
            facing = new Vec2(-1f, 0.2f);
            return WorldMath.At(new Vec2(layout.Width - 0.5f, 0.45f + 0.75f * _order));
        }

        private float _perch = 1.6f;

        /// <summary>Высота склада, на котором сидит менеджер.</summary>
        public void SetPerch(float height) { _perch = height; }

        private CheckoutStation Station
        {
            get { return Role == EmployeeRole.Cashier && State.Place >= 0 && State.Place < _game.Checkouts.All.Count ? _game.Checkouts.All[State.Place] : null; }
        }

        public void Appear(bool festive)
        {
            if (_rig != null) return;
            _rig = new CharacterRig(ModelOf(State.Def), _root);
            Vec2 facing;
            _position = _last = Goal(out facing);
            _rig.FaceDirection(facing.x, facing.z, true);
            _rig.Transform.localPosition = _position;
            _blinks = State.Worker != null ? State.Worker.Blinks : 0;
            if (!festive) return;
            // Спрыгивает сверху на своё рабочее место.
            _dropTime = 0.55f;
            _drop = 3.2f;
            _cheer = 2.2f;
        }

        public void Celebrate(float seconds) { _cheer = Mathf.Max(_cheer, seconds); }

        public void Poke()
        {
            if (_rig == null) return;
            _rig.Bump(3f);
            _cheer = Mathf.Max(_cheer, 0.8f);
            // У каждого сотрудника своя высота голоса.
            int tone = 0;
            foreach (char c in State.Def.id) tone = (tone * 31 + c) % 97;
            AudioManager.PlayRare(WorkerAI.IsRobot(Role) ? "voice_robot" : "voice_octavia", 0.3f, 0.6f, 0.80f + tone / 97f * 0.42f);
        }

        public void Tick(float dt, GroundMarks marks)
        {
            if (_rig == null) return;
            _cheer = Mathf.Max(0f, _cheer - dt);
            Vec2 facing;
            Vector3 goal = Goal(out facing);
            WorkerAI worker = State.Worker;
            if (worker != null && worker.Blinks != _blinks)
            {
                // Телепортация: вспышка там, где был, и там, где появился.
                _blinks = worker.Blinks;
                Blink(_position);
                Blink(goal);
                _position = goal;
            }
            bool walks = worker != null;
            if (walks) _position = Vector3.Lerp(_position, goal, 1f - Mathf.Exp(-dt * 14f));
            else _position = Vector3.MoveTowards(_position, goal, dt * Mathf.Max(3f, (goal - _position).magnitude * 5f));
            Vector3 step = _position - _last;
            step.y = 0f;
            float moved = dt > 0f ? step.magnitude / dt : 0f;
            _last = _position;
            _speed = Mathf.Lerp(_speed, moved < 0.12f ? 0f : moved, 1f - Mathf.Exp(-dt * 12f));
            _rig.Speed = _speed < 0.08f ? 0f : _speed;

            if (_dropTime > 0f)
            {
                _dropTime -= dt;
                float k = 1f - Mathf.Clamp01(_dropTime / 0.55f);
                _drop = 3.2f * (1f - Tween.Evaluate(Ease.OutBounce, k));
                if (_dropTime <= 0f)
                {
                    _drop = 0f;
                    FxSystem.Dust(_position, 10, 0.4f);
                    FxSystem.Confetti(_position + Vector3.up * 1.6f, 30);
                    AudioManager.Play("box", 0.7f);
                }
            }
            _rig.Transform.localPosition = _position + Vector3.up * _drop;
            _rig.FaceDirection(facing.x, facing.z);

            bool work = false;
            Pose pose = walks ? PoseOf(worker, out work) : PoseOfSeated(dt);
            _tool = Mathf.MoveTowards(_tool, work ? 1f : 0f, dt * 5f);
            _rig.Tool = _tool;
            _rig.Pose = _cheer > 0f ? Pose.Cheer : pose;
            bool riot = worker != null && worker.State == WorkerState.Stopped && _game.Events.RobotsStopped;
            if (riot != _riot)
            {
                _riot = riot;
                _rig.Glitch = riot ? 1f : 0f;
                _rig.Model.SetColor(MeshKind.Lit, Materials.Add, riot ? new Color(0.22f, 0.01f, 0.02f) : Color.clear);
            }
            if (riot)
            {
                _rig.SetFace(FaceFrame.RobotAngry, 0.3f);
                if ((_spark -= dt) <= 0f) { _spark = Random.Range(0.3f, 0.9f); FxSystem.Sparkle(_rig.Top, new Color32(255, 90, 90, 255), 4, 0.2f); }
            }
            _rig.Tick(dt);
            CarryBox(worker);
            WorkEffects(dt, worker, work);
            float floor = _game.Building.Layout.HeightAt(new Vec2(_position.x, _position.z));
            if (Role != EmployeeRole.Manager) marks.Shadow(_position, 0.50f, Mathf.Max(0f, _position.y + _drop - floor + _rig.Lift), floor);
        }

        private static void Blink(Vector3 at)
        {
            FxSystem.Wave(at + Vector3.up * 0.7f, new Color32(168, 85, 247, 255), 1.6f);
            FxSystem.Sparkle(at + Vector3.up * 0.7f, new Color32(214, 160, 255, 255), 14, 0.4f);
            AudioManager.PlayRare("pop", 0.2f, 0.4f);
        }

        private Pose PoseOf(WorkerAI worker, out bool work)
        {
            work = false;
            if (worker.State == WorkerState.Stopped) return Pose.Angry;
            if (worker.HasParcel || worker.CargoUnits > 0) return Pose.Carry;
            if (worker.State != WorkerState.Working && worker.State != WorkerState.Loading) return Pose.Idle;
            work = true;
            switch (worker.Task)
            {
                case WorkerTask.Clean: return Pose.Sweep;
                case WorkerTask.Repair:
                case WorkerTask.Tune: return Pose.Fix;
                case WorkerTask.Greet: return Mathf.Repeat(worker.Work01 * 3f, 1f) < 0.6f ? Pose.Wave : Pose.Idle;
                case WorkerTask.Research: return Pose.Think;
                default: return Pose.Work;
            }
        }

        private Pose PoseOfSeated(float dt)
        {
            CheckoutStation station = Station;
            bool busy = station != null && station.Current != null && !station.Broken;
            _idle = busy ? 0f : _idle + dt;
            if (busy) return Pose.Work;
            if (Role == EmployeeRole.Manager) return Mathf.Repeat(_idle + _order * 3f, 11f) < 3f ? Pose.Think : Pose.Idle;
            // Без покупателей кассир машет прохожим, чтобы они заглянули.
            return _idle > 7f && Mathf.Repeat(_idle, 9f) < 1.8f ? Pose.Wave : Pose.Idle;
        }

        /// <summary>Коробка в руках (или под дроном), пока сотрудник её несёт.</summary>
        private void CarryBox(WorkerAI worker)
        {
            bool has = worker != null && (worker.HasParcel || worker.CargoUnits > 0) && worker.Task != WorkerTask.Teleport;
            if (has && _box == null) _box = _pool.TakeModel("box", _root);
            else if (!has && _box != null)
            {
                _pool.Return(_box);
                _box = null;
            }
            if (_box == null) return;
            Transform t = _box.Transform, body = _rig.Transform;
            Vector3 at = Role == EmployeeRole.Drone ? _rig.Transform.position + Vector3.down * 0.52f : body.position + body.rotation * new Vector3(0f, 0.52f, 0.50f);
            t.position = at;
            t.rotation = body.rotation;
            t.localScale = Vector3.one * 0.66f;
        }

        private void WorkEffects(float dt, WorkerAI worker, bool work)
        {
            CheckoutStation station = Station;
            if (_game.Combo.TurboActive && station != null && station.Current != null)
            {
                _spark -= dt;
                if (_spark > 0f) return;
                _spark = 0.18f;
                FxSystem.Sparkle(_rig.Model.Socket("hold"), new Color32(255, 220, 90, 255), 2, 0.1f);
                return;
            }
            if (worker == null || !work) return;
            _step -= dt;
            if (_step > 0f) return;
            Vector3 front = _rig.Transform.position + _rig.Transform.rotation * new Vector3(0f, 0.1f, 0.55f);
            switch (worker.Task)
            {
                case WorkerTask.Clean:
                    _step = 0.25f;
                    FxSystem.Emote(front, FxSprite.Bubble);
                    break;
                case WorkerTask.Repair:
                case WorkerTask.Tune:
                    _step = 0.4f;
                    FxSystem.Sparkle(front + Vector3.up * 0.8f, new Color32(255, 214, 110, 255), 4, 0.2f);
                    if (worker.Task == WorkerTask.Repair) AudioManager.PlayRare("repair", 0.9f, 0.4f);
                    break;
                case WorkerTask.Research:
                    _step = 0.6f;
                    FxSystem.Sparkle(front + Vector3.up * 0.9f, new Color32(130, 255, 170, 255), 3, 0.2f);
                    break;
                default:
                    _step = 1f;
                    break;
            }
        }
    }
}
