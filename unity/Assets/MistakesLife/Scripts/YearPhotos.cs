#nullable enable

using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La foto del año (D15-6g, idea 26 aprobada por Isaias el 06-12-2026, de los recuerdos de
    /// Google Fotos): el momento que más marcó cada año, en 3D, para la línea de tu vida. Se arma
    /// lejos de la escena el mismo lugar que se ve en una salida (OutingBuilder: el modelo de
    /// Blender "salida.&lt;forma&gt;"), contigo y con la persona de ese momento con la edad que tenían
    /// ese año, y una cámara propia le saca la foto una sola vez. Solo dibuja lo que da el núcleo
    /// (LifePresenter.YearPhoto).
    /// </summary>
    public sealed class YearPhotos
    {
        /// <summary>Capa propia: solo la ven la cámara y la luz de estas fotos (29 viviendas, 28 tu pieza).</summary>
        private const int Layer = 27;

        /// <summary>Lejos de todo, y lejos de los otros estudios de fotos.</summary>
        private static readonly Vector3 Studio = new Vector3(0f, -1500f, 0f);

        /// <summary>Desde dónde mira la cámara: de frente y desde la derecha, donde el lugar no tiene muro (como las salidas).</summary>
        private static readonly Vector3 LookFrom = new Vector3(0.45f, 0.42f, -1f).normalized;

        /// <summary>Adónde mira: a la altura del pecho de las personas, que están adelante.</summary>
        private static readonly Vector3 LookAt = new Vector3(0f, 0.8f, -0.9f);

        private const float Distance = 4.6f;

        /// <summary>El fondo de la foto, fuera de los muros del lugar.</summary>
        private static readonly Color Background = new Color(0.18f, 0.16f, 0.14f);

        /// <summary>Cuántas fotos se guardan antes de botarlas todas y empezar de nuevo.</summary>
        private const int MaxKept = 40;

        private readonly int _width;
        private readonly int _height;
        private readonly Transform _root;
        private readonly Camera _camera;
        private readonly Dictionary<string, RenderTexture> _done = new Dictionary<string, RenderTexture>();

        /// <param name="owner">Dueño de las figuras y la cámara: al destruirlo se va todo.</param>
        public YearPhotos(Transform owner)
            : this(owner, 800, 520, Background, 0f)
        {
        }

        /// <summary>Fotos de otra forma, como las de pantalla completa de Tus 17 años.</summary>
        /// <param name="lower">Cuánto más abajo mira la cámara: deja a las personas en la parte de arriba de la foto.</param>
        public YearPhotos(Transform owner, int width, int height, Color background, float lower)
        {
            _width = width;
            _height = height;
            _root = new GameObject("Fotos de cada año").transform;
            _root.SetParent(owner, false);
            _root.position = Studio;
            _camera = new GameObject("Camara de las fotos del año").AddComponent<Camera>();
            _camera.transform.SetParent(_root, false);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = background;
            _camera.cullingMask = 1 << Layer;
            _camera.fieldOfView = 32f;
            _camera.enabled = false;
            _camera.transform.localPosition = LookAt + (LookFrom * Distance);
            _camera.transform.LookAt(_root.TransformPoint(LookAt + new Vector3(0f, -lower, 0f)));

            // Luz propia, que solo alumbra esta capa: la foto se ve igual de día o de noche en el juego.
            Light sun = new GameObject("Luz de las fotos del año").AddComponent<Light>();
            sun.transform.SetParent(_root, false);
            sun.type = LightType.Directional;
            sun.intensity = 0.85f;
            sun.cullingMask = 1 << Layer;
            sun.transform.rotation = Quaternion.Euler(45f, -25f, 0f);

            foreach (Camera other in Camera.allCameras)
            {
                if (other != _camera)
                {
                    other.cullingMask &= ~(1 << Layer);
                }
            }
        }

        /// <summary>La foto de ese año (se saca una sola vez por lugar, personas y edades).</summary>
        public Texture Get(YearPhotoView year)
        {
            if (_done.TryGetValue(year.Key, out RenderTexture? photo))
            {
                return photo;
            }

            if (_done.Count >= MaxKept)
            {
                Clear();
            }

            photo = new RenderTexture(_width, _height, 16) { antiAliasing = 4, name = "Foto del año " + year.Key };
            _done[year.Key] = photo;

            var holder = new GameObject("Momento del año").transform;
            holder.SetParent(_root, false);
            var kit = new ShapeKit(holder);
            OutingBuilder.Build(kit, year.Scene);

            foreach (Transform part in holder.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = Layer;
            }

            _camera.targetTexture = photo;
            _camera.Render();
            _camera.targetTexture = null;

            holder.gameObject.SetActive(false);
            kit.ReleaseMaterials();
            Object.Destroy(holder.gameObject);
            return photo;
        }

        /// <summary>Bota todas las fotos (al cerrar la línea de tu vida o si se juntan muchas).</summary>
        public void Clear()
        {
            foreach (RenderTexture photo in _done.Values)
            {
                photo.Release();
                Object.Destroy(photo);
            }

            _done.Clear();
        }
    }
}
