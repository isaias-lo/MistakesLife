#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Una flecha chica en forma de triángulo, hacia arriba (lo que sube) o hacia abajo (lo que
    /// baja). La forma dice la dirección y el color la acompaña: el color nunca va solo
    /// (D15-5, ideas 11 y 18). Malla propia, sin letras: así no depende de que la fuente tenga ▲▼.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class Pointer : MaskableGraphic
    {
        private bool _up = true;

        /// <summary>Si apunta hacia arriba (si no, hacia abajo).</summary>
        public bool Up
        {
            get => _up;
            set
            {
                _up = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            float top = _up ? r.yMax : r.yMin;
            float bottom = _up ? r.yMin : r.yMax;
            UIVertex v = UIVertex.simpleVert;
            v.color = color;
            v.position = new Vector3(r.center.x, top);
            vh.AddVert(v);
            v.position = new Vector3(r.xMax, bottom);
            vh.AddVert(v);
            v.position = new Vector3(r.xMin, bottom);
            vh.AddVert(v);
            vh.AddTriangle(0, 1, 2);
        }
    }
}
