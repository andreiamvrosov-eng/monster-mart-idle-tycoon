using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MonsterMart.Game
{
    /// <summary>Кнопка: утапливается при нажатии, звучит, поддерживает удержание для быстрых повторов.</summary>
    public sealed class UiButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler, IPointerExitHandler
    {
        public UiShape Shape;
        public RectTransform Content;
        public GameText Label;
        public UiIcon IconView;
        public Action Clicked;
        /// <summary>Повтор действия при удержании: возвращает false, когда повторять больше нечего.</summary>
        public Func<bool> Repeat;
        public string Sound = "button";

        private bool _enabled = true, _down, _repeated, _nudge;
        private float _press, _held, _next, _punch;
        private bool _animating;

        /// <summary>Недоступная кнопка откликается вежливым «нет», но действие вызывает: там же показывается причина.</summary>
        public bool Interactable { get { return _enabled; } set { _enabled = value; } }

        public void OnPointerDown(PointerEventData e)
        {
            _down = true;
            _animating = true;
            _held = 0f;
            _repeated = false;
            _next = 0.42f;
        }

        public void OnPointerUp(PointerEventData e) { _down = false; }
        public void OnPointerExit(PointerEventData e) { _down = false; }

        public void OnPointerClick(PointerEventData e)
        {
            if (_repeated) return;
            if (_enabled && Sound.Length > 0) AudioManager.Play(Sound);
            if (Clicked != null) Clicked();
        }

        /// <summary>Короткое «нельзя»: покачивание и звук отказа.</summary>
        public void Refuse()
        {
            AudioManager.Play("error");
            _nudge = true;
            _punch = 0.35f;
            _animating = true;
        }

        /// <summary>Радостный отклик на удачное действие.</summary>
        public void Celebrate()
        {
            _nudge = false;
            _punch = 0.35f;
            _animating = true;
        }

        private void OnDisable()
        {
            _down = false;
            _press = _punch = 0f;
            _animating = true;
            Apply();
        }

        private void Update()
        {
            if (!_animating) return;
            float dt = Time.unscaledDeltaTime;
            _press = Mathf.MoveTowards(_press, _down ? 1f : 0f, dt * (_down ? 14f : 9f));
            _punch = Mathf.Max(0f, _punch - dt);
            if (_down && Repeat != null)
            {
                _held += dt;
                if (_held >= _next)
                {
                    _repeated = true;
                    // Чем дольше держат, тем чаще повторяется действие.
                    _next = _held + Mathf.Max(0.05f, 0.18f - _held * 0.04f);
                    if (!Repeat()) _down = false;
                }
            }
            Apply();
            if (!_down && _press <= 0f && _punch <= 0f) _animating = false;
        }

        private void Apply()
        {
            if (Shape != null) Shape.Pressed = _press;
            if (Content != null && Shape != null)
            {
                float edge = Shape.Style.edgeHeight;
                Content.offsetMin = new Vector2(Content.offsetMin.x, edge * (1f - _press));
                Content.offsetMax = new Vector2(Content.offsetMax.x, -edge * _press * 0.6f);
            }
            float k = _punch / 0.35f;
            float scale = 1f - 0.035f * _press;
            if (_nudge) transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * 18f) * 2.6f * k);
            else
            {
                scale += Mathf.Sin(k * Mathf.PI) * 0.07f;
                if (transform.localRotation != Quaternion.identity) transform.localRotation = Quaternion.identity;
            }
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
