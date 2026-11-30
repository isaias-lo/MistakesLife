#nullable enable

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Una fila que se desliza de lado (por ejemplo, los rubros del portal de empleo) dentro de una
    /// pantalla que se desliza hacia abajo. Si el dedo se mueve más hacia arriba o abajo que de lado,
    /// el movimiento pasa a la pantalla de afuera, así nunca se traba al bajar.
    /// </summary>
    public sealed class SideScroll : ScrollRect
    {
        private ScrollRect? _outer;
        private bool _toOuter;

        protected override void Start()
        {
            base.Start();
            _outer = transform.parent != null ? transform.parent.GetComponentInParent<ScrollRect>() : null;
        }

        public override void OnInitializePotentialDrag(PointerEventData eventData)
        {
            _outer?.OnInitializePotentialDrag(eventData);
            base.OnInitializePotentialDrag(eventData);
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
            _toOuter = _outer != null && Mathf.Abs(eventData.delta.y) > Mathf.Abs(eventData.delta.x);
            if (_toOuter)
            {
                _outer!.OnBeginDrag(eventData);
            }
            else
            {
                base.OnBeginDrag(eventData);
            }
        }

        public override void OnDrag(PointerEventData eventData)
        {
            if (_toOuter)
            {
                _outer!.OnDrag(eventData);
            }
            else
            {
                base.OnDrag(eventData);
            }
        }

        public override void OnEndDrag(PointerEventData eventData)
        {
            if (_toOuter)
            {
                _outer!.OnEndDrag(eventData);
            }
            else
            {
                base.OnEndDrag(eventData);
            }

            _toOuter = false;
        }

        public override void OnScroll(PointerEventData data)
        {
            // La rueda del ratón baja la pantalla de afuera.
            if (_outer != null)
            {
                _outer.OnScroll(data);
            }
            else
            {
                base.OnScroll(data);
            }
        }
    }
}
