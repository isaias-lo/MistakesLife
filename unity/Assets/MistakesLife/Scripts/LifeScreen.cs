#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// La pantalla principal (docs/diseno-juego.md, "Pantalla principal", boceto S1Filas aprobado).
    /// De arriba hacia abajo: la cabecera (retrato, nombre y edad, curso y comuna, el mes y el
    /// día), la escena 3D del lugar donde estás, "Lo que pasa" (lo que trajo el último paso),
    /// las barras de la vida con su ícono y su porcentaje, los botones (el círculo de Volver al
    /// pasado, "Seguir un mes" y "Un año") y la barra de grupos (Tu gente, Estudios, Dinero,
    /// Celular y Más). Cuando pasa algo importante, la carta del momento ocupa el lugar de las
    /// barras y los botones hasta que el jugador decide.
    /// Se crea sola al apretar Play, en cualquier escena: no hay que configurar nada.
    /// Regla: aquí no se decide nada. Se dibuja la foto de LifePresenter (núcleo) y se le pasan los toques.
    /// </summary>
    public sealed partial class LifeScreen : MonoBehaviour
    {
        /// <summary>Cuántas líneas del diario se muestran (las más nuevas primero).</summary>
        private const int JournalLines = 60;

        /// <summary>Cuántas líneas nuevas del diario se destacan en "Lo que pasa".</summary>
        private const int NewsLines = 3;

        /// <summary>Alto máximo de lo que va en la hoja de abajo; si es más largo, tiene scroll.</summary>
        private const float MaxSheetBody = 860f;

        /// <summary>Alto máximo de "Lo que pasa" en un mes normal (el resto es para el 3D y las barras).</summary>
        private const float MaxWhatHappens = 420f;

        /// <summary>Alto que gana la hoja cuando se esconde la franja de las secciones.</summary>
        private const float HiddenBarRoom = 180f;

        /// <summary>Cuántos meses muestra la página de un capítulo (regla de forma: listas de cuatro o cinco).</summary>
        private const int MaxChapterMonths = 3;

        /// <summary>Cuántas cosas de cada mes muestra la página de un capítulo.</summary>
        private const int MaxChapterLines = 2;

        /// <summary>Cuánto se estiran los fondos de la barra y la hoja fuera de la pantalla.</summary>
        private const float Beyond = 400f;

        /// <summary>Cuánto demora la carta del evento en subir.</summary>
        private const float SlideSeconds = 0.35f;

        /// <summary>Ancho de cada botón Casa, Barrio y Trabajo (van en fila, arriba a la derecha del 3D).</summary>
        private const float ViewSwitchWidth = 180f;

        /// <summary>Alto de la etiqueta de adónde vas, abajo del 3D (dos líneas).</summary>
        private const float PlaceHeight = 100f;

        private readonly List<JournalLine> _journal = new List<JournalLine>();

        /// <summary>Las líneas del diario que trajo el último paso (las más nuevas primero).</summary>
        private readonly List<JournalLine> _lastNews = new List<JournalLine>();

        /// <summary>La noticia del país o la ciudad que salió en el último paso, si salió alguna.</summary>
        private NewsView? _lastHeadline;

        /// <summary>Si la parte de abajo muestra la lista de momentos para volver al pasado.</summary>
        private bool _pickingMoment;

        /// <summary>El momento elegido en la lista de Volver al pasado, mientras se pregunta si de verdad vuelves.</summary>
        private int? _confirmMoment;

        /// <summary>El capítulo del año que se acaba de cerrar, mientras se muestra en la hoja.</summary>
        private ChapterView? _chapter;
        private ContentDatabase? _content;
        private LifePresenter? _presenter;
        private StartMenu? _menu;
        private Tutorial? _tutorial;
        private PhoneScreen _phone = null!;

        /// <summary>La llamada que ya se abrió sola en el celular (para no abrirla de nuevo si la cierras).</summary>
        private string? _callOpenedFor;
        private MoneyScreen _money = null!;
        private BudgetScreen _budget = null!;
        private FreeTimeScreen _freeTimeScreen = null!;
        private ChildNameScreen _childName = null!;

        // El reloj rosa de la cabecera, al lado de tu plata (tiempo libre, 12-12-2026).
        private RectTransform _freeTimeHeader = null!;
        private StatusScreen _status = null!;

        // Lo último que mostró cada barra: se mueve desde ahí solo si cambió (una vez, nunca en bucle).
        private readonly Dictionary<string, int> _barsShown = new Dictionary<string, int>();
        private HousingScreen _housing = null!;
        private HealthScreen _health = null!;
        private BankScreen _bank = null!;
        private NoticeStack _notices = null!;

        /// <summary>Si la pantalla se armó para una captura: ahí el aviso del banco solo sale cuando se pide.</summary>
        private bool _capturing;
        private CourtScreen _court = null!;

        // De quién ya cayeron los sellos (D15-5f): caen una sola vez por vida.
        private string? _closedFileShown;

        // La hoja del calendario (D15-5e): qué mes ya se vio, si hay que mostrar la del mes nuevo y cuál se va.
        private string? _sheetKey;
        private bool _sheetFresh;
        private string _sheetGoneMonth = string.Empty;
        private string _sheetGoneYear = string.Empty;
        private RectTransform? _monthSheet;
        private LifeLineScreen _lifeLine = null!;

        /// <summary>"Tu infancia en un minuto" (Desde los 18, P4d).</summary>
        private ChildhoodScreen _childhood = null!;
        private FolderScreen _folder = null!;
        private HabitsScreen _habits = null!;
        private StudiesScreen _studies = null!;
        private StudyScreen _study = null!;
        private TeamScreen _team = null!;
        private ActionsScreen _actions = null!;
        private PeopleScreen _people = null!;
        private PlaceScreen _place = null!;
        private MapScreen _map = null!;
        private RectTransform _freeTime = null!;
        private RectTransform _safe = null!;
        private RectTransform _page = null!;
        private float _sheetWidth;
        private RectTransform _sheet = null!;

        // La carta del evento sube desde abajo: cuándo empezó a subir (o -1 si está quieta)
        // y de qué evento es, para animar solo cuando llega uno nuevo.
        private float _slideStart = -1f;
        private EventView? _shownEvent;

        /// <summary>La vista que tenías antes de que un momento llevara la escena a su lugar (D5c3).</summary>
        private SceneView? _viewBeforeMoment;

        /// <summary>Dónde y con quién, mientras la escena sigue un momento o el cierre del mes.</summary>
        private string? _followCaption;

        /// <summary>Si en el próximo dibujo hay que mirar el cierre del paso (D5c3) y cuántas semanas pasaron.</summary>
        private bool _checkMonth;
        private int _monthWeeks;

        /// <summary>Semanas que corrieron en el último toque de avanzar: "Lo que pasa" cuenta lo que hizo tu costumbre en ellas.</summary>
        private int _habitWeeks;

        /// <summary>Las fotos carnet de "Lo que hiciste por costumbre" (P4a).</summary>
        private PeoplePhotos? _habitPhotos;

        // La foto 3D de lo que más hizo tu costumbre en el año (idea 43).
        private YearPhotos? _habitScenes;

        /// <summary>Cuántas decisiones de la costumbre se ven en el capítulo; el resto queda en el diario.</summary>
        private const int MaxHabitLines = 4;

        /// <summary>
        /// Transparencia de la hoja mientras la carta sube: parte invisible, así nunca se ve
        /// la carta un instante en su lugar final antes de empezar a subir (el "doble toque").
        /// </summary>
        private CanvasGroup _sheetFade = null!;

        /// <summary>Si la carta se anima al llegar (no en las capturas automáticas, que son fotos quietas).</summary>
        private bool _animate = true;

        /// <summary>El aviso "Arrastra para girar", hasta que el jugador gire la maqueta una vez.</summary>
        private RectTransform _orbitHint = null!;
        private TextMeshProUGUI _orbitHintLabel = null!;

        /// <summary>Clave guardada en el teléfono cuando el jugador ya giró la maqueta (el aviso no vuelve).</summary>
        private const string OrbitSeenKey = "giro_visto";

        /// <summary>Lo que pasó en el último toque (tiempo y cambios), o null si no hay nada que contar.</summary>
        private StepSummary? _lastStep;

        private TextMeshProUGUI _name = null!;
        private TextMeshProUGUI _details = null!;
        private TextMeshProUGUI _moneyLabel = null!;
        private TextMeshProUGUI _incomeLabel = null!;
        private Image _moneyIcon = null!;
        private TextMeshProUGUI _dateLabel = null!;
        private TextMeshProUGUI _yearLabel = null!;
        private PlayerPortrait _portrait = null!;

        /// <summary>Configuración (P3a): se abre desde la portada y desde Pausa.</summary>
        private SettingsScreen _settings = null!;
        private StoreScreen _store = null!;

        /// <summary>Pausa (opción A del 14-12-2026): guardado, interruptores rápidos, Configuración y salir al menú.</summary>
        private PauseScreen _pause = null!;

        /// <summary>El botón Pausa de la tira de la fecha y su palabra.</summary>
        private TextMeshProUGUI _pauseLabel = null!;
        private PlayerPortrait? _pastPortrait;

        /// <summary>Dónde se arma tu figura del pasado para su foto (lejos de los otros retratos).</summary>
        private static readonly Vector3 PastStudio = new Vector3(0f, -580f, 0f);
        private ProfileScreen _profile = null!;
        private RectTransform _summary = null!;
        private RectTransform _bars = null!;
        private RectTransform _groups = null!;

        /// <summary>Alto de la barra de grupos: ícono, nombre y márgenes (unos 70 puntos en un celular de 390).</summary>
        private const float GroupBarHeight = 194f;
        private LifeHubScreen _hub = null!;
        private StoryScreen _story = null!;
        private WillScreen? _will;
        private RectTransform _sheetBody = null!;
        private LayoutElement _sheetSize = null!;
        private RectTransform _footer = null!;
        private RectTransform _history = null!;
        private RectTransform _news = null!;
        private RectTransform _newsBody = null!;
        private RectTransform? _newsTop;
        private RectTransform _topBar = null!;
        private RectTransform _dateStrip = null!;
        private RectTransform _focus = null!;
        private RectTransform _momentBand = null!;
        private RectTransform _momentDate = null!;
        private RectTransform? _stamp;
        private float _stampUntil;
        private RectTransform _historyBody = null!;
        private TextMeshProUGUI _historyTitle = null!;
        private Button _closeHistory = null!;
        private HomeScene _home = null!;
        private Button _roomButton = null!;
        private Button _blockButton = null!;
        private Button _workButton = null!;
        private RectTransform _viewButtons = null!;
        private string _placeCaption = string.Empty;
        private string? _workCaption;
        private TextMeshProUGUI _placeLabel = null!;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateOnPlay()
        {
            if (FindAnyObjectByType<LifeScreen>() == null)
            {
                new GameObject(nameof(LifeScreen)).AddComponent<LifeScreen>();
            }
        }

        private void Start()
        {
            Settings.Apply();
            Build();
            try
            {
                _content = CoreLoader.LoadContent();
                _menu = new StartMenu(_safe, _content)
                {
                    LifeChosen = StartLife,
                    FromEighteenChosen = StartLifeFromEighteen,
                    ContinueChosen = Refresh,
                    HelpChosen = () => _tutorial!.Show(),
                    CurrentLife = () => _presenter?.Snapshot(),
                };
                _tutorial = new Tutorial(_safe, _content);
                BuildSettings(_content);
                ContinueSavedLife();
                ShowMenu();
                if (!Settings.FirstTimeDone)
                {
                    // La primera vez (idea 37): idioma, 18+ y "¿Cómo lees mejor?", encima de la portada.
                    new FirstTimeScreen(_safe, _content).Show();
                }
            }
            catch (System.Exception ex)
            {
                // Sin contenido no hay juego: se muestra el error para poder copiarlo.
                _name.text = "Error";
                _details.textWrappingMode = TextWrappingModes.Normal;
                _details.text = ex.Message;
                Debug.LogException(ex);
            }
        }

        /// <summary>Arma Configuración y Pausa, y los conecta con la portada, el tutorial y el guardado.</summary>
        private void BuildSettings(ContentDatabase content)
        {
            _settings = new SettingsScreen(_safe, content)
            {
                CurrentLife = () => _presenter,
                HelpChosen = () => _tutorial!.Show(),
                Closed = () =>
                {
                    // Lo de atrás se vuelve a dibujar con lo elegido (la letra, los íconos).
                    if (_presenter != null && _menu != null && !_menu.IsOpen)
                    {
                        Refresh();
                    }
                },
            };
            _menu!.SettingsChosen = () => _settings.Show();
            _store = new StoreScreen(_safe, content, _portrait)
            {
                CurrentLife = () => _presenter,
                Purchased = () =>
                {
                    ApplyPurchases();
                    Save();
                },
                ContinueLife = () =>
                {
                    _settings.Close();
                    _menu!.Close();
                    Refresh();
                },
            };
            _menu.StoreChosen = () => _store.Show();
            _settings.StoreChosen = () => _store.ShowPurchases();
            _pause = new PauseScreen(_safe, _portrait)
            {
                SaveLife = Save,
                OpenSettings = () => _settings.Show(),
                OpenHelp = () => _tutorial!.Show(),
                ExitToMenu = ShowMenu,
                LifeEnded = () =>
                {
                    Save();
                    Refresh();
                },
            };
        }

        /// <summary>Deja abierto en la vida actual lo que compró la persona que juega (la Tienda del menú).</summary>
        private void ApplyPurchases()
        {
            if (_presenter != null)
            {
                PurchaseStore.Book.ApplyTo(_presenter.Session);
            }
        }

        /// <summary>Abre una página de la Tienda, para las capturas.</summary>
        public void OpenStoreForCapture(StoreScreen.Page page, string productId) => _store.ShowForCapture(page, productId);

        /// <summary>Abre Configuración en una pestaña (0 a 3), para las capturas.</summary>
        public void OpenSettingsForCapture(int tab) => _settings.Show(tab);

        /// <summary>Abre una pestaña de Configuración bajada hasta el fondo, para las capturas.</summary>
        public void OpenSettingsScrolledForCapture(int tab) => _settings.ShowScrolledForCapture(tab);

        /// <summary>Abre el buscador de Configuración con algo escrito, para las capturas.</summary>
        public void OpenSettingsSearchForCapture(string query) => _settings.ShowSearchForCapture(query);

        /// <summary>Abre la hoja del sonido de cada app, para las capturas.</summary>
        public void OpenAppSoundsForCapture() => _settings.ShowAppSounds();

        /// <summary>Abre Pausa, para las capturas.</summary>
        public void OpenPauseForCapture() => _pause.Show(_presenter!);

        /// <summary>Abre Pausa con la pregunta de terminar esta vida, para las capturas.</summary>
        public void OpenPauseEndForCapture() => _pause.ShowAskingEnd(_presenter!);

        /// <summary>Abre una pregunta de la primera vez (1 a 3), para las capturas.</summary>
        public void OpenFirstTimeForCapture(int step) => new FirstTimeScreen(_safe, _content!).Show(step);

        /// <summary>
        /// Solo para las capturas automáticas (SceneCaptures): arma la pantalla con una vida
        /// ya avanzada, sin esperar al Play, y con el menú de inicio encima si se pide.
        /// </summary>
        public void ShowForCapture(ContentDatabase content, LifePresenter life, bool withMenu)
        {
            _animate = false;
            _capturing = true;
            Build();
            _content = content;
            _menu = new StartMenu(_safe, content)
            {
                LifeChosen = StartLife,
                FromEighteenChosen = StartLifeFromEighteen,
                ContinueChosen = Refresh,
                CurrentLife = () => _presenter?.Snapshot(),
            };
            _tutorial = new Tutorial(_safe, content);
            BuildSettings(content);
            _presenter = life;
            ReloadJournal();
            Refresh();
            if (withMenu)
            {
                _menu.ShowMenu();
            }
        }

        /// <summary>Abre "Tu infancia en un minuto" de la vida actual (arriba, o al final con lo que traes), para las capturas.</summary>
        public void OpenChildhoodForCapture(bool end)
        {
            ShowChildhood(_presenter!);
            if (end)
            {
                _childhood.ScrollToEndForCapture();
            }
        }

        /// <summary>Abre un paso de la ficha de Nueva vida (1 a 3) con una vida nueva, para las capturas.</summary>
        public void OpenBirthStepForCapture(LifePresenter newLife, int step)
        {
            _menu!.ShowBirthStepForCapture(newLife, step);
        }

        /// <summary>Abre el editor de caras de una vida nueva en una pestaña, para las capturas.</summary>
        public void OpenFaceEditorForCapture(LifePresenter newLife, string tab)
        {
            _menu!.ShowFaceEditor(newLife, tab);
        }

        /// <summary>Abre el celular encima de la vida (en sus apps, en el correo o en Mensajito), para las capturas.</summary>
        /// <summary>Abre el portal de empleo del celular (0 los avisos, 1 un aviso abierto, 2 tus postulaciones), para las capturas.</summary>
        public void OpenJobPortalForCapture(int page)
        {
            _phone.ShowJobPortal(_presenter!, page);
        }

        /// <summary>Abre el celular en la llamada que suena o en la que vas (D15-3e), para las capturas.</summary>
        public void OpenCallForCapture()
        {
            _phone.ShowCall(_presenter!);
        }

        /// <summary>Abre la app Llamadas del celular (D15-3e), para las capturas.</summary>
        public void OpenCallLogForCapture()
        {
            _phone.ShowCallLog(_presenter!);
        }

        /// <summary>Abre la app de casas del celular (0 los avisos, 1 un aviso abierto), para las capturas.</summary>
        public void OpenHomeMarketForCapture(int page)
        {
            _phone.ShowHomeMarket(_presenter!, page);
        }

        /// <summary>Abre Flechazo en el celular, en una de sus páginas, para las capturas.</summary>
        public void OpenFlechazoForCapture(FlechazoScreen.Page page, int matchIndex)
        {
            _phone.ShowFlechazo(_presenter!, page, matchIndex);
        }

        /// <summary>Abre Mercado en el celular, en una de sus páginas, para las capturas.</summary>
        public void OpenMercadoForCapture(MercadoScreen.Page page, string instrumentId)
        {
            _phone.ShowMercado(_presenter!, page, instrumentId);
        }

        /// <summary>Abre Vitrina en el celular, en una de sus páginas, para las capturas.</summary>
        public void OpenVitrinaForCapture(VitrinaScreen.Page page, string appId)
        {
            _phone.ShowVitrina(_presenter!, page, appId);
        }

        /// <summary>Abre MiTubo en el celular, en una de sus páginas, para las capturas.</summary>
        public void OpenMiTuboForCapture(MiTuboScreen.Page page, string videoKey)
        {
            _phone.ShowMiTubo(_presenter!, page, videoKey);
        }

        public void OpenInstanteForCapture(InstanteScreen.Page page, bool asBoss)
        {
            _phone.ShowInstante(_presenter!, page, asBoss);
        }

        public void OpenPhoneForCapture(bool mail, bool chats = false, bool openFirstChat = false, bool bank = false)
        {
            _phone.Show(_presenter!, mail, chats, openFirstChat, bank);
        }

        /// <summary>Abre Mensajito en el grupo de la familia (idea 34), para las capturas.</summary>
        public void OpenFamilyGroupForCapture()
        {
            _phone.ShowFamilyGroup(_presenter!);
        }

        /// <summary>Abre el celular ordenándose, con una app elegida (idea 10 de los logos), para las capturas.</summary>
        public void OpenArrangingForCapture()
        {
            _phone.ShowArranging(_presenter!);
        }

        /// <summary>Abre Mensajito con su entrada quieta encima (ideas 2 y 3 de los logos), para las capturas.</summary>
        public void OpenAppEntranceForCapture()
        {
            _phone.ShowAppEntrance(_presenter!);
        }

        /// <summary>Abre tu carpeta de papeles (o uno de sus papeles), para las capturas.</summary>
        public void OpenFolderForCapture(int? paper, string? scrollTo = null)
        {
            if (paper == null)
            {
                _folder.Show(_presenter!);
            }
            else
            {
                _folder.ShowPaper(_presenter!, paper.Value);
            }

            if (scrollTo != null)
            {
                _folder.ScrollToTextForCapture(scrollTo);
            }
        }

        /// <summary>Abre tu testamento (idea 18) o su carta de elegir a quién, para las capturas.</summary>
        public void OpenWillForCapture(bool chooser)
        {
            if (chooser)
            {
                _folder.ShowWillChooser(_presenter!);
            }
            else
            {
                _folder.ShowWill(_presenter!);
            }
        }

        /// <summary>Abre la línea de tu vida (o el capítulo de un año), para las capturas.</summary>
        public void OpenLifeLineForCapture(int? year)
        {
            if (year == null)
            {
                _lifeLine.Show(_presenter!);
            }
            else
            {
                _lifeLine.ShowYear(_presenter!, year.Value);
            }
        }

        /// <summary>Abre la carpeta del juzgado encima de la vida, para las capturas.</summary>
        public void OpenCourtForCapture()
        {
            _court.Show(_presenter!);
        }

        /// <summary>Abre tus estudios en una hoja (0 notas, 1 curso o sección, 2 malla), para las capturas.</summary>
        public void OpenStudiesForCapture(int page)
        {
            _studies.Show(_presenter!, page);
        }

        /// <summary>Abre estudiar un ramo, para las capturas: 0 tus ramos, 1 con quién, 2 una pregunta respondida, 3 el resultado.</summary>
        public bool OpenStudyForCapture(int stage)
        {
            return _study.ShowForCapture(_presenter!, stage, () => _studies.Show(_presenter!));
        }

        /// <summary>Abre una página de tu pega (equipo, agenda o lo que decides) encima de la vida, para las capturas.</summary>
        public void OpenTeamForCapture(int page)
        {
            _team.Show(_presenter!, page);
        }

        /// <summary>Abre lo que puedes hacer en un grupo (gente, estudios, salud), para las capturas.</summary>
        public void OpenActionsForCapture(string group)
        {
            OpenActions(_presenter!, group);
        }

        /// <summary>Abre Tu gente (la lista o la ficha de una persona), para las capturas.</summary>
        /// <summary>Abre tus costumbres una por una (idea 39), para las capturas.</summary>
        public void OpenHabitsForCapture()
        {
            _habits.Show(_presenter!);
        }

        /// <summary>Abre la ficha de esa persona, para las capturas.</summary>
        public void OpenPersonForCapture(int personId)
        {
            _people.Show(_presenter!, personId);

            // La ficha empieza arriba (con su cara y la racha), aunque sea más larga que la pantalla.
            Canvas.ForceUpdateCanvases();
            foreach (ScrollRect scroll in GetComponentsInChildren<ScrollRect>())
            {
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        public void OpenPeopleForCapture(bool card)
        {
            LifePresenter presenter = _presenter!;
            PeopleView people = presenter.People();
            int? id = card && people.Close.Count > 0 ? people.Close[0].Id : (int?)null;
            _people.Show(presenter, id);
        }

        /// <summary>Abre Tu familia en una de sus páginas, para las capturas.</summary>
        public void OpenFamilyForCapture(string page) => _people.OpenFamilyForCapture(_presenter!, page);

        /// <summary>Abre el lugar de una sección que se toca ("estudios" o "trabajo"), para las capturas; con <paramref name="person"/>, tocando a la primera persona.</summary>
        public bool OpenPlaceForCapture(string group, bool person)
        {
            LifePresenter presenter = _presenter!;
            PlaceView? place = presenter.Place(group);
            if (place == null)
            {
                return false;
            }

            _place.Show(presenter, group);
            if (person && (place.People.Count > 0 || place.Lead != null))
            {
                _place.SelectForCapture(place.People.Count > 0 ? place.People[0].Id : place.Lead!.Id);
            }

            return true;
        }

        /// <summary>Para las capturas: la escena como queda al cerrar un paso de esas semanas (D5c3).</summary>
        public void ShowMonthForCapture(int weeks)
        {
            _checkMonth = true;
            _monthWeeks = weeks;
            _habitWeeks = weeks;
            Refresh();
        }

        /// <summary>
        /// Abre el mapa de tu barrio (D5c2), para las capturas: solo, tocando un lugar, eligiendo
        /// con quién ir o ya en la salida. False si la vida no tiene mapa o ese lugar.
        /// </summary>
        public bool OpenMapForCapture(string? placeId, bool choose, bool go)
        {
            LifePresenter presenter = _presenter!;
            if (!MapScreen.Has(presenter))
            {
                return false;
            }

            _map.Show(presenter);
            return placeId == null || _map.PrepareForCapture(placeId, choose, go);
        }

        /// <summary>Abre tu reclamo por fraude en la app de tu banco, para las capturas (D8-E2c).</summary>
        public void OpenFraudClaimForCapture()
        {
            _bank.Show(_presenter!);
            _bank.ShowClaimForCapture();
        }

        /// <summary>Abre tus escudos contra el robo en Tu dinero, para las capturas (D8-E2c).</summary>
        public void OpenShieldsForCapture()
        {
            _money.Show(_presenter!);
            _money.ShowShieldsForCapture();
        }

        /// <summary>Abre Tu dinero encima de la vida, para las capturas.</summary>
        public void OpenMoneyForCapture(bool payslip = false, bool end = false)
        {
            _money.Show(_presenter!, payslip);
            if (end)
            {
                _money.ScrollToEnd();
            }
        }

        /// <summary>
        /// Abre tu presupuesto encima de la vida, para las capturas: con <paramref name="compare"/>, la hoja de
        /// decisión del primer gasto; con <paramref name="receipt"/>, el comprobante timbrado de cambiarlo.
        /// </summary>
        public void OpenBudgetForCapture(bool compare, bool receipt = false)
        {
            _budget.Show(_presenter!);
            if (receipt)
            {
                _budget.ReceiptForCapture();
            }
            else if (compare)
            {
                _budget.CompareFirstForCapture();
            }
        }

        /// <summary>Abre lo que te mueve, para las capturas: todo (con la primera ficha arriba) o lo de una barra.</summary>
        public void OpenStatusesForCapture(string? bar)
        {
            LifeBarView? view = bar == null ? null : _presenter!.LifeBars().FirstOrDefault(b => b.Id == bar);
            if (view != null)
            {
                _status.ShowBar(_presenter!, view);
            }
            else
            {
                // Sin barra con ese nombre, es un estado: esa ficha primero (el cansancio que se agrava).
                _status.Show(_presenter!, bar);
            }
        }

        /// <summary>Abre Salud encima de la vida, para las capturas: "entrada", "lugar" o "ficha" (D8-1c).</summary>
        public void OpenHealthForCapture(string page)
        {
            _health.OpenForCapture(_presenter!, page);
        }

        /// <summary>Abre Dónde vives encima de la vida, para las capturas: una página ("casa", "mapa", "comuna", "avisos", "aviso" o "roomies") de la comuna <paramref name="communeId"/>.</summary>
        public void OpenHousingForCapture(string page, string communeId)
        {
            if (page == "banco-dividendo")
            {
                // Tu dividendo (o Tu cuota UVA) dentro de la app del banco.
                _bank.Show(_presenter!);
                _bank.ShowDividendForCapture();
                return;
            }

            _housing.OpenForCapture(_presenter!, page, communeId);
        }

        /// <summary>Abre tu banco encima de la vida, para las capturas: la cuenta, la cartola, o los bancos para elegir (y con <paramref name="answer"/>, la respuesta del primero que te abre).</summary>
        public void OpenBankForCapture(bool statement, bool answer, bool score = false, int loan = 0, int cards = 0, bool movements = false)
        {
            _bank.Show(_presenter!, statement);
            if (movements)
            {
                _bank.ShowMovementsForCapture();
            }

            if (answer)
            {
                _bank.OpenFirstForCapture();
            }

            if (score)
            {
                _bank.ShowScoreForCapture();
            }

            // 1: simula un crédito; 2: además lo pide, para ver la respuesta del banco; 3: lo firma; 4: la carta para pagarlo antes.
            LoanView? view = loan > 0 ? _presenter!.Loan() : null;
            if (view != null && view.Amounts.Count > 0)
            {
                _bank.ShowLoanForCapture(view.Amounts[Mathf.Min(2, view.Amounts.Count - 1)], view.Terms[view.Terms.Count / 2]);
                if (loan == 2)
                {
                    _bank.TakeLoanForCapture();
                }
                else if (loan == 3)
                {
                    _bank.SignLoanForCapture();
                }
                else if (loan == 4)
                {
                    _bank.PrepayLoanForCapture();
                }
            }

            // 1: las tarjetas de crédito de tu banco; 2: además pide la primera que te dan; 3: la carta de cuánto pagas.
            if (cards > 0)
            {
                _bank.ShowCardsForCapture();
                if (cards == 3)
                {
                    _bank.ShowCardPayForCapture();
                }

                if (cards == 2)
                {
                    _bank.RequestCardForCapture();
                }
            }
        }

        /// <summary>
        /// Abre el ahorro de tu banco encima de la vida, para las capturas: sin <paramref name="save"/>,
        /// la hoja para elegir dónde guardar la primera meta; con él, ahorra de verdad (abre metas,
        /// guarda y aparta el 10 % del sueldo) y muestra tus metas.
        /// </summary>
        public void OpenSavingsForCapture(bool save)
        {
            _bank.Show(_presenter!);
            if (save)
            {
                _bank.SaveForCapture();
            }
            else
            {
                _bank.ShowSavingsForCapture(true);
            }
        }

        /// <summary>Muestra el aviso del banco con lo que llegó, para las capturas.</summary>
        public void ShowBankNoticeForCapture()
        {
            _notices.Show(_presenter!);
        }

        /// <summary>Gira la maqueta, para las capturas (la vista desde otro lado).</summary>
        public void OrbitForCapture(float degrees)
        {
            _home.Orbit(degrees);
        }

        /// <summary>El menú de inicio, encima de la vida en curso (si hay una, se puede continuar).</summary>
        private void ShowMenu()
        {
            Save();
            _menu!.ShowMenu();
        }

        /// <summary>Empieza la vida que el jugador eligió entre los nacimientos posibles.</summary>
        /// <summary>
        /// Desde los 18 (P4d): mientras el simulador vive la infancia se ve "Tu infancia se está viviendo"; después,
        /// la vida empieza en el último año del colegio con "Tu infancia en un minuto" encima.
        /// </summary>
        private void StartLifeFromEighteen(LifePresenter life)
        {
            RectTransform waiting = UiFactory.Overlay(_safe, "Viviendo tu infancia", Theme.Brand);
            RectTransform words = UiFactory.Column(waiting, "Palabras", 64, 16);
            UiFactory.Stretch(words);
            words.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            UiFactory.Label(words, life.Text("ui.infancia.cargando"), TextSize.Title, Theme.BrandInk, FontStyles.Normal, Face.Title).alignment = TextAlignmentOptions.Center;
            UiFactory.Label(words, life.Text("ui.infancia.cargando_linea"), TextSize.Body, Theme.BrandInk).alignment = TextAlignmentOptions.Center;
            StartCoroutine(LiveChildhood(life, waiting));
        }

        private System.Collections.IEnumerator LiveChildhood(LifePresenter life, RectTransform waiting)
        {
            // Dos cuadros para que la pantalla de espera alcance a dibujarse antes de los segundos de simulación.
            yield return null;
            yield return null;
            life.Session.LiveChildhood();
            Destroy(waiting.gameObject);
            StartLife(life, false);
            ShowChildhood(life);
        }

        /// <summary>Muestra "Tu infancia en un minuto" y, al empezar, el tutorial de la primera vez.</summary>
        private void ShowChildhood(LifePresenter life)
        {
            ChildhoodView? childhood = life.Childhood();
            if (childhood == null)
            {
                return;
            }

            _childhood.Show(life, childhood, () =>
            {
                Refresh();
                _tutorial!.ShowFirstTime();
            });
        }

        private void StartLife(LifePresenter life) => StartLife(life, true);

        private void StartLife(LifePresenter life, bool tutorial)
        {
            _presenter = life;
            ApplyPurchases();
            _journal.Clear();
            _pickingMoment = false;
            _confirmMoment = null;
            _lastStep = null;
            _presenter.TakeNewJournal();
            _presenter.TakeNewNews();
            _lastHeadline = null;
            Refresh();
            Save();
            if (tutorial)
            {
                _tutorial!.ShowFirstTime();
            }
        }

        /// <summary>
        /// Al abrir el juego se carga la vida guardada, si hay, para ofrecer "Continuar" en el menú.
        /// Si el guardado está dañado se aparta (el error queda en la consola) y el menú solo ofrece una vida nueva.
        /// </summary>
        private bool ContinueSavedLife()
        {
            byte[]? data = SaveStore.Read();
            if (data == null)
            {
                return false;
            }

            try
            {
                _presenter = new LifePresenter(LifeSession.LoadFromBytes(_content!, data));
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex);
                SaveStore.SetAsideBroken();
                return false;
            }

            ApplyPurchases();
            ReloadJournal();
            Refresh();
            return true;
        }

        /// <summary>El diario se vuelve a leer completo (al abrir el juego o al volver al pasado); lo nuevo empieza desde aquí.</summary>
        private void ReloadJournal()
        {
            _journal.Clear();
            IReadOnlyList<JournalLine> past = _presenter!.FullJournal();
            for (int i = past.Count - 1; i >= 0 && _journal.Count < JournalLines; i--)
            {
                _journal.Add(past[i]);
            }

            _presenter.TakeNewJournal();
            _presenter.TakeNewNews();
            _lastHeadline = null;
        }

        /// <summary>Guarda la partida después de cada paso (la app se puede cerrar en cualquier momento).</summary>
        private void Save()
        {
            if (_presenter == null)
            {
                return;
            }

            try
            {
                SaveStore.Write(_presenter.Session.SaveToBytes());
            }
            catch (System.Exception ex)
            {
                // Sin espacio o sin permiso: se sigue jugando y se intenta de nuevo en el próximo paso.
                Debug.LogException(ex);
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Save();
            }
        }

        /// <summary>Arma la estructura fija de la pantalla una sola vez.</summary>
        private void Build()
        {
            RectTransform canvas = UiFactory.CreateCanvas("Pantalla de la vida");

            // La casa en 3D ocupa toda la pantalla, detrás de todo.
            RectTransform window = UiFactory.Child(canvas, "Casa");
            UiFactory.Stretch(window);
            _home = HomeScene.Create();
            _home.Viewport = window;

            RectTransform safe = UiFactory.Child(canvas, "Zona segura");
            _safe = safe;
            UiFactory.Stretch(safe);
            safe.gameObject.AddComponent<SafeArea>();
            // La barra y la hoja llegan a los bordes: así no queda un marco de cielo alrededor.
            RectTransform page = UiFactory.Column(safe, "Pagina", 0, 0);
            UiFactory.Stretch(page);
            _page = page;

            BuildTopBar(page);

            // El hueco libre: aquí se centra la casa y van los botones para cambiar de lugar.
            RectTransform focus = UiFactory.Child(page, "Hueco");
            LayoutElement room = focus.gameObject.AddComponent<LayoutElement>();
            room.flexibleHeight = 1;
            room.minHeight = 420;
            _home.Focus = focus;
            _focus = focus;
            OrbitPad pad = OrbitPad.AddTo(focus, _home);
            pad.Tapped = TapScene;
            pad.Turned = OrbitSeen;
            BuildViewSwitch(focus);
            BuildOrbitHint(focus);

            // Momento grave (D15-2b): la fecha grande sobre la escena, arriba a la izquierda.
            _momentDate = UiFactory.Column(focus, "Fecha del momento", 0, 0);
            _momentDate.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            _momentDate.anchorMin = _momentDate.anchorMax = _momentDate.pivot = new Vector2(0f, 1f);
            _momentDate.anchoredPosition = new Vector2(32f, -PlaceHeight - 40f);
            _momentDate.gameObject.AddComponent<Image>().color = Theme.OverSceneHint;
            _momentDate.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(28, 28, 14, 18);
            ContentSizeFitter dateFit = _momentDate.gameObject.AddComponent<ContentSizeFitter>();
            dateFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            dateFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _momentDate.gameObject.SetActive(false);

            // La franja del momento ("Última hora" roja o la verde de buena noticia), entre la escena y la hoja.
            _momentBand = UiFactory.Column(page, "Franja del momento", 0, 0);
            _momentBand.gameObject.SetActive(false);

            // La hoja de abajo, oscura para leer encima del 3D: lo que pasa, las barras y los botones.
            RectTransform sheet = UiFactory.Column(page, "Hoja", 0, 24);
            VerticalLayoutGroup sheetLayout = sheet.GetComponent<VerticalLayoutGroup>();
            sheetLayout.padding = new RectOffset(44, 44, 28, 28);
            sheet.gameObject.AddComponent<Image>().color = Theme.Background;
            _sheet = sheet;
            // La hoja mide lo que tiene: todo el alto que sobra es para el 3D.
            sheet.gameObject.AddComponent<LayoutElement>().flexibleHeight = 0;
            _sheetFade = sheet.gameObject.AddComponent<CanvasGroup>();
            _summary = UiFactory.Column(sheet, "Lo que pasa", 0, 8);
            _sheetBody = UiFactory.ScrollColumn(sheet, "Cuerpo", 0, 20);
            RectTransform scroll = (RectTransform)_sheetBody.parent!.parent!;
            scroll.GetComponent<Image>().color = Color.clear;
            _sheetSize = scroll.GetComponent<LayoutElement>();
            _sheetSize.flexibleHeight = 0;
            // Las tardes libres del mes (D3): cuántas quedan para hacer algo con el tiempo parado.
            _freeTime = UiFactory.Column(sheet, "Tardes libres", 0, 0);
            _bars = UiFactory.Column(sheet, "Barras de la vida", 0, 14);
            _bars.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 8, 8);
            _footer = UiFactory.Column(sheet, "Botones", 0, 12);

            BuildGroupBar(page);
            BuildHistory(safe);
            BuildNews(safe);
            _phone = new PhoneScreen(safe) { Changed = MailRead, CallChanged = CallChanged, OpenBank = presenter => _bank.Show(presenter), OpenRecord = (presenter, record) => _health.ShowRecord(presenter, record),
                OpenSickLeave = (presenter, leave) => _health.ShowLeave(presenter, leave), OpenDisability = (presenter, ruling) => _health.ShowDisability(presenter, ruling),
                OpenAid = (presenter, aidId) => _health.ShowAid(presenter, aidId) };
            _bank = new BankScreen(safe) { Changed = BankChanged, OpenBudget = presenter => _budget.Show(presenter) };
            _notices = new NoticeStack(safe)
            {
                Open = notice =>
                {
                    if (notice.AppId == AppView.BankAppId)
                    {
                        _bank.Show(_presenter!);
                    }
                    else if (notice.AppId == LifePresenter.HabitAppId)
                    {
                        // Lo de tu costumbre está en tu diario (idea 44).
                        ShowHistory(true);
                    }
                    else
                    {
                        _phone.ShowApp(_presenter!, notice.AppId, notice.Target);
                    }
                },
                OpenPhone = () => _phone.Show(_presenter!),
                Face = id =>
                {
                    _habitPhotos ??= new PeoplePhotos(transform);
                    return _habitPhotos.Of(_presenter!, id);
                },
            };
            _budget = new BudgetScreen(safe);
            _freeTimeScreen = new FreeTimeScreen(safe) { Changed = ActionDone };
            _childName = new ChildNameScreen(safe, transform) { Changed = Refresh };
            _status = new StatusScreen(safe) { OpenHealth = presenter => _health.Show(presenter) };
            _housing = new HousingScreen(safe, transform) { Changed = ActionDone };
            _bank.OpenSellHome = presenter => _housing.ShowSell(presenter);
            _health = new HealthScreen(safe, transform) { Changed = ActionDone, OpenActions = () => OpenActions(_presenter!, "salud") };
            _money = new MoneyScreen(safe) { Changed = MailRead, OpenBank = presenter => _bank.Show(presenter), OpenBudget = presenter => _budget.Show(presenter) };
            _court = new CourtScreen(safe);
            _lifeLine = new LifeLineScreen(safe, transform) { OpenJournal = () => ShowHistory(true) };
            _childhood = new ChildhoodScreen(safe, transform);
            _folder = new FolderScreen(safe);
            _habits = new HabitsScreen(safe, transform);
            _studies = new StudiesScreen(safe) { OpenCard = id => _people.Show(_presenter!, id) };
            _study = new StudyScreen(safe) { Changed = ActionDone, Requested = MailRead };
            _team = new TeamScreen(safe)
            {
                Changed = MailRead,
                OpenCard = id => _people.Show(_presenter!, id),
                OpenPortal = page => _phone.ShowJobPortal(_presenter!, page),
                OpenPosting = id => _phone.ShowJobPosting(_presenter!, id),
            };
            _actions = new ActionsScreen(safe) { Changed = ActionDone, OpenFreeTime = presenter => _freeTimeScreen.Show(presenter) };
            _people = new PeopleScreen(safe) { Changed = ActionDone };
            _place = new PlaceScreen(safe, _home)
            {
                Changed = ActionDone,
                Requested = MailRead,
                Toggled = open => _page.gameObject.SetActive(!open),
                OpenList = group => GroupScreen(_presenter!, group)?.Invoke(),
                OpenNotebook = () => _studies.Show(_presenter!, 0),
                OpenStudy = () => OpenStudy(_presenter!),
                OpenAgenda = () => _team.Show(_presenter!, TeamScreen.AgendaPage),
                OpenTeam = page => _team.Show(_presenter!, page),
                OpenOthers = group => OpenActions(_presenter!, group),
                OpenCard = id => _people.Show(_presenter!, id),
            };
            _map = new MapScreen(safe, _home)
            {
                Changed = ActionDone,
                Toggled = open => _page.gameObject.SetActive(!open),
                OpenPeople = () => _people.Show(_presenter!),
                OpenCard = id => _people.Show(_presenter!, id),
                OpenSection = group => _place.Show(_presenter!, group),
                OpenHealthPlace = placeId => _health.ShowPlace(_presenter!, placeId),
            };

            // La carta se mueve justo antes de dibujar, después de que Unity ordena la pantalla:
            // si se moviera antes, el orden la devolvería a su lugar y se vería dos veces.
            Canvas.willRenderCanvases += Slide;
        }

        private void OnDestroy()
        {
            Canvas.willRenderCanvases -= Slide;
        }

        /// <summary>Abajo del hueco, un aviso chico: "Arrastra para girar". Se va cuando el jugador gira una vez.</summary>
        private void BuildOrbitHint(RectTransform window)
        {
            _orbitHint = UiFactory.Child(window, "Aviso de girar");
            _orbitHint.anchorMin = _orbitHint.anchorMax = new Vector2(0.5f, 0f);
            _orbitHint.pivot = new Vector2(0.5f, 0f);
            _orbitHint.sizeDelta = new Vector2(460f, 72f);
            // Encima de la etiqueta del lugar, que va abajo del todo.
            _orbitHint.anchoredPosition = new Vector2(0f, PlaceHeight + 32f);
            UiFactory.RoundedImage(_orbitHint.gameObject, Translucent(Theme.Background, 0.75f)).raycastTarget = false;
            _orbitHintLabel = UiFactory.Label(_orbitHint, string.Empty, TextSize.Note, Theme.Ink);
            UiFactory.Stretch(_orbitHintLabel.rectTransform);
            _orbitHintLabel.alignment = TextAlignmentOptions.Center;
            _orbitHint.gameObject.SetActive(PlayerPrefs.GetInt(OrbitSeenKey, 0) == 0);
        }

        /// <summary>El jugador giró la maqueta: el aviso se va y no vuelve.</summary>
        private void OrbitSeen()
        {
            _orbitHint.gameObject.SetActive(false);
            PlayerPrefs.SetInt(OrbitSeenKey, 1);
        }

        /// <summary>
        /// Se tocó la maqueta: el objeto que está ahí abre su tema (docs/archivo/diseno-app.md, "La idea").
        /// La mesa y lo que hay del mes (contrato, bolsas del súper, cuentas, la tarjeta) abren Tu
        /// dinero; el celular, el celular; las fotos y la postal, tu gente.
        /// </summary>
        private void TapScene(Vector2 screenPoint)
        {
            LifePresenter? presenter = _presenter;
            if (presenter == null || presenter.Phase != LifePhase.Living)
            {
                return;
            }

            string? id = _home.Pick(screenPoint);
            if (id == null)
            {
                return;
            }

            if (id.StartsWith("escena.casa.celular", System.StringComparison.Ordinal))
            {
                PhoneView phone = presenter.Phone();
                if (phone.HasPhone || phone.HasMail)
                {
                    _phone.Show(presenter);
                }
            }
            else if (id.StartsWith("escena.casa.foto", System.StringComparison.Ordinal) || id.StartsWith("escena.casa.postal", System.StringComparison.Ordinal))
            {
                // Las fotos y postales de tu casa abren la línea de tu vida (D15-5d).
                _lifeLine.Show(presenter);
            }
            else if (MoneyThings.Contains(id))
            {
                _money.Show(presenter);
            }
            else if (id == "escena.casa.carta_tribunal" || id == "escena.casa.sello_embargo")
            {
                _court.Show(presenter);
            }
            else if ((id == "escena.casa.mochila" || id == "escena.casa.credencial_u") && StudiesScreen.HasStudies(presenter))
            {
                _studies.Show(presenter);
            }
            else if ((id == "escena.casa.credencial_pega" || id == "escena.casa.agenda_pega") && presenter.Team() != null)
            {
                _team.Show(presenter, id == "escena.casa.agenda_pega" ? TeamScreen.AgendaPage : TeamScreen.TeamPage);
            }
        }

        /// <summary>Los objetos de la casa que abren Tu dinero al tocarlos: la mesa y lo que el mes deja encima.</summary>
        private static readonly HashSet<string> MoneyThings = new HashSet<string>
        {
            "mueble.mesa", "escena.casa.cuentas", "escena.casa.contrato_arriendo", "escena.casa.bolsas_super",
            "escena.casa.bebidas", "escena.casa.tarjeta_transporte", "escena.casa.billetera_tarjeta",
        };

        /// <summary>
        /// Se leyó un correo: se vuelve a dibujar la casa (el celular deja de brillar si ya no
        /// quedan sin leer) y la hoja (el número del botón Celular), sin tocar "Lo que pasó".
        /// </summary>
        private void MailRead()
        {
            LifePresenter presenter = _presenter!;
            LifeSnapshot life = presenter.Snapshot();
            _home.Show(life.Home, life.DailyPlace, life.Workplace);
            DrawSheet(presenter, life);
            DrawGroups(presenter);
            FitSheet();
            _place.Redraw();
        }

        /// <summary>
        /// Arriba, siempre a la vista (D6-1a, idea de Isaias del 22-11-2026): a la izquierda tu
        /// cara, tu nombre y tu edad (al tocarlos se abre tu ficha); en la esquina derecha tu plata
        /// en grande con su billete (o monedas de niño) y lo que ganas al mes (al tocarla se abre
        /// Tu dinero). Debajo, la tira con la fecha corta y el año del mundo.
        /// </summary>
        private void BuildTopBar(RectTransform page)
        {
            // La franja de arriba en Pacífico, el color de marca (D15-2, elegido el 29-11-2026).
            RectTransform top = UiFactory.Child(page, "Arriba");
            _topBar = top;
            Backdrop(top, Theme.Brand, Beyond, 0f);
            HorizontalLayoutGroup row = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(40, 40, 28, 24);
            row.spacing = 24;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            // Tu cara, tu nombre y tu edad: un solo botón que abre Tu historia (idea 53; tu ficha está adentro).
            RectTransform who = UiFactory.Child(top, "Quien");
            HorizontalLayoutGroup whoRow = who.gameObject.AddComponent<HorizontalLayoutGroup>();
            whoRow.spacing = 22;
            whoRow.childAlignment = TextAnchor.MiddleLeft;
            whoRow.childControlWidth = true;
            whoRow.childControlHeight = true;
            whoRow.childForceExpandWidth = false;
            whoRow.childForceExpandHeight = false;
            who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            Image whoTouch = who.gameObject.AddComponent<Image>();
            whoTouch.color = Color.clear;
            Button whoButton = who.gameObject.AddComponent<Button>();
            whoButton.transition = Selectable.Transition.None;
            whoButton.onClick.AddListener(OpenStory);

            _portrait = new PlayerPortrait(transform);
            _profile = new ProfileScreen(_safe, _portrait);
            _hub = new LifeHubScreen(_safe, _portrait.Texture, transform)
            {
                ModuleChosen = OpenModule,
                PhotoChosen = OpenStory,
                PlaceChosen = (place, activity) => _map.ShowAt(_presenter!, place, activity),
                Changed = ActionDone,
            };
            _story = new StoryScreen(_safe, _portrait.Texture) { DoorChosen = OpenStoryDoor };
            ProfileScreen.PortraitImage(who, _portrait.Texture, 112);
            RectTransform names = UiFactory.Column(who, "Nombre y edad", 0, 2);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            _name = UiFactory.Label(names, string.Empty, TextSize.Emphasis, Theme.BrandInk, FontStyles.UpperCase, Face.Title);
            _name.overflowMode = TextOverflowModes.Ellipsis;
            _name.textWrappingMode = TextWrappingModes.NoWrap;
            _details = UiFactory.Label(names, string.Empty, TextSize.Note, Theme.BrandInk, FontStyles.Normal, Face.Mono);
            _details.overflowMode = TextOverflowModes.Ellipsis;
            _details.textWrappingMode = TextWrappingModes.NoWrap;

            // Tu plata en la esquina: lo que más se ve de la cabecera.
            RectTransform money = UiFactory.Column(top, "Tu plata", 0, 0);
            money.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;
            Image moneyTouch = money.gameObject.AddComponent<Image>();
            moneyTouch.color = Color.clear;
            Button moneyButton = money.gameObject.AddComponent<Button>();
            moneyButton.transition = Selectable.Transition.None;
            moneyButton.onClick.AddListener(() =>
            {
                if (_presenter != null && _presenter.Phase == LifePhase.Living)
                {
                    Sounds.Play(Sound.Register);
                    _money.Show(_presenter);
                }
            });
            RectTransform amountRow = UiFactory.Child(money, "Monto");
            HorizontalLayoutGroup amountLayout = amountRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            amountLayout.spacing = 14;
            amountLayout.childAlignment = TextAnchor.MiddleRight;
            amountLayout.childControlWidth = true;
            amountLayout.childControlHeight = true;
            amountLayout.childForceExpandWidth = false;
            amountLayout.childForceExpandHeight = false;
            _moneyIcon = Icons.Place(amountRow, Icons.Bill, 56, Theme.BrandInk);
            _moneyLabel = UiFactory.Label(amountRow, string.Empty, TextSize.Title, Theme.BrandInk, FontStyles.Bold, Face.Mono);
            _moneyLabel.alignment = TextAlignmentOptions.Right;
            _moneyLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _incomeLabel = UiFactory.Label(money, string.Empty, TextSize.Note, Theme.BrandInk, FontStyles.Normal, Face.Mono);
            _incomeLabel.alignment = TextAlignmentOptions.Right;
            _incomeLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _incomeLabel.richText = true;

            // El tiempo libre debajo de tu plata (12-12-2026): el reloj rosa con lo que te queda.
            // Se toca y abre "Tu tiempo libre".
            _freeTimeHeader = UiFactory.Child(money, "Tu tiempo libre");
            HorizontalLayoutGroup freeLayout = _freeTimeHeader.gameObject.AddComponent<HorizontalLayoutGroup>();
            freeLayout.childAlignment = TextAnchor.MiddleRight;
            freeLayout.padding = new RectOffset(0, 0, 10, 0);
            freeLayout.childControlWidth = true;
            freeLayout.childControlHeight = true;
            freeLayout.childForceExpandWidth = false;
            freeLayout.childForceExpandHeight = false;

            BuildDateStrip(page);
        }

        /// <summary>
        /// La tira de la fecha (Isaias, 22-11-2026): a todo el ancho, de papel para que no se
        /// confunda con lo demás, con la fecha corta sin el día de la semana ("18 de marzo") y el
        /// año del mundo ("Año 27"), que sigue creciendo con las generaciones.
        /// </summary>
        private void BuildDateStrip(RectTransform page)
        {
            RectTransform strip = UiFactory.Child(page, "Tira de la fecha");
            _dateStrip = strip;
            Backdrop(strip, Theme.Background, 0f, 0f);
            RectTransform rule = UiFactory.Child(strip, "Linea");
            rule.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            rule.gameObject.AddComponent<Image>().color = Theme.Rule;
            rule.anchorMin = Vector2.zero;
            rule.anchorMax = new Vector2(1f, 0f);
            rule.offsetMin = Vector2.zero;
            rule.offsetMax = new Vector2(0f, 2f);
            HorizontalLayoutGroup row = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(44, 44, 12, 12);
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            row.spacing = 28;
            row.padding = new RectOffset(44, 24, 8, 8);
            _dateLabel = UiFactory.Label(strip, string.Empty, TextSize.Body, Theme.Ink, FontStyles.Bold, Face.Mono);
            _dateLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _dateLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            _yearLabel = UiFactory.Label(strip, string.Empty, TextSize.Body, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            _yearLabel.alignment = TextAlignmentOptions.Right;
            _yearLabel.textWrappingMode = TextWrappingModes.NoWrap;
            BuildPauseButton(strip);
        }

        /// <summary>
        /// El botón Pausa, a la derecha de la tira de la fecha (boceto MA1 de la opción A, 14-12-2026): lo que es
        /// del juego (Configuración, Cómo se juega, salir al menú) queda aquí, aparte de lo que vives.
        /// </summary>
        private void BuildPauseButton(RectTransform strip)
        {
            RectTransform button = UiFactory.Child(strip, "Pausa");
            Image back = UiFactory.RoundedImage(button.gameObject, Theme.PauseButton);
            Button touch = button.gameObject.AddComponent<Button>();
            touch.targetGraphic = back;
            touch.onClick.AddListener(() =>
            {
                if (_presenter != null && !_capturing)
                {
                    Sounds.Play(Sound.PageTurn);
                    _pause.Show(_presenter);
                }
            });
            HorizontalLayoutGroup layout = button.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(28, 32, 14, 14);
            layout.spacing = 14;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            button.gameObject.AddComponent<LayoutElement>().minHeight = Pieces.ButtonHeight - 16;
            Icons.Place(button, Icons.Settings, 56f, Theme.Ink);
            _pauseLabel = UiFactory.Label(button, string.Empty, TextSize.Body, Theme.Ink, FontStyles.Bold);
            _pauseLabel.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>
        /// El nombre y el primer apellido ("Vicente Flores Rivera" → "Vicente Flores"): en la
        /// cabecera va nombre, apellido y edad; el nombre completo está en tu ficha.
        /// </summary>
        private static string ShortName(string fullName)
        {
            string[] parts = fullName.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > 2 ? parts[0] + " " + parts[1] : fullName;
        }

        /// <summary>Abre tu ficha, para las capturas.</summary>
        public void OpenProfileForCapture() => _profile.Show(_presenter!);

        /// <summary>
        /// Abajo de todo: la barra de grupos (Tu gente, Estudios, Dinero, Celular y Más), con su
        /// ícono de línea fina y un punto rojo si hay algo nuevo. Se llena en <see cref="DrawGroups"/>.
        /// </summary>
        private void BuildGroupBar(RectTransform page)
        {
            RectTransform bar = UiFactory.Child(page, "Grupos");
            LayoutElement barSize = bar.gameObject.AddComponent<LayoutElement>();
            barSize.minHeight = barSize.preferredHeight = GroupBarHeight;
            barSize.flexibleHeight = 0;
            Backdrop(bar, Theme.Brand, 0f, Beyond);

            // Los botones van en su propia fila, aparte del fondo y la línea: así, al volver a
            // dibujarlos, no se borran el fondo ni la línea.
            _groups = UiFactory.Child(bar, "Botones");
            UiFactory.Stretch(_groups);
            HorizontalLayoutGroup row = _groups.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(16, 16, 22, 22);
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = true;
        }

        /// <summary>
        /// En el hueco del 3D: botones para ver la casa, el barrio o el trabajo (en fila, arriba a
        /// la derecha) y, abajo, una etiqueta que dice adónde va el personaje (o su cargo en Trabajo).
        /// </summary>
        private void BuildViewSwitch(RectTransform window)
        {
            RectTransform buttons = UiFactory.Child(window, "Vista");
            _viewButtons = buttons;
            buttons.anchorMin = new Vector2(1f, 1f);
            buttons.anchorMax = new Vector2(1f, 1f);
            buttons.pivot = new Vector2(1f, 1f);
            buttons.anchoredPosition = new Vector2(-24f, -20f);
            HorizontalLayoutGroup column = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            column.spacing = 8;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = true;
            _roomButton = UiFactory.MakeButton(buttons, string.Empty, Theme.Option, Theme.Ink, () => PickView(SceneView.Room), TextSize.Note, 0, 12);
            _blockButton = UiFactory.MakeButton(buttons, string.Empty, Theme.Option, Theme.Ink, () => PickView(SceneView.Neighborhood), TextSize.Note, 0, 12);
            _workButton = UiFactory.MakeButton(buttons, string.Empty, Theme.Option, Theme.Ink, () => PickView(SceneView.Work), TextSize.Note, 0, 12);
            SizeViewSwitch(3);

            RectTransform place = UiFactory.Child(window, "Lugar");
            // Abajo, a lo ancho: con dos líneas caben empresa y cargo, que juntos son largos.
            place.anchorMin = new Vector2(0f, 0f);
            place.anchorMax = new Vector2(1f, 0f);
            place.pivot = new Vector2(0.5f, 0f);
            place.offsetMin = new Vector2(24f, 16f);
            place.offsetMax = new Vector2(-24f, 16f + PlaceHeight);
            UiFactory.RoundedImage(place.gameObject, Translucent(Theme.Background, 0.85f));
            _placeLabel = UiFactory.Label(place, string.Empty, TextSize.Note, Theme.Ink, FontStyles.Bold);
            UiFactory.Stretch(_placeLabel.rectTransform);
            _placeLabel.alignment = TextAlignmentOptions.Center;
            _placeLabel.margin = new Vector4(12f, 4f, 12f, 4f);
            // Si no cabe en dos líneas, termina en "..." en vez de achicar la letra bajo el mínimo.
            _placeLabel.overflowMode = TextOverflowModes.Ellipsis;
            PaintViewSwitch();
        }

        private void SizeViewSwitch(int count)
        {
            _viewButtons.sizeDelta = new Vector2((count * ViewSwitchWidth) + ((count - 1) * 8f), UiFactory.MinButtonHeight);
        }

        /// <summary>Tu gente y el diario completo: una hoja aparte, encima de todo, que se cierra con un botón.</summary>
        private void BuildHistory(RectTransform safe)
        {
            _history = UiFactory.Column(safe, "Tu gente y diario", 28, 16, Theme.Background);
            UiFactory.Stretch(_history);
            RectTransform header = UiFactory.Child(_history, "Titulo");
            HorizontalLayoutGroup row = header.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 16;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            _historyTitle = UiFactory.Label(header, string.Empty, TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            _historyTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            _closeHistory = UiFactory.MakeButton(header, string.Empty, Theme.Option, Theme.Ink, () => ShowHistory(false), TextSize.Note, 0, 12);
            LayoutElement close = _closeHistory.GetComponent<LayoutElement>();
            close.minWidth = close.preferredWidth = 200;
            _historyBody = UiFactory.ScrollColumn(_history, "Lista", 28, 14);
            _history.gameObject.SetActive(false);
        }

        /// <summary>
        /// El diario de lo que pasa (D15-2, pedido de Isaias del 29-11-2026): al tocar un recorte de
        /// "Lo que pasa" se abre esta página, con la franja Pacífico y su Volver, las noticias del
        /// país y todo lo que ha quedado en tu diario, cada cosa como un recorte de papel.
        /// </summary>
        private void BuildNews(RectTransform safe)
        {
            _news = UiFactory.Column(safe, "Diario de lo que pasa", 0, 0, Theme.Background);
            UiFactory.Stretch(_news);
            _news.GetComponent<Image>().sprite = null;
            _newsBody = UiFactory.ScrollColumn(_news, "Recortes", 44, 20);
            ((RectTransform)_newsBody.parent!.parent!).GetComponent<Image>().color = Color.clear;
            _news.gameObject.SetActive(false);
        }

        private void ShowNews(bool show)
        {
            _news.gameObject.SetActive(show);
            if (show && _presenter != null)
            {
                Sounds.Play(Sound.Clipping);
                DrawNews(_presenter);
            }
        }

        /// <summary>Abre el diario de lo que pasa, para las capturas.</summary>
        public void OpenNewsForCapture() => ShowNews(true);

        private void DrawNews(LifePresenter presenter)
        {
            // La franja de arriba se arma de nuevo cada vez: así toma el idioma de la partida.
            if (_newsTop != null)
            {
                GameObject old = _newsTop.gameObject;
                old.SetActive(false);
                if (Application.isPlaying)
                {
                    Destroy(old);
                }
                else
                {
                    DestroyImmediate(old);
                }
            }

            RectTransform top = Pieces.TopBar(_news, presenter.Text("ui.lo_que_pasa"), () =>
            {
                Sounds.Play(Sound.PageTurn);
                ShowNews(false);
            });
            top.SetAsFirstSibling();
            Backdrop(top, Theme.Brand, Beyond, 0f);
            _newsTop = top;

            UiFactory.Clear(_newsBody);
            ((RectTransform)_newsBody).anchoredPosition = Vector2.zero;
            IReadOnlyList<NewsView> news = presenter.News(5);
            if (news.Count > 0)
            {
                UiFactory.Label(_newsBody, presenter.Text("ui.lo_que_pasa.noticias"), TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
                foreach (NewsView item in news)
                {
                    Pieces.Clipping(_newsBody, item.DateLabel.Length > 0 ? item.DateLabel : item.AgeLabel, item.Headline);
                }
            }

            if (_journal.Count > 0)
            {
                UiFactory.Label(_newsBody, presenter.Text("ui.diario"), TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
                foreach (JournalLine line in _journal)
                {
                    Pieces.Clipping(_newsBody, line.DateLabel.Length > 0 ? line.DateLabel : line.AgeLabel, line.Text);
                }
            }
        }

        private void ShowHistory(bool show)
        {
            _history.gameObject.SetActive(show);
            if (show && _presenter != null)
            {
                DrawHistory(_presenter, _presenter.Snapshot());
            }
        }

        /// <summary>
        /// Fondo liso de la barra o de la hoja, que se estira hacia afuera de la pantalla
        /// (arriba o abajo) para tapar también las zonas del notch y de la barra del teléfono.
        /// </summary>
        private static void Backdrop(RectTransform target, Color color, float up, float down)
        {
            RectTransform back = UiFactory.Child(target, "Fondo");
            back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            back.gameObject.AddComponent<Image>().color = color;
            back.anchorMin = Vector2.zero;
            back.anchorMax = Vector2.one;
            back.offsetMin = new Vector2(-Beyond, -down);
            back.offsetMax = new Vector2(Beyond, up);
            back.SetAsFirstSibling();
        }

        private static Color Translucent(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        /// <summary>
        /// La escena sigue lo que te pasa (D5c3). Mientras un momento detiene el tiempo, se ve el
        /// lugar donde pasa (tu casa, tu sala, tu pega o un lugar del barrio de cerca) con esa
        /// persona destacada, y abajo dice dónde y con quién. Al cerrar un mes o un año, la escena
        /// queda en el lugar de lo que más marcó, junto al resumen. Al decidir un momento, o si el
        /// mes no trajo nada con lugar, vuelve la vista que tenías. Si tocas Casa, Barrio o Trabajo,
        /// manda lo que elegiste.
        /// </summary>
        private void FollowMoment(LifePresenter presenter, LifeSnapshot life)
        {
            MomentSceneView? scene;
            if (_chapter != null)
            {
                // El capítulo siempre va con imagen (D15-2c): la escena de lo que más marcó ese año.
                // No gasta el aviso del mes: al cerrar el capítulo la escena vuelve a seguir el mes.
                scene = presenter.ChapterScene(_chapter);
                ShowScene(scene);
                return;
            }

            MomentSceneView? answered = _whatHappened.Count > 0 ? _whatHappened[_whatHappened.Count - 1].Scene : null;
            if (life.Phase == LifePhase.Living && answered != null)
            {
                // Recién respondiste una carta: la escena se queda donde pasó (el bar, la fiesta)
                // mientras abajo se lee "Lo que pasó". Al cerrarlo con la X vuelve a seguir el mes.
                _checkMonth = false;
                ShowScene(answered);
                return;
            }

            if (life.Phase == LifePhase.Choosing)
            {
                scene = presenter.MomentScene();
            }
            else if (_checkMonth)
            {
                scene = life.Phase == LifePhase.Living ? presenter.MonthScene(_monthWeeks) : null;
            }
            else
            {
                // Nada nuevo: la escena se queda como está (y con su texto, si sigue a algo).
                if (_followCaption != null)
                {
                    _placeLabel.text = _followCaption;
                }

                return;
            }

            _checkMonth = false;
            if (scene == null)
            {
                if (_viewBeforeMoment.HasValue)
                {
                    SceneView back = _viewBeforeMoment.Value;
                    _viewBeforeMoment = null;
                    SetView(back == SceneView.Work && life.Workplace == null ? SceneView.Room : back);
                }

                _followCaption = null;
                _home.Highlight(null);
                ShowCaption();
                return;
            }

            ShowScene(scene);
        }

        /// <summary>Lleva la escena 3D al lugar de un momento, con su persona destacada y su texto.</summary>
        private void ShowScene(MomentSceneView scene)
        {
            if (!_viewBeforeMoment.HasValue)
            {
                _viewBeforeMoment = _home.View == SceneView.Place || _home.View == SceneView.Outing || _home.View == SceneView.Map || _home.View == SceneView.Visit ? SceneView.Room : _home.View;
            }

            SceneView view = SceneView.Room;
            if (scene.Scene == MomentSceneView.Section && scene.Place != null)
            {
                _home.ShowPlace(scene.Place);
                view = SceneView.Place;
            }
            else if (scene.Scene == MomentSceneView.Out && scene.Outing != null)
            {
                _home.ShowOuting(scene.Outing);
                view = SceneView.Outing;
            }
            else if (scene.Scene == MomentSceneView.Visit && scene.VisitHome != null)
            {
                _home.ShowVisit(scene.VisitHome);
                view = SceneView.Visit;
            }

            if (_home.View != view)
            {
                SetView(view);
            }

            _home.Highlight(scene.PersonId);
            _followCaption = scene.Caption;
            _placeLabel.text = scene.Caption;
        }

        /// <summary>Tocaste Casa, Barrio o Trabajo: la escena deja de seguir el momento y va donde elegiste.</summary>
        private void PickView(SceneView view)
        {
            _viewBeforeMoment = null;
            _followCaption = null;
            _home.Highlight(null);
            SetView(view);
        }

        private void SetView(SceneView view)
        {
            _home.View = view;
            PaintViewSwitch();
            ShowCaption();
        }

        /// <summary>En la vista Trabajo se muestra el cargo; en las otras, adónde va esta semana.</summary>
        private void ShowCaption()
        {
            _placeLabel.text = _home.View == SceneView.Work && _workCaption != null ? _workCaption : _placeCaption;
        }

        /// <summary>El botón de la vista activa va con el color de acento.</summary>
        private void PaintViewSwitch()
        {
            Paint(_roomButton, _home.View == SceneView.Room);
            Paint(_blockButton, _home.View == SceneView.Neighborhood);
            Paint(_workButton, _home.View == SceneView.Work);
        }

        private static void Paint(Button button, bool active)
        {
            ((Image)button.targetGraphic).color = active ? Theme.Accent : Theme.Option;
            button.GetComponentInChildren<TextMeshProUGUI>().color = active ? Theme.AccentText : Theme.Ink;
        }

        /// <summary>Vuelve a dibujar todo con la foto actual de la partida.</summary>
        private void Refresh()
        {
            LifePresenter presenter = _presenter!;
            IReadOnlyList<JournalLine> fresh = presenter.TakeNewJournal();
            foreach (JournalLine line in fresh)
            {
                _journal.Insert(0, line);
            }

            // Lo que se anotó en el diario en este paso se muestra en "Lo que pasa".
            _lastNews.Clear();
            for (int i = fresh.Count - 1; i >= 0 && _lastNews.Count < NewsLines; i--)
            {
                _lastNews.Add(fresh[i]);
            }

            // Y la noticia más nueva del país o la ciudad, si salió una en este paso.
            IReadOnlyList<NewsView> headlines = presenter.TakeNewNews();
            _lastHeadline = headlines.Count > 0 ? headlines[headlines.Count - 1] : null;

            if (_journal.Count > JournalLines)
            {
                _journal.RemoveRange(JournalLines, _journal.Count - JournalLines);
            }

            LifeSnapshot life = presenter.Snapshot();
            HeaderView header = presenter.Header();
            _name.text = ShortName(life.PlayerName);
            _details.text = life.AgeLabel;
            HomeMemberView? me = life.Home.Members.FirstOrDefault(m => m.IsPlayer);
            if (me != null)
            {
                _portrait.Show(me);
            }

            _moneyLabel.text = header.Money;
            // Sobre la franja Pacífico todo va en la tinta de la marca; si debes, lo dice el signo.
            _moneyLabel.color = Theme.BrandInk;
            _moneyIcon.sprite = Icons.Get(header.Cash ? Icons.Coin : Icons.Bill);
            _moneyIcon.color = Theme.BrandInk;
            _incomeLabel.text = header.Income.Length > 0
                ? $"{header.Income} <color=#{ColorUtility.ToHtmlStringRGB(Theme.BrandInk)}>{presenter.Text("ui.cabecera.al_mes")}</color>"
                : header.Cash ? $"<color=#{ColorUtility.ToHtmlStringRGB(Theme.BrandInk)}>{presenter.Text("ui.cabecera.efectivo")}</color>" : string.Empty;
            _incomeLabel.gameObject.SetActive(_incomeLabel.text.Length > 0);
            _dateLabel.text = header.Date;
            _yearLabel.text = header.Year;
            _pauseLabel.text = presenter.Text("ui.pausa.titulo");
            DrawFreeTimeHeader(presenter, life);

            _home.Show(life.Home, life.DailyPlace, life.Workplace);
            _home.SetMood(life.Happiness);
            _home.SetPast(life.Phase == LifePhase.Choosing && life.PendingEvent != null && life.PendingEvent.HappenedEarlier);
            _roomButton.GetComponentInChildren<TextMeshProUGUI>().text = presenter.Text("ui.vista.casa");
            _blockButton.GetComponentInChildren<TextMeshProUGUI>().text = presenter.Text("ui.vista.barrio");
            _workButton.GetComponentInChildren<TextMeshProUGUI>().text = presenter.Text("ui.vista.trabajo");
            _orbitHintLabel.text = presenter.Text("ui.vista.girar");

            // El botón Trabajo solo aparece si trabaja; si pierde el trabajo, se vuelve a la casa.
            _workButton.gameObject.SetActive(life.Workplace != null);
            SizeViewSwitch(life.Workplace != null ? 3 : 2);
            if (life.Workplace == null && _home.View == SceneView.Work)
            {
                SetView(SceneView.Room);
            }

            _placeCaption = life.DailyPlaceLabel;
            _workCaption = life.Workplace?.Caption;
            ShowCaption();
            FollowMoment(presenter, life);
            DrawMomentFrame(presenter, life);
            DrawLastStep(presenter);
            DrawSheet(presenter, life);
            DrawFreeTime(presenter, life);
            DrawBars(presenter, life);
            DrawActions(presenter, life);
            DrawGroups(presenter);
            FitSheet();
            if (_history.gameObject.activeSelf)
            {
                DrawHistory(presenter, life);
            }

            // Si te llegó plata a la cuenta en este paso, baja el aviso del banco.
            if (!_capturing)
            {
                _notices.Show(presenter);
            }

            // La tanda de momentos (P4g-2): la hoja antes del primero y la cartola después del último.
            if (!_capturing)
            {
                OpenMomentBatch(presenter);
            }

            // Al cerrar el mes, las decisiones chicas que se juntaron llegan como cartas (D15-7).
            if (presenter.CardsDue && !_monthCardMode && _batchOverlay == null && !_capturing)
            {
                OpenCards(presenter);
            }
        }

        // La tanda de momentos (P4g-2): la hoja antes de vivirlos y la cartola al terminar, una vez por tanda.
        private RectTransform? _batchOverlay;
        private int _batchSheetWeek = -1;
        private int _batchClosingWeek = -1;

        /// <summary>El capítulo del año que espera a que termine la tanda: se lee después de la cartola.</summary>
        private ChapterView? _chapterAfterBatch;

        private int _cardsTotal;
        private int _cardsAnswered;

        /// <summary>
        /// Las cartas del mes (D15-7, ideas 17 y 32): una a la vez, al centro como toda decisión (regla
        /// del 11-12-2026), con franja, dado y "2 de 4 decisiones del mes". Mientras quedan cartas no se
        /// puede seguir: son tus decisiones de este mes.
        /// </summary>
        private void OpenCards(LifePresenter presenter)
        {
            _cardsTotal = presenter.DecisionCards().Count;
            _cardsAnswered = 0;
            Sounds.Play(Sound.Clipping);
            ShowNextCard(presenter);
        }

        /// <summary>
        /// La tanda de momentos (P4g-2, aprobada por Isaias el 11-12-2026): si salieron varios juntos y
        /// todavía no se vive ninguno, la hoja "Tu año en N momentos"; si ya se vivieron todos, la
        /// cartola del cierre. Cada una sale una sola vez por tanda.
        /// </summary>
        private void OpenMomentBatch(LifePresenter presenter)
        {
            if (_batchOverlay != null)
            {
                return;
            }

            int week = presenter.Session.World.Date.TotalWeeks;
            MomentBatchView? batch = presenter.MomentBatch();
            if (batch != null && _batchSheetWeek != week)
            {
                _batchSheetWeek = week;
                ShowBatchSheet(presenter, batch);
                return;
            }

            BatchClosingView? closing = presenter.BatchClosing();
            if (closing != null && _batchClosingWeek != week)
            {
                _batchClosingWeek = week;
                ShowBatchClosing(presenter, closing);
                return;
            }

            // Si la tanda terminó sin cartola (la vida se acabó en ella), el capítulo igual se lee.
            if (_chapterAfterBatch != null && presenter.Phase != LifePhase.Choosing && closing == null)
            {
                _chapter = _chapterAfterBatch;
                _chapterAfterBatch = null;
                Refresh();
            }
        }

        /// <summary>
        /// La hoja de la tanda (boceto 1A, idea 1 de With Life): encima de todo, cada momento con su mes,
        /// su lugar y la cara de quien está; el clave primero con su timbre (idea 5). Se va con el botón.
        /// </summary>
        private void ShowBatchSheet(LifePresenter presenter, MomentBatchView batch)
        {
            RectTransform overlay = BatchOverlay("Tu tanda de momentos");
            RectTransform sheet = Pieces.MomentBatchSheet(overlay, batch.Kicker, batch.Title);
            _habitPhotos ??= new PeoplePhotos(transform);
            foreach (BatchMomentView moment in batch.Moments)
            {
                string head = moment.Place != null ? moment.Month + " · " + moment.Place : moment.Month;
                Texture? face = moment.PersonId.HasValue ? _habitPhotos.Of(presenter, moment.PersonId.Value) : null;
                Pieces.BatchMomentRow(sheet, face, head, moment.Text, moment.IsKey ? batch.KeyStamp : null);
            }

            if (batch.HabitNote != null)
            {
                UiFactory.Label(sheet, batch.HabitNote, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
            }

            Moves.FadeIn(sheet.gameObject, 0.35f, 0.1f);
            Sounds.Play(Sound.Clipping);
            Pieces.Button(overlay, batch.Button, ButtonKind.Primary, () =>
            {
                Sounds.Play(Sound.PageTurn);
                CloseBatchOverlay();
            });
        }

        /// <summary>
        /// La cartola del cierre (idea 8): lo que decidiste tú, lo que ya no corría y lo que hizo tu
        /// costumbre, con el timbre "Registrado" que cae una vez. Después viene el capítulo del año.
        /// </summary>
        private void ShowBatchClosing(LifePresenter presenter, BatchClosingView closing)
        {
            RectTransform overlay = BatchOverlay("Cartola de la tanda");
            RectTransform paper = Pieces.BatchClosing(overlay, closing.Title, closing.Stamp);
            Pieces.BatchClosingPart(paper, closing.DecidedLabel, closing.Decided.Count, closing.Decided.Select(l => (l.Month, l.Text)), null);
            if (closing.Expired.Count > 0)
            {
                Pieces.BatchClosingPart(paper, closing.ExpiredLabel, closing.Expired.Count, closing.Expired.Select(l => (l.Month, l.Text)), closing.ExpiredNote);
            }

            if (closing.Habits > 0)
            {
                Pieces.BatchClosingPart(paper, closing.HabitLabel, closing.Habits, Enumerable.Empty<(string, string)>(), closing.HabitNote);
            }

            Moves.FadeIn(paper.gameObject, 0.35f, 0.1f);
            RectTransform? stamp = paper.Find("Timbre") as RectTransform;
            if (stamp != null)
            {
                Moves.StampHit(stamp, 0.5f);
            }

            Sounds.Play(Sound.Clipping);
            string next = presenter.Text(_chapterAfterBatch != null ? "ui.tanda.cierre.capitulo" : "ui.tanda.cierre.seguir");
            Pieces.Button(overlay, next, ButtonKind.Primary, () =>
            {
                Sounds.Play(Sound.PageTurn);
                CloseBatchOverlay();
                if (_chapterAfterBatch != null)
                {
                    _chapter = _chapterAfterBatch;
                    _chapterAfterBatch = null;
                }

                Refresh();
            });
        }

        /// <summary>El fondo de la hoja o la cartola de la tanda, encima de todo, con lo de adentro al centro.</summary>
        private RectTransform BatchOverlay(string name)
        {
            RectTransform overlay = UiFactory.Overlay(_safe, name, Theme.Shade);
            _batchOverlay = overlay;
            VerticalLayoutGroup layout = overlay.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(40, 40, 48, 48);
            layout.spacing = 28;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return overlay;
        }

        private void CloseBatchOverlay()
        {
            if (_batchOverlay == null)
            {
                return;
            }

            Moves.PageAway(_batchOverlay, 0.45f, 0f);
            _batchOverlay = null;
        }

        /// <summary>Muestra la hoja de la tanda de ahora, para las capturas.</summary>
        public void ShowBatchSheetForCapture()
        {
            MomentBatchView? batch = _presenter!.MomentBatch();
            if (batch != null)
            {
                ShowBatchSheet(_presenter, batch);
            }
        }

        /// <summary>Muestra la cartola de la tanda que terminó, para las capturas.</summary>
        public void ShowBatchClosingForCapture()
        {
            BatchClosingView? closing = _presenter!.BatchClosing();
            if (closing != null)
            {
                ShowBatchClosing(_presenter, closing);
            }
        }

        private void ShowNextCard(LifePresenter presenter)
        {
            IReadOnlyList<DecisionCardView> cards = presenter.DecisionCards();
            if (cards.Count == 0)
            {
                _monthCardMode = false;
                Save();
                Refresh();
                return;
            }

            DecisionCardView card = cards[0];
            if (card.Scene != null)
            {
                ShowScene(card.Scene);
            }

            // Al centro, como toda decisión (regla de Isaias del 11-12-2026): la escena detrás,
            // oscurecida y bloqueada; la carta con franja, dado y lo que cambia cada respuesta.
            if (!ShowMonthCard(presenter))
            {
                Save();
                Refresh();
            }
        }

        /// <summary>Muestra las cartas del mes sin esperar a que se cierre, para las capturas.</summary>
        public void ShowCardsForCapture()
        {
            if (_presenter != null && _presenter.DecisionCards().Count > 0)
            {
                OpenCards(_presenter);
            }
        }

        /// <summary>Abriste tu cuenta: la cabecera deja el efectivo y la vida se guarda.</summary>
        private void BankChanged()
        {
            Refresh();
            Save();
        }

        /// <summary>La hoja de abajo crece con lo que tiene, hasta un máximo; si es más, tiene scroll.</summary>
        private void FitSheet()
        {
            // Primero se ordena la página entera, para que los textos sepan su ancho
            // (sin ancho, cada palabra iría en su línea y la hoja saldría altísima).
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_page);
            float height = LayoutUtility.GetPreferredHeight(_sheetBody);
            // En un mes normal "Lo que pasa" es corto, para dejar a la vista el 3D y las barras;
            // la carta de un momento, un capítulo o la lista de volver al pasado tienen más alto.
            bool normal = _presenter != null && _presenter.Phase == LifePhase.Living && !_pickingMoment && _chapter == null && _whatHappened.Count == 0;
            // Sin la franja de las secciones (capítulo y momento clave) la hoja gana ese alto.
            float room = _groups.parent.gameObject.activeSelf ? MaxSheetBody : MaxSheetBody + HiddenBarRoom;
            _sheetSize.preferredHeight = Mathf.Min(height, normal ? MaxWhatHappens : room);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_page);
            _sheetBody.anchoredPosition = Vector2.zero;
            _sheetWidth = _sheetBody.rect.width;
        }

        /// <summary>Si cambia el ancho de la pantalla (girar, primer cuadro), la hoja se vuelve a medir.</summary>
        private void LateUpdate()
        {
            if (_presenter != null && _sheetBody != null && Mathf.Abs(_sheetBody.rect.width - _sheetWidth) > 0.5f)
            {
                FitSheet();
            }

            // El timbre de "Registrado" se va solo al rato.
            if (_stamp != null && UnityEngine.Time.unscaledTime > _stampUntil)
            {
                HideStamp();
            }
        }

        /// <summary>
        /// La hoja con la carta sube desde abajo en un tercio de segundo, frenando al final, y
        /// aparece de a poco. Corre justo antes de dibujar cada cuadro (Canvas.willRenderCanvases),
        /// después de que Unity ordenó la pantalla: así el orden no la devuelve a su lugar final
        /// a mitad de camino (antes se veía la carta un instante arriba, luego abajo y subiendo).
        /// </summary>
        private void Slide()
        {
            if (_slideStart < 0f || _sheet == null)
            {
                return;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_page);
            float t = Mathf.Clamp01((UnityEngine.Time.unscaledTime - _slideStart) / SlideSeconds);
            float eased = 1f - ((1f - t) * (1f - t) * (1f - t));
            Vector2 position = _sheet.anchoredPosition;
            position.y -= (1f - eased) * _sheet.rect.height;
            _sheet.anchoredPosition = position;
            _sheetFade.alpha = Mathf.Clamp01(t * 2.5f);
            if (t >= 1f)
            {
                _slideStart = -1f;
                _sheetFade.alpha = 1f;
            }
        }

        /// <summary>Lo que va en la hoja: la semana (diario, estado y tus cosas), el evento, el legado o el final.</summary>
        private void DrawSheet(LifePresenter presenter, LifeSnapshot life)
        {
            UiFactory.Clear(_sheetBody);
            if (_pickingMoment)
            {
                DrawMoments(presenter);
                return;
            }

            if (_chapter != null)
            {
                DrawChapter(presenter, _chapter);
                return;
            }

            if (_meetingEnding != null)
            {
                DrawMeetingEnding(presenter);
                return;
            }

            if (life.Phase != LifePhase.Choosing && !_monthCardMode)
            {
                _shownEvent = null;
                CloseMomentCard();
            }

            switch (life.Phase)
            {
                case LifePhase.Choosing:
                    DrawEventCard(presenter, life);
                    break;
                case LifePhase.ChoosingHeir:
                    DrawClosedFile(presenter);
                    UiFactory.Label(_sheetBody, presenter.Text("ui.legado"), TextSize.Emphasis, Theme.Ink, FontStyles.Normal, Face.Title);
                    for (int i = 0; i < life.Heirs.Count; i++)
                    {
                        int heir = i;
                        string text = presenter.Text("ui.boton.seguir_con", life.Heirs[i].Name, life.Heirs[i].AgeInYears);
                        UiFactory.MakeButton(_sheetBody, text, Theme.Option, Theme.Ink, () => ContinueWith(heir));
                    }

                    break;
                case LifePhase.Over:
                    DrawClosedFile(presenter);
                    UiFactory.Label(_sheetBody, presenter.Text("ui.fin"), TextSize.Emphasis, Theme.Ink, FontStyles.Normal, Face.Title);
                    break;
                default:
                    // Después de responder: "Lo que pasó", hasta que lo cierres con la X o avances.
                    if (!DrawWhatHappened(presenter))
                    {
                        DrawWeek(presenter, life);
                    }

                    break;
            }
        }

        /// <summary>
        /// El expediente cerrado de la vida que terminó (D15-5f, idea 16): sus sellos caen uno tras
        /// otro, una sola vez, y el timbre "Cerrado" al final (todo se apaga en Configuración).
        /// </summary>
        private void DrawClosedFile(LifePresenter presenter)
        {
            ClosedFileView closed = presenter.ClosedFile();
            List<RectTransform> stamped = Pieces.ClosedFile(_sheetBody, closed.Kicker, closed.Name, closed.Lived,
                closed.Seals.Select((s, i) => (s.Label, s.Done, i < closed.Odds.Count ? closed.Odds[i] : string.Empty)),
                closed.Count, closed.NotDone, closed.OddsSource, out RectTransform file);
            RectTransform stamp = Pieces.ReceiptStamp(file, presenter.Text("ui.sellos.timbre"), false);
            if (_closedFileShown == closed.Name)
            {
                return;
            }

            _closedFileShown = closed.Name;
            for (int i = 0; i < stamped.Count; i++)
            {
                Moves.StampHit(stamped[i], 0.4f + (0.25f * i));
            }

            Moves.StampHit(stamp, 0.4f + (0.25f * stamped.Count) + 0.2f);
        }

        /// <summary>
        /// Un mes normal: "Lo que pasa" con lo que trajo el último paso (lo que quedó en tu
        /// diario, con su día, y la noticia del país si salió una). Si el paso no trajo nada, la
        /// última línea del diario; si todavía no hay ninguna, una línea que lo dice.
        /// </summary>
        private void DrawWeek(LifePresenter presenter, LifeSnapshot life)
        {
            // Con licencia, toda la vida lo dice (boceto C de D8-2): la franja roja con la palabra y el
            // día (nunca solo el color) y que no vas a la pega. Al tocarla se abre el expediente.
            SickLeaveView? leave = presenter.SickLeave();
            if (leave != null && leave.Band.Length > 0)
            {
                Pieces.Band(_sheetBody, leave.Band, BandKind.Breaking);
                Pieces.Clipping(_sheetBody, presenter.Text("ui.licencia.tu_licencia"), leave.BandNote, () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _health.ShowLeave(presenter);
                });
            }

            // Una guagua recién nacida sin inscribir (D8-5c-2): el recorte abre la hoja del Registro Civil.
            if (presenter.ChildName() != null)
            {
                Pieces.Clipping(_sheetBody, presenter.Text("ui.nombre_hijo.fila"), presenter.Text("ui.nombre_hijo.fila.nota"), () =>
                {
                    Sounds.Play(Sound.PageTurn);
                    _childName.Show(presenter);
                });
            }

            // La hoja del mes va arriba de lo que pasó, dentro de la hoja que se desliza: así
            // nunca aprieta la escena ni las barras (en un celular chico la hoja tiene scroll).
            DrawMonthSheet(presenter);

            // Vida ágil: lo último que hizo tu costumbre en lo que corrió, con la cara de quien estaba.
            IReadOnlyList<HabitLineView> habits = presenter.RecentHabits(_habitWeeks);
            if (habits.Count > 0)
            {
                HabitLineView last = habits[habits.Count - 1];
                _habitPhotos ??= new PeoplePhotos(transform);
                Texture? face = last.PersonId.HasValue ? _habitPhotos.Of(presenter, last.PersonId.Value) : null;
                Pieces.HabitClipping(_sheetBody, face, presenter.Text("ui.costumbre.recorte", last.Month, last.Reason), last.Choice);
            }

            var lines = new List<JournalLine>(_lastNews);
            if (lines.Count == 0 && _journal.Count > 0)
            {
                lines.Add(_journal[0]);
            }

            if (_lastHeadline != null)
            {
                string tag = presenter.Text("ui.lo_que_pasa.noticias");
                if (_lastHeadline.DateLabel.Length > 0)
                {
                    tag += " · " + _lastHeadline.DateLabel;
                }

                Happening(_sheetBody, tag, _lastHeadline.Headline);
            }

            foreach (JournalLine line in lines)
            {
                Happening(_sheetBody, line.DateLabel.Length > 0 ? line.DateLabel : line.AgeLabel, line.Text);
            }

            if (lines.Count == 0 && _lastHeadline == null)
            {
                UiFactory.Label(_sheetBody, presenter.Text("ui.lo_que_pasa.vacio"), TextSize.Emphasis, Theme.MutedInk);
            }
        }

        /// <summary>
        /// Una cosa de "Lo que pasa": un recorte de diario en papel beige (D15-2, Isaias 29-11-2026),
        /// con cuándo fue y qué pasó. Al tocarlo se abre el diario con todo lo que ha pasado.
        /// </summary>
        private void Happening(RectTransform parent, string when, string text)
        {
            Pieces.Clipping(parent, when, text, () =>
            {
                Sounds.Play(Sound.PageTurn);
                ShowNews(true);
            });
        }

        /// <summary>
        /// Las barras de la vida (boceto S1Filas): cada una con su ícono propio, su nombre, la
        /// barra verde, amarilla o roja y su porcentaje. Solo en un mes normal: cuando hay que
        /// decidir algo, la carta ocupa su lugar.
        /// D15-5 (ideas 11 y 18): arriba, las fichas de lo que te mueve (se deslizan de lado y cada
        /// una abre de dónde viene); cada barra deja una rayita donde estaba al empezar el mes, dice
        /// con su flecha cuánto cambió y se llena desde lo último que mostró. Tocar una barra abre
        /// lo que la mueve.
        /// </summary>
        private void DrawBars(LifePresenter presenter, LifeSnapshot life)
        {
            UiFactory.Clear(_bars);
            bool show = life.Phase == LifePhase.Living && !_pickingMoment && _chapter == null && _whatHappened.Count == 0;
            _bars.gameObject.SetActive(show);
            if (!show)
            {
                return;
            }

            DrawStatuses(presenter);
            foreach (LifeBarView bar in presenter.LifeBars())
            {
                RectTransform row = UiFactory.Child(_bars, bar.Label);
                HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 28;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;

                Icons.BarIcon(row, bar.Id, 60f);
                TextMeshProUGUI name = UiFactory.Label(row, bar.Label, TextSize.Body, Theme.Ink);
                LayoutElement nameSize = name.gameObject.AddComponent<LayoutElement>();
                nameSize.minWidth = nameSize.preferredWidth = 255;

                // Barras rectas y finas, como la identidad (D15-2): sin puntas redondas.
                RectTransform back = UiFactory.Child(row, "Barra");
                back.gameObject.AddComponent<Image>().color = Theme.BarBack;
                LayoutElement backSize = back.gameObject.AddComponent<LayoutElement>();
                backSize.flexibleWidth = 1;
                backSize.minHeight = backSize.preferredHeight = 22;
                RectTransform fill = UiFactory.Child(back, "Relleno");
                fill.gameObject.AddComponent<Image>().color = LevelColor(bar.Level);
                UiFactory.Stretch(fill);
                float to = Mathf.Clamp01(bar.Value / 100f);
                fill.anchorMax = new Vector2(to, 1f);

                // Una barra en 0 se ve vacía, como debe.
                fill.gameObject.SetActive(bar.Value > 0);
                if (bar.Previous is int before && before != bar.Value)
                {
                    // La rayita de dónde estaba al empezar el mes.
                    RectTransform mark = UiFactory.Child(back, "Mes pasado");
                    mark.gameObject.AddComponent<Image>().color = Theme.BarBefore;
                    float at = Mathf.Clamp01(before / 100f);
                    mark.anchorMin = new Vector2(at, -0.35f);
                    mark.anchorMax = new Vector2(at, 1.35f);
                    mark.sizeDelta = new Vector2(4f, 0f);
                }

                // Se llena desde lo último que mostró, solo si cambió.
                if (_barsShown.TryGetValue(bar.Id, out int shown) && shown != bar.Value && bar.Value > 0)
                {
                    float from = Mathf.Clamp01(shown / 100f);
                    Moves.Run(fill.gameObject, 0.6f, t => fill.anchorMax = new Vector2(Mathf.Lerp(from, to, t), 1f));
                }

                _barsShown[bar.Id] = bar.Value;

                RectTransform end = UiFactory.Child(row, "Porcentaje");
                HorizontalLayoutGroup endLayout = end.gameObject.AddComponent<HorizontalLayoutGroup>();
                endLayout.spacing = 8;
                endLayout.childAlignment = TextAnchor.MiddleRight;
                endLayout.childControlWidth = true;
                endLayout.childControlHeight = true;
                endLayout.childForceExpandWidth = false;
                endLayout.childForceExpandHeight = false;
                LayoutElement endSize = end.gameObject.AddComponent<LayoutElement>();
                endSize.minWidth = endSize.preferredWidth = 170;
                if (bar.Change != 0)
                {
                    Pieces.Arrow(end, bar.Change > 0, bar.Change > 0 ? Theme.Good : Theme.Bad, 22f);
                }

                TextMeshProUGUI percent = UiFactory.Label(end, bar.Value.ToString(), TextSize.Body, Theme.Ink, FontStyles.Normal, Face.Mono);
                percent.alignment = TextAlignmentOptions.Right;

                // Toda la fila se toca: abre lo que mueve esa barra.
                Image touch = row.gameObject.AddComponent<Image>();
                touch.color = Color.clear;
                Button button = row.gameObject.AddComponent<Button>();
                button.targetGraphic = touch;
                button.transition = Selectable.Transition.None;
                LifeBarView tapped = bar;
                button.onClick.AddListener(() => _status.ShowBar(presenter, tapped));
            }
        }

        /// <summary>
        /// Las fichas de lo que te mueve (idea 11), en una fila que se desliza de lado: las que más
        /// pesan primero y, si hay más, una ficha para verlas todas.
        /// </summary>
        private void DrawStatuses(LifePresenter presenter)
        {
            IReadOnlyList<StatusView> statuses = presenter.Statuses();
            if (statuses.Count == 0)
            {
                return;
            }

            RectTransform strip = Pieces.SideRow(_bars, Pieces.ButtonHeight * 0.75f, 14);
            foreach (StatusView status in statuses.Take(LifePresenter.StatusesOnHome))
            {
                string id = status.Id;
                Pieces.StatusChip(strip, status.Title, status.Effect, status.Good, () => _status.Show(presenter, id));
            }

            if (statuses.Count > LifePresenter.StatusesOnHome)
            {
                UnityEngine.UI.Button all = Pieces.Button(strip, presenter.Text("ui.estados.ver_todos", statuses.Count), ButtonKind.Secondary, () => _status.Show(presenter, null));
                LayoutElement allSize = all.GetComponent<LayoutElement>();
                allSize.minWidth = 380;
                allSize.minHeight = Pieces.ButtonHeight * 0.75f;
            }
        }

        private static Color LevelColor(LifeBarLevel level) =>
            level == LifeBarLevel.Good ? Theme.LevelGood : level == LifeBarLevel.Middle ? Theme.LevelMiddle : Theme.LevelLow;

        /// <summary>
        /// La barra de grupos: Tu gente, Estudios (o Trabajo, si trabajas y no estudias),
        /// Dinero, Celular y Más. Un grupo que todavía no tienes (sin celular, sin estudios ni
        /// pega) se ve apagado y no abre nada. El punto rojo dice que hay algo nuevo o en problemas.
        /// </summary>
        private void DrawGroups(LifePresenter presenter)
        {
            UiFactory.Clear(_groups);
            bool living = presenter.Phase == LifePhase.Living;
            bool studies = StudiesScreen.HasStudies(presenter);
            // Trabajo aparece con tu pega o, sin pega, con tu búsqueda (D15-3g).
            bool team = presenter.Team() != null || presenter.JobSearchPage() != null;
            PhoneView phone = presenter.Phone();
            bool hasPhone = phone.HasPhone || phone.HasMail;
            MoneyView money = presenter.Money();

            bool failing = false;
            ReportCardView? card = presenter.ReportCard();
            if (card != null)
            {
                foreach (SubjectGradesView subject in card.Subjects)
                {
                    failing |= subject.Failing;
                }
            }

            Group(Icons.People, presenter.Text("ui.grupo.tu_gente"), living, false, () => OpenGroup(presenter, "gente"), Sound.PhotoClick);
            if (studies || !team)
            {
                Group(Icons.Studies, presenter.Text("ui.grupo.estudios"), living && studies, failing, () => OpenGroup(presenter, "estudios"), Sound.PageTurn);
            }
            else
            {
                Group(Icons.Work, presenter.Text("ui.grupo.trabajo"), living, false, () => OpenGroup(presenter, "trabajo"), Sound.PageTurn);
            }

            Group(Icons.Money, presenter.Text("ui.grupo.dinero"), living, money.Debts.Count > 0, () => _money.Show(presenter), Sound.Register);
            Group(Icons.Phone, presenter.Text("ui.grupo.celular"), living && hasPhone, phone.UnreadMail + phone.UnreadChats > 0 || phone.Apps.Any(a => a.IsBank && a.Unread > 0), () => _phone.Show(presenter), Sound.PencilTap);
            // Tu vida (reemplaza a Más, 14-12-2026): los módulos en cinco grupos; el punto rojo si algo te espera.
            bool waiting = living && presenter.LifePlaces().Badge > 0;
            Group(Icons.LifeHub, presenter.Text("ui.grupo.tu_vida"), living, waiting, () => _hub.Show(presenter), Sound.PageTurn);
        }

        /// <summary>
        /// Al tocar un grupo: si hay algo que hacer en él con el tiempo parado, se abre primero
        /// eso (D3, "dentro de cada grupo"), con un botón a su pantalla de siempre; si no, se abre
        /// directo su pantalla (tu gente y diario, tu libreta, tu equipo).
        /// </summary>
        private void OpenGroup(LifePresenter presenter, string group)
        {
            // Tu gente abre el mapa de tu barrio (D5c2): tocas un lugar, eliges qué hacer y con quién.
            if (group == "gente" && MapScreen.Has(presenter))
            {
                _map.Show(presenter);
                return;
            }

            // Sin pega, Trabajo es tu búsqueda con la vitrina de la app de empleo (D15-3g).
            if (group == "trabajo" && presenter.Team() == null && presenter.JobSearchPage() != null)
            {
                _team.Show(presenter);
                return;
            }

            // Cada sección es un lugar que se toca (D5c): tu sala, tu aula o tu pega con su gente.
            if ((group == "estudios" || group == "trabajo") && PlaceScreen.Has(presenter, group))
            {
                _place.Show(presenter, group);
                return;
            }

            // Salud (D8-1c): primero la entrada con tu salud y dónde atenderte; lo demás, desde ahí.
            if (group == "salud")
            {
                _health.Show(presenter);
                return;
            }

            // Estudios con preguntas reales (D5a): primero tus ramos con su barra de dominio.
            if (group == "estudios" && presenter.StudySubjects().Count > 0)
            {
                OpenStudy(presenter);
                return;
            }

            if (presenter.FreeTime() != null && presenter.Actions(group).Count > 0)
            {
                OpenActions(presenter, group);
                return;
            }

            GroupScreen(presenter, group)?.Invoke();
        }

        /// <summary>Tus ramos con preguntas (D5a), con botones a la libreta y a lo demás que puedes hacer en Estudios.</summary>
        private void OpenStudy(LifePresenter presenter)
        {
            System.Action? others = presenter.FreeTime() != null && presenter.Actions("estudios").Count > 0
                ? () => OpenActions(presenter, "estudios")
                : (System.Action?)null;
            _study.Show(presenter, () => _studies.Show(presenter), others);
        }

        /// <summary>Abre lo que puedes hacer en un grupo, con el botón a su pantalla de siempre si tiene.</summary>
        private void OpenActions(LifePresenter presenter, string group)
        {
            string title = group == "gente" ? "ui.grupo.tu_gente" : "ui.grupo." + group;
            System.Action? screen = GroupScreen(presenter, group);
            _actions.Show(presenter, group, title, screen, screen != null ? "ui.accion.ver." + group : null);
        }

        /// <summary>La pantalla de siempre de un grupo; null si no tiene.</summary>
        private System.Action? GroupScreen(LifePresenter presenter, string group)
        {
            switch (group)
            {
                case "gente":
                    return () => _people.Show(presenter);
                case "estudios":
                    return () => _studies.Show(presenter);
                case "trabajo":
                    return () => _team.Show(presenter);
                case "salud":
                    return () => _health.Show(presenter);
                default:
                    return null;
            }
        }

        /// <summary>
        /// Se hizo algo con el tiempo parado: cambian las barras y las tardes libres, y lo que pasó
        /// queda en el diario. El tiempo no avanzó, así que "Lo que pasa" sigue igual.
        /// </summary>
        private void ActionDone()
        {
            LifePresenter presenter = _presenter!;
            LifeSnapshot life = presenter.Snapshot();
            _home.SetMood(life.Happiness);
            DrawFreeTime(presenter, life);
            DrawBars(presenter, life);
            MailRead();
        }

        /// <summary>
        /// La franja del tiempo libre (12-12-2026), entre "Lo que pasa" y las barras: el reloj rosa
        /// con lo que te queda, "3 tiempos libres en marzo" y a qué se te va; un reloj por cada uno.
        /// Se toca y abre "Tu tiempo libre". Solo en un mes normal y cuando ya tienes horario.
        /// </summary>
        private void DrawFreeTime(LifePresenter presenter, LifeSnapshot life)
        {
            UiFactory.Clear(_freeTime);
            FreeTimeView? free = life.Phase == LifePhase.Living && !_pickingMoment && _chapter == null && _whatHappened.Count == 0 ? presenter.FreeTime() : null;
            _freeTime.gameObject.SetActive(free != null);
            if (free == null)
            {
                return;
            }

            RectTransform box = UiFactory.Column(_freeTime, "Tu tiempo libre", 0, 12, Theme.Panel);
            box.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(36, 36, 24, 26);
            RectTransform line = UiFactory.Child(box, "Cuánto te queda");
            HorizontalLayoutGroup layout = line.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            Pieces.FreeTimeChip(line, free.Left.ToString(), filled: free.Left > 0, size: TextSize.Emphasis);
            TextMeshProUGUI label = UiFactory.Label(line, free.Label, TextSize.Body, Theme.Ink, FontStyles.Bold);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(line, "›", TextSize.Title, Theme.MutedInk, FontStyles.Bold);
            UiFactory.Label(box, free.Left > 0 && free.Total > 0 ? presenter.Text("ui.tardes.donde") : free.Note, TextSize.Note, Theme.MutedInk);

            Button button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box.GetComponent<Image>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                _freeTimeScreen.Show(presenter);
            });
        }

        /// <summary>El reloj rosa de la cabecera, debajo de tu plata: lo que te queda este mes. Se toca y abre "Tu tiempo libre".</summary>
        private void DrawFreeTimeHeader(LifePresenter presenter, LifeSnapshot life)
        {
            UiFactory.Clear(_freeTimeHeader);
            FreeTimeView? free = life.Phase == LifePhase.Living ? presenter.FreeTime() : null;
            _freeTimeHeader.gameObject.SetActive(free != null);
            if (free == null)
            {
                return;
            }

            RectTransform chip = Pieces.FreeTimeChip(_freeTimeHeader, free.Left.ToString(), filled: free.Left > 0, size: TextSize.Body);
            Button button = chip.gameObject.AddComponent<Button>();
            Image image = chip.GetComponent<Image>();
            image.raycastTarget = true;
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                _freeTimeScreen.Show(presenter);
            });
        }

        /// <summary>Abre la hoja del Registro Civil para las capturas: 1 sin nombre, 2 con uno que les gusta a los dos, 3 con uno que no.</summary>
        public void OpenChildNameForCapture(int step)
        {
            _childName.Show(_presenter!);
            if (step > 1)
            {
                _childName.PickForCapture(step == 2);
            }
        }

        /// <summary>Abre "Tu tiempo libre" encima de la vida, para las capturas: en una pestaña, o con la carta de activar abierta.</summary>
        public void OpenFreeTimeForCapture(FreeTimeScreen.Tab tab, bool card = false)
        {
            _freeTimeScreen.Show(_presenter!, tab);
            if (card)
            {
                _freeTimeScreen.OfferCardForCapture();
            }
        }

        /// <summary>Un botón de la barra de grupos: ícono de línea fina, nombre chico y, si hay algo, el punto rojo.</summary>
        private void Group(string icon, string label, bool enabled, bool dot, UnityEngine.Events.UnityAction open, Sound sound)
        {
            RectTransform item = UiFactory.Column(_groups, label, 0, 10);
            // Los cinco del mismo ancho, repartidos en toda la barra.
            LayoutElement width = item.gameObject.AddComponent<LayoutElement>();
            width.minWidth = width.preferredWidth = 0;
            width.flexibleWidth = 1;
            VerticalLayoutGroup layout = item.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            // Una imagen transparente para que se pueda tocar todo el botón, no solo el dibujo.
            Image hit = item.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            Button button = item.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.interactable = enabled;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(sound);
                open();
            });

            Color color = enabled ? Theme.BrandFadedInk : Translucent(Theme.BrandInk, 0.3f);
            Image drawing = Icons.Place(item, icon, 72f, color);
            if (dot && enabled)
            {
                RectTransform red = UiFactory.Child(drawing.rectTransform, "Punto rojo");
                Image redImage = red.gameObject.AddComponent<Image>();
                redImage.sprite = Icons.Get(Icons.Disc);
                redImage.color = Theme.LevelLow;
                red.anchorMin = red.anchorMax = new Vector2(1f, 1f);
                red.sizeDelta = new Vector2(25f, 25f);
                red.anchoredPosition = new Vector2(2f, -2f);
            }

            TextMeshProUGUI name = UiFactory.Label(item, label, TextSize.Note, color);
            name.alignment = TextAlignmentOptions.Center;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.rectTransform.sizeDelta = new Vector2(210f, 44f);
        }

        /// <summary>
        /// Abre lo que eligió el jugador en Tu vida (opción A, 14-12-2026). Cada módulo nuevo del juego agrega aquí
        /// su línea, además de su lugar en <see cref="LifePresenter.LifePlaces"/>.
        /// </summary>
        private void OpenModule(string moduleId)
        {
            if (_presenter == null)
            {
                return;
            }

            LifePresenter presenter = _presenter;
            switch (moduleId)
            {
                case "salud": _health.Show(presenter); break;
                case "estados": _status.Show(presenter, null); break;
                case "donde_vives": _housing.Show(presenter); break;
                case "trabajo": OpenGroup(presenter, "trabajo"); break;
                case "tiempo_libre": _freeTimeScreen.Show(presenter); break;
                case "barrio": _map.Show(presenter); break;
                case "tramites": _court.Show(presenter); break;
                case "testamento":
                    _will ??= new WillScreen(_safe);
                    _will.Show(presenter, () => _hub.Show(presenter));
                    break;
            }
        }

        /// <summary>Abre Tu historia (al tocar tu foto, idea 53).</summary>
        private void OpenStory()
        {
            if (_presenter == null || !_presenter.Session.World.Player.IsAlive)
            {
                return;
            }

            Sounds.Play(Sound.PageTurn);
            _story.Show(_presenter);
        }

        /// <summary>Lo que se abre desde Tu historia: tu ficha, tu línea, tu diario, tu carpeta o tus costumbres.</summary>
        private void OpenStoryDoor(string door)
        {
            if (_presenter == null)
            {
                return;
            }

            LifePresenter presenter = _presenter;
            switch (door)
            {
                case "ficha": _profile.Show(presenter); break;
                case "linea": _lifeLine.Show(presenter); break;
                case "diario": ShowHistory(true); break;
                case "carpeta": _folder.Show(presenter); break;
                case "costumbres": _habits.Show(presenter); break;
            }
        }

        /// <summary>Abre Tu vida, para las capturas: arriba, o bajando hasta un lugar ("barrio") y con la carta de su primera acción.</summary>
        public void OpenLifeHubForCapture(string? place, bool card)
        {
            _hub.Show(_presenter!);
            if (place != null)
            {
                _hub.PrepareForCapture(place, card);
            }
        }

        /// <summary>Abre Tu historia, para las capturas.</summary>
        public void OpenStoryForCapture() => _story.Show(_presenter!);

        /// <summary>Una fila de cosas del mismo ancho.</summary>
        private static RectTransform Row(RectTransform parent, string name)
        {
            RectTransform row = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;
            return row;
        }

        /// <summary>La familia, tu gente y el diario completo, en la hoja aparte.</summary>
        private void DrawHistory(LifePresenter presenter, LifeSnapshot life)
        {
            _historyTitle.text = presenter.Text("ui.grupo.historia");
            _closeHistory.GetComponentInChildren<TextMeshProUGUI>().text = presenter.Text("ui.boton.cerrar");
            UiFactory.Clear(_historyBody);
            _historyBody.anchoredPosition = Vector2.zero;
            UiFactory.Label(_historyBody, $"{presenter.Text("ui.generacion", life.Generation)} · {presenter.Text("ui.partida", life.Seed)}", TextSize.Note, Theme.MutedInk);

            // El diario por capítulos, del año de ahora hacia atrás.
            UiFactory.Label(_historyBody, presenter.Text("ui.diario"), TextSize.Emphasis, Theme.Ink, FontStyles.Normal, Face.Title);
            IReadOnlyList<ChapterView> chapters = presenter.Chapters();
            for (int i = chapters.Count - 1; i >= 0; i--)
            {
                ChapterView chapter = chapters[i];
                string title = chapter.IsOpen ? presenter.Text("ui.capitulo.abierto") : chapter.Title;
                UiFactory.Label(_historyBody, $"{title} · {chapter.AgeLabel}", TextSize.Body, Theme.Ink, FontStyles.Normal, Face.Hand);
                foreach (ChapterMonthView month in chapter.Months)
                {
                    UiFactory.Label(_historyBody, $"<b>{month.Month}</b>  {string.Join(" ", month.Lines)}", TextSize.Note, Theme.Ink).richText = true;
                }
            }
        }

        /// <summary>
        /// El año que se cerró, a pantalla completa y como un cambio de página (D15-2c, pedido de
        /// Isaias del 29-11-2026): arriba la escena de lo que más marcó ese año con la edad grande
        /// (ver <see cref="DrawMomentFrame"/> y <see cref="FollowMoment"/>), y acá el título, la
        /// ficha de ese día y lo que pasó en los últimos tres meses con algo, como recortes. El botón "Pasar la página" va fijo abajo. El año completo
        /// queda en el diario.
        /// </summary>
        private void DrawChapter(LifePresenter presenter, ChapterView chapter)
        {
            RectTransform page = UiFactory.Column(_sheetBody, "Capitulo", 0, 18);
            UiFactory.Label(page, chapter.Title, TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            if (chapter.Photo != null)
            {
                var lines = new List<(string Label, string Value)> { (presenter.Text("ui.ficha.cuando"), chapter.Photo.When) };
                if (chapter.Photo.Place != null)
                {
                    lines.Add((presenter.Text("ui.ficha.lugar"), chapter.Photo.Place));
                }

                if (chapter.Photo.Person != null)
                {
                    lines.Add((presenter.Text("ui.ficha.con"), chapter.Photo.Person));
                }

                Pieces.CaseFile(page, lines);
            }

            // Regla de forma: listas de cuatro o cinco. Van los últimos meses en que pasó algo.
            // Con la hoja de la costumbre (boceto A), el capítulo deja solo el último mes: el resto queda en el diario.
            int from = Mathf.Max(0, chapter.Months.Count - (chapter.ByHabit.Count > 0 ? 1 : MaxChapterMonths));
            for (int i = from; i < chapter.Months.Count; i++)
            {
                ChapterMonthView month = chapter.Months[i];
                Pieces.Clipping(page, month.Month, string.Join(" ", month.Lines.Take(MaxChapterLines)));
            }

            if (from > 0 || chapter.Months.Any(m => m.Lines.Count > MaxChapterLines))
            {
                UiFactory.Label(page, presenter.Text("ui.capitulo.resto"), TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
            }

            // Vida ágil (P4a, boceto A aprobado el 10-12-2026): lo que decidió tu costumbre ese año.
            // La costumbre en 3D (idea 43): la foto de lo que más hizo tu costumbre, en su lugar y con quien
            // estaba, va antes de la hoja.
            if (chapter.ByHabit.Count > 0 && presenter.HabitPhoto(chapter.Year) is YearPhotoView habitPhoto && habitPhoto.Scene != null)
            {
                _habitScenes ??= new YearPhotos(transform);
                Pieces.YearPhoto(page, _habitScenes.Get(habitPhoto), habitPhoto.Caption);
            }

            HabitSheet(presenter, page, presenter.Text("ui.costumbre.titulo"), chapter.ByHabit, true, MaxHabitLines);
            if (chapter.ByHabit.Count > 0)
            {
                // Tus costumbres una por una (idea 39): desde aquí decides cuáles tomas tú.
                Pieces.Button(page, presenter.Text("ui.costumbre.lista.titulo") + "  ›", ButtonKind.Secondary, () => _habits.Show(presenter));
            }
        }

        /// <summary>
        /// La hoja de lo que hizo tu costumbre: cada decisión con la cara de quien estaba, el mes y el
        /// timbre de por qué. Con <paramref name="withNote"/>, al pie dice de dónde sale tu costumbre.
        /// </summary>
        private void HabitSheet(LifePresenter presenter, RectTransform parent, string title, IReadOnlyList<HabitLineView> lines, bool withNote, int max)
        {
            if (lines.Count == 0)
            {
                return;
            }

            _habitPhotos ??= new PeoplePhotos(transform);
            RectTransform sheet = Pieces.HabitSheet(parent, title, lines.Count);
            for (int i = Mathf.Max(0, lines.Count - max); i < lines.Count; i++)
            {
                HabitLineView line = lines[i];
                Texture? face = line.PersonId.HasValue ? _habitPhotos.Of(presenter, line.PersonId.Value) : null;
                Pieces.HabitLine(sheet, face, line.Month, line.Choice, line.Reason, line.AsLastTime, line.Trait);
            }

            if (lines.Count > max)
            {
                UiFactory.Label(sheet, presenter.Text("ui.costumbre.mas", lines.Count - max), TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
            }

            if (withNote)
            {
                UiFactory.Label(sheet, presenter.Text("ui.costumbre.nota"), TextSize.Note, Theme.PaperMutedInk);
            }
        }

        private void CloseChapter()
        {
            _chapter = null;
            _habitScenes?.Clear();
            Sounds.Play(Sound.PageTurn);
            // La escena deja la imagen del capítulo y vuelve a seguir lo que te pasa.
            _checkMonth = true;
            Refresh();
        }

        /// <summary>
        /// El título "LO QUE PASA" arriba de la hoja, con cuánto tiempo corrió en el último
        /// toque, y debajo los cambios que trajo, en verde lo bueno y en rojo lo malo.
        /// </summary>
        private void DrawLastStep(LifePresenter presenter)
        {
            UiFactory.Clear(_summary);
            if (_whatHappened.Count > 0)
            {
                // "Lo que pasó" ocupa la hoja bajo el 3D: el resumen vuelve al cerrarlo con la X.
                return;
            }

            bool normal = presenter.Phase == LifePhase.Living && !_pickingMoment && _chapter == null;
            if (!normal && _lastStep == null)
            {
                return;
            }

            string title = presenter.Text("ui.lo_que_pasa");
            if (_lastStep != null && _lastStep.ElapsedLabel.Length > 0)
            {
                title += " · " + _lastStep.ElapsedLabel;
            }

            TextMeshProUGUI head = UiFactory.Label(_summary, title.ToUpperInvariant(), TextSize.Note, Theme.FadedInk, FontStyles.Bold);
            head.characterSpacing = 4f;
            if (_lastStep != null && _lastStep.Changes.Count > 0)
            {
                var parts = new List<string>();
                foreach (ChangeView change in _lastStep.Changes)
                {
                    string color = ColorUtility.ToHtmlStringRGB(change.IsGood ? Theme.Good : Theme.Bad);
                    parts.Add($"<color=#{color}>{change.Label}</color>");
                }

                TextMeshProUGUI changes = UiFactory.Label(_summary, string.Join("     ", parts), TextSize.Body, Theme.Ink, FontStyles.Bold);
                changes.richText = true;
            }
        }

        /// <summary>
        /// La hoja del calendario (D15-5e, idea 12): al empezar un mes nuevo, su hoja con lo que
        /// trae (cuotas, cumpleaños, contratos que terminan) baja grande encima de la pantalla, como
        /// en el boceto, con la hoja del mes anterior que se va. Se va cuando la tocas (nada se va
        /// solo: no exige rapidez). Después queda en "Lo que pasa" una línea con la hoja del mes,
        /// que la vuelve a abrir. Así nunca aprieta la escena ni las barras en un celular bajo.
        /// </summary>
        private void DrawMonthSheet(LifePresenter presenter)
        {
            MonthSheetView sheet = presenter.MonthSheet();
            if (_sheetKey == null)
            {
                // Al abrir la partida no se muestra: la hoja sale cuando cambia el mes.
                _sheetKey = sheet.Key;
                _sheetGoneMonth = sheet.Month;
                _sheetGoneYear = sheet.YearLine;
                return;
            }

            if (sheet.Key != _sheetKey)
            {
                _sheetKey = sheet.Key;
                _sheetFresh = true;
                OpenMonthSheet(presenter, true);
                _sheetGoneMonth = sheet.Month;
                _sheetGoneYear = sheet.YearLine;
            }

            if (!_sheetFresh)
            {
                return;
            }

            string line = sheet.Items.Count == 0 ? sheet.Empty
                : sheet.Items.Count == 1 ? sheet.Items[0].Text
                : presenter.Text("ui.hoja.y_mas", sheet.Items[0].Text, sheet.Items.Count - 1);
            Pieces.Clipping(_sheetBody, sheet.Month + " · " + presenter.Text("ui.hoja.este_mes"), line, () =>
            {
                Sounds.Play(Sound.PageTurn);
                OpenMonthSheet(presenter, false);
            });
        }

        /// <summary>La hoja del mes, grande encima de todo; con <paramref name="turn"/> la del mes que pasó se va encima.</summary>
        private void OpenMonthSheet(LifePresenter presenter, bool turn)
        {
            if (_monthSheet != null)
            {
                Destroy(_monthSheet.gameObject);
            }

            MonthSheetView sheet = presenter.MonthSheet();
            RectTransform overlay = UiFactory.Overlay(_safe, "Hoja del mes", Theme.Shade);
            _monthSheet = overlay;
            VerticalLayoutGroup layout = overlay.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 48, 48);
            layout.spacing = 24;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            RectTransform page = Pieces.CalendarSheet(overlay, sheet.Month, sheet.YearLine, sheet.Heading,
                sheet.Items.Select(i => (i.Text, i.Bad)), sheet.Empty);
            TextMeshProUGUI hint = UiFactory.Label(overlay, presenter.Text("ui.hoja.toca_seguir"), TextSize.Note, Theme.Ink, FontStyles.Normal, Face.Mono);
            hint.alignment = TextAlignmentOptions.Center;

            if (turn && _sheetGoneMonth.Length > 0)
            {
                // La hoja del mes que pasó, encima de la nueva, se va.
                RectTransform gone = Pieces.CalendarSheet(page, _sheetGoneMonth, _sheetGoneYear, string.Empty,
                    System.Array.Empty<(string, bool)>(), string.Empty);
                gone.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                gone.anchorMin = Vector2.zero;
                gone.anchorMax = Vector2.one;
                gone.offsetMin = Vector2.zero;
                gone.offsetMax = Vector2.zero;
                Moves.PageAway(gone);
                Sounds.Play(Sound.PageTurn);
            }

            // Tocar en cualquier parte la saca: la hoja se va como una página.
            UnityEngine.UI.Button close = overlay.gameObject.AddComponent<UnityEngine.UI.Button>();
            close.targetGraphic = overlay.GetComponent<Image>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                Moves.PageAway(overlay, 0.45f, 0f);
                _monthSheet = null;
                if (turn)
                {
                    // En enero, detrás de la hoja viene tu año en cifras (idea 25).
                    OpenYearSheet(presenter);
                }
            });
        }

        /// <summary>
        /// Tu año en cifras (idea 25), grande encima de todo, después de la hoja de enero: lo que
        /// ganaste, gastaste y te quedó, con quién más viviste y lo que volvió de tu pasado. Se va al tocarlo.
        /// </summary>
        private void OpenYearSheet(LifePresenter presenter, YearInNumbersView? shown = null)
        {
            YearInNumbersView? year = shown ?? presenter.YearInNumbers();
            if (year == null)
            {
                return;
            }

            int closedYear = year.Year;

            RectTransform overlay = UiFactory.Overlay(_safe, "Tu año en cifras", Theme.Shade);
            VerticalLayoutGroup layout = overlay.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 48, 48);
            layout.spacing = 24;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            RectTransform page = Pieces.YearSheet(overlay, year.Kicker, year.Title,
                year.Money.Select(l => (l.Label, l.Value, l.Tone)), year.Life.Select(l => (l.Label, l.Value, l.Tone)));
            Moves.FadeIn(page.gameObject, 0.35f, 0.1f);
            TextMeshProUGUI hint = UiFactory.Label(overlay, presenter.Text("ui.ano.toca_seguir"), TextSize.Note, Theme.Ink, FontStyles.Normal, Face.Mono);
            hint.alignment = TextAlignmentOptions.Center;

            UnityEngine.UI.Button close = overlay.gameObject.AddComponent<UnityEngine.UI.Button>();
            close.targetGraphic = overlay.GetComponent<Image>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                Moves.PageAway(overlay, 0.45f, 0f);

                // Detrás viene tu año por costumbre, si la costumbre decidió algo ese año (idea 41).
                OpenHabitYear(presenter, presenter.HabitYear(closedYear));
            });
        }

        /// <summary>
        /// Tu año por costumbre (idea 41, de Spotify Wrapped): la tarjeta que llega después de tu año en
        /// cifras, con cuántas cosas decidió tu costumbre, con quién y lo que más repetiste. Se va al tocarla.
        /// </summary>
        private void OpenHabitYear(LifePresenter presenter, HabitYearView? year)
        {
            if (year == null)
            {
                return;
            }

            RectTransform overlay = UiFactory.Overlay(_safe, "Tu año por costumbre", Theme.Shade);
            VerticalLayoutGroup layout = overlay.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(48, 48, 48, 48);
            layout.spacing = 24;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            _habitPhotos ??= new PeoplePhotos(transform);
            RectTransform card = Pieces.HabitYearCard(overlay, year.Kicker, year.Total, year.TotalLabel,
                presenter.Text("ui.costumbre.ano.gente"), year.People.Select(p => ((Texture?)_habitPhotos.Of(presenter, p.PersonId), p.Name, p.TimesLabel)),
                presenter.Text("ui.costumbre.ano.repetiste"), year.TopChoice, year.TopChoiceTimes,
                presenter.Text("ui.costumbre.ano.por_que"), presenter.Text("ui.costumbre.como_la_ultima_vez"), year.AsLastTime,
                presenter.Text("ui.costumbre.por_como_eres"), year.ByNature, year.TopTrait);
            Moves.FadeIn(card.gameObject, 0.35f, 0.1f);
            TextMeshProUGUI hint = UiFactory.Label(overlay, presenter.Text("ui.ano.toca_seguir"), TextSize.Note, Theme.Ink, FontStyles.Normal, Face.Mono);
            hint.alignment = TextAlignmentOptions.Center;

            UnityEngine.UI.Button close = overlay.gameObject.AddComponent<UnityEngine.UI.Button>();
            close.targetGraphic = overlay.GetComponent<Image>();
            close.transition = Selectable.Transition.None;
            close.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                Moves.PageAway(overlay, 0.45f, 0f);
            });
        }

        /// <summary>Muestra tu año por costumbre del año pasado, para las capturas.</summary>
        public void ShowHabitYearForCapture()
        {
            OpenHabitYear(_presenter!, _presenter!.HabitYear(_presenter.Session.World.Date.Year - 1));
        }

        /// <summary>Muestra tu año en cifras sin esperar a enero de verdad, para las capturas.</summary>
        public void ShowYearForCapture()
        {
            OpenYearSheet(_presenter!, _presenter!.YearInNumbers(_presenter.Session.World.Date.Year - 1));
        }

        /// <summary>Muestra la hoja del mes de ahora sin esperar a que cambie, para las capturas.</summary>
        public void ShowMonthSheetForCapture()
        {
            _sheetKey = "captura";
            Refresh();
        }

        /// <summary>
        /// Lo que rodea a un momento (D15-2b). En un día clave grave la escena ocupa toda la parte
        /// de arriba: se esconden la franja con tu nombre y tu plata y la fecha, que pasa a ir grande
        /// sobre la escena, y entre la escena y la hoja va la franja roja "Última hora". En una
        /// buena noticia va la franja verde. En un momento de rutina no cambia nada.
        /// </summary>
        private void DrawMomentFrame(LifePresenter presenter, LifeSnapshot life)
        {
            EventView? pending = life.Phase == LifePhase.Choosing && !_pickingMoment && _chapter == null ? life.PendingEvent : null;
            bool grave = pending != null && pending.IsGrave;
            bool good = pending != null && pending.IsGoodNews;
            // El capítulo del año va a pantalla completa, como un cambio de página (D15-2c).
            bool chapter = _chapter != null && !_pickingMoment;
            _topBar.gameObject.SetActive(!grave && !chapter);
            _dateStrip.gameObject.SetActive(!grave && !chapter);
            // En un capítulo y en un momento clave se esconde la franja de las secciones
            // (Isaias, 29-11-2026): queda más espacio para leer y nada distrae.
            bool key = pending != null && pending.IsKeyMoment;
            _groups.parent.gameObject.SetActive(!chapter && !key);

            UiFactory.Clear(_momentDate);
            _momentDate.gameObject.SetActive(grave || chapter);
            if (chapter)
            {
                UiFactory.Label(_momentDate, presenter.Text("ui.capitulo.titulo"), TextSize.Note, Theme.MutedInk, FontStyles.UpperCase, Face.Mono).textWrappingMode = TextWrappingModes.NoWrap;
                UiFactory.Label(_momentDate, _chapter!.AgeLabel, TextSize.Amount, Theme.Ink, FontStyles.Bold, Face.Mono).textWrappingMode = TextWrappingModes.NoWrap;
            }
            else if (grave)
            {
                HeaderView header = presenter.Header();
                // El mes grande y, chica debajo, la semana y tu edad: el juego no cuenta días ni horas
                // (regla de Isaias del 05-12-2026). La parte del día va en la ficha de la carta.
                string big = header.Month;
                string small = $"{header.Day} · {life.AgeLabel}";
                if (pending!.HappenedEarlier)
                {
                    // De la tanda (P4g-2): la fecha en que pasó, no la del cierre.
                    big = pending.When;
                    small = life.AgeLabel;
                }
                UiFactory.Label(_momentDate, big, TextSize.Amount, Theme.Ink, FontStyles.Bold, Face.Mono).textWrappingMode = TextWrappingModes.NoWrap;
                UiFactory.Label(_momentDate, small, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono).textWrappingMode = TextWrappingModes.NoWrap;
            }

            UiFactory.Clear(_momentBand);
            _momentBand.gameObject.SetActive(grave || good);
            if (grave)
            {
                Pieces.Band(_momentBand, presenter.Text("ui.ultima_hora"), BandKind.Breaking);
            }
            else if (good)
            {
                Pieces.Band(_momentBand, presenter.Text("ui.buena_noticia"), BandKind.Good);
            }
        }

        /// <summary>
        /// Un momento, con las dos voces de la identidad (D15-2b, elegido por Isaias el 29-11-2026).
        /// La rutina habla tranquila: cuándo, el titular y las opciones como botones rectos. Lo
        /// grave habla como expediente: el titular en rojo y mayúscula y la ficha con cuándo, dónde
        /// y con quién. Si es un error (o un acierto) que vuelve, lleva el recorte del día en que empezó.
        /// </summary>
        private void DrawEventCard(LifePresenter presenter, LifeSnapshot life)
        {
            EventView pending = life.PendingEvent!;
            if (DrawDifficultWarning(presenter, pending))
            {
                return;
            }

            if (DrawCallCard(presenter, pending) || DrawMeetingCard(presenter, pending))
            {
                CloseMomentCard();
                return;
            }

            // Regla de Isaias del 11-12-2026: toda decisión va como carta al centro, con la escena
            // detrás oscurecida y bloqueada (LifeScreen.MomentCard). Bajo el 3D no queda ninguna
            // pregunta. Siguen en la hoja solo los momentos con pantalla propia (la carta oferta, la
            // vuelta y el robo de la noche, el seguro, el fraude y el juicio con el banco).
            if (UsesMomentCard(presenter) && ShowMomentCard(presenter, pending))
            {
                _shownEvent = pending;
                return;
            }

            CloseMomentCard();

            if (_animate && (_shownEvent == null || _shownEvent.EventId != pending.EventId || _shownEvent.Text != pending.Text))
            {
                // Llegó un evento nuevo: la carta sube desde abajo. Hasta el primer cuadro de la
                // subida no se ve, para que no aparezca primero arriba (el "bloque doble").
                _slideStart = UnityEngine.Time.unscaledTime;
                _sheetFade.alpha = 0f;
            }

            if (_shownEvent == null || _shownEvent.EventId != pending.EventId)
            {
                // Cada voz suena distinto: el teletipo de la última hora o las notas de la buena noticia.
                if (pending.IsGrave)
                {
                    Sounds.Play(Sound.Breaking);
                }
                else if (pending.IsGoodNews)
                {
                    Sounds.Play(Sound.GoodNews);
                }
            }

            _shownEvent = pending;
            RectTransform card = UiFactory.Column(_sheetBody, "Evento", 0, 18);
            HeaderView header = presenter.Header();

            if (pending.BatchSize > 1)
            {
                // La tanda (P4g-2): cuál va ("2 de 4") y, si pasó hace meses, cuándo (idea 6).
                UiFactory.Label(card, presenter.BatchCount(pending.BatchPosition, pending.BatchSize), TextSize.Note, Theme.Ink, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            }

            if (pending.IsGrave)
            {
                UiFactory.Label(card, pending.Text, TextSize.Title, Theme.Bad, FontStyles.UpperCase, Face.Title);
                // En la tanda (P4g-2) el momento dice cuándo pasó, no la fecha del cierre.
                string date = pending.BatchSize > 1 ? pending.When : header.Date;
                var lines = new List<(string Label, string Value)> { (presenter.Text("ui.ficha.cuando"), pending.Hour != null ? $"{date} · {pending.Hour}" : $"{date} · {life.AgeLabel}") };
                if (pending.Place != null)
                {
                    lines.Add((presenter.Text("ui.ficha.lugar"), pending.Place));
                }

                if (pending.Person != null)
                {
                    lines.Add((presenter.Text("ui.ficha.con"), pending.Person));
                }

                Pieces.CaseFile(card, lines);
            }
            else
            {
                // Arriba: cuándo (y "Momento clave" o "Esto se recuerda"), chico y en letra de máquina.
                string when = pending.BatchSize <= 1 ? header.Date : pending.HappenedEarlier ? presenter.HappenedIn(pending) : pending.When;
                var tags = new List<string> { when, life.AgeLabel };
                if (pending.IsKeyMoment)
                {
                    tags.Add(presenter.Text("ui.momento_clave"));
                }

                UiFactory.Label(card, string.Join(" · ", tags), TextSize.Note, Theme.FadedInk, FontStyles.Normal, Face.Mono);
                UiFactory.Label(card, pending.Text, TextSize.Subtitle, Theme.Ink, FontStyles.Normal, Face.Title);
            }

            if (pending.Remembered)
            {
                // "Esto se recuerda": lo que elijas aquí puede volver años después.
                UiFactory.Label(card, presenter.Text("ui.evento.se_recuerda"), TextSize.Note, Theme.Ink, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
            }

            if (pending.Watching != null)
            {
                // Los testigos de lo que hiciste antes: están aquí, mirando.
                UiFactory.Label(card, pending.Watching, TextSize.Note, Theme.MutedInk, FontStyles.Italic);
            }

            if (pending.Origin != null)
            {
                DrawOrigin(card, pending.Origin);
            }

            // D15-3f: la carta oferta que llegó por correo se lee antes de responderla.
            if (presenter.OfferLetter() is OfferLetterView letter && letter.CanReply)
            {
                DrawOfferLetter(card, presenter, letter);
            }

            // D8-E2c: los momentos de la noche traen sus bloques (y la vuelta y el robo, sus propias opciones).
            if (DrawNightBlocks(card, presenter, pending))
            {
                return;
            }

            bool grave = pending.IsGrave;
            for (int i = 0; i < pending.Options.Count; i++)
            {
                int option = i;

                // Después de volver al pasado, la opción de la otra vez se marca como intuición.
                bool intuition = pending.IntuitionOption == i;
                string text = intuition ? presenter.Text("ui.intuicion", pending.Options[i]) : pending.Options[i];

                // Debajo, más chico: quién lo va a notar si eliges esto, o que abre tres preguntas (D5b2).
                bool quiz = pending.QuizOption == i;
                string? note = quiz ? presenter.Text("ui.tarea.saber.preguntas") : pending.NoticedBy[i].Length > 0 ? pending.NoticedBy[i] : null;
                UnityEngine.Events.UnityAction choose = quiz
                    ? (UnityEngine.Events.UnityAction)(() => OpenTaskQuiz())
                    : () =>
                    {
                        if (grave)
                        {
                            ShowStamp();
                        }

                        Choose(option);
                    };
                // La opción que corre contra el tiempo va con borde rojo y la palabra, nunca el color solo.
                bool urgent = i < pending.UrgentOptions.Count && pending.UrgentOptions[i];
                if (urgent)
                {
                    string word = presenter.Text("ui.urgente").ToUpperInvariant();
                    note = note == null ? word : word + " · " + note;
                }

                Pieces.Option(card, text, note, intuition ? ButtonKind.Primary : urgent ? ButtonKind.Urgent : ButtonKind.Secondary, choose);
            }
        }

        /// <summary>
        /// "Esto viene de acá": el recorte de diario del día en que empezó lo que hoy vuelve
        /// (cuándo, dónde, con quién, qué pasó y qué elegiste), en papel. Solo se cuenta: frente
        /// a una decisión no se vuelve al pasado, se decide (Isaias, 06-12-2026).
        /// </summary>
        private void DrawOrigin(RectTransform card, SeedOriginView origin, bool withTitle = true)
        {
            var where = new List<string> { origin.When };
            if (origin.Place != null)
            {
                where.Add(origin.Place);
            }

            if (origin.Person != null)
            {
                where.Add(origin.Person);
            }

            string text = origin.Choice != null ? $"{origin.Moment}\n{origin.Choice}" : origin.Moment;
            if (withTitle)
            {
                UiFactory.Label(card, origin.Title, TextSize.Note, Theme.FadedInk, FontStyles.UpperCase, Face.Mono);
            }

            if (origin.Photo != null)
            {
                // Tú, como eras ese día, en blanco y negro: el pasado no va a color.
                _pastPortrait ??= new PlayerPortrait(transform, PastStudio);
                _pastPortrait.Show(origin.Photo);
                Pieces.PastClipping(card, _pastPortrait.Texture, KeepTogether(string.Join(" · ", where)), text);
            }
            else
            {
                Pieces.Clipping(card, KeepTogether(string.Join(" · ", where)), text);
            }

        }

        /// <summary>
        /// El timbre "REGISTRADO" cae sobre la escena cuando eliges en un momento grave, con su
        /// golpe seco, y se va solo al rato (ver <see cref="LateUpdate"/>).
        /// </summary>
        private void ShowStamp()
        {
            if (_presenter == null)
            {
                return;
            }

            HideStamp();
            _stamp = Pieces.Stamp(_focus, _presenter.Text("ui.registrado"), new Vector2(1f, 0f), new Vector2(-40f, PlaceHeight + 56f));
            _stampUntil = UnityEngine.Time.unscaledTime + 1.6f;
            Sounds.Play(Sound.Stamp);
        }

        private void HideStamp()
        {
            if (_stamp == null)
            {
                return;
            }

            GameObject old = _stamp.gameObject;
            _stamp = null;
            old.SetActive(false);
            if (Application.isPlaying)
            {
                Destroy(old);
            }
            else
            {
                DestroyImmediate(old);
            }
        }

        /// <summary>Abre Volver al pasado con la pregunta del primer momento, para las capturas.</summary>
        public void AskGoBackForCapture()
        {
            _pickingMoment = true;
            _confirmMoment = 0;
            Refresh();
        }

        /// <summary>Deja el timbre puesto, para las capturas.</summary>
        public void ShowStampForCapture() => ShowStamp();

        /// <summary>
        /// Muestra el capítulo de un año ya cerrado, para las capturas: el último que tiene su día
        /// con lugar (o, si no hay, el último cerrado). False si la vida no ha cerrado ningún año.
        /// </summary>
        /// <param name="end">Baja hasta el final del capítulo (la hoja de la costumbre y su foto 3D).</param>
        public bool ShowChapterForCapture(bool end = false)
        {
            ChapterView? chosen = null;
            foreach (ChapterView chapter in _presenter!.Chapters())
            {
                // En Vida ágil, el último año con algo hecho por costumbre (P4a), para que se vea su hoja.
                bool habits = chapter.ByHabit.Count > 0;
                bool chosenHabits = chosen != null && chosen.ByHabit.Count > 0;
                if (!chapter.IsOpen && (chosen == null || (habits && !chosenHabits)
                    || (habits == chosenHabits && (chapter.Photo?.Place != null || chosen.Photo?.Place == null))))
                {
                    chosen = chapter;
                }
            }

            if (chosen == null)
            {
                return false;
            }

            _chapter = chosen;
            Refresh();
            if (end)
            {
                // El contenido se arma con layouts: hay que rehacerlos antes de bajar, o el alto sigue en cero.
                Canvas.ForceUpdateCanvases();
                foreach (ScrollRect scroll in GetComponentsInChildren<ScrollRect>())
                {
                    if (scroll.content != null)
                    {
                        LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
                    }

                    scroll.verticalNormalizedPosition = 0f;
                }

                Canvas.ForceUpdateCanvases();
            }

            return true;
        }

        /// <summary>
        /// Volver al pasado: las cargas que quedan y un botón por cada momento al que se puede volver.
        /// Al tocar uno se pregunta antes de gastar la carga (Isaias, 06-12-2026).
        /// </summary>
        private void DrawMoments(LifePresenter presenter)
        {
            TimeTravelView travel = presenter.TimeTravel();
            if (_confirmMoment is int chosen && chosen < travel.Moments.Count)
            {
                DrawGoBackConfirmation(presenter, travel.Moments[chosen], chosen);
                return;
            }

            UiFactory.Label(_sheetBody, presenter.Text("ui.pasado.titulo"), TextSize.Emphasis, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(_sheetBody, travel.ChargesLabel, TextSize.Note, Theme.MutedInk);
            for (int i = 0; i < travel.Moments.Count; i++)
            {
                int moment = i;
                UiFactory.MakeButton(_sheetBody, travel.Moments[i].Label, Theme.Option, Theme.Ink, () => AskGoBack(moment));
            }

            UiFactory.MakeButton(_sheetBody, presenter.Text("ui.boton.cancelar"), Theme.Card, Theme.MutedInk, () => PickMoment(false));
        }

        /// <summary>
        /// La pregunta antes de volver: a qué edad, cuántas cargas quedan y que lo vivido después
        /// se borra. "Sí, volver" gasta la carga; "Me quedo aquí" vuelve a la lista sin gastar nada.
        /// </summary>
        private void DrawGoBackConfirmation(LifePresenter presenter, MomentView moment, int position)
        {
            UiFactory.Label(_sheetBody, presenter.Text("ui.pasado.titulo"), TextSize.Emphasis, Theme.Ink, FontStyles.Normal, Face.Title);
            UiFactory.Label(_sheetBody, moment.Label, TextSize.Body, Theme.Ink);
            UiFactory.Label(_sheetBody, moment.Confirmation, TextSize.Note, Theme.MutedInk);
            Pieces.Button(_sheetBody, presenter.Text("ui.pasado.confirmar_si"), ButtonKind.Primary, () => GoBack(position));
            Pieces.Button(_sheetBody, presenter.Text("ui.pasado.confirmar_no"), ButtonKind.Secondary, () =>
            {
                _confirmMoment = null;
                Refresh();
            });
        }

        /// <summary>Elige un momento de la lista: primero se pregunta, todavía no se gasta la carga.</summary>
        private void AskGoBack(int moment)
        {
            // Con "Preguntar antes de Volver al pasado" apagado en Configuración, se vuelve directo.
            if (!Settings.AskBeforeGoBack)
            {
                GoBack(moment);
                return;
            }

            _confirmMoment = moment;
            Refresh();
        }

        /// <summary>
        /// Los botones (boceto S1Filas, diseño 1 de los tres botones): el círculo chico de Volver
        /// al pasado con sus cargas (solo si hay cargas y un momento al que volver), "Seguir un
        /// mes" ancho y amarillo, y "Un año" al lado. Los dos avanzan el período completo y los momentos salen juntos al final.
        /// Frente a una decisión no aparece; cuando la vida terminó, va como botón ancho.
        /// </summary>
        private void DrawActions(LifePresenter presenter, LifeSnapshot life)
        {
            UiFactory.Clear(_footer);
            if (_pickingMoment)
            {
                return;
            }

            if (_chapter != null)
            {
                // El capítulo se cierra con un solo botón, siempre a la vista.
                Pieces.Button(_footer, presenter.Text("ui.capitulo.pasar"), ButtonKind.Primary, CloseChapter);
                return;
            }

            TimeTravelView travel = presenter.TimeTravel();
            // Frente a una decisión no se ofrece volver al pasado: se decide (Isaias, 29-11 y
            // 06-12-2026). Volver al pasado vive en la pantalla principal (el círculo junto a
            // "Seguir un mes") y, cuando la vida terminó, como botón ancho para deshacer el final.
            bool lifeEnded = life.Phase == LifePhase.Over || life.Phase == LifePhase.ChoosingHeir;
            if (lifeEnded && travel.CanGoBack)
            {
                Pieces.Button(_footer, presenter.Text("ui.boton.volver_pasado"), ButtonKind.Secondary, () => PickMoment(true));
            }

            if (life.Phase == LifePhase.Living && _chapter == null)
            {
                RectTransform row = Row(_footer, "Avanzar");
                HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
                layout.spacing = 28;
                layout.childAlignment = TextAnchor.MiddleCenter;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                if (travel.CanGoBack && travel.Charges > 0)
                {
                    GoBackCircle(row, presenter, travel.Charges);
                }

                // Los botones rectos de las piezas comunes (D15-2): amarillo el tuyo, borde de tinta el otro.
                // Cada forma de vivir avanza a su paso (P4a, aprobado el 10-12-2026): Vida intensa una
                // semana o un mes; Vida ágil un mes o un año.
                bool agile = presenter.Session.Pace == MistakesLife.Core.Worlds.LifePace.Agile;
                Button wide = Pieces.Button(row, presenter.Text(agile ? "ui.boton.un_mes" : "ui.boton.una_semana"), ButtonKind.Primary,
                    agile ? (UnityEngine.Events.UnityAction)AdvanceMonth : AdvanceWeek);
                LayoutElement wideSize = wide.GetComponent<LayoutElement>();
                wideSize.flexibleWidth = 1;
                wideSize.minHeight = 138;
                Button side = Pieces.Button(row, presenter.Text(agile ? "ui.boton.un_ano" : "ui.boton.mes_corto"), ButtonKind.Secondary,
                    agile ? (UnityEngine.Events.UnityAction)AdvanceYear : AdvanceMonth);
                LayoutElement sideSize = side.GetComponent<LayoutElement>();
                sideSize.minWidth = sideSize.preferredWidth = 260;
                sideSize.minHeight = 138;
            }
            else if (life.Phase == LifePhase.Over)
            {
                Pieces.Button(_footer, presenter.Text("ui.boton.nueva_vida"), ButtonKind.Primary, () => _menu!.ShowBirths());
            }
            else if (life.Phase == LifePhase.ChoosingHeir)
            {
                // Con hijos también se puede empezar de cero (21-12-2026): seguir con un hijo o empezar otra vida.
                Pieces.Button(_footer, presenter.Text("ui.boton.nueva_vida"), ButtonKind.Secondary, () => _menu!.ShowBirths());
            }
        }

        /// <summary>El círculo chico de Volver al pasado: el reloj con la flecha hacia atrás y, en la esquina, las cargas que quedan.</summary>
        private void GoBackCircle(RectTransform row, LifePresenter presenter, int charges)
        {
            RectTransform rect = UiFactory.Child(row, "Volver al pasado");
            LayoutElement size = rect.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 138;
            size.minHeight = size.preferredHeight = 138;
            Image rim = rect.gameObject.AddComponent<Image>();
            rim.sprite = Icons.Get(Icons.Disc);
            rim.color = Theme.GoBackRim;
            RectTransform inside = UiFactory.Child(rect, "Fondo");
            UiFactory.Stretch(inside);
            inside.offsetMin = new Vector2(6f, 6f);
            inside.offsetMax = new Vector2(-6f, -6f);
            Image fill = inside.gameObject.AddComponent<Image>();
            fill.sprite = Icons.Get(Icons.Disc);
            fill.color = Theme.Panel;
            fill.raycastTarget = false;
            Image clock = Icons.Place(rect, Icons.GoBack, 70f, Theme.MutedInk);
            clock.rectTransform.anchoredPosition = Vector2.zero;

            RectTransform badge = UiFactory.Child(rect, "Cargas");
            Image badgeImage = badge.gameObject.AddComponent<Image>();
            badgeImage.sprite = Icons.Get(Icons.Disc);
            badgeImage.color = Theme.GoBackBadge;
            badgeImage.raycastTarget = false;
            badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
            badge.sizeDelta = new Vector2(56f, 56f);
            badge.anchoredPosition = new Vector2(-6f, -6f);
            TextMeshProUGUI count = UiFactory.Label(badge, charges.ToString(), TextSize.Note, Theme.Background, FontStyles.Bold);
            UiFactory.Stretch(count.rectTransform);
            count.alignment = TextAlignmentOptions.Center;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = rim;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PageTurn);
                PickMoment(true);
            });
        }

        /// <summary>"Una semana" (Vida intensa): la semana que viene.</summary>
        private void AdvanceWeek() => Advance(AdvanceStep.Week);

        /// <summary>"Seguir un mes" / "Un mes": el mes completo; los momentos salen juntos al final.</summary>
        private void AdvanceMonth() => Advance(AdvanceStep.Month);

        /// <summary>"Un año" (Vida ágil): un año entero; los momentos salen juntos al final.</summary>
        private void AdvanceYear() => Advance(AdvanceStep.Year);

        /// <summary>Cuánto avanza un toque.</summary>
        private enum AdvanceStep
        {
            Week,
            Month,
            Year,
        }

        /// <summary>Avanza una semana, un mes o un año; el período completo, y los momentos salen juntos al final (solo la muerte o una cita que agendaste lo cortan).</summary>
        private void Advance(AdvanceStep step)
        {
            Sounds.Play(Sound.WoodKnock);
            _whatHappened.Clear();
            LifeSnapshot before = _presenter!.Snapshot();
            StudyMark studiesBefore = StudyMark.Of(_presenter);
            int weeks = step == AdvanceStep.Year ? _presenter.AdvanceYear() : step == AdvanceStep.Month ? _presenter.AdvanceMonth() : _presenter.AdvanceWeek();
            _habitWeeks = weeks;
            ChapterView? closed = _presenter.TakeClosedChapter();
            if (closed != null && _presenter.MomentBatch() != null)
            {
                // Con varios momentos juntos, el capítulo del año se lee después de vivirlos (P4g-2).
                _chapterAfterBatch = closed;
                closed = null;
            }

            if (closed != null)
            {
                Sounds.Play(Sound.PageTurn);
            }

            _chapter = closed ?? _chapter;
            RememberStep(before, weeks);
            _checkMonth = true;
            _monthWeeks = weeks;
            studiesBefore.PlayChange(StudyMark.Of(_presenter));
            Refresh();
            Save();
        }

        /// <summary>Abre las tres preguntas de la tarea (D5b2); al terminar, el momento queda respondido.</summary>
        private void OpenTaskQuiz()
        {
            Sounds.Play(Sound.PageTurn);
            LifeSnapshot before = _presenter!.Snapshot();
            _study.ShowTaskQuiz(_presenter, () =>
            {
                RememberStep(before, 0);
                _checkMonth = true;
                _monthWeeks = 0;
                Refresh();
                Save();
            });
        }

        /// <summary>
        /// D15-3e: si el momento es una llamada de una empresa (suena el celular o te ofrecen la pega
        /// por teléfono), se vive en el celular: se abre solo una vez por llamada y en la hoja queda
        /// el aviso con el botón para volver a la llamada, por si cerraste el celular.
        /// </summary>
        private bool DrawCallCard(LifePresenter presenter, EventView pending)
        {
            PhoneCallView? call = presenter.Call();
            if (call == null)
            {
                return false;
            }

            _shownEvent = pending;
            RectTransform card = UiFactory.Column(_sheetBody, "Llamada", 0, 18);
            UiFactory.Label(card, pending.Text, TextSize.Body, Theme.Ink);
            UiFactory.MakeButton(card, presenter.Text("ui.llamada.ver"), Theme.Option, Theme.Ink, () => _phone.ShowCall(presenter));
            string key = pending.EventId + "|" + call.CallerName + "|" + call.When;
            if (key != _callOpenedFor && !_phone.IsOpen)
            {
                _callOpenedFor = key;
                Sounds.Play(Sound.PageTurn);
                _phone.ShowCall(presenter);
            }

            return true;
        }

        /// <summary>Lo que la llamada cambió en la vida (contestaste, cortaste, aceptaste): se pone al día y se guarda.</summary>
        private void CallChanged()
        {
            _checkMonth = true;
            _monthWeeks = 0;
            Refresh();
            Save();
        }

        private void Choose(int option)
        {
            LifeSnapshot before = _presenter!.Snapshot();
            _presenter.Choose(option);
            RememberStep(before, 0);
            _checkMonth = true;
            _monthWeeks = 0;
            Refresh();
            Save();
        }

        /// <summary>Guarda el resumen del paso (lo calcula el núcleo) para mostrarlo arriba de la historia.</summary>
        private void RememberStep(LifeSnapshot before, int weeks)
        {
            StepSummary summary = _presenter!.Summarize(before, _presenter.Snapshot(), weeks);
            _lastStep = summary.IsEmpty ? null : summary;
        }

        private void PickMoment(bool picking)
        {
            _pickingMoment = picking;
            _confirmMoment = null;
            Refresh();
        }

        private void GoBack(int moment)
        {
            _presenter!.GoBack(moment);
            _monthCardMode = false;
            CloseMomentCard();
            _whatHappened.Clear();
            _pickingMoment = false;
            _confirmMoment = null;
            _checkMonth = true;
            _monthWeeks = 0;
            _chapter = null;
            _lastStep = null;
            ReloadJournal();
            Refresh();
            Save();
        }

        private void ContinueWith(int heir)
        {
            _presenter!.ContinueWith(heir);
            _monthCardMode = false;
            CloseMomentCard();
            _whatHappened.Clear();
            _checkMonth = true;
            _monthWeeks = 0;
            _lastStep = null;
            Refresh();
            Save();
        }
    }
}
