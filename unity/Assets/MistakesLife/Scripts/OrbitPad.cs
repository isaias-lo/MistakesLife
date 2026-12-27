#nullable enable

using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El hueco de la pantalla donde se ve la maqueta 3D: arrastrar el dedo de lado gira la
    /// cámara alrededor (una pasada de todo el ancho de la pantalla es una vuelta entera, 360°),
    /// y tocar sin arrastrar avisa dónde se tocó, para abrir el objeto que está ahí
    /// (la mesa abre Tu dinero, el celular abre el celular...).
    /// Los botones que están encima (Casa, Barrio, Trabajo) siguen recibiendo sus toques.
    /// </summary>
    public sealed class OrbitPad : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
    {
        /// <summary>La escena que gira.</summary>
        public HomeScene? Home { get; set; }

        /// <summary>Se tocó la maqueta sin arrastrar, en este punto de la pantalla (en píxeles).</summary>
        public Action<Vector2>? Tapped { get; set; }

        /// <summary>Se giró la maqueta por primera vez desde que se abrió la pantalla.</summary>
        public Action? Turned { get; set; }

        /// <summary>
        /// Se pasó el dedo rápido de lado (un manotazo corto): cambia de lugar, +1 el que sigue y -1 el de antes.
        /// Arrastrar con calma sigue girando la maqueta.
        /// </summary>
        public Action<int>? Flicked { get; set; }

        /// <summary>Lo más que dura un manotazo y cuánto de la pantalla recorre como mínimo.</summary>
        private const float FlickSeconds = 0.22f;
        private const float FlickWidth = 0.16f;

        private float _dragStart;
        private bool _turned;

        /// <summary>Pone el hueco a recibir toques: una imagen invisible que lo cubre entero.</summary>
        public static OrbitPad AddTo(RectTransform area, HomeScene home)
        {
            Image hit = area.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            OrbitPad pad = area.gameObject.AddComponent<OrbitPad>();
            pad.Home = home;
            return pad;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragStart = Time.unscaledTime;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Home == null || Screen.width <= 0)
            {
                return;
            }

            Home.Orbit(eventData.delta.x / Screen.width * 360f);
            if (!_turned)
            {
                _turned = true;
                Turned?.Invoke();
            }
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            Vector2 moved = eventData.position - eventData.pressPosition;
            if (Time.unscaledTime - _dragStart <= FlickSeconds && Mathf.Abs(moved.x) > Screen.width * FlickWidth && Mathf.Abs(moved.x) > Mathf.Abs(moved.y) * 2f)
            {
                Flicked?.Invoke(moved.x < 0f ? 1 : -1);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!eventData.dragging)
            {
                Tapped?.Invoke(eventData.position);
            }
        }
    }
}
