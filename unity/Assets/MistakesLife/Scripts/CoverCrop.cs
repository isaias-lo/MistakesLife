#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Hace que una imagen (o un video) llene su rectángulo sin estirarse, recortando lo que sobra,
    /// como una foto que se mete en un marco. <see cref="FocusY"/> dice qué parte del alto se
    /// queda a la vista: 0 deja el borde de abajo, 1 el de arriba, 0,5 el centro.
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public sealed class CoverCrop : MonoBehaviour
    {
        /// <summary>Ancho dividido por alto de la imagen original.</summary>
        public float SourceAspect = 1f;

        /// <summary>Qué parte del alto se ve cuando hay que recortar arriba y abajo.</summary>
        public float FocusY = 0.5f;

        private RawImage? _image;
        private Vector2 _lastSize;

        private void OnEnable()
        {
            _image = GetComponent<RawImage>();
            Fit();
        }

        private void OnRectTransformDimensionsChange() => Fit();

        private void LateUpdate()
        {
            Vector2 size = ((RectTransform)transform).rect.size;
            if (size != _lastSize)
            {
                Fit();
            }
        }

        private void Fit()
        {
            if (_image == null)
            {
                return;
            }

            Vector2 size = ((RectTransform)transform).rect.size;
            _lastSize = size;
            if (size.x <= 0f || size.y <= 0f || SourceAspect <= 0f)
            {
                return;
            }

            float frameAspect = size.x / size.y;
            if (frameAspect >= SourceAspect)
            {
                // El marco es más ancho: se ve todo el ancho y se recorta arriba y abajo.
                float visible = SourceAspect / frameAspect;
                _image.uvRect = new Rect(0f, (1f - visible) * Mathf.Clamp01(FocusY), 1f, visible);
            }
            else
            {
                // El marco es más alto: se ve todo el alto y se recorta a los lados, parejo.
                float visible = frameAspect / SourceAspect;
                _image.uvRect = new Rect((1f - visible) * 0.5f, 0f, visible, 1f);
            }
        }
    }
}
