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
        private readonly Light _sun;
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
            Light sun = _sun = new GameObject("Luz de las fotos del año").AddComponent<Light>();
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

        /// <summary>Si el jugador lleva la bolita amarilla sobre la cabeza.</summary>
        public bool ShowMark { get; set; } = true;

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
            Shoot(photo, holder, kit);
            return photo;
        }

        /// <summary>
        /// Una foto tuya de cuerpo entero a la edad que tenías, con un objeto al lado si lo hay (tus juguetes, tu
        /// mochila): para los momentos que no tienen un lugar que mostrar.
        /// </summary>
        public Texture GetFigure(HomeMemberView person, string? objectId)
        {
            string key = "persona|" + person.Id + "|" + person.AgeInYears + "|" + person.Expression + "|" + objectId;
            if (_done.TryGetValue(key, out RenderTexture? photo))
            {
                return photo;
            }

            photo = new RenderTexture(_width, _height, 16) { antiAliasing = 4, name = "Foto de " + key };
            _done[key] = photo;
            var holder = new GameObject("Persona de la foto").transform;
            holder.SetParent(_root, false);
            var kit = new ShapeKit(holder);
            float height = (float)person.Height;
            kit.Shape(PrimitiveType.Cylinder, "Piso", new Vector3(0f, -0.02f, 0f), new Vector3(height * 1.7f, 0.02f, height * 1.7f), Theme.ChildhoodFloor);
            bool alone = objectId == null || Models.Find(objectId) == null;
            RoomBuilder.Person(kit, person, new Vector3(alone ? 0f : -0.2f * height, 0f, 0f), 0, 0f);
            if (!alone)
            {
                GameObject thing = Models.Place(kit, holder, objectId!, _ => { });
                // Nunca más grande que casi la mitad de la persona: varios juguetes juntos no se salen de la foto.
                Bounds size = BoundsOf(thing);
                float widest = Mathf.Max(size.size.x, size.size.z);
                if (widest > height * 0.45f)
                {
                    thing.transform.localScale = Vector3.one * (height * 0.45f / widest);
                    size = BoundsOf(thing);
                }

                Vector3 at = holder.InverseTransformPoint(size.center);
                // Los modelos vienen medidos desde su rincón de la pieza: se llevan al lado de la persona, en el piso.
                thing.transform.localPosition = new Vector3((0.26f * height) - at.x, size.extents.y - at.y, (0.08f * height) - at.z);
            }

            Vector3 from = _camera.transform.localPosition;
            Quaternion look = _camera.transform.localRotation;
            // Mira bajo: así la persona entera y su objeto quedan por encima del bloque de texto.
            var target = new Vector3(0f, height * 0.36f, 0f);
            _camera.transform.localPosition = target + (FigureLook * height * 3.2f);
            _camera.transform.LookAt(_root.TransformPoint(target));
            Shoot(photo, holder, kit);
            _camera.transform.localPosition = from;
            _camera.transform.localRotation = look;
            return photo;
        }

        /// <summary>Desde dónde se mira a una persona sola: de frente y un poco desde arriba.</summary>
        private static readonly Vector3 FigureLook = new Vector3(0.3f, 0.2f, -1f).normalized;

        private static Bounds BoundsOf(GameObject thing)
        {
            Renderer[] parts = thing.GetComponentsInChildren<Renderer>();
            Bounds bounds = parts.Length == 0 ? new Bounds(thing.transform.position, Vector3.zero) : parts[0].bounds;
            foreach (Renderer part in parts)
            {
                bounds.Encapsulate(part.bounds);
            }

            return bounds;
        }

        private void Shoot(RenderTexture photo, Transform holder, ShapeKit kit)
        {
            foreach (Transform part in holder.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = Layer;
                if (!ShowMark && part.name == "Marca sobre la cabeza")
                {
                    part.gameObject.SetActive(false);
                }
            }

            // Solo alumbra la luz propia: con el sol de la casa encima, la foto salía quemada.
            foreach (Light other in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (other != _sun)
                {
                    other.cullingMask &= ~(1 << Layer);
                }
            }

            _camera.targetTexture = photo;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            _camera.Render();
            long drawn = clock.ElapsedMilliseconds;
            RenderTexture.active = _camera.targetTexture;
            var probe = new Texture2D(4, 4);
            probe.ReadPixels(new Rect(0, 0, 4, 4), 0, 0);
            RenderTexture.active = null;
            string what = string.Empty;
            foreach (Transform part in _root.GetComponentsInChildren<Transform>())
            {
                if (part.name.EndsWith("(modelo)"))
                {
                    what += part.name + ", ";
                }
            }

            Debug.Log("TIEMPO foto " + GetType().Name + " dibujo " + drawn + " lectura " + clock.ElapsedMilliseconds + " ms: " + what);
            _camera.targetTexture = null;

            holder.gameObject.SetActive(false);
            kit.ReleaseMaterials();
            Object.Destroy(holder.gameObject);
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
