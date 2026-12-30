using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Кассир Октавия за прилавком.</summary>
    public sealed class EmployeeView
    {
        private readonly GameSimulation _game;
        private readonly EmployeeState _state;
        private readonly Transform _root;
        private readonly Vector3 _place;
        private CharacterRig _rig;
        private float _cheer, _idle, _spark;

        public EmployeeView(GameSimulation game, EmployeeState state, Transform root)
        {
            _game = game;
            _state = state;
            _root = root;
            _place = WorldMath.At(game.Building.Layout.CashierPosition);
            if (state.Hired) Appear(false);
        }

        public bool Present { get { return _rig != null; } }
        public Vector3 Position { get { return _place; } }
        public Vector3 Head { get { return _rig != null ? _rig.Top : _place + Vector3.up * 1.5f; } }

        public void Appear(bool festive)
        {
            if (_rig != null) return;
            _rig = new CharacterRig(_state.Def.id, _root);
            _rig.FaceDirection(-1f, 0.25f, true);
            Transform t = _rig.Transform;
            t.localPosition = _place;
            if (!festive) return;
            // Спрыгивает сверху на своё рабочее место.
            Tween.Run(t, 2, 0.55f, Ease.OutBounce, k => t.localPosition = _place + Vector3.up * (3.2f * (1f - k)));
            Tween.After(t, 0.22f, () =>
            {
                FxSystem.Dust(_place, 10, 0.4f);
                FxSystem.Confetti(_place + Vector3.up * 1.6f, 30);
                AudioManager.Play("box", 0.7f);
            });
            _cheer = 2.2f;
        }

        public void Celebrate(float seconds) { _cheer = Mathf.Max(_cheer, seconds); }

        public void Poke()
        {
            if (_rig == null) return;
            _rig.Bump(3f);
            _cheer = Mathf.Max(_cheer, 0.8f);
            AudioManager.PlayRare("voice_octavia", 0.3f, 0.6f);
        }

        public void Tick(float dt, GroundMarks marks)
        {
            if (_rig == null) return;
            _cheer = Mathf.Max(0f, _cheer - dt);
            bool busy = _game.Checkout.Current != null;
            _idle = busy ? 0f : _idle + dt;
            // Без покупателей кассир машет прохожим, чтобы они заглянули.
            bool wave = _idle > 7f && Mathf.Repeat(_idle, 9f) < 1.8f;
            _rig.Pose = _cheer > 0f ? Pose.Cheer : busy ? Pose.Work : wave ? Pose.Wave : Pose.Idle;
            if (busy || _cheer > 0f) _rig.FaceDirection(-1f, 0.45f); else _rig.FaceDirection(-1f, wave ? -0.4f : -0.15f);
            _rig.Tick(dt);
            if (_game.Combo.TurboActive && busy)
            {
                _spark -= dt;
                if (_spark <= 0f)
                {
                    _spark = 0.18f;
                    FxSystem.Sparkle(_rig.Model.Socket("hold"), new Color32(255, 220, 90, 255), 2, 0.1f);
                }
            }
            marks.Shadow(_place, 0.52f, Mathf.Max(0f, _rig.Transform.localPosition.y));
        }
    }
}
