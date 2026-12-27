#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El alto de una ventanita que se desliza: lo que mide su contenido, sin pasar de un máximo. Así una ventanita
    /// corta queda corta y una larga se desliza por dentro en vez de salirse de la pantalla.
    /// </summary>
    public sealed class SheetHeight : LayoutElement
    {
        public RectTransform? Content { get; set; }

        public float Max { get; set; }

        public override float minHeight
        {
            get => preferredHeight;
            set => base.minHeight = value;
        }

        public override float preferredHeight
        {
            get => Content == null ? 0f : Mathf.Min(LayoutUtility.GetPreferredHeight(Content), Max);
            set => base.preferredHeight = value;
        }
    }
}
