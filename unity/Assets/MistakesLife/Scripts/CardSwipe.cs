#nullable enable

using UnityEngine;
using UnityEngine.EventSystems;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La carta de una decisión chica se desliza con el dedo (D15-7, idea 17, de Reigns): a la
    /// izquierda es la primera opción y a la derecha la segunda. Mientras la arrastras se inclina un
    /// poco hacia ese lado; si la sueltas lejos, se va y elige; si no, vuelve a su lugar. Nunca exige
    /// rapidez: los dos botones debajo hacen lo mismo (regla de accesibilidad).
    /// </summary>
    public sealed class CardSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        /// <summary>Qué tan lejos (en puntos) hay que soltarla para que elija.</summary>
        private const float Threshold = 220f;

        /// <summary>Cuánto se inclina (en grados) por cada punto que se mueve.</summary>
        private const float TiltPerPoint = -0.04f;

        private RectTransform _card = null!;
        private Vector2 _home;
        private bool _done;

        /// <summary>Se llama con 0 (izquierda) o 1 (derecha) cuando la carta se va.</summary>
        public System.Action<int> Chosen { get; set; } = _ => { };

        /// <summary>Se llama mientras se arrastra, con -1 a 1 según hacia dónde va (para marcar la opción).</summary>
        public System.Action<float> Leaning { get; set; } = _ => { };

        private void Awake()
        {
            _card = (RectTransform)transform;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _home = _card.anchoredPosition;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (_done)
            {
                return;
            }

            float scale = _card.lossyScale.x <= 0f ? 1f : _card.lossyScale.x;
            Vector2 position = _card.anchoredPosition + new Vector2(eventData.delta.x / scale, 0f);
            _card.anchoredPosition = position;
            float dx = position.x - _home.x;
            _card.localRotation = Quaternion.Euler(0f, 0f, dx * TiltPerPoint);
            Leaning(Mathf.Clamp(dx / Threshold, -1f, 1f));
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (_done)
            {
                return;
            }

            float dx = _card.anchoredPosition.x - _home.x;
            if (Mathf.Abs(dx) >= Threshold)
            {
                Throw(dx < 0f ? 0 : 1);
                return;
            }

            // No llegó: vuelve a su lugar.
            Vector2 from = _card.anchoredPosition;
            Quaternion tilt = _card.localRotation;
            Moves.Run(gameObject, 0.2f, t =>
            {
                _card.anchoredPosition = Vector2.Lerp(from, _home, t);
                _card.localRotation = Quaternion.Slerp(tilt, Quaternion.identity, t);
            });
            Leaning(0f);
        }

        /// <summary>La carta se va hacia ese lado (también al tocar un botón) y elige esa opción.</summary>
        public void Throw(int side)
        {
            if (_done)
            {
                return;
            }

            _done = true;
            Vector2 from = _card.anchoredPosition;
            Vector2 to = from + new Vector2(side == 0 ? -1400f : 1400f, 0f);
            Quaternion tiltTo = Quaternion.Euler(0f, 0f, side == 0 ? 14f : -14f);
            Moves.Run(gameObject, 0.3f, t =>
            {
                _card.anchoredPosition = Vector2.Lerp(from, to, t);
                _card.localRotation = Quaternion.Slerp(Quaternion.identity, tiltTo, t);
                if (t >= 1f)
                {
                    Chosen(side);
                }
            });
        }
    }
}
