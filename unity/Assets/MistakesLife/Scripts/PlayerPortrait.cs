#nullable enable

using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La cara de tu personaje para la cabecera y tu ficha (D6-1a): la misma figura del 3D, armada
    /// lejos de la escena y fotografiada por una cámara propia en una imagen chica. Se vuelve a
    /// sacar la foto solo cuando cambia algo que se ve (etapa de la vida, ánimo, bastón).
    /// </summary>
    public sealed class PlayerPortrait
    {
        /// <summary>Capa propia: solo la ve la cámara del retrato.</summary>
        private const int Layer = 30;

        /// <summary>Lejos de todo, para que no aparezca en la pieza ni en el barrio.</summary>
        private static readonly Vector3 MainStudio = new Vector3(0f, -500f, 0f);

        /// <summary>Dónde se arma la figura de este retrato (cada retrato en su propio lugar).</summary>
        private readonly Vector3 Studio;

        /// <summary>Hacia dónde mira la cara de las figuras (ver RoomBuilder.FaceTurn).</summary>
        private static readonly Vector3 FaceDirection = Quaternion.Euler(0f, -30f, 0f) * Vector3.back;

        private readonly Transform _root;
        private readonly Camera _camera;
        private readonly Light _light;
        private string _key = string.Empty;
        private ShapeKit? _kit;

        /// <summary>Cuál de los colores de ropa lleva la figura (ver RoomBuilder.Person).</summary>
        private int _shirt;

        /// <param name="owner">Dueño de la figura y la cámara: al destruirlo se va todo.</param>
        public PlayerPortrait(Transform owner)
            : this(owner, MainStudio)
        {
        }

        /// <param name="owner">Dueño de la figura y la cámara: al destruirlo se va todo.</param>
        /// <param name="studio">Dónde se arma la figura: otro retrato (el del editor de caras) usa otro lugar para no verse en este.</param>
        public PlayerPortrait(Transform owner, Vector3 studio)
        {
            Studio = studio;
            _root = new GameObject("Retrato del jugador").transform;
            _root.SetParent(owner, false);
            _root.position = Studio;
            Texture = new RenderTexture(256, 256, 16) { antiAliasing = 4, name = "Retrato" };
            _camera = new GameObject("Camara del retrato").AddComponent<Camera>();
            _camera.transform.SetParent(_root, false);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Theme.Option;
            _camera.cullingMask = 1 << Layer;
            _camera.fieldOfView = 30f;
            _camera.targetTexture = Texture;
            _camera.enabled = false;
            // La luz de la foto: suave, de frente y un poco de lado, como en una foto carnet. Solo se prende al sacarla.
            _light = new GameObject("Luz del retrato").AddComponent<Light>();
            _light.transform.SetParent(_camera.transform, false);
            _light.transform.localRotation = Quaternion.Euler(16f, 24f, 0f);
            _light.type = LightType.Directional;
            _light.renderMode = LightRenderMode.ForcePixel;
            _light.shadows = LightShadows.None;
            _light.color = new Color(1f, 0.97f, 0.93f);
            _light.intensity = 0.32f;
            _light.cullingMask = 1 << Layer;
            _light.enabled = false;
            foreach (Camera other in Camera.allCameras)
            {
                if (other != _camera)
                {
                    other.cullingMask &= ~(1 << Layer);
                }
            }
        }

        /// <summary>La foto, para ponerla en una RawImage.</summary>
        public RenderTexture Texture { get; }

        /// <summary>
        /// El fondo de la foto (liso, del color de las fotos carnet). Transparente para recortar a la
        /// persona y ponerla encima de otra imagen (la miniatura de un video de MiTubo).
        /// </summary>
        public Color Background
        {
            get => _camera.backgroundColor;
            set => _camera.backgroundColor = value;
        }

        /// <summary>Saca la foto de tu personaje (si algo que se ve cambió desde la última).</summary>
        public void Show(HomeMemberView player) => Show(player, false);

        /// <summary>
        /// Saca la foto de alguien en otra imagen (la foto carnet de una persona de tu gente) y
        /// deja este retrato listo para la siguiente. La imagen puede ser más alta que ancha.
        /// </summary>
        public void ShootInto(HomeMemberView person, RenderTexture target)
        {
            RenderTexture own = _camera.targetTexture;
            _camera.targetTexture = target;
            // Cada persona con su color de ropa, siempre el mismo: sale de su número.
            _shirt = Mathf.Abs(person.Id);
            Show(person, true);
            _shirt = 0;
            _camera.targetTexture = own;
            _key = string.Empty;
            // La foto ya está: la figura se apaga, para que no salga en la foto de otra pantalla.
            foreach (Transform child in _root)
            {
                if (child != _camera.transform)
                {
                    child.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>Saca la foto; con <paramref name="force"/>, aunque parezca que nada cambió (el editor de caras).</summary>
        public void Show(HomeMemberView player, bool force)
        {
            // La cara cambia con el peinado, la barba, los lentes y las canas: se vuelve a sacar la foto cada año.
            var face = player.Face;
            string look = face == null ? string.Empty : $"{player.AgeInYears}|{face.HairStyle}|{face.Beard}|{face.GlassesChoice}|{face.SkinTone}|{face.Width}|{face.Nose}";
            string key = $"{player.Id}|{player.Stage}|{player.IsFemale}|{player.AgeInYears >= 80}|{player.Happiness / 25}|{player.Expression}|{look}";
            if (key == _key && !force)
            {
                return;
            }

            _key = key;
            for (int i = _root.childCount - 1; i >= 0; i--)
            {
                Transform child = _root.GetChild(i);
                if (child != _camera.transform)
                {
                    // Se apaga antes: Unity la borra al final del cuadro y la foto se saca ahora.
                    child.gameObject.SetActive(false);
                    Object.Destroy(child.gameObject);
                }
            }

            var holder = new GameObject("Figura").transform;
            holder.SetParent(_root, false);
            // Los colores de la figura anterior se borran: el editor de caras saca muchas fotos.
            _kit?.ReleaseMaterials();
            var kit = new ShapeKit(holder);
            _kit = kit;
            RoomBuilder.Person(kit, player, Studio, _shirt, 0f);

            Transform? head = null;
            bool bun = false;
            foreach (Transform part in holder.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = Layer;
                if (part.name == "Marca sobre la cabeza")
                {
                    part.gameObject.SetActive(false);
                }
                else if (part.name == "gente.pelo_mono")
                {
                    bun = true;
                }
                else if (part.name == "Cabeza" || part.name == "gente.cabeza")
                {
                    head = part;
                }
            }

            if (head == null)
            {
                return;
            }

            // La cabeza y un poco de hombros, de frente a la cara. La cabeza armada con las piezas
            // de Blender se mide por lo que se ve; la figura simple es una esfera.
            float size = head.lossyScale.y;
            Vector3 center = head.position;
            Renderer[] shapes = head.GetComponentsInChildren<Renderer>();
            if (head.name == "gente.cabeza" && shapes.Length > 0)
            {
                // La pieza trae el cuello: el centro de la cabeza es su origen, y el alto sale de la coronilla.
                float top = center.y;
                foreach (Renderer shape in shapes)
                {
                    top = Mathf.Max(top, shape.bounds.max.y);
                }

                // Con un moño arriba, la foto se aleja un poco para que quepa.
                size = (top - center.y) * (bun ? 2.45f : 2.15f);
            }

            Vector3 target = center + new Vector3(0f, -size * 0.17f, 0f);
            // Un poco de lado: se ven la nariz, el moño y la forma de la cara.
            _camera.transform.position = target + (Quaternion.Euler(0f, 16f, 0f) * FaceDirection * size * 3.4f) + new Vector3(0f, size * 0.18f, 0f);
            _camera.transform.LookAt(target);
            _light.enabled = true;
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
            _light.enabled = false;
        }
    }
}
