#nullable enable

using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Un gráfico de línea como el de las apps de bolsa (pedido de Isaias del 04-12-2026): la
    /// línea de los cierres de izquierda a derecha, un relleno suave bajo la línea, una línea
    /// cortada a la altura de donde partió el periodo (para ver de un vistazo si quedó arriba o
    /// abajo) y un punto en el último cierre. Se dibuja con el ancho que le toque, sin
    /// animaciones (nada se mueve ni parpadea). Lo que significa (sube o baja, cuánto, el máximo
    /// y el mínimo) va siempre escrito al lado: la línea sola nunca dice nada. Los hechos de una
    /// empresa van como un punto con anillo sobre la línea y su número encima (o debajo, si el
    /// punto está muy arriba); la lista con palabras va bajo el gráfico.
    /// </summary>
    public sealed class LineChart : MaskableGraphic
    {
        /// <summary>Qué tan visible es el relleno bajo la línea, arriba (abajo se desvanece del todo).</summary>
        private const float FillAlpha = 0.22f;

        private readonly List<double> _values = new List<double>();
        private readonly List<(int Index, RectTransform Label)> _marks = new List<(int Index, RectTransform Label)>();
        private Color _baseline = Color.clear;
        private Color _mark = Color.clear;
        private float _thickness = 5f;

        /// <summary>
        /// Arma un gráfico del alto pedido dentro de <paramref name="parent"/>. La línea va en
        /// <paramref name="line"/> (el relleno, en el mismo color más suave) y la línea cortada
        /// de partida en <paramref name="baseline"/>.
        /// </summary>
        public static LineChart Create(Transform parent, IReadOnlyList<double> values, Color line, Color baseline, float height,
            IReadOnlyList<(int Index, string Label)>? marks = null, Color? markColor = null)
        {
            RectTransform rect = UiFactory.Child(parent, "Gráfico de línea");
            LayoutElement size = rect.gameObject.AddComponent<LayoutElement>();
            size.preferredHeight = size.minHeight = height;
            size.flexibleWidth = 1;
            // Unity no siempre agrega solo el CanvasRenderer al armar la pantalla por código
            // (en las capturas faltaba): se agrega antes, a mano.
            if (rect.GetComponent<CanvasRenderer>() == null)
            {
                rect.gameObject.AddComponent<CanvasRenderer>();
            }

            LineChart chart = rect.gameObject.AddComponent<LineChart>();
            chart.raycastTarget = false;
            chart.color = line;
            chart._baseline = baseline;
            chart._thickness = Mathf.Max(4f, height / 60f);
            chart._values.AddRange(values);
            chart._mark = markColor ?? line;
            foreach ((int index, string text) in marks ?? Array.Empty<(int, string)>())
            {
                if (index < 0 || index >= values.Count)
                {
                    continue;
                }

                TextMeshProUGUI label = UiFactory.Label(rect, text, TextSize.Note, chart._mark, FontStyles.Bold, Face.Mono);
                label.alignment = TextAlignmentOptions.Center;
                RectTransform labelRect = label.rectTransform;
                labelRect.anchorMin = labelRect.anchorMax = Vector2.zero;
                labelRect.pivot = new Vector2(0.5f, 0.5f);
                labelRect.sizeDelta = new Vector2(90f, 40f);
                chart._marks.Add((index, labelRect));
            }

            chart.PlaceLabels();
            chart.SetVerticesDirty();
            return chart;
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_values.Count < 2)
            {
                return;
            }

            Rect area = rectTransform.rect;
            float margin = _thickness * 2f;
            Vector2[] points = Points(area, margin);

            // El relleno: de la línea hacia abajo, más suave mientras más abajo.
            Color top = new Color(color.r, color.g, color.b, FillAlpha * color.a);
            Color bottom = new Color(color.r, color.g, color.b, 0f);
            for (int i = 0; i < points.Length - 1; i++)
            {
                Quad(vh, points[i], points[i + 1], new Vector2(points[i + 1].x, area.yMin), new Vector2(points[i].x, area.yMin), top, top, bottom, bottom);
            }

            // La línea cortada de donde partió el periodo.
            float start = points[0].y;
            const float dash = 16f;
            const float gap = 12f;
            float thin = Mathf.Max(2f, _thickness * 0.45f);
            for (float x = area.xMin + margin; x < area.xMax - margin; x += dash + gap)
            {
                float end = Mathf.Min(x + dash, area.xMax - margin);
                Quad(vh, new Vector2(x, start + (thin / 2)), new Vector2(end, start + (thin / 2)), new Vector2(end, start - (thin / 2)), new Vector2(x, start - (thin / 2)),
                    _baseline, _baseline, _baseline, _baseline);
            }

            // La línea: un trazo por tramo y un cuadradito en cada unión para que no queden cortes.
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 along = (points[i + 1] - points[i]).normalized;
                Vector2 side = new Vector2(-along.y, along.x) * (_thickness / 2);
                Quad(vh, points[i] + side, points[i + 1] + side, points[i + 1] - side, points[i] - side, color, color, color, color);
                Dot(vh, points[i], _thickness / 2, color);
            }

            // El último cierre, con un punto más grande.
            Dot(vh, points[points.Length - 1], _thickness * 1.6f, color);

            // Los hechos: un anillo (punto grande del color de la marca con el centro del color de la línea).
            foreach ((int index, RectTransform _) in _marks)
            {
                Dot(vh, points[index], _thickness * 2.2f, _mark);
                Dot(vh, points[index], _thickness * 1.1f, color);
            }
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            PlaceLabels();
        }

        /// <summary>Pone cada número sobre su marca (debajo si la marca está en el cuarto de arriba).</summary>
        private void PlaceLabels()
        {
            if (_values.Count < 2 || _marks.Count == 0)
            {
                return;
            }

            Rect area = rectTransform.rect;
            float margin = _thickness * 2f;
            Vector2[] points = Points(area, margin);
            float gap = (_thickness * 2.2f) + 22f;
            foreach ((int index, RectTransform label) in _marks)
            {
                Vector2 point = points[index] - new Vector2(area.xMin, area.yMin);
                bool high = point.y > area.height * 0.75f;
                label.anchoredPosition = new Vector2(Mathf.Clamp(point.x, 30f, Mathf.Max(30f, area.width - 30f)), point.y + (high ? -gap : gap));
            }
        }

        /// <summary>Dónde cae cada cierre dentro del rectángulo (de izquierda a derecha, del más bajo al más alto).</summary>
        private Vector2[] Points(Rect area, float margin)
        {
            double low = double.MaxValue;
            double high = double.MinValue;
            foreach (double value in _values)
            {
                low = Math.Min(low, value);
                high = Math.Max(high, value);
            }

            var points = new Vector2[_values.Count];
            for (int i = 0; i < _values.Count; i++)
            {
                float x = area.xMin + margin + ((area.width - (2 * margin)) * i / (_values.Count - 1));
                points[i] = new Vector2(x, Height(area, margin, _values[i], low, high));
            }

            return points;
        }

        private static float Height(Rect area, float margin, double value, double low, double high)
        {
            float fraction = high - low < 1e-9 ? 0.5f : (float)((value - low) / (high - low));
            return area.yMin + margin + ((area.height - (2 * margin)) * fraction);
        }

        private static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
        {
            int first = vh.currentVertCount;
            vh.AddVert(a, ca, Vector2.zero);
            vh.AddVert(b, cb, Vector2.zero);
            vh.AddVert(c, cc, Vector2.zero);
            vh.AddVert(d, cd, Vector2.zero);
            vh.AddTriangle(first, first + 1, first + 2);
            vh.AddTriangle(first + 2, first + 3, first);
        }

        /// <summary>Un punto redondo (un polígono de 16 lados).</summary>
        private static void Dot(VertexHelper vh, Vector2 center, float radius, Color fill)
        {
            const int sides = 16;
            int first = vh.currentVertCount;
            vh.AddVert(center, fill, Vector2.zero);
            for (int i = 0; i <= sides; i++)
            {
                float angle = Mathf.PI * 2f * i / sides;
                vh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, fill, Vector2.zero);
            }

            for (int i = 1; i <= sides; i++)
            {
                vh.AddTriangle(first, first + i, first + i + 1);
            }
        }
    }
}
