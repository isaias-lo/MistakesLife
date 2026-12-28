#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Pide como mínimo una parte del alto de su padre (el bloque de un momento de Tus 17 años ocupa siempre la misma
    /// parte de la pantalla, sea cual sea el celular). Si lo de adentro necesita más, crece.
    /// </summary>
    public sealed class ShareOfHeight : LayoutElement
    {
        /// <summary>De 0 a 1, qué parte del alto del padre.</summary>
        public float Share { get; set; }

        /// <summary>Se calcula cada vez que se ordena la pantalla, con el alto que tiene el padre en ese momento.</summary>
        public override float minHeight => transform.parent is RectTransform parent ? parent.rect.height * Share : 0f;
    }
}
