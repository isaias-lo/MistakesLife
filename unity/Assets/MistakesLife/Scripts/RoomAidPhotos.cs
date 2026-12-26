#nullable enable

using System.Collections.Generic;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Las fotos de "Tu pieza" en la invalidez (D8-3b parte 3, idea 15): la pieza antes y ahora. Se
    /// arma lejos de la escena una pieza chica (piso, muro de la cabecera, la cama y la mesa) y una
    /// cámara propia le saca dos fotos: sin nada y con las ayudas técnicas que tienes, con los mismos
    /// modelos de Blender que se ven en tu casa (escena.casa.silla_ruedas y los demás).
    /// </summary>
    public sealed class RoomAidPhotos
    {
        /// <summary>Capa propia: solo la ven la cámara y la luz de estas fotos (la 29 es de las viviendas).</summary>
        private const int Layer = 28;

        /// <summary>Lejos de todo, y lejos del estudio de las viviendas.</summary>
        private static readonly Vector3 Studio = new Vector3(0f, -1200f, 0f);

        /// <summary>Dónde va la mesa en la foto, medida desde la cama: a la derecha y hacia los pies.</summary>
        private static readonly Vector3 TableSpot = new Vector3(2.7f, 0f, -0.9f);

        /// <summary>Desde dónde mira la cámara: de frente y desde la derecha, un poco desde arriba.</summary>
        private static readonly Vector3 LookFrom = new Vector3(0.55f, 0.55f, -1f).normalized;

        private static readonly Vector3 LookAt = new Vector3(1.3f, 0.55f, 0f);

        private const float Distance = 5.4f;

        private static readonly Color Floor = new Color(0.55f, 0.42f, 0.30f);
        private static readonly Color Wall = new Color(0.86f, 0.82f, 0.74f);
        private static readonly Color Background = new Color(0.18f, 0.16f, 0.14f);

        private readonly Transform _root;
        private readonly Camera _camera;
        private readonly Dictionary<string, RenderTexture> _done = new Dictionary<string, RenderTexture>();

        /// <param name="owner">Dueño de las figuras y la cámara: al destruirlo se va todo.</param>
        public RoomAidPhotos(Transform owner)
        {
            _root = new GameObject("Fotos de tu pieza").transform;
            _root.SetParent(owner, false);
            _root.position = Studio;
            _camera = new GameObject("Camara de tu pieza").AddComponent<Camera>();
            _camera.transform.SetParent(_root, false);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Background;
            _camera.cullingMask = 1 << Layer;
            _camera.fieldOfView = 32f;
            _camera.enabled = false;
            _camera.transform.localPosition = LookAt + (LookFrom * Distance);
            _camera.transform.LookAt(_root.TransformPoint(LookAt));

            Light sun = new GameObject("Luz de tu pieza").AddComponent<Light>();
            sun.transform.SetParent(_root, false);
            sun.type = LightType.Directional;
            sun.intensity = 0.7f;
            sun.cullingMask = 1 << Layer;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            foreach (Camera other in Camera.allCameras)
            {
                if (other != _camera)
                {
                    other.cullingMask &= ~(1 << Layer);
                }
            }
        }

        /// <summary>La foto de la pieza con esos objetos de la escena (vacío: la pieza de antes).</summary>
        /// <param name="bed">La cama de la foto: la de adulto en la invalidez, la de una plaza de niño en "Tu pieza" de tu familia.</param>
        /// <param name="withTable">Sin la mesa (tu pieza de niño), la cama queda al centro de la foto.</param>
        public Texture Get(IReadOnlyList<string> sceneIds, string bed = "mueble.cama_adulto", bool withTable = true)
        {
            string key = bed + "#" + withTable + "#" + string.Join("|", sceneIds);
            if (_done.TryGetValue(key, out RenderTexture? photo))
            {
                return photo;
            }

            photo = new RenderTexture(800, 500, 16) { antiAliasing = 4, name = "Tu pieza " + key };
            _done[key] = photo;

            var holder = new GameObject("Pieza").transform;
            holder.SetParent(_root, false);
            var kit = new ShapeKit(holder);
            kit.Box("Piso", new Vector3(1f, -0.05f, 0f), new Vector3(6f, 0.1f, 4f), Floor);
            kit.Box("Muro", new Vector3(1f, 1.2f, 1.08f), new Vector3(6f, 2.4f, 0.08f), Wall);
            Models.Place(kit, holder, bed, k =>
                k.Box("Cama", new Vector3(0.3f, 0.25f, 0f), new Vector3(0.9f, 0.5f, 1.9f), new Color(0.55f, 0.45f, 0.62f)));

            var table = new GameObject("Mesa").transform;
            table.SetParent(holder, false);
            table.localPosition = TableSpot;
            if (withTable)
            {
                Models.Place(kit, table, "mueble.mesa", k =>
                    k.Box("Mesa", new Vector3(0f, 0.4f, 0f), new Vector3(1.4f, 0.08f, 0.9f), Palette.Wood));
            }
            else
            {
                // Sin mesa, la pieza se corre para que la cama quede donde mira la cámara.
                holder.localPosition = new Vector3(LookAt.x - 0.2f, 0f, 0f);
            }

            foreach (string id in sceneIds)
            {
                // Las cosas de la mesa (la lupa, el tensiómetro) van en la mesa; las demás junto a la cama.
                bool onTable = id == "escena.casa.lupa_luz" || id == "escena.casa.tensiometro";
                Models.Place(kit, onTable ? table : holder, id, _ => { });
            }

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
    }
}
