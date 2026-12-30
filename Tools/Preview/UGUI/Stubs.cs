// Замены тех частей uGUI, которые игре не нужны (старый Text, мультиэкранность).
namespace UnityEngine.UI
{
    public class Text : MaskableGraphic { public string text { get; set; } }
    internal static class MultipleDisplayUtilities
    {
        public static bool GetRelativeMousePositionForDrag(EventSystems.PointerEventData e, ref Vector2 p) { p = e.position; return true; }
        internal static Vector3 GetRelativeMousePositionForRaycast(EventSystems.PointerEventData e) => e.position;
        public static Vector3 RelativeMouseAtScaled(Vector2 p, int d) => p;
    }
}
