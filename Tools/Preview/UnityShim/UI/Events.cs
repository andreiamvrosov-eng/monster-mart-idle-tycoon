// Касания интерфейса: что под пальцем, нажатие, перетаскивание, щелчок.
using System;
using System.Collections.Generic;

namespace UnityEngine.EventSystems
{
    /// <summary>Основа элементов интерфейса.</summary>
    public abstract class UIBehaviour : MonoBehaviour
    {
        protected virtual void Awake() { }
        protected virtual void OnEnable() { }
        protected virtual void OnDisable() { }
        protected virtual void OnDestroy() { }
    }

    public interface IEventSystemHandler { }
    public interface IPointerDownHandler : IEventSystemHandler { void OnPointerDown(PointerEventData e); }
    public interface IPointerUpHandler : IEventSystemHandler { void OnPointerUp(PointerEventData e); }
    public interface IPointerClickHandler : IEventSystemHandler { void OnPointerClick(PointerEventData e); }
    public interface IPointerExitHandler : IEventSystemHandler { void OnPointerExit(PointerEventData e); }
    public interface IInitializePotentialDragHandler : IEventSystemHandler { void OnInitializePotentialDrag(PointerEventData e); }
    public interface IBeginDragHandler : IEventSystemHandler { void OnBeginDrag(PointerEventData e); }
    public interface IDragHandler : IEventSystemHandler { void OnDrag(PointerEventData e); }
    public interface IEndDragHandler : IEventSystemHandler { void OnEndDrag(PointerEventData e); }
    public interface IScrollHandler : IEventSystemHandler { void OnScroll(PointerEventData e); }

    public class BaseEventData { }
    public class PointerEventData : BaseEventData
    {
        public int pointerId { get; set; }
        public Vector2 position { get; set; }
        public Vector2 delta { get; set; }
        public Vector2 pressPosition { get; set; }
        public Vector2 scrollDelta { get; set; }
        public bool dragging { get; set; }
        /// <summary>Ждать ли заметного сдвига, прежде чем начать перетаскивание.</summary>
        public bool useDragThreshold { get; set; } = true;

        // Кому достались нажатие, щелчок и перетаскивание этого пальца.
        internal GameObject over, press, click, drag;
        internal bool canClick;
    }

