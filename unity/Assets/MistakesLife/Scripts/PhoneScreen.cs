#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// El celular del personaje (docs/archivo/diseno-app.md, "Redes"). Se abre encima de la vida y se ve
    /// como un celular de verdad: marco oscuro con su cámara arriba, barra de estado con la fecha,
    /// la señal y la batería, el fondo de pantalla, las apps como íconos de color con su globo
    /// rojo de avisos, y abajo el dock y la rayita de inicio. El correo se ve como una app de
    /// correo: blanca, con la bandeja "Recibidos" (inicial de quien manda, asunto, vista previa,
    /// hace cuánto llegó y un punto azul si no está leído) y cada correo abierto como un mensaje.
    /// Mensajito se ve como una app de mensajes: la lista de chats (foto con inicial, nombre, último
    /// mensaje, hace cuánto y el globo verde de no vistos) y cada conversación con sus burbujas
    /// (blancas las de la otra persona, verdes las tuyas) sobre el fondo beige, y abajo lo que
    /// puedes contestar. Regla: aquí no se decide nada; se dibuja lo que da LifePresenter (Phone,
    /// Mail, Chats, Chat) y se le pasan los toques (ReadMail, ReadChat, ReplyChat).
    /// </summary>
    public sealed partial class PhoneScreen
    {
        private const string ChatAppId = "app.mensajito";

        /// <summary>Cuántas apps van por fila (y en el dock).</summary>
        private const int AppsPerRow = 4;

        /// <summary>Radio de las esquinas de <see cref="UiFactory.Rounded"/> (para dibujar círculos).</summary>
        private const float RoundedCorner = 28f;

        private const float IconSize = 150f;

        /// <summary>El timbre ATRASADA sobre el ícono del banco va más chico que un timbre normal.</summary>
        private const float LateStampScale = 0.55f;

        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _screen = null!;
        private Image _screenImage = null!;

        /// <summary>Los colores de la app de casas que se está mirando (cambian con el país).</summary>
        private AppBrand _homeBrand = Theme.MiTecho;
        private TextMeshProUGUI _clock = null!;
        private RectTransform _appBar = null!;
        private Image _appBarImage = null!;
        private TextMeshProUGUI _appTitle = null!;
        private RectTransform _appLogo = null!;

        /// <summary>Lado del logo en la barra de una app abierta del celular.</summary>
        private const int AppBarLogo = 72;

        // La entrada de una app (ideas 2 y 3 de los logos): el tamaño del logo al centro y los tiempos.
        private const float EntranceLogo = 240f;
        private const float EntranceGrow = 0.3f;
        private const float EntranceHold = 0.25f;
        private const float EntranceFade = 0.3f;

        /// <summary>La entrada de la app que se está abriendo, mientras se ve.</summary>
        private RectTransform? _entrance;

        /// <summary>Si el jugador está ordenando su celular (idea 10 de los logos) y qué app eligió para mover.</summary>
        private bool _arranging;
        private string? _picked;

        /// <summary>Descargar apps (idea 7 de los logos): las apps nuevas que ya se vieron descargar en esta sesión.</summary>
        private readonly HashSet<string> _downloaded = new HashSet<string>();

        // Cuánto tarda en llenarse el anillo de una app que se descarga, cuánto espera y su tamaño en el ícono.
        private const float DownloadSeconds = 0.9f;
        private const float DownloadDelay = 0.2f;
        private const float DownloadRing = 0.6f;

        /// <summary>Cuánto se levanta la app elegida al ordenar.</summary>
        private const float PickedLift = 1.12f;
        private Button _back = null!;
        private Image _scrollImage = null!;
        private RectTransform _body = null!;
        private RectTransform _dock = null!;

        /// <summary>
        /// Los botones de la derecha de la barra de la app (buscar y avisos en MiTubo). Vacíos y
        /// ocultos salvo que la app los pida.
        /// </summary>
        private RectTransform _appTools = null!;

        /// <summary>
        /// La barra de abajo propia de una app (Inicio, Cortos, Crear… en MiTubo), entre lo que se
        /// ve y la rayita. Vacía y oculta salvo que la app la pida.
        /// </summary>
        private RectTransform _appNav = null!;
        private TextMeshProUGUI _closeLabel = null!;
        private LifePresenter? _presenter;

        /// <summary>Las rayitas de la señal y la batería con su color de siempre (las apps con marca las pintan del color de su franja).</summary>
        private readonly List<(Image Mark, Color Normal)> _statusMarks = new List<(Image Mark, Color Normal)>();

        /// <summary>Las fotos 3D de las viviendas de Mi Techo (las mismas de Dónde vives); se arman la primera vez.</summary>
        private HousingPhotos? _photos;

        /// <summary>Las fotos carnet de la gente de Flechazo (perfiles y matches); se arman la primera vez.</summary>
        private PeoplePhotos? _peoplePhotos;

        /// <summary>Las fotos 3D de Instante (la del carrete en el bar), sacadas una vez cada una.</summary>
        private YearPhotos? _instantPhotos;

        /// <summary>Las personas recortadas, sin fondo, para ponerlas sobre la miniatura de un video de MiTubo.</summary>
        private PeoplePhotos? _cutouts;

        public PhoneScreen(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>Se llama cuando se lee un correo, para que la vida actualice el punto rojo.</summary>
        public Action? Changed { get; set; }

        /// <summary>Abre tu banco (la cuenta y la cartola) desde la app del banco del celular.</summary>
        public Action<LifePresenter>? OpenBank { get; set; }

        /// <summary>Abre la ficha médica que trae adjunta un correo (D8-1c), tal como estaba el día del correo.</summary>
        public Action<LifePresenter, MedicalRecordView>? OpenRecord { get; set; }

        /// <summary>Abre la licencia médica que trae adjunta un correo (D8-2b), tal como estaba ese día.</summary>
        public Action<LifePresenter, SickLeaveView>? OpenSickLeave { get; set; }

        /// <summary>Abre el dictamen de invalidez que llegó adjunto, como era ese día (D8-3b).</summary>
        public Action<LifePresenter, DisabilityView>? OpenDisability { get; set; }

        /// <summary>Abre la hoja de una ayuda técnica (la resolución de Senadis adjunta en un correo).</summary>
        public Action<LifePresenter, string>? OpenAid { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Abre el celular en la pantalla de inicio (las apps), o directo en la bandeja del correo o en Mensajito.</summary>
        /// <summary>Abre el celular en el portal de empleo: 0 los avisos, 1 el primer aviso abierto, 2 tus postulaciones.</summary>
        public void ShowJobPortal(LifePresenter presenter, int page)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            JobPostingView? first = page == 1 ? presenter.JobPortal()?.Postings.FirstOrDefault() : null;
            if (first != null)
            {
                DrawJobPosting(first.Id);
            }
            else
            {
                DrawJobPortal(page == 2);
            }
        }

        /// <summary>Abre el celular en un aviso del portal de empleo (desde la vitrina de tu búsqueda, D15-3g).</summary>
        public void ShowJobPosting(LifePresenter presenter, string postingId)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            DrawJobPosting(postingId);
        }

        /// <summary>Abre el celular en la app de casas (D7b-1a): 0 los avisos, 1 el primer aviso abierto.</summary>
        public void ShowHomeMarket(LifePresenter presenter, int page)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            HomeSaleRowView? first = page == 1 ? presenter.HomeMarket()?.Listings.FirstOrDefault() : null;
            if (first != null)
            {
                DrawHomeSale(first.Id, null);
            }
            else
            {
                DrawHomeMarket(null);
            }
        }

        /// <summary>Abre Flechazo en una de sus páginas (para las capturas).</summary>
        public void ShowFlechazo(LifePresenter presenter, FlechazoScreen.Page page, int matchIndex)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            DrawFlechazo(page, matchIndex);
        }

        /// <summary>Abre Mercado en una de sus páginas (para las capturas).</summary>
        public void ShowMercado(LifePresenter presenter, MercadoScreen.Page page, string instrumentId)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            DrawMercado(page, instrumentId);
        }

        /// <summary>Abre MiTubo en una de sus páginas (para las capturas), con la clave del video si es uno.</summary>
        public void ShowMiTubo(LifePresenter presenter, MiTuboScreen.Page page, string videoKey)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            DrawMiTubo(page, videoKey);
        }

        /// <summary>Solo para las capturas: abre Instante en una página; con <paramref name="asBoss"/>, el perfil como lo ve tu jefe o jefa.</summary>
        public void ShowInstante(LifePresenter presenter, InstanteScreen.Page page, bool asBoss)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            InstanteScreen.AsBossForCapture = asBoss;
            DrawInstante(page);
        }

        /// <summary>Solo para las capturas: el id del correo que se abre al mostrar el buzón (null = el buzón).</summary>
        public static string? OpenMailForCapture { get; set; }

        public void Show(LifePresenter presenter, bool mail = false, bool chats = false, bool openFirstChat = false, bool bank = false)
        {
            _presenter = presenter;
            _arranging = false;
            _picked = null;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            if (bank)
            {
                DrawBankApp();
            }
            else if (mail && OpenMailForCapture != null && presenter.Mail().FirstOrDefault(m => m.MailId == OpenMailForCapture) is MailView open)
            {
                // Para las capturas: ese correo abierto (la citación del juzgado, D8-E2c-2).
                DrawMessage(open);
            }
            else if (mail)
            {
                DrawInbox();
            }
            else if (chats)
            {
                IReadOnlyList<ChatSummaryView> list = presenter.Chats();
                if (openFirstChat && list.Count > 0)
                {
                    // Para las capturas: la conversación de más arriba abierta.
                    DrawConversation(list[0].OtherId);
                }
                else
                {
                    DrawChats();
                }
            }
            else
            {
                DrawHome();
            }
        }

        public void Close()
        {
            EndEntrance();
            _arranging = false;
            _picked = null;
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
            }
        }

        /// <summary>El punto rojo de "algo nuevo" (docs/archivo/diseno-app.md, "tus cosas"), en la esquina de un botón.</summary>
        public static void RedDot(Transform button)
        {
            RectTransform dot = Corner(button, "Punto rojo", 28f, new Vector2(-10f, -10f));
            Circle(dot.gameObject, Theme.Bad, 28f);
        }

        /// <summary>
        /// Arma una sola vez la capa: fondo oscuro, el celular al centro (marco, cámara, pantalla con
        /// barra de estado, barra de la app, lo que se ve, dock y rayita) y Cerrar debajo.
        /// </summary>
        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Celular", Theme.Shade);

            RectTransform device = UiFactory.Child(_layer, "Marco del celular");
            device.anchorMin = new Vector2(0.07f, 0.11f);
            device.anchorMax = new Vector2(0.93f, 0.97f);
            device.offsetMin = Vector2.zero;
            device.offsetMax = Vector2.zero;
            UiFactory.RoundedImage(device.gameObject, Theme.PhoneBody).pixelsPerUnitMultiplier = 0.5f;

            _screen = UiFactory.Child(device, "Pantalla");
            _screen.anchorMin = Vector2.zero;
            _screen.anchorMax = Vector2.one;
            _screen.offsetMin = new Vector2(20f, 20f);
            _screen.offsetMax = new Vector2(-20f, -20f);
            _screenImage = UiFactory.RoundedImage(_screen.gameObject, Theme.PhoneWallpaper);
            _screenImage.pixelsPerUnitMultiplier = 0.6f;
            _screen.gameObject.AddComponent<RectMask2D>();
            VerticalLayoutGroup column = _screen.gameObject.AddComponent<VerticalLayoutGroup>();
            column.padding = new RectOffset(0, 0, 0, 14);
            column.spacing = 0;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;

            BuildStatusBar(_screen);
            BuildAppBar(_screen);

            RectTransform content = UiFactory.ScrollColumn(_screen, "Lo que se ve", 28, 20);
            _body = content;
            _scrollImage = ((RectTransform)content.parent!.parent!).GetComponent<Image>();
            _scrollImage.color = Color.clear;

            _appNav = UiFactory.Child(_screen, "Barra de abajo de la app");
            VerticalLayoutGroup navColumn = _appNav.gameObject.AddComponent<VerticalLayoutGroup>();
            navColumn.childControlWidth = true;
            navColumn.childControlHeight = true;
            navColumn.childForceExpandWidth = true;
            navColumn.childForceExpandHeight = false;
            _appNav.gameObject.SetActive(false);

            _dock = UiFactory.Child(_screen, "Dock");
            HorizontalLayoutGroup dock = _dock.gameObject.AddComponent<HorizontalLayoutGroup>();
            dock.padding = new RectOffset(28, 28, 18, 18);
            dock.spacing = 12;
            dock.childControlWidth = true;
            dock.childControlHeight = true;
            dock.childForceExpandWidth = true;
            dock.childForceExpandHeight = false;
            UiFactory.RoundedImage(_dock.gameObject, Theme.PhoneDock);

            // La rayita de abajo de los celulares sin botón.
            RectTransform homeLine = UiFactory.Child(_screen, "Rayita de inicio");
            homeLine.gameObject.AddComponent<LayoutElement>().preferredHeight = 34;
            RectTransform bar = UiFactory.Child(homeLine, "Rayita");
            bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0.5f);
            bar.sizeDelta = new Vector2(260f, 12f);
            UiFactory.RoundedImage(bar.gameObject, Theme.PhoneHomeLine).pixelsPerUnitMultiplier = 4f;

            // La cámara de adelante, un punto negro arriba al centro (encima de la pantalla).
            RectTransform notch = UiFactory.Child(device, "Camara");
            notch.anchorMin = notch.anchorMax = new Vector2(0.5f, 1f);
            notch.pivot = new Vector2(0.5f, 1f);
            notch.sizeDelta = new Vector2(44f, 44f);
            notch.anchoredPosition = new Vector2(0f, -36f);
            Image lens = notch.gameObject.AddComponent<Image>();
            lens.sprite = Icons.Get(Icons.Disc);
            lens.color = Color.black;
            lens.raycastTarget = false;

            // Cerrar, debajo del celular.
            RectTransform under = UiFactory.Child(_layer, "Debajo del celular");
            under.anchorMin = new Vector2(0.25f, 0.02f);
            under.anchorMax = new Vector2(0.75f, 0.095f);
            under.offsetMin = Vector2.zero;
            under.offsetMax = Vector2.zero;
            VerticalLayoutGroup underLayout = under.gameObject.AddComponent<VerticalLayoutGroup>();
            underLayout.childControlWidth = true;
            underLayout.childControlHeight = true;
            underLayout.childForceExpandWidth = true;
            underLayout.childForceExpandHeight = true;
            Button close = UiFactory.MakeButton(under, string.Empty, Theme.Option, Theme.Ink, Close, TextSize.Note, 0, 12);
            _closeLabel = close.GetComponentInChildren<TextMeshProUGUI>();
        }

        /// <summary>Arriba de la pantalla: la fecha a la izquierda, la señal y la batería a la derecha.</summary>
        private void BuildStatusBar(RectTransform screen)
        {
            RectTransform status = UiFactory.Child(screen, "Barra de estado");
            HorizontalLayoutGroup row = status.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(44, 40, 26, 10);
            row.spacing = 14;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            _clock = UiFactory.Label(status, string.Empty, TextSize.Note, Theme.Ink, FontStyles.Bold);
            NoWrap(_clock);
            // La fecha cabe siempre a la izquierda de la cámara: si es larga, baja un poco la letra.
            _clock.enableAutoSizing = true;
            _clock.fontSizeMax = TextSize.Note;
            _clock.fontSizeMin = 24;
            LayoutElement clockSize = _clock.gameObject.AddComponent<LayoutElement>();
            clockSize.minWidth = clockSize.preferredWidth = 352;
            clockSize.minHeight = clockSize.preferredHeight = 44;
            UiFactory.Child(status, "Hueco").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            // La señal: cuatro rayitas de alto creciente.
            RectTransform signal = UiFactory.Child(status, "Senal");
            LayoutElement signalSize = signal.gameObject.AddComponent<LayoutElement>();
            signalSize.preferredWidth = signalSize.minWidth = 52;
            signalSize.preferredHeight = 30;
            for (int i = 0; i < 4; i++)
            {
                RectTransform line = UiFactory.Child(signal, "Rayita de senal");
                line.anchorMin = line.anchorMax = new Vector2(0f, 0f);
                line.pivot = new Vector2(0f, 0f);
                line.sizeDelta = new Vector2(9f, 9f + (i * 7f));
                line.anchoredPosition = new Vector2(i * 13f, 0f);
                Image mark = line.gameObject.AddComponent<Image>();
                mark.color = Theme.Ink;
                _statusMarks.Add((mark, Theme.Ink));
            }

            // La batería: un borde, el relleno y la puntita.
            RectTransform battery = UiFactory.Child(status, "Bateria");
            LayoutElement batterySize = battery.gameObject.AddComponent<LayoutElement>();
            batterySize.preferredWidth = batterySize.minWidth = 62;
            batterySize.preferredHeight = 30;
            RectTransform shell = UiFactory.Child(battery, "Borde");
            shell.anchorMin = new Vector2(0f, 0f);
            shell.anchorMax = new Vector2(0.9f, 1f);
            shell.offsetMin = shell.offsetMax = Vector2.zero;
            Image shellImage = UiFactory.RoundedImage(shell.gameObject, Theme.PhoneBattery);
            shellImage.pixelsPerUnitMultiplier = 3f;
            _statusMarks.Add((shellImage, Theme.PhoneBattery));
            RectTransform fill = UiFactory.Child(shell, "Carga");
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(0.8f, 1f);
            fill.offsetMin = new Vector2(4f, 4f);
            fill.offsetMax = new Vector2(0f, -4f);
            Image fillImage = UiFactory.RoundedImage(fill.gameObject, Theme.Ink);
            fillImage.pixelsPerUnitMultiplier = 4f;
            _statusMarks.Add((fillImage, Theme.Ink));
            RectTransform tip = UiFactory.Child(battery, "Puntita");
            tip.anchorMin = new Vector2(0.93f, 0.33f);
            tip.anchorMax = new Vector2(1f, 0.67f);
            tip.offsetMin = tip.offsetMax = Vector2.zero;
            Image tipImage = tip.gameObject.AddComponent<Image>();
            tipImage.color = Theme.PhoneBattery;
            _statusMarks.Add((tipImage, Theme.PhoneBattery));
        }

        /// <summary>La barra de una app abierta: Volver a la izquierda, el logo de la app y la página en que estás.</summary>
        private void BuildAppBar(RectTransform screen)
        {
            _appBar = UiFactory.Child(screen, "Barra de la app");
            _appBarImage = _appBar.gameObject.AddComponent<Image>();
            HorizontalLayoutGroup row = _appBar.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(16, 28, 8, 8);
            row.spacing = 12;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            _back = UiFactory.MakeButton(_appBar, string.Empty, Color.clear, Theme.MailBlue, DrawHome, TextSize.Note, 0, 12);
            LayoutElement backSize = _back.GetComponent<LayoutElement>();
            backSize.minWidth = backSize.preferredWidth = 176;
            backSize.flexibleWidth = 0;
            _back.GetComponentInChildren<TextMeshProUGUI>().alignment = TextAlignmentOptions.Left;
            NoWrap(_back.GetComponentInChildren<TextMeshProUGUI>());
            // El logo de la app abierta (07-12-2026): dentro de una app se reconoce por su logo, no por su nombre.
            _appLogo = UiFactory.Child(_appBar, "Logo de la app");
            HorizontalLayoutGroup logoRow = _appLogo.gameObject.AddComponent<HorizontalLayoutGroup>();
            logoRow.childControlWidth = true;
            logoRow.childControlHeight = true;
            logoRow.childForceExpandWidth = false;
            logoRow.childForceExpandHeight = false;
            _appTitle = UiFactory.Label(_appBar, string.Empty, TextSize.Subtitle, Theme.PaperInk, FontStyles.Bold);
            NoWrap(_appTitle);
            _appTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            _appTools = UiFactory.Child(_appBar, "Botones de la app");
            HorizontalLayoutGroup tools = _appTools.gameObject.AddComponent<HorizontalLayoutGroup>();
            tools.spacing = 4;
            tools.childAlignment = TextAnchor.MiddleRight;
            tools.childControlWidth = true;
            tools.childControlHeight = true;
            tools.childForceExpandWidth = false;
            tools.childForceExpandHeight = false;
            _appTools.gameObject.SetActive(false);
        }

        /// <summary>
        /// La pantalla de inicio: la fecha grande sobre el fondo, las apps en filas de cuatro
        /// y las primeras cuatro en el dock, cada una con su globo rojo si tiene algo nuevo.
        /// </summary>
        private void DrawHome()
        {
            LifePresenter presenter = _presenter!;
            PhoneView phone = presenter.Phone();
            Prepare(home: true, title: string.Empty, back: null);

            TextMeshProUGUI date = UiFactory.Label(_body, presenter.Snapshot().DateLabel, TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            date.alignment = TextAlignmentOptions.Center;
            if (phone.HasPhone && phone.Apps.Count > 1)
            {
                ArrangeBar(phone);
            }
            else
            {
                _arranging = false;
                _picked = null;
            }

            Space(_body, 40f);

            if (!phone.HasPhone)
            {
                TextMeshProUGUI note = UiFactory.Label(_body, presenter.Text(phone.HasMail ? "ui.celular.solo_correo" : "ui.celular.sin_nada"), TextSize.Body, Theme.Ink);
                note.alignment = TextAlignmentOptions.Center;
                if (phone.HasMail)
                {
                    string? mailLogo = AppLogos.ForApp(AppView.MailAppId);
                    Icon(_dock, AppView.MailAppId, presenter.Text(AppView.MailAppId), phone.UnreadMail, DrawInbox, logoId: mailLogo,
                        opening: (icon, go) => OpenWithEntrance(icon, mailLogo, go));
                    FillRow(_dock, 1);
                }
                else
                {
                    _dock.gameObject.SetActive(false);
                }

                return;
            }

            // Las primeras cuatro van al dock; las demás, en filas sobre el fondo.
            RectTransform? line = null;
            int inGrid = 0;
            for (int i = AppsPerRow; i < phone.Apps.Count; i++)
            {
                if (inGrid % AppsPerRow == 0)
                {
                    line = AppRow(_body);
                }

                AddApp(line!, phone.Apps[i]);
                inGrid++;
            }

            if (line != null)
            {
                FillRow(line, inGrid);
            }

            int inDock = Math.Min(AppsPerRow, phone.Apps.Count);
            for (int i = 0; i < inDock; i++)
            {
                AddApp(_dock, phone.Apps[i]);
            }

            FillRow(_dock, inDock);
        }

        /// <summary>
        /// Abre una app como si la tocaras en el celular (D15-5b: al tocar un aviso que bajó). Con un
        /// chat de Mensajito, abre esa conversación.
        /// </summary>
        public void ShowApp(LifePresenter presenter, string appId, int target)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            if (appId == ChatAppId && (target >= 0 || target == LifePresenter.FamilyGroupId))
            {
                OpenWithEntrance(null, AppLogos.ForApp(ChatAppId), () => DrawConversation(target));
                return;
            }

            AppView? app = presenter.Phone().Apps.FirstOrDefault(a => a.AppId == appId);
            if (app == null)
            {
                DrawHome();
                return;
            }

            OpenWithEntrance(null, AppLogos.ForApp(app.AppId, app.Brand), OpenAction(app));
        }

        /// <summary>Para las capturas: Mensajito abierto con su entrada quieta encima (idea 3 de los logos).</summary>
        public void ShowAppEntrance(LifePresenter presenter)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            EndEntrance();
            DrawChats();
            string? logoId = AppLogos.ForApp(ChatAppId);
            if (logoId != null)
            {
                Entrance(logoId, out _);
            }
        }

        /// <summary>Para las capturas: el celular ordenándose, con la primera app elegida (idea 10 de los logos).</summary>
        public void ShowArranging(LifePresenter presenter)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            _arranging = true;
            _picked = presenter.Phone().Apps.FirstOrDefault()?.AppId;
            DrawHome();
        }

        /// <summary>
        /// La app que quedó esperando los permisos: al responder la carta se abre sola. Antes el celular se cerraba y
        /// no volvía, y parecía que la app se había caído (Isaias, 26-12-2026).
        /// </summary>
        public string? WaitingApp { get; set; }

        /// <summary>Lo que hace tocar una app: abrirla en su primera pantalla.</summary>
        private Action OpenAction(AppView app)
        {
            Action go = FirstScreen(app);
            // Abrirla le quita el timbre "Nueva" (idea 7 de los logos).
            return () =>
            {
                _presenter?.OpenedApp(app.AppId);
                // La primera vez, la app pide permisos (Vitrina parte 3, idea 5): la carta al centro la abre la vida.
                if (_presenter != null && _presenter.AskAppPermissions(app.AppId))
                {
                    WaitingApp = app.AppId;
                    Close();
                    CallChanged?.Invoke();
                    return;
                }

                go();
            };
        }

        private Action FirstScreen(AppView app)
        {
            JobPortalView? portal = _presenter?.JobPortal();
            return app.IsMail ? (Action)DrawInbox
                : app.AppId == ChatAppId ? (Action)DrawChats
                : app.IsBank ? (Action)DrawBankApp
                : app.AppId == portal?.AppId ? (Action)OpenJobPortal
                : app.AppId == _presenter?.HomeMarket()?.AppId ? () => DrawHomeMarket(null)
                : app.AppId == InstanteScreen.AppId ? () => DrawInstante(InstanteScreen.Page.Home)
                : app.AppId == MistakesLife.Core.Economy.JobCallRules.AppId ? (Action)DrawCallLog
                : app.AppId == FlechazoScreen.AppId ? () => DrawFlechazo(FlechazoScreen.Page.Discover, -1)
                : app.AppId == MercadoScreen.AppId ? () => DrawMercado(MercadoScreen.Page.Today, string.Empty)
                : app.AppId == MiTuboScreen.AppId ? () => DrawMiTubo(MiTuboScreen.Page.Home, string.Empty)
                : app.AppId == VitrinaScreen.AppId ? () => DrawVitrina(VitrinaScreen.Page.ForYou, string.Empty)
                : () => DrawEmptyApp(app);
        }

        private void AddApp(RectTransform row, AppView app)
        {
            Action open = _arranging ? () => Pick(app.AppId) : OpenAction(app);
            bool lifted = _arranging && _picked == app.AppId;
            // El timbre de la app: ATRASADA si debes una cuota; si no, Nueva si llegó y no la abres (idea 7).
            string? stamp = app.Late ? _presenter!.Text("ui.celular.atrasada") : null;
            string? fresh = !app.Late && app.IsNew ? _presenter!.Text("ui.celular.nueva") : null;
            // Una app nueva se descarga una vez a la vista: el anillo se llena sobre su ícono.
            bool download = app.IsNew && _downloaded.Add(app.AppId);
            string? logoId = AppLogos.ForApp(app.AppId, app.Brand);
            if (logoId != null)
            {
                Icon(row, app.AppId, app.Name, app.Unread, open, logoId: logoId, late: stamp, fresh: fresh,
                    opening: _arranging ? null : (icon, go) => OpenWithEntrance(icon, logoId, go), lifted: lifted, download: download);
                return;
            }

            JobPortalView? portal = _presenter?.JobPortal();
            if (portal != null && app.AppId == portal.AppId)
            {
                // El ícono del portal lleva el color de su marca en el país (naranjo Vacante, celeste Laburo).
                AppBrand brand = Theme.JobPortalBrand(portal.Brand);
                Icon(row, app.AppId, app.Name, app.Unread, open, brand.Header, brand.HeaderInk, late: stamp, fresh: fresh, lifted: lifted, download: download);
                return;
            }

            HomeMarketView? homeMarket = _presenter?.HomeMarket();
            if (homeMarket != null && app.AppId == homeMarket.AppId)
            {
                // El ícono de la app de casas lleva el color de su marca en el país (terracota Mi Techo, celeste Mudate).
                AppBrand home = Theme.HomeMarketBrand(homeMarket.Brand);
                Icon(row, app.AppId, app.Name, app.Unread, open, home.Accent, home.AccentInk, late: stamp, fresh: fresh, lifted: lifted, download: download);
                return;
            }

            if (app.AppId == MistakesLife.Core.Economy.JobCallRules.AppId)
            {
                // Llamadas: el verde de Contestar, con la letra oscura (o blanca en modo claro) para que se lea.
                Icon(row, app.AppId, app.Name, app.Unread, open, Theme.CallAnswer, Theme.CallAnswerInk, late: stamp, fresh: fresh, lifted: lifted, download: download);
                return;
            }

            Icon(row, app.AppId, app.Name, app.Unread, open, late: stamp, fresh: fresh, lifted: lifted, download: download);
        }

        /// <summary>
        /// Ordenar tu celular (idea 10 de los logos, aprobada por Isaias el 07-12-2026): el botón
        /// Ordenar / Listo bajo la fecha y, mientras ordenas, qué hacer, en palabras. Se ordena tocando
        /// (una app y después la otra), sin arrastrar ni apurarse.
        /// </summary>
        /// <summary>La clave del ajuste "íconos en un color" en este teléfono.</summary>
        private const string OneColorKey = "celular.iconos_un_color";

        private static bool? _oneColor;

        /// <summary>
        /// Si las apps del celular se ven en un solo color (idea 8 de los logos). Es un gusto de quien juega,
        /// no de la vida: se guarda en el teléfono (fuera de la partida) y no cambia el logo dentro de cada app.
        /// </summary>
        public static bool OneColorIcons
        {
            get => _oneColor ??= PlayerPrefs.GetInt(OneColorKey, 0) == 1;
            set
            {
                _oneColor = value;
                if (Application.isPlaying)
                {
                    PlayerPrefs.SetInt(OneColorKey, value ? 1 : 0);
                    PlayerPrefs.Save();
                }
            }
        }

        private void ArrangeBar(PhoneView phone)
        {
            LifePresenter presenter = _presenter!;
            RectTransform bar = UiFactory.Child(_body, "Ordenar tu celular");
            VerticalLayoutGroup column = bar.gameObject.AddComponent<VerticalLayoutGroup>();
            column.spacing = 12;
            column.childAlignment = TextAnchor.UpperCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = false;
            column.childForceExpandHeight = false;
            Button toggle = UiFactory.MakeButton(bar, presenter.Text(_arranging ? "ui.celular.ordenar_listo" : "ui.celular.ordenar"),
                Theme.PhoneDock, Theme.Ink, () =>
                {
                    _arranging = !_arranging;
                    _picked = null;
                    DrawHome();
                }, TextSize.Note, 0, 12);
            LayoutElement toggleSize = toggle.GetComponent<LayoutElement>();
            toggleSize.minWidth = toggleSize.preferredWidth = 240;
            if (_arranging)
            {
                // Íconos en un color (idea 8 de los logos): se elige aquí, como en los celulares de verdad,
                // y queda guardado en este teléfono para todas las vidas.
                Button tint = UiFactory.MakeButton(bar, presenter.Text(OneColorIcons ? "ui.celular.iconos_color" : "ui.celular.iconos_un_color"),
                    Theme.PhoneDock, Theme.Ink, () =>
                    {
                        OneColorIcons = !OneColorIcons;
                        DrawHome();
                    }, TextSize.Note, 0, 12);
                LayoutElement tintSize = tint.GetComponent<LayoutElement>();
                tintSize.minWidth = tintSize.preferredWidth = 420;
                AppView? picked = _picked == null ? null : phone.Apps.FirstOrDefault(a => a.AppId == _picked);
                TextMeshProUGUI help = UiFactory.Label(bar, picked != null ? presenter.Text("ui.celular.ordenar_elegida", picked.Name)
                    : presenter.Text("ui.celular.ordenar_ayuda"), TextSize.Note, Theme.Ink);
                help.alignment = TextAlignmentOptions.Center;
            }
        }

        /// <summary>Al ordenar: la primera app que tocas se levanta; la segunda cambia de lugar con ella.</summary>
        private void Pick(string appId)
        {
            if (_picked == null || _picked == appId)
            {
                _picked = _picked == appId ? null : appId;
            }
            else
            {
                _presenter!.SwapApps(_picked, appId);
                _picked = null;
                Sounds.Play(Sound.PencilTap);
            }

            DrawHome();
        }

        /// <summary>Una app que todavía no tiene nada adentro: su ícono grande, su nombre y el aviso.</summary>
        private void DrawEmptyApp(AppView app)
        {
            string? logoId = AppLogos.ForApp(app.AppId, app.Brand);
            Prepare(home: false, title: logoId != null ? string.Empty : app.Name, back: DrawHome, logoId: logoId);
            _appBarImage.color = Theme.PhoneWallpaper;
            _appTitle.color = Theme.Ink;
            Space(_body, 120f);
            RectTransform holder = UiFactory.Child(_body, "Icono grande");
            HorizontalLayoutGroup center = holder.gameObject.AddComponent<HorizontalLayoutGroup>();
            center.childAlignment = TextAnchor.MiddleCenter;
            center.childControlWidth = false;
            center.childControlHeight = false;
            holder.gameObject.AddComponent<LayoutElement>().preferredHeight = 220;
            RectTransform icon = UiFactory.Child(holder, "Icono");
            icon.sizeDelta = new Vector2(220f, 220f);
            UiFactory.RoundedImage(icon.gameObject, logoId != null ? Theme.AppLogoTile(logoId) : Theme.App(app.AppId)).pixelsPerUnitMultiplier = 0.55f;
            if (logoId != null)
            {
                Symbol(icon, logoId, 220f);
            }
            else
            {
                Letter(icon, app.Name, 110);
            }

            Space(_body, 20f);
            TextMeshProUGUI name = UiFactory.Label(_body, app.Name, TextSize.Subtitle, Theme.Ink, FontStyles.Bold, Face.Title);
            name.alignment = TextAlignmentOptions.Center;
            TextMeshProUGUI empty = UiFactory.Label(_body, _presenter!.Text("ui.celular.app_vacia"), TextSize.Body, Theme.MutedInk);
            empty.alignment = TextAlignmentOptions.Center;
        }

        /// <summary>
        /// La app de casas (D7b-1a): Mi Techo en Chile. Arriba las comunas para elegir (la elegida en
        /// su color y en negrita), lo que tienes para el pie y los avisos de venta del mes: la foto 3D
        /// de la vivienda, qué es, el precio en UF y lo que pagarías al mes, y en palabras si cumples
        /// lo que piden los bancos (✓ o ✗, nunca solo el color).
        /// </summary>
        private void DrawHomeMarket(string? communeId)
        {
            LifePresenter presenter = _presenter!;
            HomeMarketView? market = presenter.HomeMarket(communeId);
            if (market == null)
            {
                DrawHome();
                return;
            }

            Prepare(home: false, title: market.Name, back: DrawHome);
            HomeMarketTheme();
            UiFactory.Label(_body, presenter.Text("ui.mitecho.en_venta") + " · " + market.CommuneName, TextSize.Title, Theme.Ink, FontStyles.Bold, Face.Title);
            Space(_body, 8f);
            RectTransform? row = null;
            for (int i = 0; i < market.Communes.Count; i++)
            {
                if (i % 2 == 0)
                {
                    row = AppRow(_body);
                }

                HomeMarketCommuneView commune = market.Communes[i];
                Button chip = UiFactory.MakeButton(row!, commune.Name, commune.Chosen ? _homeBrand.Accent : _homeBrand.Card,
                    commune.Chosen ? _homeBrand.AccentInk : Theme.Ink, () => DrawHomeMarket(commune.Id));
                chip.GetComponentInChildren<TextMeshProUGUI>().fontStyle = commune.Chosen ? FontStyles.Bold : FontStyles.Normal;
            }

            if (row != null && market.Communes.Count % 2 == 1)
            {
                // Un hueco al lado de la última, para que mida lo mismo que las demás.
                UiFactory.Child(row, "Hueco");
            }

            Space(_body, 12f);
            if (market.Visit != null)
            {
                // La casa que estás viendo va primero (D7b-1b): en qué va y qué puedes hacer.
                HomeVisitCard(market.Visit, market.CommuneId);
                Space(_body, 12f);
            }

            UiFactory.Label(_body, market.SavingsLabel, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            if (market.Listings.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.mitecho.ninguno"), TextSize.Body, Theme.MutedInk);
            }

            _photos ??= new HousingPhotos(_parent);
            foreach (HomeSaleRowView listing in market.Listings)
            {
                Pieces.PhotoCard(_body, _photos.Get(listing.TypeId, listing.FormId, listing.ClassId), listing.Title, listing.PriceLabel,
                    listing.PaymentLabel, RowTone.Normal, () => DrawHomeSale(listing.Id, market.CommuneId));
                UiFactory.Label(_body, listing.FitLabel, TextSize.Note, listing.MeetsAll ? Theme.Good : Theme.Bad, FontStyles.Normal, Face.Mono);
            }

            Space(_body, 12f);
            UiFactory.Label(_body, market.Note, TextSize.Note, Theme.MutedInk);
        }

        /// <summary>
        /// Un aviso de venta abierto: la foto grande, qué es y dónde, el precio en UF y en pesos, las
        /// cuentas del crédito en filas y lo que piden los bancos uno por uno, con ✓ o ✗.
        /// </summary>
        private void DrawHomeSale(string listingId, string? communeId)
        {
            LifePresenter presenter = _presenter!;
            HomeMarketView? market = presenter.HomeMarket(communeId);
            HomeSaleDetailView? sale = presenter.HomeSale(listingId);
            if (market == null || sale == null)
            {
                DrawHomeMarket(communeId);
                return;
            }

            Prepare(home: false, title: market.Name, back: () => DrawHomeMarket(communeId));
            HomeMarketTheme();
            _photos ??= new HousingPhotos(_parent);
            Pieces.Photo(_body, _photos.Get(sale.TypeId, sale.FormId, sale.ClassId), false, Pieces.WidePhotoHeight);
            Space(_body, 12f);
            UiFactory.Label(_body, sale.Title, TextSize.Title, Theme.Ink, FontStyles.Bold, Face.Title);
            UiFactory.Label(_body, sale.Details, TextSize.Note, Theme.MutedInk);
            UiFactory.Label(_body, sale.PriceLabel, TextSize.BigTitle, Theme.Ink, FontStyles.Bold, Face.Mono);
            UiFactory.Label(_body, sale.PesosLabel, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            if (!string.IsNullOrEmpty(sale.FeesLabel))
            {
                UiFactory.Label(_body, sale.FeesLabel, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            }

            Space(_body, 16f);
            RectTransform sums = UiFactory.Column(_body, "Cuentas", 24, 10, _homeBrand.Card);
            foreach (HomeSaleLineView line in sale.Lines)
            {
                UiFactory.Label(sums, line.Label, TextSize.Note, Theme.MutedInk);
                UiFactory.Label(sums, line.Value, TextSize.Body, Theme.Ink, FontStyles.Bold, Face.Mono);
            }

            Space(_body, 16f);
            foreach (RequirementView requirement in sale.Requirements)
            {
                UiFactory.Label(_body, (requirement.Met ? "✓ " : "✗ ") + requirement.Label, TextSize.Body, requirement.Met ? Theme.Good : Theme.Bad);
            }

            Space(_body, 12f);
            UiFactory.Label(_body, sale.Note, TextSize.Note, Theme.MutedInk);
            Space(_body, 16f);
            if (sale.Visit != null)
            {
                HomeVisitCard(sale.Visit, communeId);
            }
            else if (sale.CanSchedule)
            {
                // Ir a verla gasta una tarde libre: lo dice el botón mismo.
                UiFactory.MakeButton(_body, sale.ScheduleLabel, _homeBrand.Accent, _homeBrand.AccentInk, () =>
                {
                    presenter.ScheduleHomeVisit(sale.Id);
                    Changed?.Invoke();
                    DrawHomeSale(listingId, communeId);
                });
            }
            else
            {
                UiFactory.Label(_body, sale.ScheduleLabel, TextSize.Body, Theme.MutedInk);
            }
        }

        /// <summary>
        /// La casa que estás viendo (D7b-1b): su título, el precio, en qué va dicho en palabras y,
        /// si ya la viste, los botones para quedártela, ofrecer menos o seguir buscando.
        /// </summary>
        private void HomeVisitCard(HomeVisitView visit, string? communeId)
        {
            LifePresenter presenter = _presenter!;
            RectTransform card = UiFactory.Column(_body, "Tu casa", 24, 10, _homeBrand.Card);
            UiFactory.Label(card, presenter.Text("ui.mitecho.tu_casa"), TextSize.Note, _homeBrand.Accent, FontStyles.Bold, Face.Mono);
            UiFactory.Label(card, visit.Title, TextSize.Body, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(card, visit.PriceLabel, TextSize.Title, Theme.Ink, FontStyles.Bold, Face.Mono);
            UiFactory.Label(card, visit.StatusLabel, TextSize.Body, Theme.Ink);
            if (visit.CanPay)
            {
                UiFactory.MakeButton(card, presenter.Text("ui.mitecho.como_pagas"), _homeBrand.Accent, _homeBrand.AccentInk,
                    () => DrawHomePay(null, null, communeId));
            }

            if (visit.CanChoose)
            {
                UiFactory.MakeButton(card, presenter.Text("ui.mitecho.quedarmela"), _homeBrand.Accent, _homeBrand.AccentInk, () =>
                {
                    presenter.ChooseHome();
                    Changed?.Invoke();
                    DrawHomeMarket(communeId);
                });
            }

            if (visit.CanOffer)
            {
                UiFactory.MakeButton(card, visit.OfferLabel, _homeBrand.Screen, Theme.Ink, () =>
                {
                    presenter.OfferForHome();
                    Changed?.Invoke();
                    DrawHomeMarket(communeId);
                });
            }

            if (visit.HasPaperwork)
            {
                // Ya firmaste o vas a firmar la promesa: los papeles se siguen en "Mis trámites".
                UiFactory.MakeButton(card, presenter.Text("ui.tramites.ver"), _homeBrand.Accent, _homeBrand.AccentInk,
                    () => DrawHomeProcedures(communeId));
                return;
            }

            UiFactory.MakeButton(card, presenter.Text("ui.mitecho.seguir_buscando"), _homeBrand.Screen, Theme.MutedInk, () =>
            {
                presenter.KeepLookingForHome();
                Changed?.Invoke();
                DrawHomeMarket(communeId);
            });
        }

        /// <summary>
        /// "Mis trámites" (D7b-2): la línea de tiempo de los papeles de tu casa, como el seguimiento de
        /// un pedido. Arriba cuántos pasos llevas con su barra, cada paso con su símbolo (✓ ◷ ○ !) además
        /// del color, los plazos que corren y, al final, el botón para echarse atrás con lo que pierdes.
        /// </summary>
        private void DrawHomeProcedures(string? communeId)
        {
            LifePresenter presenter = _presenter!;
            HomePaperworkView? papers = presenter.HomeProcedures();
            if (papers == null)
            {
                DrawHomeMarket(communeId);
                return;
            }

            Prepare(home: false, title: presenter.Text("ui.tramites.titulo"), back: () => DrawHomeMarket(communeId));
            HomeMarketTheme();
            RectTransform head = UiFactory.Column(_body, "Tu casa", 24, 10, _homeBrand.Card);
            UiFactory.Label(head, papers.Title, TextSize.Body, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(head, papers.PriceLabel, TextSize.Title, Theme.Ink, FontStyles.Bold, Face.Mono);
            UiFactory.Label(head, papers.ProgressLabel, TextSize.Note, _homeBrand.Accent, FontStyles.Bold, Face.Mono);
            Pieces.Meter(head, (float)papers.Progress, RowTone.Good);

            foreach (PaperworkStepView step in papers.Steps)
            {
                bool decide = step.State == PaperworkStepView.Decide;
                bool done = step.State == PaperworkStepView.Done;
                RectTransform row = UiFactory.Column(_body, "Paso", 20, 4, decide ? _homeBrand.Card : _homeBrand.Screen);
                bool waiting = step.State == PaperworkStepView.Waiting;
                // El símbolo dice el estado; el color solo acompaña (verde hecho, rojo te toca decidir).
                Color symbol = decide ? Theme.Bad : done ? Theme.Good : waiting ? Theme.FadedInk : _homeBrand.Accent;
                UiFactory.Label(row, step.Symbol, TextSize.Title, symbol, FontStyles.Bold, Face.Mono);
                UiFactory.Label(row, step.Title, TextSize.Body, waiting ? Theme.MutedInk : Theme.Ink, FontStyles.Bold);
                UiFactory.Label(row, step.Detail, TextSize.Note, Theme.MutedInk);
            }

            // La plata para la firma (D7b-2a-2): cada gasto por su nombre y la barra de lo que ya tienes.
            if (papers.MoneyLines.Count > 0)
            {
                Space(_body, 16f);
                UiFactory.Label(_body, presenter.Text("ui.tramites.plata"), TextSize.Note, _homeBrand.Accent, FontStyles.Bold, Face.Mono);
                RectTransform money = UiFactory.Column(_body, "Plata", 24, 8, _homeBrand.Card);
                foreach (HomeSaleLineView line in papers.MoneyLines)
                {
                    UiFactory.Label(money, line.Label, TextSize.Note, Theme.MutedInk);
                    UiFactory.Label(money, line.Value, TextSize.Body, Theme.Ink, FontStyles.Bold, Face.Mono);
                }

                UiFactory.Label(money, papers.MoneyTotal, TextSize.Body, Theme.Ink, FontStyles.Bold, Face.Mono);
                UiFactory.Label(money, papers.MoneyHave, TextSize.Note, Theme.MutedInk);
                Pieces.Meter(money, (float)papers.MoneyProgress, papers.MoneyShort ? RowTone.Bad : RowTone.Good);
                UiFactory.Label(money, (papers.MoneyShort ? "✗  " : "✓  ") + papers.MoneyGap, TextSize.Body, papers.MoneyShort ? Theme.Bad : Theme.Good, FontStyles.Bold);
            }

            // Lo que vas a firmar, para leerlo antes (idea 2 del tablero).
            if (papers.Reading.Count > 0)
            {
                Space(_body, 16f);
                UiFactory.Label(_body, presenter.Text("ui.tramites.firma.lees"), TextSize.Note, _homeBrand.Accent, FontStyles.Bold, Face.Mono);
                RectTransform reading = UiFactory.Column(_body, "Escritura", 24, 8, _homeBrand.Card);
                foreach (string part in papers.Reading)
                {
                    UiFactory.Label(reading, "•  " + part, TextSize.Body, Theme.Ink);
                }
            }

            // Tus papeles (idea 7): la promesa, la escritura y la inscripción, guardadas como tarjetas.
            if (papers.Papers.Count > 0)
            {
                Space(_body, 16f);
                UiFactory.Label(_body, presenter.Text("ui.tramites.papeles"), TextSize.Note, _homeBrand.Accent, FontStyles.Bold, Face.Mono);
                foreach (HomeSaleLineView paper in papers.Papers)
                {
                    RectTransform card = UiFactory.Column(_body, "Papel", 20, 4, _homeBrand.Card);
                    UiFactory.Label(card, paper.Label, TextSize.Body, Theme.Ink, FontStyles.Bold);
                    UiFactory.Label(card, paper.Value, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
                }
            }

            // El dividendo de cada mes (D7b-2a-3): sale solo desde la firma.
            if (papers.Dividend.Length > 0)
            {
                Space(_body, 16f);
                UiFactory.Label(_body, presenter.Text("ui.tramites.dividendo"), TextSize.Note, _homeBrand.Accent, FontStyles.Bold, Face.Mono);
                RectTransform dividend = UiFactory.Column(_body, "Dividendo", 20, 4, _homeBrand.Card);
                UiFactory.Label(dividend, papers.Dividend, TextSize.Body, Theme.Ink);
            }

            // Tu arriendo (D7b-2a-3): el aviso que pide el contrato y el botón para avisarle al arrendador.
            if (papers.Lease.Count > 0)
            {
                Space(_body, 16f);
                UiFactory.Label(_body, presenter.Text("ui.tramites.arriendo"), TextSize.Note, _homeBrand.Accent, FontStyles.Bold, Face.Mono);
                RectTransform lease = UiFactory.Column(_body, "Arriendo", 20, 6, _homeBrand.Card);
                foreach (string line in papers.Lease)
                {
                    UiFactory.Label(lease, "•  " + line, TextSize.Body, Theme.Ink);
                }

                if (papers.NoticeLabel.Length > 0)
                {
                    UiFactory.MakeButton(lease, papers.NoticeLabel, _homeBrand.Accent, _homeBrand.AccentInk, () =>
                    {
                        presenter.GiveLeaseNotice();
                        Changed?.Invoke();
                        DrawHomeProcedures(communeId);
                    });
                }
            }

            if (papers.Deadlines.Count > 0)
            {
                Space(_body, 16f);
                UiFactory.Label(_body, presenter.Text("ui.tramites.plazos"), TextSize.Note, _homeBrand.Accent, FontStyles.Bold, Face.Mono);
                foreach (string deadline in papers.Deadlines)
                {
                    UiFactory.Label(_body, "◷  " + deadline, TextSize.Body, Theme.Ink);
                }
            }

            UiFactory.Label(_body, papers.Note, TextSize.Note, Theme.MutedInk);
            if (papers.DesistLabel.Length > 0)
            {
                UiFactory.MakeButton(_body, papers.DesistLabel, _homeBrand.Screen, Theme.Bad, () =>
                {
                    presenter.DesistHome();
                    Changed?.Invoke();
                    DrawHomeMarket(communeId);
                });
            }
        }

        /// <summary>
        /// "¿Cómo la pagas?" (D7b-1c): al contado si te alcanza, o con crédito: el pie y los años en
        /// botones (el elegido en su color y en negrita), lo que piden los bancos con ✓ o ✗, y cada
        /// banco con su tasa, el dividendo y lo que contestó, dicho en palabras.
        /// </summary>
        private void DrawHomePay(double? downShare, int? years, string? communeId)
        {
            LifePresenter presenter = _presenter!;
            HomeMarketView? market = presenter.HomeMarket(communeId);
            HomePayView? pay = presenter.HomePay(downShare, years);
            if (market == null || pay == null)
            {
                DrawHomeMarket(communeId);
                return;
            }

            Prepare(home: false, title: market.Name, back: () => DrawHomeMarket(communeId));
            HomeMarketTheme();
            UiFactory.Label(_body, presenter.Text("ui.mitecho.como_pagas"), TextSize.Title, Theme.Ink, FontStyles.Bold, Face.Title);
            UiFactory.Label(_body, pay.Title, TextSize.Body, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(_body, pay.PriceLabel, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            Space(_body, 12f);

            RectTransform cash = UiFactory.Column(_body, "Contado", 24, 10, _homeBrand.Card);
            UiFactory.Label(cash, pay.CashLabel, TextSize.Body, Theme.Ink);
            if (pay.CanPayCash)
            {
                UiFactory.MakeButton(cash, presenter.Text("ui.mitecho.pagar.contado_boton"), _homeBrand.Accent, _homeBrand.AccentInk, () =>
                {
                    presenter.PayHomeCash();
                    Changed?.Invoke();
                    DrawHomeMarket(communeId);
                });
            }

            Space(_body, 12f);
            if (pay.Banks.Count == 0)
            {
                // Un país sin bancos que den crédito para casas todavía (Argentina hasta el crédito UVA, D7b-1d-3): solo al contado.
                return;
            }

            UiFactory.Label(_body, presenter.Text("ui.mitecho.pagar.credito"), TextSize.Title, Theme.Ink, FontStyles.Bold, Face.Title);
            HomePayChoices(presenter.Text("ui.mitecho.pagar.pie"), pay.DownOptions, pay.CanRequest, communeId);
            HomePayChoices(presenter.Text("ui.mitecho.pagar.plazo"), pay.YearOptions, pay.CanRequest, communeId);
            Space(_body, 8f);
            foreach (RequirementView requirement in pay.Requirements)
            {
                UiFactory.Label(_body, (requirement.Met ? "✓ " : "✗ ") + requirement.Label, TextSize.Body, requirement.Met ? Theme.Good : Theme.Bad);
            }

            if (pay.PartnerLabel.Length > 0)
            {
                // Pedir el crédito entre los dos: en qué va con tu pareja, lo que el banco revisa de ella o él y el botón.
                RectTransform together = UiFactory.Column(_body, "Pareja", 24, 8, _homeBrand.Card);
                UiFactory.Label(together, pay.PartnerLabel, TextSize.Body, pay.WithPartner ? Theme.Good : Theme.Ink);
                if (pay.PartnerNote.Length > 0)
                {
                    UiFactory.Label(together, pay.PartnerNote, TextSize.Note, Theme.MutedInk);
                }

                foreach (RequirementView check in pay.PartnerReview)
                {
                    UiFactory.Label(together, (check.Met ? "✓ " : "✗ ") + check.Label, TextSize.Note, check.Met ? Theme.Good : Theme.Bad);
                }

                if (pay.PartnerAction.Length > 0)
                {
                    string action = pay.PartnerAction;
                    UiFactory.MakeButton(together, pay.PartnerButton, _homeBrand.Accent, _homeBrand.AccentInk, () =>
                    {
                        presenter.MortgagePartnerAction(action);
                        Changed?.Invoke();
                        DrawHomePay(pay.DownShare, pay.Years, communeId);
                    });
                }

                Space(_body, 8f);
            }

            HomePayHelp(pay, communeId);
            Space(_body, 12f);
            UiFactory.Label(_body, presenter.Text("ui.mitecho.pagar.bancos"), TextSize.Note, _homeBrand.Accent, FontStyles.Bold, Face.Mono);
            foreach (HomeBankView bank in pay.Banks)
            {
                RectTransform card = UiFactory.Column(_body, "Banco", 24, 8, _homeBrand.Card);
                UiFactory.Label(card, bank.Name, TextSize.Body, Theme.Ink, FontStyles.Bold);
                UiFactory.Label(card, bank.RateLabel + " · " + bank.PaymentLabel, TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
                if (bank.RateNote.Length > 0)
                {
                    UiFactory.Label(card, bank.RateNote, TextSize.Note, Theme.MutedInk);
                }

                if (bank.LaterLabel.Length > 0)
                {
                    // La cuota que sube con la inflación (crédito UVA): hoy y en unos años, cada barra con su monto.
                    float now = Mathf.Clamp01(1f / Mathf.Max(1f, (float)bank.LaterRatio));
                    UiFactory.Label(card, bank.NowLabel, TextSize.Note, Theme.Ink, FontStyles.Normal, Face.Mono);
                    Pieces.Meter(card, now, RowTone.Normal);
                    UiFactory.Label(card, bank.LaterLabel, TextSize.Note, Theme.Ink, FontStyles.Normal, Face.Mono);
                    Pieces.Meter(card, 1f, RowTone.Normal);
                }

                Color ink = bank.State == "aprobado" ? Theme.Good : bank.State == "rechazado" ? Theme.Bad : Theme.Ink;
                UiFactory.Label(card, bank.StatusLabel, TextSize.Body, ink);
                if (bank.CanAccept)
                {
                    UiFactory.MakeButton(card, presenter.Text("ui.mitecho.pagar.seguir"), _homeBrand.Accent, _homeBrand.AccentInk, () =>
                    {
                        presenter.AcceptMortgage(bank.BankId);
                        Changed?.Invoke();
                        DrawHomeMarket(communeId);
                    });
                }

                Space(_body, 4f);
            }

            if (pay.CanRequest)
            {
                UiFactory.MakeButton(_body, pay.RequestLabel, _homeBrand.Accent, _homeBrand.AccentInk, () =>
                {
                    presenter.RequestMortgage(pay.DownShare, pay.Years);
                    Changed?.Invoke();
                    DrawHomePay(null, null, communeId);
                });
            }
            else
            {
                UiFactory.Label(_body, pay.RequestLabel, TextSize.Body, Theme.MutedInk);
            }

            Space(_body, 12f);
            UiFactory.Label(_body, pay.Note, TextSize.Note, Theme.MutedInk);
        }

        /// <summary>
        /// Si no te alcanza el pie (D7b-1c2): cuánto te falta y las salidas, cada una en su tarjeta:
        /// pedirle a tu mamá o tu papá (tú eliges cuánto; lo que te contestó va con ✓ o ✗) y la meta de ahorro.
        /// </summary>
        private void HomePayHelp(HomePayView pay, string? communeId)
        {
            LifePresenter presenter = _presenter!;
            if (pay.ShortLabel == null && pay.Family.Count == 0)
            {
                return;
            }

            Space(_body, 12f);
            if (pay.ShortLabel != null)
            {
                UiFactory.Label(_body, pay.ShortLabel, TextSize.Body, Theme.Ink, FontStyles.Bold);
            }

            if (pay.Family.Count > 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.mitecho.ayuda.titulo"), TextSize.Note, _homeBrand.Accent, FontStyles.Bold, Face.Mono);
                foreach (HomeHelpView person in pay.Family)
                {
                    RectTransform card = UiFactory.Column(_body, "Familia", 24, 8, _homeBrand.Card);
                    UiFactory.Label(card, person.Name, TextSize.Body, Theme.Ink, FontStyles.Bold);
                    Color ink = person.State == "ayudo" ? Theme.Good : person.State == "no_pudo" ? Theme.Bad : Theme.MutedInk;
                    UiFactory.Label(card, person.StatusLabel, TextSize.Body, ink);
                    foreach (HomeHelpAskView ask in person.Asks)
                    {
                        UiFactory.MakeButton(card, ask.Label, _homeBrand.Accent, _homeBrand.AccentInk, () =>
                        {
                            presenter.AskFamilyForDownPayment(person.PersonId, ask.Share, pay.DownShare, pay.Years);
                            Changed?.Invoke();
                            DrawHomePay(pay.DownShare, pay.Years, communeId);
                        });
                    }

                    Space(_body, 4f);
                }
            }

            if (pay.SaveLabel != null)
            {
                RectTransform card = UiFactory.Column(_body, "Ahorro", 24, 8, _homeBrand.Card);
                UiFactory.Label(card, presenter.Text("ui.mitecho.ahorro.titulo"), TextSize.Body, Theme.Ink, FontStyles.Bold);
                UiFactory.Label(card, pay.SaveLabel, TextSize.Body, Theme.MutedInk);
                if (pay.CanSave)
                {
                    UiFactory.MakeButton(card, presenter.Text("ui.mitecho.ahorro.abrir"), _homeBrand.Accent, _homeBrand.AccentInk, () =>
                    {
                        presenter.SaveForDownPayment(pay.DownShare, pay.Years);
                        Changed?.Invoke();
                        DrawHomePay(pay.DownShare, pay.Years, communeId);
                    });
                }
            }
        }

        /// <summary>Una fila de botones para elegir el pie o los años; mientras los bancos revisan, no se cambian.</summary>
        private void HomePayChoices(string title, IReadOnlyList<HomePayChoiceView> choices, bool open, string? communeId)
        {
            UiFactory.Label(_body, title, TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
            RectTransform row = AppRow(_body);
            foreach (HomePayChoiceView choice in choices)
            {
                Button chip = UiFactory.MakeButton(row, choice.Label, choice.Chosen ? _homeBrand.Accent : _homeBrand.Card,
                    choice.Chosen ? _homeBrand.AccentInk : Theme.Ink, () =>
                    {
                        if (open)
                        {
                            DrawHomePay(choice.DownShare, choice.Years, communeId);
                        }
                    });
                TextMeshProUGUI label = chip.GetComponentInChildren<TextMeshProUGUI>();
                label.fontStyle = choice.Chosen ? FontStyles.Bold : FontStyles.Normal;
                label.fontSize = TextSize.Note;
            }
        }

        /// <summary>Instante, la app de fotos: se dibuja en <see cref="InstanteScreen"/>, con sus colores del modo del juego.</summary>
        private void DrawInstante(InstanteScreen.Page page)
        {
            InstanteScreen.Draw(new InstanteScreen.Frame(
                _body,
                _presenter!,
                title =>
                {
                    Prepare(home: false, title: string.Empty, back: DrawHome, logoId: "instante");
                    _screenImage.color = Theme.InstanteBack;
                    _scrollImage.color = Theme.InstanteBack;
                    _appBarImage.color = Theme.InstanteBack;
                    _appTitle.color = Theme.InstanteInk;
                    _clock.color = Theme.InstanteInk;
                    _back.GetComponentInChildren<TextMeshProUGUI>().color = Theme.InstanteAccent;
                },
                DrawInstante,
                () => Changed?.Invoke(),
                DrawConversation,
                scene => (_instantPhotos ??= new YearPhotos(_parent)).Get(scene),
                id => (_peoplePhotos ??= new PeoplePhotos(_parent)).Of(_presenter!, id)), page);
        }

        /// <summary>Flechazo, la app de citas: se dibuja en <see cref="FlechazoScreen"/>, con sus colores del modo del juego.</summary>
        private void DrawFlechazo(FlechazoScreen.Page page, int matchIndex)
        {
            PeoplePhotos photos = _peoplePhotos ??= new PeoplePhotos(_parent);
            photos.Trim();
            FlechazoScreen.Draw(new FlechazoScreen.Frame(
                _body,
                _presenter!,
                title =>
                {
                    Prepare(home: false, title: string.Empty, back: DrawHome, logoId: "flechazo");
                    _screenImage.color = Theme.FlechazoBack;
                    _scrollImage.color = Theme.FlechazoBack;
                    _appBarImage.color = Theme.FlechazoBack;
                    _appTitle.color = Theme.FlechazoAccent;
                    TMP_FontAsset? brand = Fonts.Brand("flechazo", true);
                    if (brand != null)
                    {
                        _appTitle.font = brand;
                    }

                    _clock.color = Theme.FlechazoInk;
                    _back.GetComponentInChildren<TextMeshProUGUI>().color = Theme.FlechazoAccent;
                },
                DrawFlechazo,
                () => Changed?.Invoke(),
                DrawConversation,
                figure => photos.Of(figure)), page, matchIndex);
        }

        /// <summary>Mercado, la app de inversiones: se dibuja en <see cref="MercadoScreen"/>, con sus colores del modo del juego.</summary>
        private void DrawMercado(MercadoScreen.Page page, string instrumentId)
        {
            PeoplePhotos photos = _peoplePhotos ??= new PeoplePhotos(_parent);
            photos.Trim();
            MercadoScreen.Draw(new MercadoScreen.Frame(
                _body,
                _presenter!,
                title =>
                {
                    Prepare(home: false, title: string.Empty, back: DrawHome, logoId: "mercado");
                    _screenImage.color = Theme.MercadoBack;
                    _scrollImage.color = Theme.MercadoBack;
                    _appBarImage.color = Theme.MercadoBack;
                    _appTitle.color = Theme.MercadoAccent;
                    TMP_FontAsset? brand = Fonts.Brand("mercado", true);
                    if (brand != null)
                    {
                        // La letra de la marca ya es gruesa: con negrita encima TextMeshPro la cambia por la del juego.
                        _appTitle.font = brand;
                        _appTitle.fontStyle = FontStyles.Normal;
                    }

                    _clock.color = Theme.MercadoInk;
                    _back.GetComponentInChildren<TextMeshProUGUI>().color = Theme.MercadoAccent;
                },
                DrawMercado,
                () => Changed?.Invoke(),
                figure => photos.Of(figure)), page, instrumentId);
        }

        /// <summary>MiTubo, la app de videos: se dibuja en <see cref="MiTuboScreen"/>, con sus colores del modo del juego.</summary>
        private void DrawMiTubo(MiTuboScreen.Page page, string videoKey)
        {
            PeoplePhotos photos = _peoplePhotos ??= new PeoplePhotos(_parent);
            photos.Trim();
            // Las personas de las miniaturas, sin fondo y más grandes: van encima de su pieza en 3D.
            PeoplePhotos cutouts = _cutouts ??= new PeoplePhotos(_parent, Color.clear, MiTuboScreen.CutoutWidth, MiTuboScreen.CutoutHeight);
            cutouts.Trim();
            MiTuboScreen.Draw(new MiTuboScreen.Frame(
                _body,
                _appTools,
                _appNav,
                _presenter!,
                (title, back) =>
                {
                    Prepare(home: false, title: title, back: back ? (Action)(() => DrawMiTubo(page == MiTuboScreen.Page.MyVideo || page == MiTuboScreen.Page.Live ? MiTuboScreen.Page.Profile : MiTuboScreen.Page.Home, string.Empty)) : DrawHome, logoId: "mitubo");
                    _screenImage.color = Theme.MiTuboBack;
                    _scrollImage.color = Theme.MiTuboBack;
                    _appBarImage.color = Theme.MiTuboTop;
                    _appTitle.color = Theme.MiTuboInk;
                    _clock.color = Theme.MiTuboInk;
                    _back.GetComponentInChildren<TextMeshProUGUI>().color = Theme.MiTuboAccent;
                },
                DrawMiTubo,
                () => Changed?.Invoke(),
                figure => photos.Of(figure),
                figure => cutouts.Of(figure)), page, videoKey);
        }

        /// <summary>Vitrina, la tienda de apps: se dibuja en <see cref="VitrinaScreen"/>, con sus colores del modo del juego.</summary>
        private void DrawVitrina(VitrinaScreen.Page page, string appId)
        {
            PeoplePhotos photos = _peoplePhotos ??= new PeoplePhotos(_parent);
            photos.Trim();
            VitrinaScreen.Draw(new VitrinaScreen.Frame(
                _body,
                _presenter!,
                (title, back) =>
                {
                    Prepare(home: false, title: title, back: back ? (Action)(() => DrawVitrina(VitrinaScreen.Page.ForYou, string.Empty)) : DrawHome, logoId: VitrinaScreen.LogoId);
                    _screenImage.color = Theme.VitrinaBack;
                    _scrollImage.color = Theme.VitrinaBack;
                    _appBarImage.color = Theme.VitrinaTop;
                    _appTitle.color = Theme.VitrinaInk;
                    _clock.color = Theme.VitrinaInk;
                    _back.GetComponentInChildren<TextMeshProUGUI>().color = Theme.VitrinaAccent;
                },
                DrawVitrina,
                () =>
                {
                    // La app bajada se descarga a la vista en el celular (el anillo de la idea 7).
                    Changed?.Invoke();
                    DrawHome();
                },
                appId =>
                {
                    // Sin la edad: la carta al centro la abre la vida, con el celular cerrado.
                    if (_presenter!.AskToLieForApp(appId))
                    {
                        Close();
                        CallChanged?.Invoke();
                    }
                },
                appId =>
                {
                    // Con control parental: la carta para pedir permiso la abre la vida, con el celular cerrado.
                    if (_presenter!.AskParentForApp(appId))
                    {
                        Close();
                        CallChanged?.Invoke();
                    }
                },
                appId =>
                {
                    // La app falsa no se instala: se abre al tiro y la carta al centro te pide tu clave.
                    if (_presenter!.DownloadFakeApp(appId))
                    {
                        Close();
                        CallChanged?.Invoke();
                    }
                },
                figure => photos.Of(figure)), page, appId);
        }

        /// <summary>Abre Vitrina en una de sus páginas (para las capturas).</summary>
        public void ShowVitrina(LifePresenter presenter, VitrinaScreen.Page page, string appId)
        {
            _presenter = presenter;
            Ensure();
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            DrawVitrina(page, appId);
        }

        /// <summary>
        /// Los colores de la app de casas del país: Mi Techo oscuro cálido con su terracota de techo,
        /// Mudate celeste porteño sobre tinta.
        /// </summary>
        private void HomeMarketTheme()
        {
            _homeBrand = Theme.HomeMarketBrand(_presenter?.HomeMarket()?.Brand ?? Theme.MiTecho.Id);
            _screenImage.color = _homeBrand.Screen;
            _scrollImage.color = _homeBrand.Screen;
            _appBarImage.color = _homeBrand.Screen;
            _appTitle.color = Theme.Ink;
            _clock.color = Theme.Ink;
        }

        /// <summary>
        /// La app de tu banco (D6-1d): blanca como las apps de banco, con el logo, el saldo y los
        /// avisos de cada plata que te llegó (los nuevos en negrita y con su punto azul). Abajo,
        /// el botón para ver la cuenta y la cartola. Al abrirla, los avisos quedan vistos.
        /// </summary>
        private void DrawBankApp()
        {
            LifePresenter presenter = _presenter!;
            BankAppView? bank = presenter.BankApp();
            if (bank == null)
            {
                DrawHome();
                return;
            }

            Prepare(home: false, title: presenter.Text("ui.banco.tu_cuenta"), back: DrawHome, logoId: bank.BankId);
            MailTheme();

            RectTransform head = UiFactory.Child(_body, "Banco");
            HorizontalLayoutGroup headRow = head.gameObject.AddComponent<HorizontalLayoutGroup>();
            headRow.spacing = 22;
            headRow.childAlignment = TextAnchor.MiddleLeft;
            headRow.childControlWidth = true;
            headRow.childControlHeight = true;
            headRow.childForceExpandWidth = false;
            headRow.childForceExpandHeight = false;
            BankLogo(head, bank, 110, TextSize.Subtitle);
            RectTransform money = UiFactory.Column(head, "Saldo", 0, 2);
            money.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(money, presenter.Text("ui.banco.saldo").ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold, Face.Mono);
            TextMeshProUGUI balance = UiFactory.Label(money, bank.BalanceLabel, TextSize.BigTitle, Theme.PaperInk, FontStyles.Bold, Face.Mono);
            NoWrap(balance);

            Space(_body, 8f);
            UiFactory.MakeButton(_body, presenter.Text("ui.banco.app_ver_cuenta"), Theme.MailBlue, Color.white, () =>
            {
                Close();
                OpenBank?.Invoke(presenter);
            });
            Space(_body, 8f);

            TextMeshProUGUI title = UiFactory.Label(_body, presenter.Text("ui.banco.avisos"), TextSize.BigTitle, Theme.PaperInk, FontStyles.Bold, Face.Title);
            NoWrap(title);
            if (bank.Notices.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.banco.sin_avisos"), TextSize.Body, Theme.PaperMutedInk);
            }

            foreach (BankNoticeView notice in bank.Notices)
            {
                BankNoticeRow(bank, notice);
            }

            // Lo que se ve ya quedó visto: el globo rojo se apaga.
            if (bank.Notices.Count > 0 && bank.Notices[0].IsNew)
            {
                presenter.ReadBankNotices();
                Changed?.Invoke();
            }
        }

        /// <summary>El logo de tu banco (07-12-2026); si todavía no tiene, sus iniciales en el color de su tipo.</summary>
        private static void BankLogo(RectTransform parent, BankAppView bank, int size, int initialsSize)
        {
            if (AppLogos.Has(bank.BankId))
            {
                Pieces.AppLogo(parent, bank.BankId, size);
                return;
            }

            RectTransform logo = UiFactory.Child(parent, "Logo");
            UiFactory.RoundedImage(logo.gameObject, Theme.BankKind(bank.Kind));
            LayoutElement logoSize = logo.gameObject.AddComponent<LayoutElement>();
            logoSize.minWidth = logoSize.preferredWidth = size;
            logoSize.minHeight = logoSize.preferredHeight = size;
            TextMeshProUGUI initials = UiFactory.Label(logo, bank.Initials, initialsSize, Color.white, FontStyles.Bold);
            initials.alignment = TextAlignmentOptions.Center;
            UiFactory.Stretch(initials.rectTransform);
        }

        /// <summary>Un aviso del banco: el logo chico, lo que te llegó y cuándo; los nuevos con su punto azul.</summary>
        private void BankNoticeRow(BankAppView bank, BankNoticeView notice)
        {
            RectTransform row = UiFactory.Child(_body, "Aviso");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 16, 22);
            layout.spacing = 22;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            BankLogo(row, bank, 72, TextSize.Note);

            RectTransform text = UiFactory.Column(row, "Texto del aviso", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            FontStyles weight = notice.IsNew ? FontStyles.Bold : FontStyles.Normal;
            UiFactory.Label(text, notice.Text, TextSize.Body, Theme.PaperInk, weight);
            UiFactory.Label(text, notice.DateLabel, TextSize.Note, notice.IsNew ? Theme.MailBlue : Theme.PaperMutedInk, weight);

            if (notice.IsNew)
            {
                RectTransform dot = UiFactory.Child(row, "Nuevo");
                LayoutElement dotSize = dot.gameObject.AddComponent<LayoutElement>();
                dotSize.minWidth = dotSize.preferredWidth = 24;
                dotSize.minHeight = dotSize.preferredHeight = 24;
                Circle(dot.gameObject, Theme.MailBlue, 24f);
            }

            Divider(_body);
        }

        /// <summary>
        /// La bandeja, como una app de correo: "Recibidos", cuántos sin leer, y cada correo en una
        /// fila con la inicial de quien manda, el asunto, la vista previa y hace cuánto llegó.
        /// </summary>
        private void DrawInbox()
        {
            LifePresenter presenter = _presenter!;
            PhoneView phone = presenter.Phone();
            Prepare(home: false, title: string.Empty, back: phone.HasPhone ? DrawHome : (Action?)null, logoId: "correo");
            MailTheme();

            TextMeshProUGUI title = UiFactory.Label(_body, presenter.Text("ui.correo.recibidos"), TextSize.BigTitle, Theme.PaperInk, FontStyles.Bold, Face.Title);
            NoWrap(title);
            if (phone.UnreadMail > 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.correo.sin_leer", phone.UnreadMail), TextSize.Note, Theme.MailBlue, FontStyles.Bold);
            }

            IReadOnlyList<MailView> mail = presenter.Mail();
            if (mail.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.correo.vacio"), TextSize.Body, Theme.PaperMutedInk);
                return;
            }

            foreach (MailView message in mail)
            {
                MailRow(message);
            }
        }

        /// <summary>Una fila de la bandeja; tocarla abre el correo.</summary>
        private void MailRow(MailView message)
        {
            MailView chosen = message;
            RectTransform row = UiFactory.Child(_body, "Correo");
            row.gameObject.AddComponent<Image>().color = Theme.MailWhite;
            Button open = row.gameObject.AddComponent<Button>();
            open.targetGraphic = row.GetComponent<Image>();
            open.onClick.AddListener(() => DrawMessage(chosen));
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 16, 22);
            layout.spacing = 22;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            Avatar(row, message, YourBankId(), 96f);

            RectTransform text = UiFactory.Column(row, "Texto del correo", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            FontStyles weight = message.Read ? FontStyles.Normal : FontStyles.Bold;

            RectTransform top = UiFactory.Child(text, "Quien y cuando");
            HorizontalLayoutGroup topRow = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            topRow.spacing = 12;
            topRow.childAlignment = TextAnchor.MiddleLeft;
            topRow.childControlWidth = true;
            topRow.childControlHeight = true;
            topRow.childForceExpandWidth = false;
            topRow.childForceExpandHeight = false;
            TextMeshProUGUI sender = UiFactory.Label(top, message.Sender, TextSize.Body, Theme.PaperInk, weight);
            NoWrap(sender);
            sender.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI when = UiFactory.Label(top, message.WhenLabel, TextSize.Note, message.Read ? Theme.PaperMutedInk : Theme.MailBlue, weight);
            NoWrap(when);
            when.alignment = TextAlignmentOptions.Right;

            TextMeshProUGUI subject = UiFactory.Label(text, message.Subject, TextSize.Body, Theme.PaperInk, weight);
            NoWrap(subject);
            TextMeshProUGUI preview = UiFactory.Label(text, message.Preview, TextSize.Note, Theme.PaperMutedInk);
            preview.textWrappingMode = TextWrappingModes.Normal;
            preview.maxVisibleLines = 2;
            preview.overflowMode = TextOverflowModes.Ellipsis;

            if (!message.Read)
            {
                // El punto azul de "sin leer", a la derecha como en los correos de verdad.
                RectTransform dot = UiFactory.Child(row, "Sin leer");
                LayoutElement dotSize = dot.gameObject.AddComponent<LayoutElement>();
                dotSize.minWidth = dotSize.preferredWidth = 24;
                dotSize.minHeight = dotSize.preferredHeight = 24;
                Circle(dot.gameObject, Theme.MailBlue, 24f);
            }

            Divider(_body);
        }

        /// <summary>Un correo abierto, como un mensaje: el asunto, quién lo manda y para quién, y el texto. Al abrirlo queda leído.</summary>
        private void DrawMessage(MailView message)
        {
            LifePresenter presenter = _presenter!;
            if (!message.Read)
            {
                presenter.ReadMail(message.Index);
                Changed?.Invoke();
            }

            Prepare(home: false, title: presenter.Text("ui.correo.recibidos"), back: DrawInbox, logoId: "correo");
            MailTheme();

            UiFactory.Label(_body, message.Subject, TextSize.Title, Theme.PaperInk, FontStyles.Normal, Face.Title);

            RectTransform from = UiFactory.Child(_body, "De");
            HorizontalLayoutGroup fromRow = from.gameObject.AddComponent<HorizontalLayoutGroup>();
            fromRow.spacing = 22;
            fromRow.childAlignment = TextAnchor.MiddleLeft;
            fromRow.childControlWidth = true;
            fromRow.childControlHeight = true;
            fromRow.childForceExpandWidth = false;
            fromRow.childForceExpandHeight = false;
            Avatar(from, message, YourBankId(), 96f);
            RectTransform who = UiFactory.Column(from, "Quien", 0, 2);
            who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI sender = UiFactory.Label(who, message.Sender, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
            NoWrap(sender);
            TextMeshProUGUI to = UiFactory.Label(who, $"{presenter.Text("ui.correo.para_ti")} · {message.WhenLabel}", TextSize.Note, Theme.PaperMutedInk);
            NoWrap(to);

            Divider(_body);
            UiFactory.Label(_body, message.Body, TextSize.Body, Theme.PaperInk);
            Space(_body, 12f);
            UiFactory.Label(_body, message.DateLabel, TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);

            // El documento adjunto (D8-1c): la ficha médica como estaba ese día, que se abre al tocarlo.
            MedicalRecordView? record = message.Attachment.Length > 0 ? presenter.MailRecord(message.Index) : null;
            if (record != null && OpenRecord != null)
            {
                Space(_body, 12f);
                Pieces.Row(_body, message.Attachment, "›", presenter.Text("ui.correo.adjunto_abrir"), RowTone.Normal, () => OpenRecord.Invoke(presenter, record));
            }

            // D15-3f: la carta oferta adjunta, con el líquido calculado con las leyes del país.
            OfferLetterView? letter = message.Attachment.Length > 0 ? presenter.MailOfferLetter(message.Index) : null;
            if (letter != null)
            {
                Space(_body, 12f);
                Divider(_body);
                UiFactory.Label(_body, letter.Title.ToUpperInvariant(), TextSize.Note, Theme.PaperMutedInk, FontStyles.Normal, Face.Mono);
                UiFactory.Label(_body, letter.Company + " · " + letter.Position, TextSize.Body, Theme.PaperInk, FontStyles.Bold);
                foreach ((string label, string value) in new[]
                {
                    (presenter.Text("ui.carta.sueldo"), letter.Gross),
                    (presenter.Text("ui.carta.liquido"), letter.Net),
                    (presenter.Text("ui.carta.contrato"), letter.Contract),
                    (presenter.Text("ui.carta.empiezas"), letter.Start),
                })
                {
                    UiFactory.Label(_body, label + ": " + value, TextSize.Body, Theme.PaperInk, FontStyles.Normal, Face.Mono);
                }

                UiFactory.Label(_body, letter.Signer, TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
                if (letter.Note != null)
                {
                    UiFactory.Label(_body, letter.Note, TextSize.Note, Theme.PaperInk, FontStyles.Bold);
                }

                if (letter.CanReply)
                {
                    UiFactory.Label(_body, presenter.Text("ui.carta.responde_al_cerrar"), TextSize.Note, Theme.PaperMutedInk);
                }
            }

            // D15-3h: tu liquidación de sueldo adjunta (la del último mes, que es la que el juego guarda).
            PayslipView? payslip = message.Attachment.Length > 0 ? presenter.MailPayslip(message.Index) : null;
            if (payslip != null)
            {
                Space(_body, 12f);
                Divider(_body);
                MoneyScreen.DrawPayslip(_body, presenter, payslip);
            }

            // O la ficha "Lo que heredaste" (herencia F2c-2), completa dentro del correo de la notaría.
            InheritanceView? inheritance = message.Attachment.Length > 0 ? presenter.MailInheritance(message.Index) : null;
            if (inheritance != null)
            {
                Space(_body, 12f);
                Divider(_body);
                InheritancePaper.Draw(_body, presenter, inheritance, _peoplePhotos ??= new PeoplePhotos(_parent));
            }

            // O la licencia médica (D8-2b), con el timbre de cómo estaba el día que llegó el correo.
            SickLeaveView? leave = message.Attachment.Length > 0 ? presenter.MailSickLeave(message.Index) : null;
            if (leave != null && OpenSickLeave != null)
            {
                Space(_body, 12f);
                Pieces.Row(_body, message.Attachment, leave.Stamp, presenter.Text("ui.correo.adjunto_abrir"), RowTone.Normal, () => OpenSickLeave.Invoke(presenter, leave));
            }

            // O el dictamen de invalidez (D8-3b), con el timbre de cómo era el día que llegó el correo.
            DisabilityView? ruling = message.Attachment.Length > 0 ? presenter.MailDisability(message.Index) : null;
            if (ruling != null && OpenDisability != null)
            {
                Space(_body, 12f);
                Pieces.Row(_body, message.Attachment, ruling.Stamp, presenter.Text("ui.correo.adjunto_abrir"), RowTone.Normal, () => OpenDisability.Invoke(presenter, ruling));
            }

            // O la citación del juzgado (D8-E2c-2): el papel con el tribunal, el rol, las partes,
            // el mes de la audiencia (nunca el día) y la materia, con su timbre "Citado".
            CourtSummonsView? summons = message.Attachment.Length > 0 ? presenter.MailCourtSummons(message.Index) : null;
            if (summons != null)
            {
                Space(_body, 12f);
                RectTransform paper = Pieces.Record(_body, presenter.Text("ui.noche.citacion.titulo"),
                    new[] { summons.Court, summons.Rit, summons.Parties, summons.When }, summons.Matter);
                RectTransform stamp = Pieces.ReceiptStamp(paper, summons.Stamp, true, true);
                Moves.StampHit(stamp, 0.4f);
            }

            // O la resolución de Senadis (D8-3b parte 3): abre la hoja de esa ayuda, con su timbre de hoy.
            string? aidId = message.Attachment.Length > 0 ? presenter.MailStateAid(message.Index) : null;
            DisabilityAidSheetView? aidSheet = aidId == null ? null : presenter.DisabilityAidSheet(aidId);
            if (aidId != null && aidSheet != null && OpenAid != null)
            {
                string id = aidId;
                Action<LifePresenter, string> openAid = OpenAid;
                Space(_body, 12f);
                Pieces.Row(_body, message.Attachment, aidSheet.Status, presenter.Text("ui.correo.adjunto_abrir"), RowTone.Normal, () => openAid.Invoke(presenter, id));
            }
        }

        /// <summary>
        /// Mensajito, la lista de chats: cada persona que te ha escrito, del chat más reciente al
        /// más viejo, con su foto (la inicial), su nombre, el último mensaje y el globo verde.
        /// </summary>
        private void DrawChats()
        {
            LifePresenter presenter = _presenter!;
            Prepare(home: false, title: presenter.Text("ui.mensajito.chats"), back: DrawHome, logoId: "mensajito");
            ChatTheme(conversation: false);

            // "Nuevo chat": escribirle tú primero a alguien de tu vida.
            Button write = UiFactory.MakeButton(_body, presenter.Text("ui.mensajito.nuevo_chat"), Theme.ChatGreen, Color.white, DrawContacts, TextSize.Note, 0, 18);
            write.name = "Nuevo chat";
            Space(_body, 8f);

            // El grupo de tu familia, siempre arriba (idea 34).
            ChatSummaryView? family = presenter.FamilyGroupSummary();
            if (family != null)
            {
                ChatRow(family);
            }

            IReadOnlyList<ChatSummaryView> chats = presenter.Chats();
            if (chats.Count == 0 && family == null)
            {
                Space(_body, 60f);
                TextMeshProUGUI empty = UiFactory.Label(_body, presenter.Text("ui.mensajito.vacio"), TextSize.Body, Theme.PaperMutedInk);
                empty.alignment = TextAlignmentOptions.Center;
                return;
            }

            foreach (ChatSummaryView chat in chats)
            {
                ChatRow(chat);
            }
        }

        /// <summary>
        /// "Nuevo chat": la gente de tu vida a la que puedes escribirle (familia, pareja, amigos,
        /// colegas). Tocar a alguien abre su conversación, aunque nunca se hayan escrito.
        /// </summary>
        private void DrawContacts()
        {
            LifePresenter presenter = _presenter!;
            Prepare(home: false, title: presenter.Text("ui.mensajito.nuevo_chat"), back: DrawChats, logoId: "mensajito");
            ChatTheme(conversation: false);

            IReadOnlyList<ChatContactView> contacts = presenter.ChatContacts();
            if (contacts.Count == 0)
            {
                Space(_body, 60f);
                TextMeshProUGUI empty = UiFactory.Label(_body, presenter.Text("ui.mensajito.sin_contactos"), TextSize.Body, Theme.PaperMutedInk);
                empty.alignment = TextAlignmentOptions.Center;
                return;
            }

            foreach (ChatContactView contact in contacts)
            {
                ContactRow(contact);
            }
        }

        /// <summary>Una fila de "Nuevo chat": la foto, el nombre y qué es esa persona para ti.</summary>
        private void ContactRow(ChatContactView contact)
        {
            int otherId = contact.OtherId;
            RectTransform row = UiFactory.Child(_body, "Contacto");
            row.gameObject.AddComponent<Image>().color = Theme.MailWhite;
            Button open = row.gameObject.AddComponent<Button>();
            open.targetGraphic = row.GetComponent<Image>();
            open.onClick.AddListener(() => DrawConversation(otherId));
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 16, 16);
            layout.spacing = 22;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            ProfilePhoto(row, contact.Name, contact.OtherId, 104f);

            RectTransform text = UiFactory.Column(row, "Texto del contacto", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI name = UiFactory.Label(text, contact.Name, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold);
            NoWrap(name);
            if (contact.Relation.Length > 0 && contact.Relation != contact.Name)
            {
                TextMeshProUGUI relation = UiFactory.Label(text, contact.Relation, TextSize.Note, Theme.PaperMutedInk);
                NoWrap(relation);
            }

            Divider(_body);
        }

        /// <summary>Una fila de la lista de chats; tocarla abre la conversación.</summary>
        private void ChatRow(ChatSummaryView chat)
        {
            int otherId = chat.OtherId;
            RectTransform row = UiFactory.Child(_body, "Chat");
            row.gameObject.AddComponent<Image>().color = Theme.MailWhite;
            Button open = row.gameObject.AddComponent<Button>();
            open.targetGraphic = row.GetComponent<Image>();
            open.onClick.AddListener(() => DrawConversation(otherId));
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 16, 16);
            layout.spacing = 22;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            if (chat.OtherId == LifePresenter.FamilyGroupId)
            {
                Pieces.IconTile(row, "🏠", 104f, Theme.ChatPill);
            }
            else
            {
                ProfilePhoto(row, chat.Name, chat.OtherId, 104f);
            }

            RectTransform text = UiFactory.Column(row, "Texto del chat", 0, 4);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            FontStyles weight = chat.Unread > 0 ? FontStyles.Bold : FontStyles.Normal;

            RectTransform top = UiFactory.Child(text, "Quien y cuando");
            HorizontalLayoutGroup topRow = top.gameObject.AddComponent<HorizontalLayoutGroup>();
            topRow.spacing = 12;
            topRow.childAlignment = TextAnchor.MiddleLeft;
            topRow.childControlWidth = true;
            topRow.childControlHeight = true;
            topRow.childForceExpandWidth = false;
            topRow.childForceExpandHeight = false;
            TextMeshProUGUI name = UiFactory.Label(top, chat.Name, TextSize.Emphasis, Theme.PaperInk, FontStyles.Bold);
            NoWrap(name);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI when = UiFactory.Label(top, chat.When, TextSize.Note, chat.Unread > 0 ? Theme.ChatBadge : Theme.PaperMutedInk, weight);
            NoWrap(when);
            when.alignment = TextAlignmentOptions.Right;

            RectTransform bottom = UiFactory.Child(text, "Ultimo mensaje");
            HorizontalLayoutGroup bottomRow = bottom.gameObject.AddComponent<HorizontalLayoutGroup>();
            bottomRow.spacing = 12;
            bottomRow.childAlignment = TextAnchor.MiddleLeft;
            bottomRow.childControlWidth = true;
            bottomRow.childControlHeight = true;
            bottomRow.childForceExpandWidth = false;
            bottomRow.childForceExpandHeight = false;
            string last = chat.LastFromPlayer ? _presenter!.Text("ui.mensajito.tu", chat.LastMessage) : chat.LastMessage;
            TextMeshProUGUI preview = UiFactory.Label(bottom, last, TextSize.Note, chat.Unread > 0 ? Theme.PaperInk : Theme.PaperMutedInk, weight);
            NoWrap(preview);
            preview.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (chat.Unread > 0)
            {
                RectTransform badge = UiFactory.Child(bottom, "No vistos");
                LayoutElement size = badge.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = 50;
                size.minHeight = size.preferredHeight = 50;
                Circle(badge.gameObject, Theme.ChatBadge, 50f);
                TextMeshProUGUI count = UiFactory.Label(badge, chat.Unread > 99 ? "99+" : chat.Unread.ToString(), TextSize.Note, Color.white, FontStyles.Bold);
                count.alignment = TextAlignmentOptions.Center;
                UiFactory.Stretch(count.rectTransform);
                NoWrap(count);
            }

            Divider(_body);
        }

        /// <summary>
        /// Una conversación abierta: arriba qué es esa persona para ti, los mensajes en burbujas con
        /// el día como separador, y abajo lo que puedes contestar si te preguntó algo. Al abrirla, ya
        /// viste todo.
        /// </summary>
        private void DrawConversation(int otherId)
        {
            if (otherId == LifePresenter.FamilyGroupId)
            {
                DrawFamilyGroup();
                return;
            }

            LifePresenter presenter = _presenter!;
            presenter.ReadChat(otherId);
            Changed?.Invoke();
            ChatView? chat = presenter.Chat(otherId);
            if (chat == null)
            {
                DrawChats();
                return;
            }

            Prepare(home: false, title: chat.Name, back: DrawChats, logoId: "mensajito");
            ChatTheme(conversation: true);

            if (chat.Relation.Length > 0 && chat.Relation != chat.Name)
            {
                Pill(_body, chat.Relation);
            }

            string day = string.Empty;
            foreach (ChatBubbleView message in chat.Messages)
            {
                if (message.Day != day)
                {
                    day = message.Day;
                    Pill(_body, day);
                }

                Bubble(message);
            }

            Space(_body, 16f);
            if (chat.LeftOnRead)
            {
                // Te dejó en visto: leyó lo que le escribiste y no contestó.
                TextMeshProUGUI seen = UiFactory.Label(_body, presenter.Text("ui.mensajito.visto"), TextSize.Note, Theme.PaperMutedInk, FontStyles.Italic);
                seen.alignment = TextAlignmentOptions.Right;
            }

            if (chat.Replies.Count == 0 && chat.Openers.Count > 0)
            {
                // Escribirle tú primero: lo que contesta depende de lo que siente por ti.
                UiFactory.Label(_body, presenter.Text("ui.mensajito.que_escribir"), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold);
                foreach (ChatOpenerView opener in chat.Openers)
                {
                    string openerId = opener.Id;
                    Button button = UiFactory.MakeButton(_body, opener.Text, Theme.MailWhite, Theme.ChatGreen, () =>
                    {
                        presenter.WriteChat(otherId, openerId);
                        Changed?.Invoke();
                        DrawConversation(otherId);
                    }, TextSize.Note, 0, 18);
                    TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
                    label.fontStyle = FontStyles.Normal;
                }
            }
            else if (chat.Replies.Count == 0)
            {
                string note = chat.WaitingAnswer ? presenter.Text("ui.mensajito.esperando")
                    : chat.ReplyAfterEvent ? presenter.Text("ui.mensajito.despues_del_evento")
                    : presenter.Text("ui.mensajito.nada_pendiente");
                TextMeshProUGUI nothing = UiFactory.Label(_body, note, TextSize.Note, Theme.PaperMutedInk);
                nothing.alignment = TextAlignmentOptions.Center;
            }
            else
            {
                UiFactory.Label(_body, presenter.Text("ui.mensajito.responder"), TextSize.Note, Theme.PaperMutedInk, FontStyles.Bold);
                for (int i = 0; i < chat.Replies.Count; i++)
                {
                    int reply = i;
                    Button button = UiFactory.MakeButton(_body, chat.Replies[i], Theme.MailWhite, Theme.ChatGreen, () =>
                    {
                        presenter.ReplyChat(otherId, reply);
                        Changed?.Invoke();
                        DrawConversation(otherId);
                    }, TextSize.Note, 0, 18);
                    TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>();
                    label.fontStyle = FontStyles.Normal;
                }
            }

            ScrollToBottom();
        }

        /// <summary>Una burbuja: la de la otra persona a la izquierda y blanca; la tuya a la derecha y verde.</summary>
        private void Bubble(ChatBubbleView message)
        {
            RectTransform row = UiFactory.Child(_body, message.FromPlayer ? "Mensaje tuyo" : "Mensaje");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 0;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            // El hueco del otro lado: la burbuja crece con el texto hasta dejarle ese mínimo.
            if (message.FromPlayer)
            {
                Gap(row);
            }

            RectTransform bubble = UiFactory.Column(row, "Burbuja", 20, 0, message.FromPlayer ? Theme.BubbleMine : Theme.BubbleTheirs);
            bubble.GetComponent<Image>().pixelsPerUnitMultiplier = 1.4f;
            bubble.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0;
            TextMeshProUGUI text = UiFactory.Label(bubble, message.Text, TextSize.Body, Theme.PaperInk);
            text.textWrappingMode = TextWrappingModes.Normal;

            // Idea 56 (D8-E2c): el comprobante de la transferencia, como foto pegada al mensaje.
            if (message.Receipt != null && _presenter != null)
            {
                bubble.GetComponent<VerticalLayoutGroup>().spacing = 12;
                Pieces.TransferSlip(bubble, _presenter.Text("ui.chat.comprobante"), message.Receipt.Amount, message.Receipt.Detail);
            }

            if (!message.FromPlayer)
            {
                Gap(row);
            }
        }

        private static void Gap(RectTransform row)
        {
            LayoutElement gap = UiFactory.Child(row, "Hueco").gameObject.AddComponent<LayoutElement>();
            gap.minWidth = 150;
            gap.flexibleWidth = 1;
        }

        /// <summary>Un cartelito redondo al centro (el día, o qué es esa persona para ti).</summary>
        private static void Pill(RectTransform parent, string text)
        {
            RectTransform holder = UiFactory.Child(parent, "Cartelito");
            HorizontalLayoutGroup center = holder.gameObject.AddComponent<HorizontalLayoutGroup>();
            center.childAlignment = TextAnchor.MiddleCenter;
            center.childControlWidth = true;
            center.childControlHeight = true;
            center.childForceExpandWidth = false;
            center.childForceExpandHeight = false;
            RectTransform pill = UiFactory.Column(holder, "Fondo del cartelito", 12, 0, Theme.ChatPill);
            pill.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(26, 26, 8, 8);
            TextMeshProUGUI label = UiFactory.Label(pill, text, TextSize.Note, Theme.PaperMutedInk);
            label.alignment = TextAlignmentOptions.Center;
            NoWrap(label);
        }

        /// <summary>Lleva el scroll al final, donde están los mensajes nuevos (como en las apps de verdad).</summary>
        private void ScrollToBottom()
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_body);
            ScrollRect? scroll = _scrollImage.GetComponent<ScrollRect>();
            if (scroll != null)
            {
                scroll.verticalNormalizedPosition = 0f;
            }
        }

        /// <summary>Los colores de Mensajito: barra verde con letras blancas, la lista blanca y la conversación beige.</summary>
        private void ChatTheme(bool conversation)
        {
            Color back = conversation ? Theme.ChatWallpaper : Theme.MailWhite;
            _screenImage.color = Theme.ChatGreen;
            _scrollImage.color = back;
            _appBarImage.color = Theme.ChatGreen;
            _appTitle.color = Color.white;
            _clock.color = Color.white;
            _back.GetComponentInChildren<TextMeshProUGUI>().color = Color.white;
        }

        /// <summary>La foto de perfil: un círculo con la inicial, de un color que no cambia para cada persona.</summary>
        private static void ProfilePhoto(RectTransform parent, string name, int personId, float diameter)
        {
            Color[] colors = Theme.ProfilePhotos;
            RectTransform face = UiFactory.Child(parent, "Foto de perfil");
            LayoutElement size = face.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = diameter;
            size.minHeight = size.preferredHeight = diameter;
            Circle(face.gameObject, colors[Math.Abs(personId) % colors.Length], diameter);
            Letter(face, name, 46);
        }

        /// <summary>
        /// Prepara la pantalla para lo que se va a dibujar: la fecha arriba, el fondo de pantalla o
        /// el de la app, la barra de la app (con Volver si hay adónde, y el logo de la app con
        /// <paramref name="logoId"/>; entonces <paramref name="title"/> es la página, no el nombre de la app)
        /// y el dock solo en el inicio.
        /// </summary>
        private void Prepare(bool home, string title, Action? back, string? logoId = null)
        {
            LifePresenter presenter = _presenter!;
            _clock.text = presenter.Snapshot().DateLabel;
            _closeLabel.text = presenter.Text("ui.boton.cerrar");
            _screenImage.color = Theme.PhoneWallpaper;
            _scrollImage.color = Color.clear;
            _clock.color = Theme.Ink;
            foreach ((Image mark, Color normal) in _statusMarks)
            {
                mark.color = normal;
            }

            // Lo que una app con marca propia cambia (el portal de empleo) vuelve a lo de siempre.
            TMP_FontAsset? bodyFont = Fonts.Get(Face.Body);
            if (bodyFont != null)
            {
                _appTitle.font = bodyFont;
            }

            _appTitle.fontSize = TextSize.Subtitle;
            _appTitle.fontStyle = FontStyles.Bold;
            _appTitle.richText = false;
            VerticalLayoutGroup bodyLayout = _body.GetComponent<VerticalLayoutGroup>();
            bodyLayout.padding = new RectOffset(28, 28, 28, 28);
            bodyLayout.spacing = 20;
            bodyLayout.childAlignment = TextAnchor.UpperLeft;

            _appBar.gameObject.SetActive(!home);
            _appTitle.text = title;
            UiFactory.Clear(_appLogo);
            bool hasLogo = logoId != null && AppLogos.Has(logoId);
            _appLogo.gameObject.SetActive(hasLogo);
            if (hasLogo)
            {
                Pieces.AppLogo(_appLogo, logoId!, AppBarLogo);
            }

            TextMeshProUGUI backLabel = _back.GetComponentInChildren<TextMeshProUGUI>();
            backLabel.text = "‹ " + presenter.Text("ui.boton.volver");
            backLabel.color = Theme.MailBlue;
            Action target = back ?? new Action(DrawHome);
            _back.onClick.RemoveAllListeners();
            _back.onClick.AddListener(() => target());
            _back.gameObject.SetActive(back != null);

            _dock.gameObject.SetActive(home);
            UiFactory.Clear(_dock);
            UiFactory.Clear(_appTools);
            _appTools.gameObject.SetActive(false);
            UiFactory.Clear(_appNav);
            _appNav.gameObject.SetActive(false);
            HidePinBar();
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
        }

        /// <summary>Los colores de la app de correo: blanca, con letras oscuras.</summary>
        private void MailTheme()
        {
            _screenImage.color = Theme.MailWhite;
            _scrollImage.color = Theme.MailWhite;
            _appBarImage.color = Theme.MailWhite;
            _appTitle.color = Theme.PaperInk;
            _clock.color = Theme.PaperInk;
        }

        private static RectTransform AppRow(RectTransform parent)
        {
            RectTransform row = UiFactory.Child(parent, "Fila de apps");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 12;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return row;
        }

        /// <summary>Huecos vacíos al final de una fila, para que cada app ocupe lo mismo.</summary>
        private static void FillRow(RectTransform row, int used)
        {
            for (int i = used; i < AppsPerRow; i++)
            {
                UiFactory.Child(row, "Hueco").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }
        }

        /// <summary>
        /// El ícono de una app: un cuadrado redondeado de su color con su logo (o su inicial, si
        /// todavía no tiene), el nombre debajo y, si tiene algo nuevo, el globo rojo con cuántos.
        /// </summary>
        private static void Icon(RectTransform parent, string appId, string name, int unread, Action open, Color? color = null, Color? letterColor = null, string? logoId = null, string? late = null, Action<RectTransform, Action>? opening = null, bool lifted = false, bool download = false, string? fresh = null)
        {
            RectTransform cell = UiFactory.Child(parent, "App");
            LayoutElement share = cell.gameObject.AddComponent<LayoutElement>();
            share.flexibleWidth = 1;
            // Todas las apps de una fila del mismo ancho, aunque un nombre sea más largo.
            share.minWidth = share.preferredWidth = 0;
            VerticalLayoutGroup layout = cell.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            RectTransform icon = UiFactory.Child(cell, "Icono");
            LayoutElement size = icon.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = IconSize;
            size.minHeight = size.preferredHeight = IconSize;
            Image image = UiFactory.RoundedImage(icon.gameObject, OneColorIcons ? Theme.PhoneOneTile
                : logoId != null ? Theme.AppLogoTile(logoId) : color ?? Theme.App(appId));
            image.pixelsPerUnitMultiplier = 0.75f;
            if (lifted)
            {
                // La app elegida al ordenar: se levanta y lleva un borde; el texto de arriba dice cuál es.
                icon.localScale = new Vector3(PickedLift, PickedLift, 1f);
                Outline border = icon.gameObject.AddComponent<Outline>();
                border.effectColor = Theme.PhonePicked;
                border.effectDistance = new Vector2(5f, -5f);
            }

            Button button = icon.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() =>
            {
                if (opening != null)
                {
                    opening(icon, open);
                }
                else
                {
                    open();
                }
            });
            if (logoId != null)
            {
                // El logo de la app (07-12-2026); su nombre va solo aquí, debajo del ícono.
                Symbol(icon, logoId, IconSize);
            }
            else
            {
                Letter(icon, name, 72, OneColorIcons ? Theme.PhoneOneInk : letterColor);
            }

            TextMeshProUGUI label = UiFactory.Label(cell, name, TextSize.Note, Theme.Ink);
            label.alignment = TextAlignmentOptions.Center;
            NoWrap(label);

            if (download)
            {
                Download(icon);
            }

            if (late != null)
            {
                // El timbre con su palabra (idea 6 de los logos): debes una cuota, o la app es nueva (idea 7). Nunca solo el color.
                RectTransform stamp = Pieces.Stamp(icon, late, new Vector2(0.5f, 0f), new Vector2(0f, 10f));
                stamp.localScale = new Vector3(LateStampScale, LateStampScale, 1f);
            }
            else if (fresh != null)
            {
                // Nueva (idea 7 de los logos): en azul, como el punto de una app recién bajada; la palabra lo dice.
                RectTransform stamp = Pieces.Stamp(icon, fresh, new Vector2(0.5f, 0f), new Vector2(0f, 10f), Theme.PhoneNewInk, Theme.StampBack, Face.Mono);
                stamp.localScale = new Vector3(LateStampScale, LateStampScale, 1f);
            }

            if (unread > 0)
            {
                RectTransform badge = Corner(icon, "Globo de avisos", 56f, new Vector2(16f, 16f));
                Circle(badge.gameObject, Theme.PhoneNotice, 56f);
                TextMeshProUGUI count = UiFactory.Label(badge, unread > 99 ? "99+" : unread.ToString(), TextSize.Note, Color.white, FontStyles.Bold);
                count.alignment = TextAlignmentOptions.Center;
                UiFactory.Stretch(count.rectTransform);
                NoWrap(count);
            }
        }

        /// <summary>
        /// Abre una app con su entrada (ideas 2 y 3 de los logos, aprobadas por Isaias el 07-12-2026):
        /// el cuadro del ícono crece hasta llenar la pantalla con el logo al centro, como un banco que
        /// carga, y se desvanece sobre la app ya abierta. Dura menos de un segundo, pasa una vez, no
        /// tapa nada que se pueda tocar y con el movimiento apagado (<see cref="Moves.Enabled"/>) la app
        /// se abre de inmediato. Sin <paramref name="icon"/> (al tocar un aviso) la entrada no crece:
        /// solo se ve el logo y se desvanece.
        /// </summary>
        private void OpenWithEntrance(RectTransform? icon, string? logoId, Action open)
        {
            Rect? from = icon != null ? LocalRect(icon) : (Rect?)null;
            EndEntrance();
            open();
            if (logoId == null || !AppLogos.Has(logoId) || !Moves.Enabled || !Application.isPlaying)
            {
                return;
            }

            RectTransform cover = Entrance(logoId, out RectTransform symbol);
            CanvasGroup group = cover.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Rect screen = _screen.rect;
            Vector2 startMin = from.HasValue ? from.Value.min - screen.min : Vector2.zero;
            Vector2 startMax = from.HasValue ? from.Value.max - screen.max : Vector2.zero;
            float startScale = from.HasValue ? from.Value.width / EntranceLogo : 1f;
            Moves.Run(cover.gameObject, from.HasValue ? EntranceGrow : 0f, t =>
            {
                cover.offsetMin = Vector2.LerpUnclamped(startMin, Vector2.zero, t);
                cover.offsetMax = Vector2.LerpUnclamped(startMax, Vector2.zero, t);
                float scale = Mathf.Lerp(startScale, 1f, t);
                symbol.localScale = new Vector3(scale, scale, 1f);
            });
            Moves.Run(cover.gameObject, EntranceFade, t =>
            {
                group.alpha = 1f - t;
                if (t >= 1f && _entrance == cover)
                {
                    EndEntrance();
                }
            }, (from.HasValue ? EntranceGrow : 0f) + EntranceHold);
        }

        /// <summary>
        /// La entrada de una app ya llena (idea 3): toda la pantalla del color de la app con su logo
        /// grande al centro, sin el nombre. De noche va sobre el Pacífico: el color oscuro de cada app parecía una
        /// pantalla negra.
        /// </summary>
        private RectTransform Entrance(string logoId, out RectTransform symbol)
        {
            RectTransform cover = UiFactory.Child(_screen, "Entrada de la app");
            cover.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            cover.anchorMin = Vector2.zero;
            cover.anchorMax = Vector2.one;
            cover.offsetMin = cover.offsetMax = Vector2.zero;
            Image tile = UiFactory.RoundedImage(cover.gameObject, Theme.LightMode ? Theme.AppLogoTile(logoId) : Theme.Background);
            tile.pixelsPerUnitMultiplier = 0.6f;
            tile.raycastTarget = false;
            Image mark = Icons.Place(cover, "logo." + logoId, EntranceLogo, Theme.AppLogoInk(logoId));
            mark.GetComponent<LayoutElement>().ignoreLayout = true;
            symbol = mark.rectTransform;
            symbol.anchorMin = symbol.anchorMax = symbol.pivot = new Vector2(0.5f, 0.5f);
            symbol.anchoredPosition = Vector2.zero;
            _entrance = cover;
            return cover;
        }

        /// <summary>Quita la entrada que quedó (al cerrar el celular o al abrir otra app).</summary>
        private void EndEntrance()
        {
            if (_entrance != null)
            {
                UnityEngine.Object.Destroy(_entrance.gameObject);
                _entrance = null;
            }
        }

        /// <summary>Dónde queda <paramref name="target"/> dentro de la pantalla del celular.</summary>
        private Rect LocalRect(RectTransform target)
        {
            Vector3[] corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 min = _screen.InverseTransformPoint(corners[0]);
            Vector2 max = _screen.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// Descargar apps (idea 7 de los logos, aprobada por Isaias el 07-12-2026): sobre el ícono de una
        /// app que llegó, una sombra y un anillo que se llena, una sola vez; al llenarse se va. Con el
        /// movimiento apagado no se dibuja: el timbre "Nueva" ya dice lo mismo en palabras.
        /// </summary>
        private static void Download(RectTransform icon)
        {
            if (!Moves.Enabled || !Application.isPlaying)
            {
                return;
            }

            RectTransform shade = UiFactory.Child(icon, "Descargando");
            shade.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(shade);
            Image shadeImage = UiFactory.RoundedImage(shade.gameObject, Theme.PhoneDownloadShade);
            shadeImage.pixelsPerUnitMultiplier = 0.75f;
            shadeImage.raycastTarget = false;
            float ring = IconSize * DownloadRing;
            Image track = Icons.Place(shade, Icons.Ring, ring, Theme.PhoneDownloadTrack);
            Image fill = Icons.Place(shade, Icons.Ring, ring, Theme.PhoneDownloadFill);
            foreach (Image part in new[] { track, fill })
            {
                part.GetComponent<LayoutElement>().ignoreLayout = true;
                RectTransform rect = part.rectTransform;
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
            }

            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            Moves.Run(shade.gameObject, DownloadSeconds, t =>
            {
                fill.fillAmount = t;
                if (t >= 1f)
                {
                    UnityEngine.Object.Destroy(shade.gameObject);
                }
            }, DownloadDelay);
        }

        /// <summary>El símbolo del logo de una app al centro de su ícono, del color que va sobre su cuadro.</summary>
        private static void Symbol(RectTransform icon, string logoId, float size)
        {
            Image symbol = Icons.Place(icon, "logo." + logoId, size, OneColorIcons ? Theme.PhoneOneInk : Theme.AppLogoInk(logoId));
            symbol.GetComponent<LayoutElement>().ignoreLayout = true;
            symbol.raycastTarget = false;
            RectTransform rect = symbol.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
        }

        /// <summary>La inicial grande y blanca al centro de un ícono.</summary>
        private static void Letter(RectTransform icon, string name, int size, Color? color = null)
        {
            string initial = name.Length > 0 ? name.Substring(0, 1).ToUpperInvariant() : "?";
            TextMeshProUGUI letter = UiFactory.Label(icon, initial, size, color ?? Color.white, FontStyles.Bold, Face.Title);
            letter.alignment = TextAlignmentOptions.Center;
            UiFactory.Stretch(letter.rectTransform);
            letter.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        /// <summary>El id de tu banco, para el logo de sus correos; null si no tienes cuenta.</summary>
        private string? YourBankId() => _presenter?.BankApp()?.BankId;

        /// <summary>
        /// Quién manda el correo (ideas 4 y 5 de los logos, 07-12-2026): si es una app o un banco, su
        /// logo; si es la estafa que se hace pasar por tu banco, el logo de tu banco casi igual (otro
        /// tono, el símbolo un poco corrido), como los correos falsos de verdad. Si no, el círculo con la
        /// inicial, del color de su tema.
        /// </summary>
        private static void Avatar(RectTransform parent, MailView message, string? yourBank, float diameter)
        {
            string? logo = AppLogos.ForSender(message.SenderId, yourBank);
            if (logo != null)
            {
                if (AppLogos.IsFakeSender(message.SenderId))
                {
                    Pieces.FakeAppLogo(parent, logo, diameter);
                }
                else
                {
                    Pieces.AppLogo(parent, logo, diameter);
                }

                return;
            }

            string sender = message.Sender;
            string topic = message.Topic;
            RectTransform avatar = UiFactory.Child(parent, "Inicial de quien manda");
            LayoutElement size = avatar.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = diameter;
            size.minHeight = size.preferredHeight = diameter;
            Circle(avatar.gameObject, Theme.MailTopic(topic), diameter);
            Letter(avatar, InitialOf(sender), 44);
        }

        /// <summary>La primera letra que importa ("Tu banco" es "B", no "T").</summary>
        private static string InitialOf(string sender)
        {
            string[] words = sender.Split(' ');
            foreach (string word in words)
            {
                if (word.Length > 2 && char.IsLetter(word[0]))
                {
                    return word;
                }
            }

            return sender;
        }

        /// <summary>Un círculo de verdad con el sprite redondeado (las esquinas crecen hasta la mitad).</summary>
        private static void Circle(GameObject target, Color color, float diameter)
        {
            Image image = UiFactory.RoundedImage(target, color);
            image.pixelsPerUnitMultiplier = (RoundedCorner * 2f) / diameter;
        }

        /// <summary>Un cuadrito pegado a la esquina de arriba a la derecha, fuera del orden de su padre.</summary>
        private static RectTransform Corner(Transform parent, string name, float size, Vector2 offset)
        {
            RectTransform rect = UiFactory.Child(parent, name);
            rect.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = offset;
            return rect;
        }

        private static void Divider(RectTransform parent)
        {
            RectTransform line = UiFactory.Child(parent, "Linea");
            line.gameObject.AddComponent<Image>().color = Theme.MailLine;
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = 2;
        }

        private static void Space(RectTransform parent, float height)
        {
            UiFactory.Child(parent, "Espacio").gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        }

        private static void NoWrap(TextMeshProUGUI label)
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }
    }
}
