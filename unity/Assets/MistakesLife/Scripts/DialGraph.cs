#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El dial de tu puntaje (D15-3h3, aprobado por Isaias el 03-12-2026): medio aro de izquierda
    /// a derecha partido en los tramos del país (en Chile desde 1, 400, 600 y 800), cada uno de
    /// su color, y una aguja que marca tu puntaje. El color nunca va solo: el número, la frase y
    /// la leyenda de los tramos van escritos al lado (ver Pieces.Dial). Malla propia, sin imágenes,
    /// para que la aguja suba desde cero al entrar.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class DialGraph : MaskableGraphic
    {
        private IReadOnlyList<(float From, Color Tint)> _bands = new List<(float, Color)>();
        private float _value;
        private float _shown = 1f;
        private Color _needle = Color.white;

        /// <summary>Qué parte del radio ocupa el aro.</summary>
        public const float Band = 0.2f;

        /// <summary>El hueco entre un tramo y otro, en grados.</summary>
        public const float Gap = 1.5f;

        /// <summary>Los tramos (desde qué parte del dial empieza cada uno, de 0 a 1), dónde va la aguja (de 0 a 1) y su color.</summary>
        public void Set(IReadOnlyList<(float From, Color Tint)> bands, float value, Color needle)
        {
            _bands = bands;
            _value = Mathf.Clamp01(value);
            _needle = needle;
            SetVerticesDirty();
        }

        /// <summary>Cuánto del camino hizo la aguja, de 0 a 1, para que suba al entrar.</summary>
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
            // El centro del dial va abajo al medio: el medio aro ocupa todo el ancho o todo el alto.
            float outer = Mathf.Min(rect.width / 2f, rect.height);
            Vector2 center = new Vector2(rect.center.x, rect.yMin);
            float inner = outer * (1f - Band);
            for (int i = 0; i < _bands.Count; i++)
            {
                float from = _bands[i].From;
                float to = i + 1 < _bands.Count ? _bands[i + 1].From : 1f;
                float start = (from * 180f) + (i > 0 ? Gap / 2f : 0f);
                float end = (to * 180f) - (i + 1 < _bands.Count ? Gap / 2f : 0f);
                if (end > start)
                {
                    Arc(vh, center, inner, outer, start, end, _bands[i].Tint);
                }
            }

            // La aguja: una lengüeta del centro hasta el aro, y un círculo en el centro.
            float angle = _value * _shown * 180f;
            Vector2 along = Direction(angle);
            Vector2 side = new Vector2(-along.y, along.x) * (outer * 0.035f);
            Vector2 tip = center + (along * (outer * 0.96f));
            int first = vh.currentVertCount;
            vh.AddVert(center + side, _needle, Vector2.zero);
            vh.AddVert(tip, _needle, Vector2.zero);
            vh.AddVert(center - side, _needle, Vector2.zero);
            vh.AddTriangle(first, first + 1, first + 2);
            Disc(vh, center, outer * 0.07f, _needle);
        }

        /// <summary>Un arco entre dos ángulos, medidos desde la izquierda (0) hasta la derecha (180) por arriba.</summary>
        private static void Arc(VertexHelper vh, Vector2 center, float inner, float outer, float start, float end, Color32 tint)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt((end - start) / 3f));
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

        private static void Disc(VertexHelper vh, Vector2 center, float radius, Color32 tint)
        {
            const int steps = 24;
            int middle = vh.currentVertCount;
            vh.AddVert(center, tint, Vector2.zero);
            for (int i = 0; i <= steps; i++)
            {
                float radians = i * Mathf.PI * 2f / steps;
                vh.AddVert(center + (new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * radius), tint, Vector2.zero);
                if (i > 0)
                {
                    vh.AddTriangle(middle, middle + i, middle + i + 1);
                }
            }
        }

        /// <summary>0 grados a la izquierda, 90 arriba y 180 a la derecha.</summary>
        private static Vector2 Direction(float degrees)
        {
            float radians = (180f - degrees) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
        }
    }
}
