#nullable enable

using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Filtros para daltonismo (idea 35, boceto CF2 de Configuración): una capa transparente encima de todo
    /// que toma lo que ya se dibujó (pantallas, apps y la escena 3D) y le corrige los colores con el
    /// sombreador <c>Resources/Shaders/FiltroDeColor.shader</c>. Corrige, no simula: lo que una persona con
    /// daltonismo no distingue (por ejemplo, el verde de "lo que ganas" y el rojo de "lo malo") se corre a
    /// colores que sí distingue (el método "daltonize" de Fidaner, Lin y Ozguven, con la simulación de
    /// Viénot, Brettel y Mollon). No toca las reglas del juego ni los colores guardados en <see cref="Theme"/>.
    /// La capa no recibe toques: todo lo de abajo se sigue tocando igual.
    /// </summary>
    public static class ScreenFilter
    {
        private static GameObject? _layer;
        private static Material? _material;

        /// <summary>El filtro que se ve ahora.</summary>
        public static ColorFilterMode Current { get; private set; }

        /// <summary>Pone o quita el filtro de color de toda la pantalla.</summary>
        public static void Set(ColorFilterMode mode)
        {
            Current = mode;
            if (mode == ColorFilterMode.None)
            {
                if (_layer != null)
                {
                    _layer.SetActive(false);
                }

                return;
            }

            if (_layer == null)
            {
                Build();
            }

            if (_layer == null || _material == null)
            {
                return;
            }

            _material.SetFloat("_Mode", (int)mode);
            _layer.SetActive(true);
        }

        private static void Build()
        {
            Shader? shader = Resources.Load<Shader>("Shaders/FiltroDeColor");
            if (shader == null || !shader.isSupported)
            {
                // Un celular que no puede con el sombreador se queda con los colores como vienen.
                return;
            }

            _material = new Material(shader);
            _layer = new GameObject("Filtro de color");
            if (Application.isPlaying)
            {
                Object.DontDestroyOnLoad(_layer);
            }

            Canvas canvas = _layer.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.overrideSorting = true;
            canvas.sortingOrder = short.MaxValue;

            RectTransform cover = UiFactory.Child(_layer.transform, "Capa");
            UiFactory.Stretch(cover);
            Image image = cover.gameObject.AddComponent<Image>();
            image.material = _material;
            image.raycastTarget = false;
        }
    }
}
