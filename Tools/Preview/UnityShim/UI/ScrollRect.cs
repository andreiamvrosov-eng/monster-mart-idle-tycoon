// Прокрутка: за пальцем, по инерции и с упругим краем.
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
    public sealed class ScrollRect : UIBehaviour, IInitializePotentialDragHandler, IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        public enum MovementType { Unrestricted, Elastic, Clamped }
        private Vector2 m_Velocity, m_Grab, m_Last;
        private bool m_Dragging;

        public RectTransform viewport { get; set; }
        public RectTransform content { get; set; }
        public bool horizontal { get; set; } = true;
        public bool vertical { get; set; } = true;
        public MovementType movementType { get; set; } = MovementType.Elastic;
        /// <summary>За сколько секунд примерно возвращается оттянутый край.</summary>
        public float elasticity { get; set; } = 0.1f;
        /// <summary>Какая доля скорости остаётся через секунду.</summary>
        public float decelerationRate { get; set; } = 0.135f;
        public float scrollSensitivity { get; set; } = 1f;
        public bool inertia { get; set; } = true;
        public Vector2 velocity { get => m_Velocity; set => m_Velocity = value; }
        public void StopMovement() { m_Velocity = Vector2.zero; }

        private RectTransform View => viewport != null ? viewport : (RectTransform)transform;

        public void OnInitializePotentialDrag(PointerEventData e) { m_Velocity = Vector2.zero; }

        public void OnBeginDrag(PointerEventData e)
        {
            if (content == null) return;
            m_Grab = content.anchoredPosition - Local(e);
            m_Last = content.anchoredPosition;
            m_Dragging = true;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!m_Dragging) return;
            Vector2 now = content.anchoredPosition, want = m_Grab + Local(e);
            if (!horizontal) want.x = now.x;
            if (!vertical) want.y = now.y;
            Vector2 back = Excess(want - now), size = View.rect.size;
            if (movementType == MovementType.Clamped) want += back;
            else if (movementType == MovementType.Elastic) want += back - new Vector2(Stretch(back.x, size.x), Stretch(back.y, size.y));
            content.anchoredPosition = want;
        }

        public void OnEndDrag(PointerEventData e) { m_Dragging = false; }

        public void OnScroll(PointerEventData e)
        {
            if (content == null) return;
            Vector2 step = Vector2.zero;
            if (vertical) step.y = -e.scrollDelta.y * scrollSensitivity;
            else if (horizontal) step.x = e.scrollDelta.y * scrollSensitivity;
            content.anchoredPosition += step + Excess(step);
            m_Velocity = Vector2.zero;
        }

        /// <summary>Чем дальше тянут за край, тем сильнее он сопротивляется: никогда не уходит дальше размера окна.</summary>
        private static float Stretch(float over, float size)
        {
            if (size <= 0f || over == 0f) return 0f;
            float pull = Mathf.Abs(over);
            return Mathf.Sign(over) * size * (1f - 1f / (pull * 0.55f / size + 1f));
        }

        private Vector2 Local(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(View, e.position, null, out Vector2 p);
            return p;
        }

        /// <summary>На сколько нужно сдвинуть содержимое, чтобы оно снова закрывало окно.</summary>
        private Vector2 Excess(Vector2 shift)
        {
            if (movementType == MovementType.Unrestricted) return Vector2.zero;
            Rect view = View.rect, body = content.rect;
            Vector3 at = content.localPosition, scale = content.localScale;
            return new Vector2(
                horizontal ? Excess(at.x + shift.x + body.xMin * scale.x, body.width * scale.x, view.xMin, view.width, content.pivot.x) : 0f,
                vertical ? Excess(at.y + shift.y + body.yMin * scale.y, body.height * scale.y, view.yMin, view.height, content.pivot.y) : 0f);
        }

        private static float Excess(float from, float length, float viewFrom, float viewLength, float pivot)
        {
            // Короткое содержимое прижимается к своей опорной стороне: у списков это верх.
            if (length <= viewLength) return viewFrom + (viewLength - length) * pivot - from;
            if (from > viewFrom) return viewFrom - from;
            float end = from + length, viewEnd = viewFrom + viewLength;
            return end < viewEnd ? viewEnd - end : 0f;
        }

        private void LateUpdate()
        {
            if (content == null) return;
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            Vector2 now = content.anchoredPosition;
            if (m_Dragging)
            {
                if (inertia) m_Velocity = Vector2.Lerp(m_Velocity, (now - m_Last) / dt, Mathf.Clamp01(dt * 10f));
                m_Last = now;
                return;
            }
            Vector2 back = Excess(Vector2.zero);
            if (back == Vector2.zero && m_Velocity == Vector2.zero) return;
            Axis(ref now.x, ref m_Velocity.x, back.x, dt);
            Axis(ref now.y, ref m_Velocity.y, back.y, dt);
            content.anchoredPosition = now;
            if (movementType == MovementType.Clamped) content.anchoredPosition += Excess(Vector2.zero);
            m_Last = now;
        }

        private void Axis(ref float at, ref float speed, float back, float dt)
        {
            if (movementType == MovementType.Elastic && back != 0f)
            {
                float target = at + back;
                at = Mathf.SmoothDamp(at, target, ref speed, elasticity, float.PositiveInfinity, dt);
                if (Mathf.Abs(target - at) < 0.5f && Mathf.Abs(speed) < 5f) { at = target; speed = 0f; }
                return;
            }
            speed = inertia ? speed * Mathf.Pow(decelerationRate, dt) : 0f;
            if (Mathf.Abs(speed) < 1f) speed = 0f;
            at += speed * dt;
        }
    }
}
