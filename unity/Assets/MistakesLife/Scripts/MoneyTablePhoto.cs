#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// "Tu mesa" en 3D (Tu dinero con vida, 27-12-2026): la cubierta de madera con el sobre del sueldo, las
    /// cuentas, el chanchito y la tarjeta, que son los mismos modelos de Blender de tu casa. Se arma lejos de la
    /// escena, con cámara y luz propias. Solo dibuja lo que dice <see cref="MoneyTableView"/>: el chanchito crece
    /// con lo que guardas y las boletas se amontonan si te atrasas.
    /// </summary>
    public sealed class MoneyTablePhoto
    {
        /// <summary>Capa propia: solo la ven la cámara y las luces de la mesa.</summary>
        private const int Layer = 25;

        private static readonly Vector3 Studio = new Vector3(0f, -400f, 200f);

        private static readonly Vector3 Eye = new Vector3(0f, 0.98f, -0.45f);
        private static readonly Vector3 LookAt = new Vector3(0f, 0f, 0.035f);

        /// <summary>Lo que abarca la cámara, en grados: a lo ancho lo del boceto, y a lo alto nunca menos que las cosas de la mesa.</summary>
        private const float WideAngle = 32.9f;
        private const float TallAngle = 37f;

        /// <summary>Desde qué altura cae el sobre.</summary>
        private const float DropHeight = 0.55f;

        private readonly Transform _root;
        private readonly Camera _camera;
        private readonly Light _lamp;
        private readonly Dictionary<string, Bounds> _spots = new Dictionary<string, Bounds>();
        private RenderTexture? _photo;
        private Transform? _holder;
        private ShapeKit? _kit;
        private Transform? _envelope;
        private Vector3 _envelopeRest;
        private Quaternion _envelopeTurn;

        /// <param name="owner">Dueño de la mesa y la cámara: al destruirlo se va todo.</param>
        public MoneyTablePhoto(Transform owner)
        {
            _root = new GameObject("Mesa de la plata").transform;
            _root.SetParent(owner, false);
            _root.position = Studio;
            _camera = new GameObject("Camara de la mesa").AddComponent<Camera>();
            _camera.transform.SetParent(_root, false);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.cullingMask = 1 << Layer;
            _camera.nearClipPlane = 0.05f;
            _camera.farClipPlane = 6f;
            _camera.enabled = false;
            _camera.transform.localPosition = Eye;
            _camera.transform.LookAt(_root.TransformPoint(LookAt));

            // La lámpara de la izquierda, tibia: hace la sombra corta de cada cosa sobre la madera.
            _lamp = new GameObject("Lampara de la mesa").AddComponent<Light>();
            _lamp.transform.SetParent(_root, false);
            _lamp.type = LightType.Directional;
            _lamp.cullingMask = 1 << Layer;
            _lamp.shadows = LightShadows.Soft;
            _lamp.shadowStrength = 0.55f;
            _lamp.transform.rotation = Quaternion.Euler(52f, 140f, 0f);
        }

        /// <summary>Arma la mesa y saca la foto del tamaño pedido.</summary>
        public Texture Build(MoneyTableView table, int width, int height)
        {
            Clear();
            foreach (Camera other in Camera.allCameras)
            {
                if (other != _camera)
                {
                    other.cullingMask &= ~(1 << Layer);
                }
            }

            _photo = new RenderTexture(width, height, 16) { antiAliasing = 4, name = "Tu mesa" };
            _camera.targetTexture = _photo;
            _camera.aspect = (float)width / height;
            _camera.fieldOfView = Mathf.Max(TallAngle, 2f * Mathf.Rad2Deg * Mathf.Atan(Mathf.Tan(WideAngle * Mathf.Deg2Rad / 2f) * height / width));
            _camera.backgroundColor = Theme.TableEdge;
            _lamp.color = Theme.TableLamp;
            _lamp.intensity = Theme.LightMode ? 0.74f : 0.64f;

            _holder = new GameObject("Mesa").transform;
            _holder.SetParent(_root, false);
            _kit = new ShapeKit(_holder);
            Models.Place(_kit, _holder, "dinero.mesa", k => k.Box("Cubierta", new Vector3(0f, -0.02f, 0f), new Vector3(1.7f, 0.04f, 1.5f), Palette.Wood));

            // Atrasado, las cuentas se toman la mesa: van al centro y grandes, y lo demás se corre a la derecha.
            bool late = table.Overdue > 0;
            bool few = table.Things.Count <= 2 && !late;
            foreach (MoneyThingView thing in table.Things)
            {
                switch (thing.Id)
                {
                    case MoneyThingView.Salary:
                    case MoneyThingView.Cash:
                        _envelope = few ? Put(thing.Id, "escena.casa.sobre_aporte", -0.13f, -0.09f, 10f, 1.1f) : Put(thing.Id, "escena.casa.sobre_aporte", -0.17f, -0.16f, 8f, 1.2f);
                        _envelopeRest = _envelope.localPosition;
                        _envelopeTurn = _envelope.localRotation;
                        break;
                    case MoneyThingView.Bills:
                        PutBills(table);
                        break;
                    case MoneyThingView.Piggy:
                        // Crece con lo que guardas, hasta lo que cabe en su lugar.
                        float size = 1f + (0.25f * Mathf.Sqrt((float)table.PiggyLevel));
                        if (few)
                        {
                            Put(thing.Id, "escena.casa.alcancia", table.Things.Count == 1 ? 0f : 0.10f, 0.035f, 20f, size * 1.25f);
                        }
                        else
                        {
                            Put(thing.Id, "escena.casa.alcancia", 0.17f, 0.11f, 20f, late ? 0.95f : size * 1.12f);
                        }

                        break;
                    case MoneyThingView.Card:
                        bool high = late && table.Things.All(t => t.Id != MoneyThingView.Piggy);
                        if (table.Loan || table.CardId.Length == 0)
                        {
                            Put(thing.Id, "escena.casa.hoja_credito", 0.20f, high ? 0.10f : -0.13f, -8f, high ? 0.8f : 0.72f, 0f, !(high && table.CardId.Length > 0));
                        }

                        if (table.CardId.Length > 0)
                        {
                            Put(thing.Id, CardModel(table.CardId), high ? 0.20f : 0.17f, high ? -0.17f : -0.15f, -12f, high ? 1.6f : 1.7f, 0.004f);
                        }

                        break;
                }
            }

            foreach (Transform part in _holder.GetComponentsInChildren<Transform>(true))
            {
                part.gameObject.layer = Layer;
            }

            Shoot();
            return _photo;
        }

        /// <summary>El sobre cae a la mesa (idea 2): de 0 (arriba) a 1 (sobre la madera). Vuelve a sacar la foto en cada paso.</summary>
        public void DropEnvelope(float t)
        {
            if (_envelope == null || _photo == null)
            {
                return;
            }

            float up = 1f - (t * t);
            _envelope.localPosition = _envelopeRest + new Vector3(0f, DropHeight * up, -0.12f * up);
            _envelope.localRotation = Quaternion.Euler(-18f * up, 26f * up, 0f) * _envelopeTurn;
            Shoot();
        }

        /// <summary>
        /// Saca la foto con la luz de la mesa y nada más: ni el sol de tu casa ni la luz de la estación, que la queman.
        /// </summary>
        private void Shoot()
        {
            foreach (Light other in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (other != _lamp)
                {
                    other.cullingMask &= ~(1 << Layer);
                }
            }

            Color before = RenderSettings.ambientLight;
            RenderSettings.ambientLight = Theme.TableShade;
            _camera.Render();
            RenderSettings.ambientLight = before;
        }

        /// <summary>Dónde quedó esa cosa en la foto, de 0 a 1 en cada eje; null si no está en la mesa.</summary>
        public Rect? Area(string thingId)
        {
            if (!_spots.TryGetValue(thingId, out Bounds box))
            {
                return null;
            }

            Vector2 low = Vector2.one;
            Vector2 high = Vector2.zero;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector2 point = _camera.WorldToViewportPoint(corner);
                low = Vector2.Min(low, point);
                high = Vector2.Max(high, point);
            }

            low = Vector2.Max(low, Vector2.zero);
            high = Vector2.Min(high, Vector2.one);
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        /// <summary>Guarda todo: la mesa no gasta nada mientras no se ve.</summary>
        public void Clear()
        {
            _spots.Clear();
            _envelope = null;
            _camera.targetTexture = null;
            if (_holder != null)
            {
                _holder.gameObject.SetActive(false);
                _kit?.ReleaseMaterials();
                Remove(_holder.gameObject);
                _holder = null;
            }

            if (_photo != null)
            {
                _photo.Release();
                Remove(_photo);
                _photo = null;
            }
        }

        private static void Remove(Object thing)
        {
            if (Application.isPlaying)
            {
                Object.Destroy(thing);
            }
            else
            {
                Object.DestroyImmediate(thing);
            }
        }

        /// <summary>Las boletas: tantas como cuentas pagas; atrasado, grandes y al centro.</summary>
        private void PutBills(MoneyTableView table)
        {
            Transform pile = table.Overdue > 0
                ? Put(MoneyThingView.Bills, "escena.casa.cuentas", -0.10f, -0.06f, 0f, 1.05f, 0.006f)
                : Put(MoneyThingView.Bills, "escena.casa.cuentas", -0.15f, 0.115f, 0f, 0.72f);
            int shown = 0;
            foreach (Renderer paper in pile.GetComponentsInChildren<Renderer>(true))
            {
                shown++;
                paper.gameObject.SetActive(shown <= Mathf.Max(1, table.Bills));
            }

            // Con meses de atraso, debajo asoma otro montón.
            if (table.Overdue > 1)
            {
                Put(MoneyThingView.Bills, "escena.casa.cuentas", -0.13f, 0.14f, 38f, 0.85f, 0f, false);
            }
        }

        /// <summary>
        /// Pone un modelo de la casa sobre la mesa, centrado en ese punto y apoyado en la madera. Los modelos vienen
        /// en su lugar de la casa y miran hacia el fondo: aquí se dan vuelta para leerlos de frente.
        /// </summary>
        /// <param name="counts">Si cuenta para saber dónde se toca (los montones que solo tapan la mesa no).</param>
        private Transform Put(string thingId, string modelId, float x, float z, float turn, float scale, float lift = 0f, bool counts = true)
        {
            var spot = new GameObject(thingId).transform;
            spot.SetParent(_holder, false);
            Transform model = Models.Place(_kit!, spot, modelId, k => k.Box(thingId, Vector3.zero, new Vector3(0.2f, 0.01f, 0.12f), Palette.Paper)).transform;
            Bounds box = BoundsOf(model);
            model.position -= new Vector3(box.center.x, box.min.y, box.center.z) - spot.position;
            spot.localRotation = Quaternion.Euler(0f, 180f - turn, 0f);
            spot.localScale = Vector3.one * scale;
            spot.localPosition = new Vector3(x, lift, z);
            if (counts)
            {
                Bounds now = BoundsOf(spot);
                if (_spots.TryGetValue(thingId, out Bounds before))
                {
                    now.Encapsulate(before);
                }

                _spots[thingId] = now;
            }

            return spot;
        }

        private static Bounds BoundsOf(Transform thing)
        {
            Renderer[] parts = thing.GetComponentsInChildren<Renderer>(true);
            if (parts.Length == 0)
            {
                return new Bounds(thing.position, Vector3.one * 0.1f);
            }

            Bounds box = parts[0].bounds;
            foreach (Renderer part in parts.Skip(1))
            {
                box.Encapsulate(part.bounds);
            }

            return box;
        }

        private static string CardModel(string cardId)
        {
            string tier = cardId.Substring(cardId.LastIndexOf('.') + 1);
            return "escena.casa.tarjeta_" + (tier == "gold" || tier == "platinum" || tier == "black" ? tier : "clasica");
        }
    }
}
