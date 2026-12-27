#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El alto de una ventanita que se desliza: lo que mide su contenido, sin pasar de un máximo. Así una ventanita
    /// corta queda corta y una larga se desliza por dentro en vez de salirse de la pantalla.
    /// </summary>
    public sealed class SheetHeight : MonoBehaviour, ILayoutElement
    {
        public RectTransform? Content;

        public float Max;

        public float minWidth => -1f;

        public float preferredWidth => -1f;

        public float flexibleWidth => -1f;

        public float minHeight => preferredHeight;

        public float preferredHeight => Content == null ? 0f : Mathf.Min(LayoutUtility.GetPreferredHeight(Content), Max);

        public float flexibleHeight => 0f;

        public int layoutPriority => 10;

        public void CalculateLayoutInputHorizontal()
        {
        }

        public void CalculateLayoutInputVertical()
        {
        }
    }
}
