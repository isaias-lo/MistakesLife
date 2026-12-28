#nullable enable

using MistakesLife.Core.Presentation;
using UnityEngine;
using UnityEngine.Rendering;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La vida del jugador en 3D, estilo maqueta: la pieza (muebles y una figura por persona),
    /// el barrio (la cuadra con el camino adonde va esa semana) o el lugar de trabajo,
    /// vistos desde arriba en diagonal.
    /// Lo que se ve sale de <see cref="HomeView"/> (núcleo): el nivel del hogar decide
    /// colores y muebles, y la etapa de vida decide cuna, cama o escritorio.
    /// Se dibuja dentro de un rectángulo de la pantalla que le indica <see cref="LifeScreen"/>.
    /// </summary>
    public sealed class HomeScene : MonoBehaviour
    {
        /// <summary>Cielo nublado, para cuando el jugador está triste.</summary>
        private static readonly Color GreySky = new Color(0.62f, 0.64f, 0.68f);

        private Light _sun = null!;

        private bool _classroom;
        private Camera _camera = null!;
        private Transform _room = null!;
        private Transform _block = null!;
        private Transform _work = null!;
        private Transform _place = null!;
        private string? _placeShown;
        private string _placeHeard = SoundScape.QuietRoom;
        private string _workHeard = SoundScape.QuietRoom;
        private string _homeHeard = SoundScape.QuietRoom;
        private GameObject? _highlight;

        /// <summary>El color de la marca de la persona del momento: el mismo coral cálido de "Momento clave".</summary>
        private static readonly Color MomentMark = new Color(0.93f, 0.48f, 0.34f);
        private ShapeKit _kit = null!;
        private SceneView _view = SceneView.Room;
        private RectTransform? _viewport;
        private RectTransform? _focus;
        private string? _shown;

        /// <summary>Cuánto giró el jugador la cámara alrededor de la maqueta (0 = la vista de siempre).</summary>
        private float _yaw;

        /// <summary>
        /// Adónde se corre y cuánto se aleja la cámara de la pieza: en el interior de una vivienda
        /// grande (D7a-5e) se aleja para que quepa entera, con su terraza o su patio.
        /// </summary>
        private Vector3 _roomShift;

        /// <summary>Dónde está la cama si el jugador está en ella, enfermo; null si no.</summary>
        private Vector3? _sickbed;

        /// <summary>Adónde se mira al estar en cama (el pecho y el velador) y desde dónde.</summary>
        private static readonly Vector3 SickbedCenter = new Vector3(0.5f, 0.6f, 0.3f);
        private static readonly Vector3 SickbedEye = new Vector3(-0.92f, 1.65f, -1.98f);
        private float _roomZoom = 1f;
        private Vector3 _visitShift;
        private float _visitZoom = 1f;

        /// <summary>
        /// Cuánto se ve a lo ancho: el ancho que tenía la ventana 3D de antes (1016 x 560 con 30°
        /// de alto). Con la pantalla a lo alto se abre el ángulo vertical para que la pieza quepa
        /// igual a lo ancho, un poco más cerca (sobraba cielo a los lados). En las capturas
        /// apaisadas el ángulo no baja de 30°, así que quedan exactamente como antes.
        /// </summary>
        private const float HalfWidthTan = 0.445f;

        /// <summary>El rectángulo de la interfaz donde se ve la casa.</summary>
        public RectTransform? Viewport
        {
            get => _viewport;
            set => _viewport = value;
        }

        /// <summary>
        /// La parte de la pantalla que queda libre entre la barra de arriba y la hoja de abajo:
        /// la casa se centra ahí, aunque el 3D se dibuje en toda la pantalla.
        /// </summary>
        public RectTransform? Focus
        {
            get => _focus;
            set => _focus = value;
        }

        /// <summary>Crea la escena (cámaras, luz y raíz de la pieza).</summary>
        public static HomeScene Create()
        {
            var go = new GameObject(nameof(HomeScene));
            HomeScene scene = go.AddComponent<HomeScene>();
            scene.Setup();
            return scene;
        }

        private void Setup()
        {
            // Cámara de fondo: pinta toda la pantalla del color de la interfaz.
            // Va después de cualquier cámara que ya traiga la escena (profundidad -1), así la tapa.
            Camera background = new GameObject("Camara de fondo").AddComponent<Camera>();
            background.transform.SetParent(transform, false);
            background.clearFlags = CameraClearFlags.SolidColor;
            background.backgroundColor = Theme.Background;
            background.cullingMask = 0;
            background.depth = -0.5f;

            // Cámara de la casa: vista de maqueta, en diagonal desde arriba.
            _camera = new GameObject("Camara de la casa").AddComponent<Camera>();
            _camera.transform.SetParent(transform, false);
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.fieldOfView = 30f;
            _camera.depth = 0;

            Light sun = new GameObject("Sol").AddComponent<Light>();
            _sun = sun;
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.intensity = 0.75f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            // Luz ambiente pareja (sin cielo), para que los colores no se quemen.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.45f);

            _room = new GameObject("Pieza").transform;
            _room.SetParent(transform, false);
            _block = new GameObject("Barrio").transform;
            _block.SetParent(transform, false);
            _work = new GameObject("Trabajo").transform;
            _work.SetParent(transform, false);
            _place = new GameObject("Lugar").transform;
            _place.SetParent(transform, false);
            _kit = new ShapeKit(_room);
            ApplyMode();
        }

        /// <summary>Qué se está viendo: la pieza, el barrio o el trabajo. Al cambiar, la cámara vuelve a su vista de siempre.</summary>
        public SceneView View
        {
            get => _view;
            set
            {
                _view = value;
                _yaw = 0f;
                ApplyMode();
            }
        }

        private bool _closeUp;
        private string _me = string.Empty;

        /// <summary>De cerca, con tu gente llenando la imagen: así se ve tu casa en la portada del menú.</summary>
        public bool CloseUp
        {
            get => _closeUp;
            set
            {
                _closeUp = value;
                ApplyMode();
            }
        }

        private static string MemberId(HomeView home)
        {
            foreach (HomeMemberView member in home.Members)
            {
                if (member.IsPlayer)
                {
                    return member.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }
            }

            return string.Empty;
        }

        /// <summary>El punto entre tú y el resto de tu casa, a la altura del pecho. Falso si no estás.</summary>
        private bool MiddleOfPeople(out Vector3 middle)
        {
            middle = default;
            Transform? me = FindIn(_room, _me);
            if (me == null || !RoomBuilder.Measure(_room, me, string.Empty, out Bounds mine))
            {
                return false;
            }

            Vector3 all = Vector3.zero;
            int count = 0;
            foreach (Transform item in _room.GetComponentsInChildren<Transform>(true))
            {
                if (item.name.StartsWith(RoomBuilder.FamilyPrefix, System.StringComparison.Ordinal) && RoomBuilder.Measure(_room, item, string.Empty, out Bounds body))
                {
                    all += body.center;
                    count++;
                }
            }

            middle = Vector3.Lerp(mine.center, all / count, 0.4f);
            middle.y = mine.min.y + 0.8f;
            return true;
        }

        /// <summary>Cómo suena lo que se está viendo (D16b): un lugar de <see cref="SoundScape"/>.</summary>
        public string Heard => _view switch
        {
            SceneView.Room => _homeHeard,
            SceneView.Neighborhood => SoundScape.Street,
            SceneView.Work => _workHeard,
            _ => _placeHeard,
        };

        /// <summary>Cuánto está girada la cámara, de 0 a 360 grados.</summary>
        public float Yaw => _yaw;

        /// <summary>
        /// Gira la cámara alrededor de la maqueta (positivo, hacia la derecha), sin límite:
        /// se puede dar la vuelta entera. Los muros que quedan entre la cámara y la pieza se
        /// esconden, como en una maqueta a la que se le saca una pared para mirar adentro.
        /// </summary>
        public void Orbit(float degrees)
        {
            _yaw = Mathf.Repeat(_yaw + degrees, 360f);
            ApplyMode();
        }

        /// <summary>
        /// El objeto de la maqueta que está bajo un punto de la pantalla (en píxeles): su id, como
        /// "mueble.mesa" o "escena.casa.celular", o null si ahí no hay nada con id. Si hay varios
        /// (el celular sobre la mesa), gana el más chico: es el que se quiso tocar.
        /// </summary>
        public string? Pick(Vector2 screenPoint)
        {
            Transform root = ActiveRoot;
            string? best = null;
            float bestArea = float.MaxValue;
            foreach (Transform item in root.GetComponentsInChildren<Transform>())
            {
                if (!IsTouchable(item.name))
                {
                    continue;
                }

                if (ScreenRect(item, out Rect rect) && rect.Contains(screenPoint) && rect.width * rect.height < bestArea)
                {
                    // Un modelo hecho a mano se llama "<id> (modelo)": cuenta como su id.
                    int space = item.name.IndexOf(' ');
                    best = space > 0 ? item.name.Substring(0, space) : item.name;
                    bestArea = rect.width * rect.height;
                }
            }

            return best;
        }

        /// <summary>Lo que se ve ahora: la pieza, el barrio, el trabajo o el lugar de una sección.</summary>
        private Transform ActiveRoot => _view switch
        {
            SceneView.Neighborhood => _block,
            SceneView.Work => _work,
            SceneView.Place => _place,
            SceneView.Map => _place,
            SceneView.Outing => _place,
            SceneView.Visit => _place,
            _ => _room,
        };

        /// <summary>
        /// Lo que se puede tocar tiene un id: los objetos de la casa ("escena.", "mueble.") y, en
        /// el lugar de una sección, la gente ("persona.&lt;id&gt;") y sus cosas ("lugar.cosa."). En tu casa
        /// también se toca a la gente ("familia.&lt;id&gt;", D16b).
        /// </summary>
        private static bool IsTouchable(string name) =>
            name.StartsWith("escena.", System.StringComparison.Ordinal)
            || name.StartsWith("mueble.", System.StringComparison.Ordinal)
            || name.StartsWith(PlaceBuilder.PersonPrefix, System.StringComparison.Ordinal)
            || name.StartsWith(RoomBuilder.FamilyPrefix, System.StringComparison.Ordinal)
            || name.StartsWith("lugar.cosa.", System.StringComparison.Ordinal)
            || name.StartsWith(MapBuilder.PlacePrefix, System.StringComparison.Ordinal);

        /// <summary>
        /// Dónde está, dentro de la ventana 3D, lo más alto de un objeto del lugar (la cabeza de
        /// una persona, el borde de la pizarra): de 0 a 1 de izquierda a derecha y de abajo arriba.
        /// Sirve para poner su nombre encima. False si no está o queda detrás de la cámara.
        /// </summary>
        public bool TopOf(string id, out Vector2 point)
        {
            point = default;
            Transform? item = FindIn(_place, id);
            if (item == null || !item.gameObject.activeInHierarchy)
            {
                return false;
            }

            bool any = false;
            Bounds bounds = default;
            foreach (Renderer shape in item.GetComponentsInChildren<Renderer>())
            {
                if (!any)
                {
                    bounds = shape.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(shape.bounds);
                }
            }

            if (!any)
            {
                return false;
            }

            Vector3 viewport = _camera.WorldToViewportPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            if (viewport.z <= 0f)
            {
                return false;
            }

            point = new Vector2(viewport.x, viewport.y);
            return true;
        }

        private static Transform? FindIn(Transform root, string name)
        {
            foreach (Transform item in root.GetComponentsInChildren<Transform>())
            {
                if (item.name == name)
                {
                    return item;
                }
            }

            return null;
        }

        /// <summary>
        /// Dibuja el lugar de una sección (tu sala, tu aula o tu pega) con su gente; si nada
        /// cambió desde la última vez, no hace nada. Se ve con <see cref="SceneView.Place"/>.
        /// </summary>
        public void ShowPlace(PlaceView place)
        {
            if (place.Signature == _placeShown)
            {
                return;
            }

            _placeShown = place.Signature;
            _classroom = place.IsClassroom;
            _placeHeard = place.Workplace == null ? SoundScape.Classroom : SoundScape.OfWork(OfficeBuilder.PlaceOf(place.Workplace));
            ShapeKit.ClearChildren(_place);
            _kit.Parent = _place;
            PlaceBuilder.Build(_kit, place);
            _kit.Parent = _room;
            ApplyMode();
        }

        /// <summary>
        /// Dibuja el mapa de tu barrio con sus lugares (D5c2); si nada cambió, no hace nada.
        /// Se ve con <see cref="SceneView.Map"/>.
        /// </summary>
        public void ShowMap(NeighborhoodView map, HomeMemberView? player)
        {
            string signature = "mapa|" + map.Signature + "|" + (player?.AgeInYears ?? 0);
            if (signature == _placeShown)
            {
                return;
            }

            _placeShown = signature;
            _placeHeard = SoundScape.Street;
            ShapeKit.ClearChildren(_place);
            _kit.Parent = _place;
            MapBuilder.Build(_kit, map, player);
            _kit.Parent = _room;
        }

        /// <summary>Dibuja una salida del barrio: el lugar con el jugador y con quien fue. Se ve con <see cref="SceneView.Outing"/>.</summary>
        public void ShowOuting(OutingView outing)
        {
            string signature = "salida|" + outing.Signature;
            if (signature == _placeShown)
            {
                return;
            }

            _placeShown = signature;
            _placeHeard = SoundScape.OfOuting(outing.Shape);
            ShapeKit.ClearChildren(_place);
            _kit.Parent = _place;
            OutingBuilder.Build(_kit, outing);
            _kit.Parent = _room;
            HideWallsInFront();
        }

        /// <summary>
        /// Dibuja una casa en venta por dentro (D7b-1b): el interior de Blender de la vivienda del
        /// aviso, vacío como se muestra una casa que se vende, contigo y el corredor. Se ve con
        /// <see cref="SceneView.Visit"/>, encuadrada como tu casa.
        /// </summary>
        public void ShowVisit(HomeView home)
        {
            string signature = "visita|" + home.Signature;
            if (signature == _placeShown)
            {
                return;
            }

            _placeShown = signature;
            _placeHeard = SoundScape.QuietRoom;
            ShapeKit.ClearChildren(_place);
            _kit.Parent = _place;
            Anchors anchors = RoomBuilder.CreateAnchors(_place, home);
            RoomBuilder.BuildRoom(_kit, home, anchors);
            RoomBuilder.EmptyForSale(_place);
            RoomBuilder.BuildPeople(_kit, home.Members, anchors["ancla.gente"].localPosition);
            (_visitShift, _visitZoom) = RoomBuilder.Frame(_place, home);
            _kit.Parent = _room;
            ApplyMode();
        }

        /// <summary>
        /// Destaca a la persona de un momento (D5c3) en lo que se ve ahora: un anillo a sus pies y
        /// una flecha suave sobre su cabeza, del color de los momentos. Con null se quita. Si esa
        /// persona no está en la escena (no es de tu curso, no vive contigo), no se marca a nadie.
        /// </summary>
        public void Highlight(int? personId)
        {
            if (_highlight != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_highlight);
                }
                else
                {
                    DestroyImmediate(_highlight);
                }

                _highlight = null;
            }

            if (personId == null)
            {
                return;
            }

            string id = personId.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            Transform root = ActiveRoot;
            Transform? person = FindIn(root, PlaceBuilder.PersonPrefix + id) ?? FindIn(root, RoomBuilder.FamilyPrefix + id);
            if (person == null)
            {
                return;
            }

            Bounds bounds = default;
            bool any = false;
            foreach (Renderer shape in person.GetComponentsInChildren<Renderer>())
            {
                if (any)
                {
                    bounds.Encapsulate(shape.bounds);
                }
                else
                {
                    bounds = shape.bounds;
                    any = true;
                }
            }

            if (!any)
            {
                return;
            }

            _highlight = new GameObject("Marca del momento");
            _highlight.transform.SetParent(root, false);
            Transform previous = _kit.Parent;
            _kit.Parent = _highlight.transform;
            Vector3 feet = root.InverseTransformPoint(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
            // Quien está sentado llega con el cuerpo más abajo que el piso: el anillo va siempre sobre él.
            feet.y = Mathf.Max(feet.y, 0f);
            Vector3 head = root.InverseTransformPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            float width = Mathf.Max(bounds.size.x, bounds.size.z) * 1.6f;
            _kit.Shape(PrimitiveType.Cylinder, "Anillo del momento", feet + new Vector3(0f, 0.015f, 0f), new Vector3(width, 0.01f, width), MomentMark);
            GameObject arrow = _kit.Shape(PrimitiveType.Cube, "Flecha del momento", head + new Vector3(0f, 0.28f, 0f), new Vector3(0.16f, 0.16f, 0.16f), MomentMark);
            arrow.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
            _kit.Parent = previous;
        }

        /// <summary>El rectángulo de la pantalla que ocupa un objeto (todas sus formas visibles).</summary>
        private bool ScreenRect(Transform item, out Rect rect)
        {
            rect = default;
            bool any = false;
            Vector2 min = Vector2.positiveInfinity;
            Vector2 max = Vector2.negativeInfinity;
            foreach (Renderer shape in item.GetComponentsInChildren<Renderer>())
            {
                if (!shape.enabled)
                {
                    continue;
                }

                Bounds bounds = shape.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = bounds.center + Vector3.Scale(bounds.extents, new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1));
                    Vector3 screen = _camera.WorldToScreenPoint(point);
                    if (screen.z <= 0f)
                    {
                        continue;
                    }

                    min = Vector2.Min(min, screen);
                    max = Vector2.Max(max, screen);
                    any = true;
                }
            }

            if (any)
            {
                rect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }

            return any;
        }

        /// <summary>
        /// Dibuja la casa, el barrio y, si trabaja, el lugar de trabajo;
        /// si nada cambió desde la última vez, no hace nada.
        /// </summary>
        public void Show(HomeView home, DailyPlace place, WorkplaceView? workplace)
        {
            if (_season != home.Season)
            {
                _season = home.Season;
                ApplyLight();
            }

            string signature = home.Signature + "|" + place + "|" + (workplace?.Signature ?? "-");
            if (signature == _shown)
            {
                return;
            }

            _shown = signature;
            _me = RoomBuilder.FamilyPrefix + MemberId(home);
            _homeHeard = SoundScape.OfHome(home.Members.Count);
            _workHeard = workplace == null ? SoundScape.QuietRoom : SoundScape.OfWork(OfficeBuilder.PlaceOf(workplace));
            Clear();

            _kit.Parent = _room;
            int first = _room.childCount;
            Anchors anchors = RoomBuilder.CreateAnchors(_room, home);
            RoomBuilder.BuildRoom(_kit, home, anchors);
            RoomBuilder.BuildFurniture(_kit, home, anchors);
            HomePeople.Build(_kit, home, anchors);
            SceneObjectBuilder.BuildRoomObjects(_kit, home, anchors);
            (_roomShift, _roomZoom) = RoomBuilder.Frame(_room, home);
            _sickbed = null;
            foreach (HomeMemberView member in home.Members)
            {
                if (member.IsPlayer && member.Activity == HomeActivity.Rest && home.PlayerStage != LifeStage.Baby)
                {
                    _sickbed = anchors["ancla.cama"].position;
                }
            }

            GroundShadow.Build(_kit, _room, first);

            _kit.Parent = _block;
            NeighborhoodBuilder.Build(_kit, home, place);

            if (workplace != null)
            {
                _kit.Parent = _work;
                OfficeBuilder.Build(_kit, workplace);
            }

            // La cámara vuelve a encuadrar: la pieza nueva puede ser más grande (D7a-5e).
            ApplyMode();
        }

        /// <summary>
        /// El ánimo del jugador se nota en la luz: con felicidad baja el cielo se nubla y
        /// el sol baja; desde 60 hacia arriba, día despejado. Es solo cómo se ve el número.
        /// </summary>
        public void SetMood(int happiness, bool sick = false)
        {
            // Enfermo, la casa se ve apagada aunque andes contento (idea 24).
            _clear = Mathf.Clamp01(happiness / 60f) * (sick ? 0f : 1f);
            _sick = sick;
            ApplyLight();
        }

        /// <summary>La estación que se ve (null: todavía ninguna) y qué tan despejado está el ánimo, de 0 a 1.</summary>
        private Season? _season;
        private float _clear = 1f;

        private bool _sick;

        /// <summary>Cuánta luz queda en la casa cuando dejaste pasar una enfermedad: en penumbra, pero se ve todo.</summary>
        private const float SickSun = 0.5f;
        private const float SickAmbient = 0.62f;
        private static readonly Color SickSky = new Color(0.36f, 0.38f, 0.40f);

        /// <summary>Pone el cielo, el sol y la luz de las sombras según la estación (D16b) y el ánimo del jugador.</summary>
        private void ApplyLight()
        {
            SeasonLight light = SeasonLight.Of(_season ?? Season.Spring);
            _camera.backgroundColor = Color.Lerp(GreySky, light.Sky, _clear);
            _sun.color = light.Sun;
            _sun.intensity = Mathf.Lerp(light.Strength * 0.67f, light.Strength, _clear);
            _sun.transform.rotation = Quaternion.Euler(light.Height, -30f, 0f);
            RenderSettings.ambientLight = light.Ambient;
            if (_sick)
            {
                _camera.backgroundColor = SickSky;
                _sun.intensity *= SickSun;
                RenderSettings.ambientLight = light.Ambient * SickAmbient;
            }
        }

        /// <summary>
        /// Un momento de la tanda que pasó hace meses (P4g-2, idea 6 de Recuerdos de Google Fotos): la
        /// escena sale un poco apagada, como algo que ya ocurrió. Va después de <see cref="SetMood"/>.
        /// </summary>
        public void SetPast(bool past)
        {
            if (!past)
            {
                return;
            }

            _camera.backgroundColor = Color.Lerp(_camera.backgroundColor, GreySky, 0.5f);
            _sun.intensity *= 0.8f;
        }

        /// <summary>
        /// Dibuja la vista actual en una imagen del tamaño pedido, sin pasar por la pantalla.
        /// Lo usan las capturas automáticas para revisar el diseño sin abrir el juego.
        /// </summary>
        public Texture2D RenderToTexture(int width, int height, float shift = 0f)
        {
            var target = new RenderTexture(width, height, 24) { antiAliasing = Mathf.Max(1, QualitySettings.antiAliasing) };
            RenderTexture? previous = RenderTexture.active;
            Rect onScreen = _camera.rect;
            _camera.targetTexture = target;
            _camera.rect = new Rect(0f, 0f, 1f, 1f);
            Fit(width / (float)height, shift);
            _camera.Render();

            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();

            RenderTexture.active = previous;
            _camera.targetTexture = null;
            _camera.rect = onScreen;
            _camera.ResetProjectionMatrix();
            target.Release();
            DestroyImmediate(target);
            return image;
        }

        private void LateUpdate()
        {
            if (_viewport == null)
            {
                return;
            }

            // El lienzo es de pantalla completa: sus esquinas ya están en píxeles.
            var corners = new Vector3[4];
            _viewport.GetWorldCorners(corners);
            float width = corners[2].x - corners[0].x;
            float height = corners[2].y - corners[0].y;
            if (width > 1f && height > 1f)
            {
                _camera.pixelRect = new Rect(corners[0].x, corners[0].y, width, height);
                Fit(width / height, FocusShift(corners[0].y, height));
            }
        }

        /// <summary>
        /// Cuánto subir la imagen (de -1 a 1, en alto de pantalla) para que la casa quede al centro
        /// del hueco libre (<see cref="Focus"/>) y no detrás de la barra o de la hoja.
        /// </summary>
        public float FocusShift(float viewportBottom, float viewportHeight)
        {
            if (_focus == null || viewportHeight <= 1f)
            {
                return 0f;
            }

            var corners = new Vector3[4];
            _focus.GetWorldCorners(corners);
            // Mientras otra pantalla cambia de tamaño la hoja, el hueco puede quedar aplastado un instante: ahí la
            // casa se caía al fondo y quedaba puro cielo (lo vio Isaias en su teléfono). Se guarda el último bueno.
            if (corners[2].y - corners[0].y < viewportHeight * SmallestFocus)
            {
                return _lastShift;
            }

            float center = ((corners[0].y + corners[2].y) / 2f) - viewportBottom;
            _lastShift = Mathf.Clamp(((center / viewportHeight) * 2f) - 1f, 0f, MaxShift);
            return _lastShift;
        }

        /// <summary>Lo más chico que puede ser el hueco del 3D para hacerle caso (en parte del alto de la pantalla).</summary>
        private const float SmallestFocus = 0.12f;

        /// <summary>Lo más que la casa sube.</summary>
        private const float MaxShift = 0.7f;

        private float _lastShift;

        /// <summary>
        /// Ajusta la cámara a la forma de la imagen: el ángulo vertical se abre para que a lo ancho
        /// se vea lo mismo, y la imagen se corre hacia arriba o abajo según <paramref name="shift"/>.
        /// </summary>
        private void Fit(float aspect, float shift)
        {
            _camera.ResetProjectionMatrix();
            _camera.aspect = aspect;
            _camera.fieldOfView = Mathf.Clamp(2f * Mathf.Atan(HalfWidthTan / aspect) * Mathf.Rad2Deg, 30f, 100f);
            if (Mathf.Abs(shift) > 0.001f)
            {
                Matrix4x4 projection = _camera.projectionMatrix;
                projection[1, 2] = -shift;
                _camera.projectionMatrix = projection;
            }
        }

        private void Clear()
        {
            ShapeKit.ClearChildren(_room);
            ShapeKit.ClearChildren(_block);
            ShapeKit.ClearChildren(_work);
            ShapeKit.ClearChildren(_place);
            _placeShown = null;
            _kit.ReleaseMaterials();
        }

        /// <summary>
        /// Mueve la cámara y muestra solo lo que se está viendo. Cada vista tiene su punto de
        /// siempre (desde donde se mira) y su centro (adonde se mira); el giro del jugador
        /// mueve la cámara en círculo alrededor de ese centro, a la misma altura.
        /// </summary>
        private void ApplyMode()
        {
            _room.gameObject.SetActive(_view == SceneView.Room);
            _block.gameObject.SetActive(_view == SceneView.Neighborhood);
            _work.gameObject.SetActive(_view == SceneView.Work);
            _place.gameObject.SetActive(_view == SceneView.Place || _view == SceneView.Map || _view == SceneView.Outing || _view == SceneView.Visit);
            (Vector3 eye, Vector3 center) = _view switch
            {
                // Más alta y más lejos: se ve la cuadra entera y el colegio no tapa las casas.
                SceneView.Neighborhood => (new Vector3(-1f, 34f, -26f), new Vector3(-1f, 0f, 2.5f)),
                SceneView.Work => (new Vector3(4.4f, 6.4f, -7.6f), new Vector3(-0.2f, 0.5f, 0.4f)),
                // La sala se mira desde el costado: el curso mira a la pizarra (a la izquierda) y así se le ven las caras.
                SceneView.Place when _classroom => (new Vector3(-1.2f, 7.6f, -9.4f), new Vector3(-0.3f, 0.4f, 0.3f)),
                // El lugar de una sección se mira un poco más de arriba, para ver a todos en sus puestos.
                SceneView.Place => (new Vector3(4.6f, 7.4f, -7.4f), new Vector3(-0.2f, 0.4f, 0.4f)),
                // El mapa del barrio, desde bien arriba para ver todos sus lugares.
                SceneView.Map => (new Vector3(0f, 17f, -13f), new Vector3(0f, 0f, 0.6f)),
                // Una salida, de cerca: el lugar y las dos figuras.
                SceneView.Outing => (new Vector3(3.6f, 4.6f, -5.6f), new Vector3(0f, 0.6f, 0.4f)),
                _ => (new Vector3(3.6f, 5.4f, -6.4f), new Vector3(-0.2f, 0.5f, 0.5f)),
            };

            if (_view == SceneView.Room && _sickbed.HasValue)
            {
                // En cama se mira de cerca, desde los pies, con el velador al otro lado (boceto 2A del 27-12-2026).
                center = _sickbed.Value + SickbedCenter;
                eye = center + SickbedEye;
            }
            else if (_view == SceneView.Room)
            {
                if (_closeUp && MiddleOfPeople(out Vector3 middle))
                {
                    center = middle;
                    eye = center + new Vector3(1.7f, 3.1f, -3.1f);
                }
                else
                {
                    Vector3 offset = (eye - center) * _roomZoom;
                    center += _roomShift;
                    eye = center + offset;
                }
            }
            else if (_view == SceneView.Visit)
            {
                // La casa en venta se mira como tu casa: desde la misma esquina, alejada para que quepa entera.
                Vector3 offset = (eye - center) * _visitZoom;
                center += _visitShift;
                eye = center + offset;
            }

            _camera.transform.position = center + (Quaternion.Euler(0f, _yaw, 0f) * (eye - center));
            _camera.transform.LookAt(center);
            HideWallsInFront();
        }

        /// <summary>
        /// Los muros (las formas que se llaman "Muro ...") que quedan entre la cámara y el centro
        /// de la pieza o del trabajo se esconden; los del otro lado se ven. Con la vista de
        /// siempre no se esconde ninguno.
        /// </summary>
        private void HideWallsInFront()
        {
            Vector3 toCamera = _camera.transform.position;
            toCamera.y = 0f;
            foreach (Transform root in new[] { _room, _work, _place })
            {
                foreach (Renderer shape in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!shape.name.StartsWith("Muro", System.StringComparison.Ordinal))
                    {
                        continue;
                    }

                    // Hacia dónde está el muro desde el centro de su lugar, en el piso.
                    Vector3 side = shape.transform.position - root.position;
                    side.y = 0f;
                    shape.enabled = Vector3.Dot(side.normalized, toCamera.normalized) < 0.25f;
                }
            }
        }
    }
}
