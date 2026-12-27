#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Un bloque de color con el borde de arriba en diagonal (más alto a la derecha), como el corte entre las
    /// dos vidas del menú. Es el fondo de cada momento de Tus 17 años. Malla propia: se ve nítido en cualquier
    /// celular y no necesita una imagen.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SlantBlock : MaskableGraphic
    {
        private float _slant = 160f;

        /// <summary>Cuánto más abajo parte el borde a la izquierda que a la derecha.</summary>
        public float Slant
        {
            get => _slant;
            set
            {
                _slant = value;
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            UIVertex v = UIVertex.simpleVert;
            v.color = color;
            v.position = new Vector3(r.xMin, r.yMin);
            vh.AddVert(v);
            v.position = new Vector3(r.xMin, r.yMax - _slant);
            vh.AddVert(v);
            v.position = new Vector3(r.xMax, r.yMax);
            vh.AddVert(v);
            v.position = new Vector3(r.xMax, r.yMin);
            vh.AddVert(v);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }
}
