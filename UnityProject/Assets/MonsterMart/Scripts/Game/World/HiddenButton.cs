using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Тайная кнопка у пола под первой кассой: одна из пасхалок. Пока её не нажали, она мигает, потом горит спокойно.</summary>
    public sealed class HiddenButton
    {
        private readonly GameSimulation _game;
        private readonly Prop _prop;
        private readonly Transform _cap;
        private readonly Vector3 _rest;
        private bool _found;
        private float _time, _push, _light = -1f;

        public HiddenButton(GameSimulation game, Transform parent)
        {
            _game = game;
            _prop = new Prop("HiddenButton", parent, Vector3.zero, 0);
            _prop.Show("hidden_button", false);
            _cap = _prop.Model.Bone("cap");
            _rest = _prop.Model.RestPosition("cap");
            _found = Found();
        }

        private bool Found()
        {
            foreach (EggDefinition e in _game.Database.eggs) if (e.id == "hidden_button") return _game.Eggs.IsFound(e);
            return true;
        }

        private Vector3 Centre { get { return _prop.Holder.position + Vector3.up * 0.11f; } }

        /// <summary>Палец попал в кнопку. Во время обучения она молчит, чтобы не отвлекать.</summary>
        public bool Hit(Ray ray)
        {
            return !_game.Tutorial.IsActive && _prop.Holder.gameObject.activeSelf && WorldMath.Hit(ray, Centre, new Vector3(0.2f, 0.17f, 0.2f)) >= 0f;
        }

        public void Press()
        {
            _push = 1f;
            FxSystem.Sparkle(Centre, new Color32(255, 90, 110, 255), 12, 0.25f);
            AudioManager.Play("button", 0.8f, 0.7f);
            _game.Eggs.PressHiddenButton();
            _found = true;
        }
        public void Tick(CheckoutController checkout, float dt)
        {
            bool built = checkout.Station.Built;
            if (_prop.Holder.gameObject.activeSelf != built) _prop.Holder.gameObject.SetActive(built);
            if (!built) return;
            // Игрок видит стороны кассы, которые смотрят к -X и -Z: кнопка всегда на одной из них, у дальнего от кассового аппарата края.
            bool sideways = Turns.Sideways(checkout.Station.Place.Turn);
            _prop.Place(checkout.Position + (sideways ? new Vector3(-0.37f, 0f, -0.98f) : new Vector3(-0.98f, 0f, -0.37f)), sideways ? 90 : 0);

            _time += dt;
            _push = Mathf.Max(0f, _push - dt * 4f);
            _cap.localPosition = _rest + new Vector3(0f, 0f, 0.03f * _push);
            float beat = _time % 2.6f;
            float light = _found ? 0.45f : beat < 0.14f || beat > 0.3f && beat < 0.44f ? 1.7f : 0.2f;
            if (light == _light) return;
            _light = light;
            _prop.Model.SetFloat(MeshKind.Lit, Materials.Emission, light);
            _prop.Model.SetFloat(MeshKind.Glow, Materials.Emission, light);
        }
    }
}