    /// <summary>Раздаёт касания элементам. Работает раньше игровых объектов, чтобы отклик был в том же кадре.</summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class EventSystem : UIBehaviour
    {
        public static EventSystem current { get; private set; }
        public int pixelDragThreshold { get; set; } = 10;
        private readonly Dictionary<int, PointerEventData> m_Fingers = new Dictionary<int, PointerEventData>();
        private readonly PointerEventData m_Wheel = new PointerEventData { pointerId = -1 };
        private static readonly List<Component> s_Targets = new List<Component>();

        protected override void OnEnable() { current = this; }
        protected override void OnDisable() { if (current == this) current = null; }

        private void Update()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began) Press(t);
                if (!m_Fingers.TryGetValue(t.fingerId, out PointerEventData e)) continue;
                e.delta = t.phase == TouchPhase.Began ? Vector2.zero : t.position - e.position;
                e.position = t.position;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { m_Fingers.Remove(t.fingerId); Release(e); }
                else if (e.delta != Vector2.zero) Move(e);
            }
            if (Input.mouseScrollDelta == Vector2.zero) return;
            m_Wheel.position = Input.mousePosition;
            m_Wheel.scrollDelta = Input.mouseScrollDelta;
            Send<IScrollHandler>(Owner<IScrollHandler>(At(m_Wheel.position)), m_Wheel, (h, e) => h.OnScroll(e));
        }

        private void Press(Touch t)
        {
            var e = new PointerEventData { pointerId = t.fingerId, position = t.position, pressPosition = t.position, canClick = true };
            m_Fingers[t.fingerId] = e;
            e.over = At(e.position);
            e.press = Owner<IPointerDownHandler>(e.over);
            e.click = Owner<IPointerClickHandler>(e.over);
            e.drag = Owner<IDragHandler>(e.over);
            Send<IPointerDownHandler>(e.press, e, (h, d) => h.OnPointerDown(d));
            Send<IInitializePotentialDragHandler>(e.drag, e, (h, d) => h.OnInitializePotentialDrag(d));
        }

        private void Move(PointerEventData e)
        {
            Hover(e, At(e.position));
            if (e.drag == null) return;
            if (!e.dragging)
            {
                if (e.useDragThreshold && (e.position - e.pressPosition).sqrMagnitude < (float)pixelDragThreshold * pixelDragThreshold) return;
                Send<IBeginDragHandler>(e.drag, e, (h, d) => h.OnBeginDrag(d));
                e.dragging = true;
                // Палец повёл список, а не нажал кнопку в нём: кнопку отпускаем без щелчка.
                if (e.press != e.drag) { Send<IPointerUpHandler>(e.press, e, (h, d) => h.OnPointerUp(d)); e.press = null; e.canClick = false; }
            }
            Send<IDragHandler>(e.drag, e, (h, d) => h.OnDrag(d));
        }

        private static void Release(PointerEventData e)
        {
            GameObject now = At(e.position);
            Hover(e, now);
            Send<IPointerUpHandler>(e.press, e, (h, d) => h.OnPointerUp(d));
            if (e.canClick && e.click != null && Owner<IPointerClickHandler>(now) == e.click) Send<IPointerClickHandler>(e.click, e, (h, d) => h.OnPointerClick(d));
            if (e.dragging) Send<IEndDragHandler>(e.drag, e, (h, d) => h.OnEndDrag(d));
            e.dragging = false;
            Hover(e, null);
        }

        /// <summary>Сообщает об уходе пальца всем элементам, над которыми его больше нет.</summary>
        private static void Hover(PointerEventData e, GameObject now)
        {
            GameObject old = e.over;
            e.over = now;
            if (ReferenceEquals(old, now) || old == null) return;
            for (Transform t = old.transform; t != null; t = t.parent)
            {
                if (now != null && now.transform.IsChildOf(t)) return;
                Send<IPointerExitHandler>(t.gameObject, e, (h, d) => h.OnPointerExit(d));
            }
        }

        /// <summary>Ближайший элемент вверх по дереву, который понимает такое событие.</summary>
        private static GameObject Owner<T>(GameObject g) where T : IEventSystemHandler
        {
            for (Transform t = g != null ? g.transform : null; t != null; t = t.parent) if (t.gameObject.TryGetComponent(out T h) && Live(h)) return t.gameObject;
            return null;
        }

        private static bool Live(object h) => !(h is Behaviour b) || b.isActiveAndEnabled;

        private static void Send<T>(GameObject g, PointerEventData e, Action<T, PointerEventData> call) where T : IEventSystemHandler
        {
            if (g == null) return;
            // Обработчик может удалить элементы, поэтому идём по копии списка.
            Component[] all = g.m_Components.ToArray();
            foreach (Component c in all)
            {
                if (!(c is T h) || c == null || !Live(h)) continue;
                try { call(h, e); } catch (Exception x) { Debug.LogException(x, c); }
            }
        }

        /// <summary>Самый верхний элемент под точкой экрана.</summary>
        internal static GameObject At(Vector2 p)
        {
            List<Canvas> all = Canvas.Sorted();
            for (int i = all.Count - 1; i >= 0; i--)
            {
                UI.GraphicRaycaster r = all[i].m_Raycaster;
                if (r is null || !r.isActiveAndEnabled) continue;
                GameObject hit = Hit(all[i].gameObject, p);
                if (hit is object) return hit;
            }
            return null;
        }

        private static GameObject Hit(GameObject g, Vector2 p)
        {
            if (!g.activeSelf) return null;
            CanvasGroup group = g.m_Group;
            if (group is object && group.enabled && !group.blocksRaycasts) return null;
            Transform t = g.m_Transform;
            if (g.m_Mask is object && g.m_Mask.enabled && !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)t, p)) return null;
            for (int i = t.m_Children.Count - 1; i >= 0; i--)
            {
                GameObject hit = Hit(t.m_Children[i].m_GameObject, p);
                if (hit is object) return hit;
            }
            UI.Graphic own = g.m_Graphic;
            return own is object && own.raycastTarget && own.enabled && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)t, p) ? g : null;
        }
    }

    /// <summary>В Unity этот компонент читает касания; здесь их читает сам EventSystem.</summary>
    public sealed class StandaloneInputModule : UIBehaviour { }
}

namespace UnityEngine.UI
{
    /// <summary>Отметка «этот холст принимает касания».</summary>
    public sealed class GraphicRaycaster : EventSystems.UIBehaviour
    {
        internal override void OnAttached() { base.OnAttached(); GetComponent<Canvas>().m_Raycaster = this; }
    }
}
