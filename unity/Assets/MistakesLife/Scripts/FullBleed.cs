#nullable enable

using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Estira un fondo hasta los bordes de la pantalla aunque viva dentro de la zona segura (<see cref="SafeArea"/>):
    /// los textos y botones esquivan la cámara del celular, pero la imagen llena todo.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class FullBleed : MonoBehaviour
    {
        private readonly Vector3[] _screen = new Vector3[4];
        private readonly Vector3[] _room = new Vector3[4];

        private void OnEnable() => Fit();

        private void LateUpdate() => Fit();

        private void Fit()
        {
            Canvas? canvas = GetComponentInParent<Canvas>();
            if (canvas == null || !(transform.parent is RectTransform parent))
            {
                return;
            }

            ((RectTransform)canvas.rootCanvas.transform).GetWorldCorners(_screen);
            parent.GetWorldCorners(_room);
            var rect = (RectTransform)transform;
            Vector2 min = parent.InverseTransformVector(_screen[0] - _room[0]);
            Vector2 max = parent.InverseTransformVector(_screen[2] - _room[2]);
            if (rect.offsetMin != min || rect.offsetMax != max)
            {
                rect.offsetMin = min;
                rect.offsetMax = max;
            }
        }
    }
}
