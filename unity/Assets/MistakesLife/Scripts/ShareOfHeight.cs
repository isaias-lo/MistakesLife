#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Pide como mínimo una parte del alto de su padre (el bloque de un momento de Tus 17 años ocupa siempre la misma
    /// parte de la pantalla, sea cual sea el celular). Si lo de adentro necesita más, crece.
    /// </summary>
    public sealed class ShareOfHeight : MonoBehaviour, ILayoutElement
    {
        /// <summary>De 0 a 1, qué parte del alto del padre.</summary>
        public float Share { get; set; }

        public float minWidth => -1f;
        public float preferredWidth => -1f;
        public float flexibleWidth => -1f;
        public float minHeight => transform.parent is RectTransform parent ? parent.rect.height * Share : 0f;
        public float preferredHeight => -1f;
        public float flexibleHeight => -1f;
        public int layoutPriority => 1;

        public void CalculateLayoutInputHorizontal()
        {
        }

        public void CalculateLayoutInputVertical()
        {
        }
    }
}
