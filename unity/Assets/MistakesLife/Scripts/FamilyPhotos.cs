#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La foto de tu familia en 3D (pantallas de tu familia, bocetos 1 y 3 aprobados por Isaias el 21-12-2026):
    /// quienes vivían contigo ese año, parados en el living de una casa (el modelo de Blender "salida.casa"), cada uno
    /// con la edad que tenía. Los grandes atrás y los chicos adelante, como en una foto de verdad. Se arma lejos de la
    /// escena con una cámara y una luz propias, y cada foto se saca una sola vez. Solo dibuja lo que da el núcleo
    /// (<see cref="FamilyPhotoView.Figures"/>).
    /// </summary>
    public sealed class FamilyPhotos
    {
        /// <summary>Capa propia: solo la ven la cámara y la luz de estas fotos (27 fotos del año, 28 tu pieza, 29 viviendas).</summary>
        private const int Layer = 26;

        private const string LightName = "Luz de las fotos de tu familia";

        /// <summary>Lejos de todo y de los otros estudios de fotos.</summary>
        private static readonly Vector3 Studio = new Vector3(0f, -1800f, 0f);

        /// <summary>Desde dónde mira la cámara: de frente y un poco desde la derecha, donde el living no tiene muro.</summary>
        private static readonly Vector3 LookFrom = new Vector3(0.35f, 0.32f, -1f).normalized;

        /// <summary>Adónde mira: a la altura del pecho de la fila de atrás.</summary>
        private static readonly Vector3 LookAt = new Vector3(0f, 0.85f, -0.9f);

        private const float Distance = 5.2f;

        /// <summary>Cuánto se separa una persona de la otra en la misma fila, en metros.</summary>
        private const float Spacing = 0.62f;

        /// <summary>Dónde se para cada fila: los grandes atrás, los chicos adelante.</summary>
        private const float BackRow = -0.75f;

        private const float FrontRow = -1.35f;

        private static readonly Color Background = new Color(0.18f, 0.16f, 0.14f);

        /// <summary>Cuántas fotos se guardan antes de botarlas todas.</summary>
        private const int MaxKept = 12;

        private readonly Transform _root;
        private readonly Camera _camera;
        private readonly Dictionary<string, RenderTexture> _done = new Dictionary<string, RenderTexture>();

        /// <param name="owner">Dueño de las figuras y la cámara: al destruirlo se va todo.</param>
        public FamilyPhotos(Transform owner)
        {
            _root = new GameObject("Fotos de tu familia").transform;
            _root.SetParent(owner, false);
            _root.position = Studio;
            _camera = new GameObject("Camara de las fotos de tu familia").AddComponent<Camera>();
            _camera.transform.SetParent(_root, false);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Background;
            _camera.cullingMask = 1 << Layer;
            _camera.fieldOfView = 32f;
            _camera.enabled = false;
            _camera.transform.localPosition = LookAt + (LookFrom * Distance);
            _camera.transform.LookAt(_root.TransformPoint(LookAt));

            // Luz propia: la foto se ve igual de día o de noche en el juego.
            Light sun = new GameObject(LightName).AddComponent<Light>();
            sun.transform.SetParent(_root, false);
            sun.type = LightType.Directional;
            sun.intensity = 0.9f;
            sun.cullingMask = 1 << Layer;
            sun.transform.rotation = Quaternion.Euler(40f, -20f, 0f);

            foreach (Camera other in Camera.allCameras)
            {
                if (other != _camera)
                {
                    other.cullingMask &= ~(1 << Layer);
                }
            }
        }

        /// <summary>La foto de ese año (se saca una vez por gente y edades).</summary>
        public Texture Get(FamilyPhotoView photo)
        {
            string key = photo.Key;
            if (_done.TryGetValue(key, out RenderTexture? done))
            {
                return done;
            }

            if (_done.Count >= MaxKept)
            {
                Clear();
            }

            done = new RenderTexture(800, 560, 16) { antiAliasing = 4, name = "Foto de tu familia " + key };
            _done[key] = done;

            var holder = new GameObject("Tu familia ese año").transform;
            holder.SetParent(_root, false);
            var kit = new ShapeKit(holder);
            Models.Place(kit, holder, "salida." + LifePresenter.HomePhotoShape, _ => { });

            // Los grandes atrás y los chicos adelante, cada fila centrada.
            List<HomeMemberView> back = photo.Figures.Where(f => f.Stage != LifeStage.Baby && f.Stage != LifeStage.Child).ToList();
            List<HomeMemberView> front = photo.Figures.Where(f => f.Stage == LifeStage.Baby || f.Stage == LifeStage.Child).ToList();
            if (back.Count == 0)
            {
                back = front;
                front = new List<HomeMemberView>();
            }

            int index = 0;
            foreach ((List<HomeMemberView> row, float z) in new[] { (back, BackRow), (front, FrontRow) })
            {
                for (int i = 0; i < row.Count; i++)
                {
                    float x = (i - ((row.Count - 1) / 2f)) * Spacing;
                    RoomBuilder.Person(kit, row[i], new Vector3(x, 0f, z), index++, markerSize: 0f);
                }
            }

            foreach (Transform part in holder.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = Layer;
            }

            // El sol de la casa también alumbraba el estudio y la foto salía quemada: aquí solo vale la luz propia.
            foreach (Light other in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (other.name != LightName)
                {
                    other.cullingMask &= ~(1 << Layer);
                }
            }

            _camera.targetTexture = done;
            _camera.Render();
            _camera.targetTexture = null;

            holder.gameObject.SetActive(false);
            kit.ReleaseMaterials();
            Object.Destroy(holder.gameObject);
            return done;
        }

        /// <summary>Bota todas las fotos (al cerrar Tu familia o si se juntan muchas).</summary>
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
