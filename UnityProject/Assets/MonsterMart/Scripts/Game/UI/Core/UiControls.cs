using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MonsterMart.Game
{
    /// <summary>Простое касание без звука и анимации: фон окна, режим снимка.</summary>
    public sealed class UiClick : MonoBehaviour, IPointerClickHandler
    {
        public Action Clicked;
        public void OnPointerClick(PointerEventData e) { if (!e.dragging && Clicked != null) Clicked(); }
    }

    /// <summary>Переключатель «вкл/выкл».</summary>
    public sealed class UiSwitch
    {
        private readonly UiButton _button;
        private readonly UiShape _knob;
        private bool _on;

        public UiSwitch(Transform parent, bool on, Action<bool> changed)
        {
            _button = Ui.Button("Switch", parent, new ShapeStyle { radius = 32f }, null);
            _button.Content.Stretch();
            _knob = Ui.Panel("Knob", _button.Content, UiTheme.Round(new ShapeStyle { top = UiTheme.White, bottom = UiTheme.Hex(0xD9CCFF), line = UiTheme.Hex(0x3A1F86, 90), border = 2f, shadow = new Color32(8, 3, 22, 120), shadowBlur = 8f, shadowDrop = 3f }, 50f));
            ShapeStyle s = _knob.Style;
            s.edgeHeight = 0f;
            _knob.Style = s;
            _on = on;
            Paint(1f);
            _button.Clicked = () =>
            {
                _on = !_on;
                Tween.Run(_button, 1, 0.16f, Ease.OutCubic, Paint);
                changed(_on);
            };
        }

        public RectTransform Rect { get { return (RectTransform)_button.transform; } }

        public void Set(bool on) { _on = on; Paint(1f); }

        private void Paint(float k)
        {
            float x = _on ? k : 1f - k;
            _knob.Place(Ui.Left, Ui.Centre, Mathf.Lerp(33f, 87f, x), 0f, 50f, 50f);
            Color32 a = Color32.Lerp(UiTheme.Hex(0x1B0F3D), UiTheme.Hex(0x5FE047), x), b = Color32.Lerp(UiTheme.Hex(0x2C1B5E), UiTheme.Hex(0x2FB92A), x);
            _button.Shape.Style = new ShapeStyle { top = a, bottom = b, line = UiTheme.Hex(0x8B68EE, 200), radius = 32f, border = 3f };
        }
    }

    /// <summary>Ползунок 0..1.</summary>
    public sealed class UiSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler, IBeginDragHandler, IEndDragHandler
    {
        private UiBar _bar;
        private UiShape _knob;
        private Action<float> _changed, _released;
        private RectTransform _rect;
        private float _value;

        public static UiSlider Create(Transform parent, float value, Action<float> changed, Action<float> released)
        {
            UiTouchArea area = Ui.Area("Slider", parent);
            var s = area.gameObject.AddComponent<UiSlider>();
            s._rect = area.rectTransform;
            s._bar = Ui.Bar("Bar", area.transform).Stretch(0f, 22f, 0f, 22f);
            s._bar.Paint(UiTheme.Hex(0xC9A7FF), UiTheme.Neon);
            ShapeStyle style = UiTheme.Round(new ShapeStyle { top = UiTheme.White, bottom = UiTheme.Hex(0xD9CCFF), line = UiTheme.Hex(0x7440E6), border = 5f, shadow = new Color32(8, 3, 22, 130), shadowBlur = 10f, shadowDrop = 4f }, 54f);
            style.edgeHeight = 0f;
            s._knob = Ui.Panel("Knob", area.transform, style).Place(Ui.Left, Ui.Centre, 0f, 0f, 54f, 54f);
            s._changed = changed;
            s._released = released;
            s.Set(value);
            return s;
        }

        public void Set(float value)
        {
            _value = Mathf.Clamp01(value);
            _bar.Value = _value;
            var rt = _knob.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(_value, 0.5f);
            rt.anchoredPosition = new Vector2(27f - 54f * _value, 0f);
        }

        private void Follow(PointerEventData e)
        {
            Vector2 local;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, e.position, null, out local)) return;
            Rect r = _rect.rect;
            float v = Mathf.Clamp01((local.x - r.xMin - 27f) / Mathf.Max(1f, r.width - 54f));
            if (v < 0.03f) v = 0f;
            Set(v);
            if (_changed != null) _changed(_value);
        }

        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = false; }
        public void OnPointerDown(PointerEventData e) { Follow(e); }
        public void OnBeginDrag(PointerEventData e) { }
        public void OnDrag(PointerEventData e) { Follow(e); }
        public void OnEndDrag(PointerEventData e) { }
        public void OnPointerUp(PointerEventData e) { if (_released != null) _released(_value); }
    }

    /// <summary>Ряд взаимоисключающих кнопок.</summary>
    public sealed class UiSegments
    {
        private readonly UiButton[] _buttons;
        private readonly RectTransform _root;
        private int _selected = -1;

        public UiSegments(Transform parent, int count, float textSize, Action<int> changed)
        {
            UiShape back = Ui.Panel("Segments", parent, UiTheme.Slot(28f));
            _root = back.rectTransform;
            _buttons = new UiButton[count];
            for (int i = 0; i < count; i++)
            {
                int index = i;
                UiButton b = Ui.TextButton("Option" + i, back.transform, new ShapeStyle { radius = 22f }, "", textSize, () =>
                {
                    if (_selected == index) return;
                    Select(index);
                    changed(index);
                });
                var rt = (RectTransform)b.transform;
                rt.anchorMin = new Vector2(i / (float)count, 0f);
                rt.anchorMax = new Vector2((i + 1) / (float)count, 1f);
                rt.offsetMin = new Vector2(6f, 6f);
                rt.offsetMax = new Vector2(-6f, -6f);
                b.Content.Stretch();
                b.Label.Shrink = true;
                _buttons[i] = b;
            }
        }

        public RectTransform Rect { get { return _root; } }

        public void SetText(int index, string text) { _buttons[index].Label.Text = text; }

        public void Select(int index)
        {
            _selected = index;
            for (int i = 0; i < _buttons.Length; i++)
            {
                bool on = i == index;
                _buttons[i].Shape.Style = on
                    ? new ShapeStyle { top = UiTheme.Hex(0xA47BFF), bottom = UiTheme.Hex(0x7440E6), line = UiTheme.Hex(0xD9C4FF), radius = 22f, border = 3f, gloss = new Color32(255, 255, 255, 60) }
                    : new ShapeStyle { radius = 22f };
                _buttons[i].Label.Solid(on ? UiTheme.White : UiTheme.Muted);
            }
        }
    }

    /// <summary>Вертикально прокручиваемая область с обрезкой.</summary>
    public sealed class UiScroll
    {
        public readonly RectTransform View, Content;
        private readonly ScrollRect _scroll;

        public UiScroll(Transform parent)
        {
            UiTouchArea area = Ui.Area("Scroll", parent);
            View = area.rectTransform;
            View.gameObject.AddComponent<RectMask2D>();
            Content = Ui.Node("Content", View);
            Content.anchorMin = new Vector2(0f, 1f);
            Content.anchorMax = new Vector2(1f, 1f);
            Content.pivot = new Vector2(0.5f, 1f);
            Content.offsetMin = Content.offsetMax = Vector2.zero;
            _scroll = View.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = View;
            _scroll.content = Content;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.elasticity = 0.08f;
            _scroll.decelerationRate = 0.12f;
            _scroll.scrollSensitivity = 60f;
        }

        public void SetHeight(float height) { Content.sizeDelta = new Vector2(Content.sizeDelta.x, height); }

        public void ToTop()
        {
            _scroll.StopMovement();
            Content.anchoredPosition = new Vector2(Content.anchoredPosition.x, 0f);
        }

        /// <summary>На сколько прокручено вниз.</summary>
        public float Position { get { return Content.anchoredPosition.y; } }

        /// <summary>Докрутили до самого низа.</summary>
        public bool AtEnd { get { return Content.rect.height > View.rect.height && Position >= Content.rect.height - View.rect.height - 6f; } }
        public void JumpTo(float top)
        {
            _scroll.StopMovement();
            Tween.Kill(Content, 5);
            float max = Mathf.Max(0f, Content.rect.height - View.rect.height);
            Content.anchoredPosition = new Vector2(Content.anchoredPosition.x, Mathf.Clamp(top, 0f, max));
        }

        /// <summary>Прокрутить так, чтобы строка оказалась у верхнего края.</summary>
        public void ScrollTo(float top)
        {
            float max = Mathf.Max(0f, Content.rect.height - View.rect.height);
            float from = Content.anchoredPosition.y, to = Mathf.Clamp(top, 0f, max);
            Tween.Run(Content, 5, 0.3f, Ease.InOut, k => Content.anchoredPosition = new Vector2(Content.anchoredPosition.x, Mathf.Lerp(from, to, k)));
        }
    }
}
