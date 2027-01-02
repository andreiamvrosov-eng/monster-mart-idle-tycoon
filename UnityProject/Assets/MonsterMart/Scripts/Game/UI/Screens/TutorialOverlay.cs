using System;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Подсказки обучения: табличка с заданием, рука с кольцом у нужного места, кнопка «Пропустить».</summary>
    public sealed class TutorialOverlay
    {
        private readonly GameManager _game;
        private readonly UiLayer _layer;
        private readonly UiShape _plate;
        private readonly UiIcon _icon, _hand;
        private readonly GameText _text, _step;
        private readonly UiButton _skip, _language;
        private readonly GameText _languageName;
        private readonly RectTransform _pointer;
        private readonly UiRing _ring, _wave;
        private readonly CanvasGroup _plateGroup, _pointerGroup;

        private string _key;
        private int _number;
        private object _argument;
        private RectTransform _rect;
        private Vector3 _world;
        private bool _onWorld, _textVisible;
        private float _worldRadius, _time, _show, _aim;
        private Vector2 _at;
        private float _radius = 70f;

        /// <summary>Игрок нажал «Пропустить».</summary>
        public Action Skipped;

        public TutorialOverlay(GameManager game, UiLayer layer, UiLayer top)
        {
            _game = game;
            _layer = layer;
            ShapeStyle style = UiTheme.Panel(40f);
            style.line = UiTheme.Green;
            style.border = 5f;
            style.dots = 0f;
            _plate = Ui.Panel("Task", layer.Safe, style).Row(18f, 164f, 18f, 124f);
            _plateGroup = Ui.Group(_plate);
            _plateGroup.alpha = 0f;
            _icon = Ui.Icon("Icon", _plate.transform, "byte").Place(Ui.Left, 14f, 0f, 104f, 104f);
            _step = Ui.Title("Step", _plate.transform, "", 25f, UiTheme.Green, TextAnchor.MiddleLeft).Row(130f, 12f, 260f, 32f);
            _text = Ui.Label("Text", _plate.transform, "", 33f, UiTheme.White, TextAnchor.MiddleLeft).Stretch(130f, 42f, 240f, 12f);
            _text.Wrap = true;
            _text.Shrink = true;

            _pointer = Ui.Node("Pointer", layer.Full).Place(Ui.BottomLeft, Ui.Centre, 0f, 0f, 10f, 10f);
            _pointerGroup = Ui.Group(_pointer);
            _pointerGroup.alpha = 0f;
            _wave = Ui.Ring("Wave", _pointer).Place(Ui.Centre, 0f, 0f, 100f, 100f);
            _ring = Ui.Ring("Ring", _pointer).Place(Ui.Centre, 0f, 0f, 100f, 100f);
            _ring.Value = _wave.Value = 1f;
            _ring.color = UiTheme.Green;
            _ring.Thickness = 10f;
            _ring.Back = _wave.Back = UiTheme.Clear;
            _hand = Ui.Icon("Hand", _pointer, "hand").Place(Ui.Centre, new Vector2(0.16f, 0.92f), 0f, 0f, 170f, 170f);
            _hand.Shadow = 0.05f;

            _skip = Ui.TextButton("Skip", top.Safe, UiTheme.Radius(UiTheme.ButtonViolet(), 34f), "", 29f, () => { if (Skipped != null) Skipped(); });
            _skip.Place(Ui.TopRight, -34f, -184f, 212f, 84f);
            _skip.Label.Shrink = true;
            Ui.Show(_skip, false);

            // Игра открывается на английском. Если язык телефона есть в игре, его можно включить одним касанием.
            _language = Ui.Button("Language", top.Safe, UiTheme.Radius(UiTheme.ButtonGrey(), 32f), SwitchLanguage);
            _language.Place(Ui.TopLeft, 30f, -304f, 236f, 76f);
            Ui.Icon("Globe", _language.Content, "globe").Place(Ui.Left, Ui.Centre, 40f, 4f, 42f, 42f);
            _languageName = Ui.Label("Name", _language.Content, "", 29f, UiTheme.White, TextAnchor.MiddleLeft).Stretch(70f, 0f, 14f, 9f);
            _languageName.Shrink = true;
            Ui.Show(_language, false);
            Relocalize();
        }

        public void ShowSkip(bool visible)
        {
            Ui.Show(_skip, visible);
            ShowLanguage(visible);
        }

        private void ShowLanguage(bool visible)
        {
            string code = visible ? L.Suggested : null;
            Ui.Show(_language, code != null);
            if (code != null) _languageName.Text = L.NameOf(code);
        }

        private void SwitchLanguage()
        {
            string code = L.Suggested;
            ShowLanguage(false);
            if (code != null) _game.SetLanguage(code);
        }
        /// <summary>Задание и номер шага; пустой ключ убирает табличку.</summary>
        public void SetTask(string key, string icon, int step, object argument = null)
        {
            _key = key;
            _number = step;
            _argument = argument;
            _textVisible = key != null;
            if (key == null) return;
            _icon.Icon = icon;
            Relocalize();
            Tween.Punch(_plate.transform, 0.07f, 0.4f);
        }

        public void Relocalize()
        {
            _skip.Label.Text = L.Get("ui.skip");
            if (_key == null) return;
            _step.Text = L.Get("tutorial.step", _number, TutorialDirector.StepCount);
            _text.Text = _argument != null ? L.Get(_key, _argument) : L.Get(_key);
        }

        public void PointAt(RectTransform rect)
        {
            if (_rect != rect) _aim = 0f;
            _rect = rect;
            _onWorld = false;
        }

        public void PointAt(Vector3 world, float radius)
        {
            if (!_onWorld) _aim = 0f;
            _rect = null;
            _onWorld = true;
            _world = world;
            _worldRadius = radius;
        }

        public void PointNowhere()
        {
            _rect = null;
            _onWorld = false;
        }

        public void Tick(float dt)
        {
            _time += dt;
            bool open = !_game.Ui.ModalOpen;
            float plate = _textVisible && open ? 1f : 0f;
            _plateGroup.alpha = Mathf.MoveTowards(_plateGroup.alpha, plate, dt * 5f);

            bool visible = open && (_onWorld || _rect != null && _rect.gameObject.activeInHierarchy);
            _show = Mathf.MoveTowards(_show, visible ? 1f : 0f, dt * 6f);
            _pointerGroup.alpha = _show;
            if (!visible) return;

            Vector2 at;
            float radius;
            if (_onWorld)
            {
                at = _layer.FromScreen(_game.Camera.ToScreen(_world));
                radius = _worldRadius;
            }
            else
            {
                Vector3 centre = _rect.TransformPoint(_rect.rect.center);
                at = _layer.FromScreen(centre);
                radius = Mathf.Min(_rect.rect.width, _rect.rect.height) * 0.5f;
                if (_rect.rect.width > _rect.rect.height * 1.6f) radius = _rect.rect.height * 0.62f;
            }
            _aim = Mathf.MoveTowards(_aim, 1f, dt * 3f);
            float follow = _show < 0.2f ? 1f : _aim >= 1f ? 1f : 1f - Mathf.Exp(-dt * 14f);
            _at = Vector2.Lerp(_at, at, follow);
            _radius = Mathf.Lerp(_radius, radius, follow);
            _pointer.anchoredPosition = _at;
            float beat = Mathf.Repeat(_time, 0.9f) / 0.9f, size = _radius * 2f + 26f;
            _ring.rectTransform.sizeDelta = Vector2.one * (size + Mathf.Sin(_time * 7f) * 6f);
            _wave.rectTransform.sizeDelta = Vector2.one * (size + beat * 90f);
            _wave.Thickness = 8f * (1f - beat) + 1f;
            _wave.color = new Color32(115, 255, 87, (byte)(200f * (1f - beat)));
            // Рука «нажимает» в такт кольцам; у правого края экрана отражается, чтобы не уйти за границу.
            float press = Mathf.Max(0f, Mathf.Sin(_time * Mathf.PI * 2f / 0.9f));
            bool mirror = _at.x > _layer.Size.x - 190f;
            bool low = _at.y < 190f;
            float reach = 26f * (1f - press);
            _hand.rectTransform.anchoredPosition = new Vector2((mirror ? -1f : 1f) * (_radius * 0.34f + reach), (low ? 1f : -1f) * (_radius * 0.34f + reach));
            _hand.transform.localScale = new Vector3(mirror ? -1f : 1f, low ? -1f : 1f, 1f) * (1f - 0.08f * press);
        }
    }
}
