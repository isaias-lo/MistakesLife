#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las fotos de las viviendas de Dónde vives (regla de forma 2: primero una imagen). Cada
    /// vivienda se arma lejos de la escena con sus piezas 3D y una cámara propia le saca una foto,
    /// una sola vez por vivienda. Usa el modelo de Blender de esa vivienda
    /// (Resources/Modelos/&lt;id de la vivienda&gt;.fbx, tools/blender/viviendas.py); una vivienda que
    /// todavía no tiene modelo usa la casa del barrio de su clase (barrio.casa_humilde,
    /// barrio.casa_media, barrio.casa_acomodada) o, para un departamento, un edificio simple de reserva.
    /// También saca la foto de la maqueta de la ciudad (ciudad.santiago).
    /// </summary>
    public sealed class HousingPhotos
    {
        /// <summary>Capa propia: solo la ven la cámara y la luz de estas fotos.</summary>
        private const int Layer = 29;

        /// <summary>Lejos de todo, para que no aparezca en la casa ni en el barrio.</summary>
        private static readonly Vector3 Studio = new Vector3(0f, -900f, 0f);

        /// <summary>Desde dónde mira la cámara: de frente, un poco desde la izquierda y desde arriba, como la foto de un aviso.</summary>
        private static readonly Vector3 LookFrom = new Vector3(-0.45f, 0.32f, -1f).normalized;

        /// <summary>El cielo de la foto (un día nublado de Santiago).</summary>
        private static readonly Color Sky = new Color(0.74f, 0.80f, 0.85f);

        /// <summary>La vereda y el pasto bajo la vivienda.</summary>
        private static readonly Color Ground = new Color(0.36f, 0.38f, 0.34f);

        private readonly Transform _root;
        private readonly Camera _camera;
        private readonly Vector3 _lookFrom;
        private readonly Dictionary<string, RenderTexture> _done = new Dictionary<string, RenderTexture>();

        /// <param name="owner">Dueño de las figuras y la cámara: al destruirlo se va todo.</param>
        /// <param name="lookFrom">
        /// Desde dónde mira la cámara, si no es la de un aviso. Una sala por dentro (muros al fondo y a la
        /// izquierda, como las salidas) se mira desde adelante y la derecha, donde no hay muro.
        /// </param>
        public HousingPhotos(Transform owner, Vector3? lookFrom = null)
        {
            _lookFrom = (lookFrom ?? LookFrom).normalized;
            _root = new GameObject("Fotos de viviendas").transform;
            _root.SetParent(owner, false);
            _root.position = Studio;
            _camera = new GameObject("Camara de las viviendas").AddComponent<Camera>();
            _camera.transform.SetParent(_root, false);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Sky;
            _camera.cullingMask = 1 << Layer;
            _camera.fieldOfView = 30f;
            _camera.enabled = false;

            // Luz propia, que solo alumbra esta capa: la foto se ve igual de día o de noche en el juego.
            Light sun = new GameObject("Sol de las fotos").AddComponent<Light>();
            sun.transform.SetParent(_root, false);
            sun.type = LightType.Directional;
            sun.intensity = 0.85f;
            sun.cullingMask = 1 << Layer;
            sun.transform.rotation = Quaternion.Euler(40f, 30f, 0f);

            foreach (Camera other in Camera.allCameras)
            {
                if (other != _camera)
                {
                    other.cullingMask &= ~(1 << Layer);
                }
            }
        }

        /// <summary>
        /// La foto de una vivienda. <paramref name="formId"/> ("vivienda.departamento") y
        /// <paramref name="classId"/> ("baja", "media", "alta") deciden la reserva mientras no hay modelo propio.
        /// </summary>
        public Texture Get(string typeId, string formId, string classId, string sign = "")
        {
            string key = sign.Length == 0 ? typeId : typeId + "|" + sign;
            if (_done.TryGetValue(key, out RenderTexture? photo))
            {
                return photo;
            }

            photo = new RenderTexture(600, 450, 16) { antiAliasing = 4, name = "Foto " + key };
            _done[key] = photo;

            var holder = new GameObject(typeId).transform;
            holder.SetParent(_root, false);
            var kit = new ShapeKit(holder);
            kit.Box("Suelo", new Vector3(0f, -0.06f, 0f), new Vector3(400f, 0.1f, 400f), Ground);
            Models.Place(kit, holder, typeId, k => Fallback(k, formId, classId));

            Bounds? bounds = null;
            foreach (Renderer shape in holder.GetComponentsInChildren<Renderer>(true))
            {
                shape.gameObject.layer = Layer;
                if (shape.gameObject.name == "Suelo")
                {
                    continue;
                }

                if (bounds == null)
                {
                    bounds = shape.bounds;
                }
                else
                {
                    Bounds b = bounds.Value;
                    b.Encapsulate(shape.bounds);
                    bounds = b;
                }
            }

            foreach (Transform part in holder.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = Layer;
            }

            Bounds frame = bounds ?? new Bounds(Studio + Vector3.up, Vector3.one * 4f);
            if (sign.Length > 0)
            {
                // El letrero de "se arrienda" (D7b-3b-2, idea 14): clavado delante de la casa, a la izquierda de
                // la foto (a la derecha lo tapaba "Así te ven"). Con el tamaño de los letreros de corredora,
                // 90 × 60 cm (el modelo es de 60 × 40: ×1,5). No cuenta para encuadrar: la casa manda.
                GameObject board = Models.Place(kit, holder, sign, k => k.Box("Letrero", new Vector3(0f, 1.0f, 0f), new Vector3(0.6f, 0.4f, 0.02f), Palette.DarkWood));
                board.transform.localScale = Vector3.one * 1.5f;
                board.transform.position = new Vector3(frame.min.x + 1.2f, Studio.y, frame.min.z - 0.5f);
                foreach (Transform part in board.GetComponentsInChildren<Transform>(true))
                {
                    part.gameObject.layer = Layer;
                }
            }

            // Que quepa entera: una torre manda por su alto y una casa por su ancho (la foto es 4:3).
            float half = Mathf.Tan(15f * Mathf.Deg2Rad);
            float wide = new Vector2(frame.extents.x, frame.extents.z).magnitude;
            float distance = Mathf.Max(frame.extents.y / half, wide / (half * 4f / 3f)) * 1.15f;
            _camera.transform.position = frame.center + (_lookFrom * distance);
            _camera.transform.LookAt(frame.center);
            _camera.targetTexture = photo;
            _camera.Render();
            _camera.targetTexture = null;

            // Se apaga antes: Unity la borra al final del cuadro y la foto ya quedó sacada.
            holder.gameObject.SetActive(false);
            kit.ReleaseMaterials();
            Object.Destroy(holder.gameObject);
            return photo;
        }

        /// <summary>Mientras no hay modelo de Blender de la vivienda: la casa del barrio de su clase, o un edificio de reserva.</summary>
        private static void Fallback(ShapeKit kit, string formId, string classId)
        {
            Color wall = classId == "alta" ? new Color(0.90f, 0.88f, 0.82f) : classId == "media" ? new Color(0.86f, 0.74f, 0.58f) : new Color(0.78f, 0.70f, 0.62f);
            if (formId == "vivienda.departamento")
            {
                Building(kit, classId, wall);
                return;
            }

            string house = classId == "alta" ? "barrio.casa_acomodada" : classId == "media" ? "barrio.casa_media" : "barrio.casa_humilde";
            GameObject placed = Models.Place(kit, kit.Parent, house, k =>
            {
                float height = classId == "baja" ? 2.5f : 4.6f;
                k.Box("Casa", new Vector3(0f, height / 2f, 0f), new Vector3(4.4f, height, 4f), wall);
                k.Box("Puerta", new Vector3(-0.8f, 1.0f, -2.02f), new Vector3(0.8f, 2.0f, 0.06f), Palette.DarkWood);
                k.Box("Ventana", new Vector3(0.8f, 1.4f, -2.02f), new Vector3(1.1f, 0.8f, 0.06f), new Color(0.62f, 0.80f, 0.92f));
            });
            Models.Paint(placed, wall);
        }

        /// <summary>Un edificio de departamentos de reserva (mínimo, hasta su modelo de Blender): bloque con filas de ventanas.</summary>
        private static void Building(ShapeKit kit, string classId, Color wall)
        {
            int floors = classId == "baja" ? 4 : classId == "media" ? 8 : 10;
            const float floorHeight = 2.7f;
            const float width = 12f;
            const float depth = 10f;
            float height = floors * floorHeight;
            kit.Box("Edificio", new Vector3(0f, height / 2f, 0f), new Vector3(width, height, depth), wall);
            Color glass = new Color(0.50f, 0.64f, 0.74f);
            for (int floor = 0; floor < floors; floor++)
            {
                for (int column = 0; column < 4; column++)
                {
                    float x = -4.5f + (column * 3f);
                    float y = (floor * floorHeight) + 1.5f;
                    kit.Box("Ventana", new Vector3(x, y, (-depth / 2f) - 0.03f), new Vector3(1.6f, 1.3f, 0.06f), glass);
                }
            }
        }
    }
}
