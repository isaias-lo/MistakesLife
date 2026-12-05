#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El anillo de tu sueldo (D15-3h2, idea 3 del tablero): un aro partido en tramos, uno por
    /// cada parte en que se va tu sueldo y lo que te queda. Parte arriba y gira como un reloj.
    /// El color de cada tramo nunca va solo: al lado va su leyenda escrita (ver Pieces.Ring).
    /// Se dibuja con malla propia, sin imágenes, para que se pueda ver crecer al entrar.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RingGraph : MaskableGraphic
    {
        private IReadOnlyList<(float Share, Color Tint)> _slices = new List<(float, Color)>();
        private float _shown = 1f;

        /// <summary>Qué parte del radio ocupa el aro (el resto es el hueco del centro).</summary>
        public const float Band = 0.24f;

        /// <summary>El hueco entre un tramo y otro, en grados.</summary>
        public const float Gap = 2.5f;

        /// <summary>Los tramos, en orden; sus partes suman 1.</summary>
        public void Set(IReadOnlyList<(float Share, Color Tint)> slices)
        {
            _slices = slices;
            SetVerticesDirty();
        }

        /// <summary>Cuánto del aro se ve, de 0 a 1, para que se llene al entrar.</summary>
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
            Rect rect = GetPixelAdjustedRect();
            Vector2 center = rect.center;
            float outer = Mathf.Min(rect.width, rect.height) / 2f;
            float inner = outer * (1f - Band);
            float limit = 360f * _shown;
            float from = 0f;
            foreach ((float share, Color tint) in _slices)
            {
                float to = from + (360f * share);
                // Un tramo muy chico igual se ve: el hueco solo se quita si queda espacio.
                float gap = to - from > Gap * 2f && _slices.Count > 1 ? Gap / 2f : 0f;
                float start = from + gap;
                float end = Mathf.Min(to - gap, limit);
                if (end > start)
                {
                    Arc(vh, center, inner, outer, start, end, tint);
                }

                from = to;
            }
        }

        /// <summary>Un arco del aro entre dos ángulos, medidos desde arriba y en el sentido del reloj.</summary>
        private static void Arc(VertexHelper vh, Vector2 center, float inner, float outer, float start, float end, Color32 tint)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt((end - start) / 4f));
            for (int i = 0; i < steps; i++)
            {
                Vector2 a = Direction(Mathf.Lerp(start, end, i / (float)steps));
                Vector2 b = Direction(Mathf.Lerp(start, end, (i + 1) / (float)steps));
                int first = vh.currentVertCount;
                vh.AddVert(center + (a * inner), tint, Vector2.zero);
                vh.AddVert(center + (a * outer), tint, Vector2.zero);
                vh.AddVert(center + (b * outer), tint, Vector2.zero);
                vh.AddVert(center + (b * inner), tint, Vector2.zero);
                vh.AddTriangle(first, first + 1, first + 2);
                vh.AddTriangle(first, first + 2, first + 3);
            }
        }

        private static Vector2 Direction(float degrees)
        {
            float radians = (90f - degrees) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
    }
}
