#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Tu firma en tinta (idea 34): dibuja los trazos (puntos de 0 a 1 dentro del recuadro) como una
    /// línea de lápiz. Si <see cref="Drawable"/> está activo, se traza con el dedo: cada vez que levantas
    /// el dedo empieza un trazo nuevo. No exige rapidez: se puede trazar lento y borrar.
    /// </summary>
    public sealed class SignatureInk : MaskableGraphic, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private readonly List<List<Vector2>> _strokes = new List<List<Vector2>>();
        private List<Vector2>? _current;

        /// <summary>Grosor del trazo.</summary>
        public const float Thickness = 5f;

        /// <summary>Si se puede trazar con el dedo (el recuadro para firmar) o solo se muestra (en un papel).</summary>
        public bool Drawable { get; set; }

        /// <summary>Los trazos, cada punto de 0 a 1 dentro del recuadro (y hacia arriba).</summary>
        public IReadOnlyList<IReadOnlyList<(float X, float Y)>> Strokes()
        {
            var strokes = new List<IReadOnlyList<(float X, float Y)>>();
            foreach (List<Vector2> stroke in _strokes)
            {
                var points = new List<(float X, float Y)>();
                foreach (Vector2 point in stroke)
                {
                    points.Add((point.x, point.y));
                }

                strokes.Add(points);
            }

            return strokes;
        }

        /// <summary>Pone los trazos que se guardaron.</summary>
        public void Set(IReadOnlyList<IReadOnlyList<(float X, float Y)>> strokes)
        {
            _strokes.Clear();
            foreach (IReadOnlyList<(float X, float Y)> stroke in strokes)
            {
                var points = new List<Vector2>();
                foreach ((float x, float y) in stroke)
                {
                    points.Add(new Vector2(x, y));
                }

                _strokes.Add(points);
            }

            SetVerticesDirty();
        }

        /// <summary>Borra todo para volver a trazar.</summary>
        public void Clear()
        {
            _strokes.Clear();
            _current = null;
            SetVerticesDirty();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Drawable)
            {
                return;
            }

            _current = new List<Vector2>();
            _strokes.Add(_current);
            Add(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Drawable && _current != null)
            {
                Add(eventData);
            }
        }

        public void OnPointerUp(PointerEventData eventData) => _current = null;

        private void Add(PointerEventData eventData)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out Vector2 local))
            {
                return;
            }

            Rect rect = rectTransform.rect;
            var point = new Vector2(Mathf.Clamp01((local.x - rect.xMin) / rect.width), Mathf.Clamp01((local.y - rect.yMin) / rect.height));
            if (_current!.Count > 0 && (_current[_current.Count - 1] - point).sqrMagnitude < 0.00002f)
            {
                return;
            }

            _current.Add(point);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = GetPixelAdjustedRect();
            Vector2 At(Vector2 point) => new Vector2(rect.xMin + (point.x * rect.width), rect.yMin + (point.y * rect.height));
            float half = Thickness / 2f;
            foreach (List<Vector2> stroke in _strokes)
            {
                if (stroke.Count == 1)
                {
                    Vector2 dot = At(stroke[0]);
                    Quad(vh, dot + new Vector2(-half, -half), dot + new Vector2(-half, half), dot + new Vector2(half, half), dot + new Vector2(half, -half));
                    continue;
                }

                for (int i = 0; i < stroke.Count - 1; i++)
                {
                    Vector2 from = At(stroke[i]);
                    Vector2 to = At(stroke[i + 1]);
                    Vector2 along = (to - from).normalized;
                    Vector2 side = new Vector2(-along.y, along.x) * half;

                    // Se alarga medio grosor en cada punta para que las uniones no queden cortadas.
                    from -= along * half;
                    to += along * half;
                    Quad(vh, from - side, from + side, to + side, to - side);
                }
            }
        }

        private void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            int start = vh.currentVertCount;
            Color32 tint = color;
            vh.AddVert(a, tint, Vector2.zero);
            vh.AddVert(b, tint, Vector2.zero);
            vh.AddVert(c, tint, Vector2.zero);
            vh.AddVert(d, tint, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
