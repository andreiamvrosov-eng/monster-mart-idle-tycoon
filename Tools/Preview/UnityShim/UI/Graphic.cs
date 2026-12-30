// Рисуемые элементы интерфейса: построение геометрии и очередь перестройки.
using System;
using System.Collections.Generic;

namespace UnityEngine.UI
{
    /// <summary>Накопитель вершин. Сразу раскладывает их так, как ждёт видеокарта.</summary>
    public sealed class VertexHelper
    {
        internal float[] vertex = new float[GfxCommand.VertexFloats * 256];
        internal int[] index = new int[1024];
        internal int floats, indices;

        public int currentVertCount => floats / GfxCommand.VertexFloats;
        public int currentIndexCount => indices;
        public void Clear() { floats = indices = 0; }

        public void AddVert(UIVertex v)
        {
            const float S = 1f / 255f;
            if (floats + GfxCommand.VertexFloats > vertex.Length) Array.Resize(ref vertex, vertex.Length * 2);
            float[] b = vertex;
            int k = floats;
            b[k] = v.position.x; b[k + 1] = v.position.y; b[k + 2] = v.position.z;
            b[k + 3] = 0f; b[k + 4] = 0f; b[k + 5] = -1f;
            b[k + 6] = v.color.r * S; b[k + 7] = v.color.g * S; b[k + 8] = v.color.b * S; b[k + 9] = v.color.a * S;
            b[k + 10] = v.uv0.x; b[k + 11] = v.uv0.y; b[k + 12] = v.uv0.z; b[k + 13] = v.uv0.w;
            b[k + 14] = v.uv1.x; b[k + 15] = v.uv1.y; b[k + 16] = v.uv1.z; b[k + 17] = v.uv1.w;
            b[k + 18] = v.uv2.x; b[k + 19] = v.uv2.y; b[k + 20] = v.uv2.z; b[k + 21] = v.uv2.w;
            b[k + 22] = 0f;
            floats = k + GfxCommand.VertexFloats;
        }

        public void AddTriangle(int a, int b, int c)
        {
            if (indices + 3 > index.Length) Array.Resize(ref index, index.Length * 2);
            index[indices] = a; index[indices + 1] = b; index[indices + 2] = c;
            indices += 3;
        }
    }

    /// <summary>Элемент, который рисует себя сам. Перестраивается раз за кадр и только после изменений.</summary>
    public abstract class Graphic : EventSystems.UIBehaviour
    {
        private static readonly List<Graphic> s_Dirty = new List<Graphic>();
        private static readonly VertexHelper s_Helper = new VertexHelper();
        private Color m_Color = Color.white;
        private bool m_Queued;

        public virtual Color color { get => m_Color; set { if (m_Color.Equals(value)) return; m_Color = value; SetVerticesDirty(); } }
        /// <summary>Принимает ли элемент касания.</summary>
        public virtual bool raycastTarget { get; set; } = true;
        public RectTransform rectTransform => (RectTransform)transform;
        public CanvasRenderer canvasRenderer => m_GameObject.m_Renderer;
        public virtual Material defaultMaterial => null;
        public virtual Material material { get => defaultMaterial; set { } }
        public virtual Texture mainTexture => Texture2D.whiteTexture;

        internal override void OnAttached() { base.OnAttached(); m_GameObject.m_Graphic = this; if (m_GameObject.m_Renderer is null) m_GameObject.AddComponent<CanvasRenderer>(); }
        internal override void OnDetached() { base.OnDetached(); m_GameObject.m_Graphic = null; }

        public virtual void SetVerticesDirty()
        {
            if (m_Queued || !isActiveAndEnabled) return;
            m_Queued = true;
            s_Dirty.Add(this);
        }
        public virtual void SetMaterialDirty() => SetVerticesDirty();
        public virtual void SetAllDirty() => SetVerticesDirty();

        protected override void OnEnable() { SetAllDirty(); }
        protected override void OnDisable() { canvasRenderer?.Clear(); }

        public Rect GetPixelAdjustedRect() => rectTransform.rect;

        protected virtual void UpdateGeometry()
        {
            s_Helper.Clear();
            Rect r = rectTransform.rect;
            if (r.width >= 0f && r.height >= 0f) OnPopulateMesh(s_Helper);
            canvasRenderer.Set(s_Helper, material);
        }

        protected abstract void OnPopulateMesh(VertexHelper vh);

        internal static void RebuildAll()
        {
            // Перестройка одного элемента может пометить другой, поэтому список растёт на ходу.
            for (int i = 0; i < s_Dirty.Count; i++)
            {
                Graphic g = s_Dirty[i];
                g.m_Queued = false;
                if (!g.isActiveAndEnabled) continue;
                try { g.UpdateGeometry(); } catch (Exception e) { Debug.LogException(e, g); }
            }
            s_Dirty.Clear();
        }
    }

    /// <summary>Элемент, который можно обрезать окном прокрутки.</summary>
    public abstract class MaskableGraphic : Graphic { }

    /// <summary>Обрезает всё, что внутри, по своему прямоугольнику.</summary>
    public sealed class RectMask2D : EventSystems.UIBehaviour
    {
        internal override void OnAttached() { base.OnAttached(); m_GameObject.m_Mask = this; }
        internal override void OnDetached() { base.OnDetached(); m_GameObject.m_Mask = null; }
    }
}
