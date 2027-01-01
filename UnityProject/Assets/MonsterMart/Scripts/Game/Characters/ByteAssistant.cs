using System;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    public enum ByteMood { Neutral, Joy, Surprise, Laugh, Scared, Proud, Annoyed, Suspicious, Sleep, Rich, Turbo, Love }

    /// <summary>
    /// Робот-помощник Байт: парит в магазине, комментирует события, показывает на нужное место.
    /// Реплики ограничены по частоте; важные (обучение) вытесняют обычные.
    /// </summary>
    public sealed class ByteAssistant
    {
        private const float QuietGap = 5f;
        private static readonly Vector3 Home = new Vector3(1.55f, 0.95f, 0.75f);

        private readonly GameSimulation _game;
        private readonly GameSettings _settings;
        private readonly Transform _root;
        private CharacterRig _rig;
        private CosmeticDefinition _look;
        private Vector3 _position = Home, _goal = Home, _velocity, _lookAt;
        private bool _hasGoal, _visible;
        private float _sinceSpoke = 100f, _idle, _chatter = 22f, _bubbleLeft, _waveLeft, _cheerLeft, _emote;
        private int _priority;
        private bool _sleeping;
        private int _lastLine = -1;

        /// <summary>Байт заговорил: текст, секунды, важность.</summary>
        public event Action<string, float> Spoke;
        public event Action Hushed;

        public ByteAssistant(GameSimulation game, GameSettings settings, Transform root)
        {
            _game = game;
            _settings = settings;
            _root = root;
            Dress();
            game.Cosmetics.Changed += kind => { if (kind == CosmeticKind.ByteLook) Dress(); };
        }

        /// <summary>Надеть выбранный или примеряемый облик.</summary>
        private void Dress()
        {
            CosmeticDefinition look = _game.Cosmetics.Selected(CosmeticKind.ByteLook);
            if (_rig != null && _look == look) return;
            CharacterRig old = _rig;
            _look = look;
            _rig = ByteLooks.Create(look, _root);
            _rig.FaceDirection(-0.4f, -1f, true);
            Place();
            if (old == null) return;
            UnityEngine.Object.Destroy(old.Model.Root);
            _rig.Model.Root.SetActive(_visible);
            if (!_visible) return;
            _rig.Bump(5f);
            FxSystem.Sparkle(_position + Vector3.up * 0.35f, UiTheme.Parse(look.color), 16, 0.5f);
            Feel(ByteMood.Joy, 1.6f);
        }

        public Vector3 Head { get { return _rig.Top + Vector3.up * 0.05f; } }
        public Vector3 Position { get { return _position; } }
        public bool Visible { get { return _visible; } }
        public bool Talking { get { return _bubbleLeft > 0f; } }
        public CharacterRig Rig { get { return _rig; } }
        public bool Sleeping { get { return _sleeping; } }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            _rig.Model.Root.SetActive(visible);
        }

        /// <summary>Мгновенно поставить Байта (вступление).</summary>
        public void Teleport(Vector3 at)
        {
            _position = _goal = at;
            _velocity = Vector3.zero;
            Place();
        }

        /// <summary>Подлететь к месту и смотреть на точку.</summary>
        public void GuideTo(Vector3 hover, Vector3 lookAt)
        {
            _goal = hover;
            _lookAt = lookAt;
            _hasGoal = true;
        }

        public void GoHome()
        {
            _goal = Home;
            _hasGoal = false;
        }

        /// <summary>Сказать фразу. priority 0 — болтовня, 1 — события, 2 — обучение.</summary>
        public bool Say(string text, ByteMood mood, float seconds, int priority)
        {
            if (!_visible) return false;
            if (priority < 2 && !_settings.ByteHints) { Feel(mood, Mathf.Min(seconds, 1.6f)); return false; }
            if (_bubbleLeft > 0f && priority <= _priority && priority < 2) return false;
            if (priority == 0 && _sinceSpoke < QuietGap) return false;
            Wake();
            _priority = priority;
            _bubbleLeft = seconds;
            _sinceSpoke = 0f;
            _idle = 0f;
            Feel(mood, seconds);
            _rig.Bump(1.6f);
            AudioManager.PlayRare(Voice(mood), 0.25f, 0.55f);
            if (Spoke != null) Spoke(text, seconds);
            return true;
        }

        public void Hush()
        {
            _bubbleLeft = 0f;
            _priority = 0;
            if (Hushed != null) Hushed();
        }

        private static string Voice(ByteMood mood)
        {
            switch (mood)
            {
                case ByteMood.Joy:
                case ByteMood.Laugh:
                case ByteMood.Proud:
                case ByteMood.Rich:
                case ByteMood.Turbo:
                case ByteMood.Love: return "byte_happy";
                case ByteMood.Annoyed:
                case ByteMood.Sleep: return "byte_sad";
                case ByteMood.Scared:
                case ByteMood.Surprise:
                case ByteMood.Suspicious: return "byte_alert";
                default: return "byte_" + UnityEngine.Random.Range(1, 5);
            }
        }

        public void Feel(ByteMood mood, float seconds)
        {
            FaceFrame frame;
            switch (mood)
            {
                case ByteMood.Joy: frame = FaceFrame.Happy; _waveLeft = 0.9f; break;
                case ByteMood.Surprise: frame = FaceFrame.Surprised; break;
                case ByteMood.Laugh: frame = FaceFrame.Laugh; _cheerLeft = 0.7f; break;
                case ByteMood.Scared: frame = FaceFrame.Scared; break;
                case ByteMood.Proud: frame = FaceFrame.Proud; break;
                case ByteMood.Annoyed: frame = FaceFrame.Annoyed; break;
                case ByteMood.Suspicious: frame = FaceFrame.Suspicious; break;
                case ByteMood.Sleep: frame = FaceFrame.Sleepy; break;
                case ByteMood.Rich: frame = FaceFrame.Stars; _cheerLeft = 1f; break;
                case ByteMood.Turbo: frame = FaceFrame.Turbo; _cheerLeft = 1.4f; break;
                case ByteMood.Love: frame = FaceFrame.Hearts; break;
                default: frame = FaceFrame.Talk; break;
            }
            _rig.SetFace(frame, seconds);
        }

        private void Wake()
        {
            if (!_sleeping) return;
            _sleeping = false;
            _rig.SetFace(FaceFrame.Surprised, 0.6f);
        }

        /// <summary>Любое действие игрока: Байт не засыпает.</summary>
        public void NoticePlayer()
        {
            _idle = 0f;
            Wake();
        }

        /// <summary>Игрок коснулся Байта: он отвечает шуткой или подсказкой.</summary>
        public void Poke()
        {
            bool wasSleeping = _sleeping;
            Wake();
            _rig.Bump(4f);
            FxSystem.Sparkle(_position + Vector3.up * 0.4f, new Color32(150, 255, 130, 255), 6, 0.25f);
            if (_bubbleLeft > 0f) { AudioManager.PlayRare("byte_1", 0.15f, 0.4f); return; }
            _sinceSpoke = 100f;
            if (wasSleeping) Say(L.Get("byte.woke"), ByteMood.Surprise, 2.6f, 1);
            else Say(Advice() ?? RandomLine("byte.poke", 10), _lastMood, 3.4f, 1);
        }

        private ByteMood _lastMood = ByteMood.Neutral;

        private string RandomLine(string key, int count)
        {
            int i = UnityEngine.Random.Range(0, count);
            if (i == _lastLine) i = (i + 1) % count;
            _lastLine = i;
            _lastMood = i % 3 == 0 ? ByteMood.Laugh : i % 3 == 1 ? ByteMood.Suspicious : ByteMood.Joy;
            return L.Get(key + "." + (i + 1));
        }

        /// <summary>Полезная подсказка по текущему положению дел или null.</summary>
        private string Advice()
        {
            foreach (ShelfState shelf in _game.Building.Shelves)
            {
                if (!shelf.Built || shelf.Product == null) continue;
                if (shelf.Stock == 0 && shelf.Product.Stored > 0) { _lastMood = ByteMood.Surprise; return L.Get("byte.shelf_empty", L.Get(shelf.Product.Def.NameKey)); }
                if (shelf.Stock == 0 && shelf.Product.Stored == 0 && _game.Inventory.IncomingOf(shelf.Product) == 0) { _lastMood = ByteMood.Scared; return L.Get("byte.no_goods", L.Get(shelf.Product.Def.NameKey)); }
            }
            ShopLevelDefinition next = _game.Building.NextShopLevel;
            if (next != null && _game.Wallet.CanAfford(next.cost)) { _lastMood = ByteMood.Joy; return L.Get("byte.can_expand"); }
            foreach (CheckoutStation s in _game.Checkouts.All)
                if (s.Built && s.Broken) { _lastMood = ByteMood.Scared; return L.Get("byte.broken"); }
            if (_game.Litter.All.Count >= 5) { _lastMood = ByteMood.Annoyed; return L.Get("byte.dirty"); }
            if (_game.Quests.Ready > 0) { _lastMood = ByteMood.Joy; return L.Get("byte.quest_ready"); }
            if (_game.LevelRoad.Ready > 0) { _lastMood = ByteMood.Love; return L.Get("byte.gift_ready"); }
            if (_game.Checkouts.Waiting >= 4 * _game.Checkouts.BuiltCount) { _lastMood = ByteMood.Scared; return L.Get("byte.queue"); }
            return null;
        }

        public void Tick(float dt, GroundMarks marks)
        {
            if (!_visible) return;
            _sinceSpoke += dt;
            _idle += dt;
            if (_bubbleLeft > 0f)
            {
                _bubbleLeft -= dt;
                if (_bubbleLeft <= 0f) Hush();
            }
            _waveLeft -= dt;
            _cheerLeft -= dt;

            if (!_sleeping && _idle > 40f && !_game.Tutorial.IsActive && _bubbleLeft <= 0f)
            {
                _sleeping = true;
                GoHome();
            }
            if (_sleeping)
            {
                _rig.SetFace(FaceFrame.Sleepy, 0.5f);
                _emote -= dt;
                if (_emote <= 0f) { _emote = 1.5f; FxSystem.Emote(Head, FxSprite.Sleep); }
            }
            else if (!_game.Tutorial.IsActive && _bubbleLeft <= 0f)
            {
                _chatter -= dt;
                if (_chatter <= 0f)
                {
                    _chatter = UnityEngine.Random.Range(28f, 46f);
                    string text = Advice() ?? RandomLine("byte.idle", 16);
                    Say(text, _lastMood, 3.6f, 0);
                }
            }

            // Плавный полёт к цели с лёгким наклоном по ходу движения.
            Vector3 to = _goal - _position;
            _velocity = Vector3.Lerp(_velocity, Vector3.ClampMagnitude(to * 3.2f, 5.5f), 1f - Mathf.Exp(-dt * 6f));
            _position += _velocity * dt;
            var flat = new Vector2(_velocity.x, _velocity.z);
            _rig.Speed = flat.magnitude > 0.35f ? flat.magnitude : 0f;
            if (_rig.Speed > 0.6f && _bubbleLeft <= 0f) _rig.FaceDirection(_velocity.x, _velocity.z);
            else if (_hasGoal && _bubbleLeft <= 0f) { Vector3 d = _lookAt - _position; _rig.FaceDirection(d.x - 0.6f, d.z - 0.6f); }
            else _rig.FaceDirection(-0.35f, -1f);
            _rig.Pose = _sleeping ? Pose.Sleep : _cheerLeft > 0f ? Pose.Cheer : _waveLeft > 0f ? Pose.Wave : Pose.Idle;
            _rig.Tick(dt);
            Place();
            marks.Shadow(_position, 0.30f, _position.y);
        }

        private void Place()
        {
            // Модель нарисована так, что «ноги» на высоте 7 см над началом координат.
            _rig.Transform.localPosition = _position;
        }
    }
}
