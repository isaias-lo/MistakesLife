#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Una línea que une puntos de izquierda a derecha (la de tu plata mes a mes, D15-3h). Las
    /// alturas van de 0 a 1; un punto se puede marcar con un cuadrado de otro color. Se dibuja
    /// con el tamaño que le da la pantalla, así sirve en cualquier celular.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LineGraph : MaskableGraphic
    {
        private IReadOnlyList<double> _heights = new List<double>();
        private int _marked = -1;
        private Color _markColor = Color.white;
        private float _shown = 1f;

        /// <summary>Grosor de la línea.</summary>
        public const float Thickness = 6f;

        /// <summary>Lado del cuadrado que marca un punto.</summary>
        public const float MarkSize = 22f;

        public void Set(IReadOnlyList<double> heights, int marked, Color markColor)
        {
            _heights = heights;
            _marked = marked;
            _markColor = markColor;
            SetVerticesDirty();
        }

        /// <summary>Cuánto de la línea se ve, de 0 a 1, para que se dibuje de izquierda a derecha al entrar.</summary>
        public float Shown
        {
            get => _shown;
            set
            {
                _shown = Mathf.Clamp01(value);
                SetVerticesDirty();
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int count = _heights.Count;
            if (count < 2)
            {
                return;
            }

            Rect rect = GetPixelAdjustedRect();
            float pad = MarkSize / 2f;
            float width = rect.width - (pad * 2f);
            float height = rect.height - (pad * 2f);
            Vector2 Point(int i) => new Vector2(
                rect.xMin + pad + (width * i / (count - 1)),
                rect.yMin + pad + (height * (float)_heights[i]));

            float reach = _shown * (count - 1);
            for (int i = 0; i < count - 1 && i < reach; i++)
            {
                Vector2 from = Point(i);
                Vector2 to = Point(i + 1);
                float part = Mathf.Clamp01(reach - i);
                to = Vector2.Lerp(from, to, part);
                Vector2 side = (to - from).normalized;
                side = new Vector2(-side.y, side.x) * (Thickness / 2f);
                Quad(vh, from - side, from + side, to + side, to - side, color);
            }

            if (_marked >= 0 && _marked < count && _marked <= reach)
            {
                Vector2 at = Point(_marked);
                float half = MarkSize / 2f;
                Quad(vh, at + new Vector2(-half, -half), at + new Vector2(-half, half), at + new Vector2(half, half), at + new Vector2(half, -half), _markColor);
            }
        }

        private static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 tint)
        {
            int start = vh.currentVertCount;
            vh.AddVert(a, tint, Vector2.zero);
            vh.AddVert(b, tint, Vector2.zero);
            vh.AddVert(c, tint, Vector2.zero);
            vh.AddVert(d, tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
