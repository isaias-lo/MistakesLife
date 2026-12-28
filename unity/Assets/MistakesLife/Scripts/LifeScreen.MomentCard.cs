#nullable enable

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Rediseño aprobado por Isaias el 26-12-2026 ("no juntes tantas cosas, todo se ve del mismo tamaño"): arriba la
    /// foto 3D del lugar, después la pregunta grande y las respuestas; se fueron la fecha y la línea de lo que tienes.
    /// La carta del momento al centro de la pantalla (regla de Isaias del 11-12-2026: toda decisión
    /// como la carta A de la invitación del grupo, al estilo de BitLife). La escena queda detrás,
    /// oscurecida y bloqueada hasta que respondes. La carta lleva la identidad de su app o lugar
    /// (logo, colores, caras), lo que tienes, cada respuesta corta con su ícono y su precio, y al
    /// tocarla se abre lo que te cambia (▲ lo malo, ✓ lo bueno); se confirma con "Hacer esto".
    /// Además: la que te conviene marcada solo con una franja (sin decir "el juego recomienda", Isaias 11-12-2026), el dado, "1 de 4" si vienen varios, tocar el fondo para mirar la
    /// escena y "Responder así las próximas veces" (ideas 58 a 63). Al responder, la carta se va y
    /// bajo el 3D queda "Lo que pasó" (<see cref="DrawWhatHappened"/>). Solo dibuja lo que da
    /// LifePresenter.MomentCard() (y NightInvitation() para el grupo de Mensajito).
    /// </summary>
    public sealed partial class LifeScreen
    {
        private const int GroupFaceWidth = 84;
        private const int CardFaceWidth = 96;

        /// <summary>El logo chico de la app arriba de una carta que también lleva cara.</summary>
        private const int AppTagSize = 72;
        private const int ChoiceIcon = 60;
        private const int CardMargin = 40;
        private const int CardTop = 90;

        /// <summary>Lo que la carta deja libre abajo.</summary>
        private const int CardBottom = 60;

        /// <summary>La foto del lugar donde pasa, arriba de la carta: su alto y el tamaño con que se dibuja.</summary>
        private const int PlacePhotoHeight = 420;
        private const int PlacePhotoWidth = 1000;

        /// <summary>Lo que puede crecer la carta al tocar otra respuesta: la foto solo va si también cabe eso.</summary>
        private const float ChoiceGrowth = 140f;

        /// <summary>Hasta cuántas letras la pregunta va en la letra más grande; más larga, un tamaño menos.</summary>
        private const int ShortQuestion = 90;
        private const int LongQuestion = 170;
        private const int DiceIcon = 44;
        private const int SealIcon = 40;

        /// <summary>Lo que tarda cada mitad del giro de la carta (idea 15).</summary>
        private const float FlipHalf = 0.16f;

        /// <summary>Alto de la primera línea del reverso, donde cae el timbre.</summary>
        private const int BackStampRow = 100;

        /// <summary>Alto del botón del dado: del tamaño de un botón para el dedo (regla de accesibilidad).</summary>
        private const int DiceHeight = 88;

        /// <summary>Cuánto se ve bajo la primera respuesta cuando la carta baja sola a mostrarla.</summary>
        private const float ChoicePeekMargin = 24f;

        private const int HintHeight = 60;
        private const int MinCardHeight = 360;

        /// <summary>La capa de la carta (el fondo oscuro con la carta encima), si está abierta.</summary>
        private RectTransform? _momentLayer;

        /// <summary>De qué momento es la carta abierta, para no rearmarla en cada Refresh.</summary>
        private string? _momentKey;

        /// <summary>La respuesta tocada (se abre lo que te cambia); al abrir, la que te conviene.</summary>
        private int _momentPick = -1;

        /// <summary>Si marcaste "Responder así las próximas veces".</summary>
        private bool _momentAlways;

        /// <summary>Si la carta está bajada para mirar la escena (idea 60).</summary>
        private bool _momentPeek;

        /// <summary>Las fotos 3D que salen en una carta (la foto de la noche).</summary>
        private YearPhotos? _cardPhotos;

        /// <summary>
        /// Si la carta abierta es una de las chicas del mes (D15-7) y no el momento de la semana: se
        /// arma con MonthCard() y se responde con ChooseCard(), como las demás cartas al centro.
        /// </summary>
        private bool _monthCardMode;

        /// <summary>Hasta cuántas letras la cuenta de la tanda ("2 de 4") va junto al dado.</summary>
        private const int ShortBatch = 10;

        /// <summary>Lado del logo de la app en el sello "Viene de".</summary>
        private const int OriginLogo = 44;

        /// <summary>
        /// Si el momento pendiente va como carta al centro: todos menos los que tienen su pantalla
        /// propia en la hoja (la carta oferta que se lee antes de responder, y los de la noche con
        /// cajas propias: la vuelta, el robo, el seguro, el fraude y el juicio). La invitación del
        /// grupo sí va como carta, con Mensajito.
        /// </summary>
        private static bool UsesMomentCard(LifePresenter presenter)
        {
            if (presenter.NightInvitation() != null)
            {
                return true;
            }

            bool letter = presenter.OfferLetter() is OfferLetterView offer && offer.CanReply;
            return !letter && presenter.NightCard() == null && presenter.FraudHearing() == null && presenter.FraudVerdict() == null;
        }

        /// <summary>
        /// Abre (o deja abierta) la carta del momento que espera tu respuesta. Devuelve false si este
        /// momento no va como carta (la llamada, la junta, la carta oferta y los momentos de la noche
        /// con su pantalla propia se quedan bajo el 3D).
        /// </summary>
        private bool ShowMomentCard(LifePresenter presenter, EventView pending)
        {
            MomentCardView? card = presenter.MomentCard();
            if (card == null || card.Choices.Count == 0)
            {
                return false;
            }

            string key = MomentKey(presenter, pending);
            if (_momentLayer != null && _momentKey == key)
            {
                return true;
            }

            CloseMomentCard();
            _momentKey = key;
            _momentAlways = false;
            _momentPeek = false;
            _momentPick = -1;
            for (int i = 0; i < card.Choices.Count; i++)
            {
                if (card.Choices[i].Recommended || card.Choices[i].Intuition)
                {
                    _momentPick = i;
                    break;
                }
            }

            if (pending.IsGrave)
            {
                Sounds.Play(Sound.Breaking);
            }
            else if (pending.IsGoodNews)
            {
                Sounds.Play(Sound.GoodNews);
            }
            else
            {
                Sounds.Play(Sound.PageTurn);
            }

            BuildMomentCard(presenter, pending, card, true);
            return true;
        }

        /// <summary>Quita la carta (al responder, al cambiar de vida o al volver al pasado).</summary>
        private void CloseMomentCard()
        {
            if (_momentLayer != null)
            {
                GameObject old = _momentLayer.gameObject;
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

            _momentLayer = null;
            _momentKey = null;
        }

        /// <summary>El aviso "Toca el fondo para mirar la escena" (o para volver a la carta).</summary>
        /// <summary>
        /// Leer en voz alta (Configuración, Ver mejor): al llegar una carta se lee lo que pasa y cada
        /// respuesta con su número, con la voz del celular. No hace nada si el ajuste está apagado.
        /// </summary>
        private static void ReadMomentAloud(LifePresenter presenter, EventView pending, MomentCardView card)
        {
            if (!Settings.ReadAloud)
            {
                return;
            }

            var words = new System.Text.StringBuilder(pending.Text);
            for (int i = 0; i < card.Choices.Count; i++)
            {
                words.Append(". ").Append(presenter.Text("ui.voz.respuesta", i + 1, card.Choices[i].Title));
            }

            Voice.Read(words.ToString());
        }

        private void MomentHint(RectTransform holder, LifePresenter presenter, Color ink)
        {
            TextMeshProUGUI label = UiFactory.Label(holder, presenter.Text(_momentPeek ? "ui.carta.volver" : "ui.carta.mirar"), TextSize.Note, ink, FontStyles.Normal, Face.Mono);
            UiFactory.Stretch(label.rectTransform);
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
        }

        /// <summary>Arma la capa entera: el fondo que bloquea, la carta y la ayuda para mirar la escena.</summary>
        private void BuildMomentCard(LifePresenter presenter, EventView pending, MomentCardView card, bool arriving)
        {
            float? keptScroll = null;
            if (_momentLayer != null)
            {
                // Se rearma entera (otra respuesta tocada, el dado): la anterior se quita primero.
                string? key = _momentKey;
                // Se guarda hasta dónde bajaste: al tocar otra respuesta la carta no vuelve arriba.
                ScrollRect? before = _momentLayer.GetComponentInChildren<ScrollRect>();
                keptScroll = before != null && before.content != null ? before.content.anchoredPosition.y : (float?)null;
                CloseMomentCard();
                _momentKey = key;
            }

            NightInvitationView? invitation = presenter.NightInvitation();
            AppBrand brand = invitation != null ? Theme.MensajitoCard : Theme.MomentCard;

            // El fondo: la escena se ve oscurecida y no se toca. Tocarlo baja la carta para mirar la
            // escena; tocarlo otra vez la sube (idea 60, sin exigir mantener apretado).
            RectTransform layer = UiFactory.Overlay(_safe, "Carta del momento", Theme.MomentShade);
            _momentLayer = layer;
            Button shade = layer.gameObject.AddComponent<Button>();
            shade.transition = Selectable.Transition.None;
            shade.onClick.AddListener(() =>
            {
                _momentPeek = !_momentPeek;
                BuildMomentCard(presenter, pending, card, false);
            });

            if (_momentPeek)
            {
                // Mirando la escena: el fondo se aclara y la carta se esconde hasta que vuelvas a tocar.
                // El aviso va arriba, para no tapar la barra de secciones de abajo.
                layer.GetComponent<Image>().color = Color.clear;
                RectTransform peekHint = UiFactory.Child(layer, "Mirar la escena");
                peekHint.anchorMin = new Vector2(0f, 1f);
                peekHint.anchorMax = new Vector2(1f, 1f);
                peekHint.pivot = new Vector2(0.5f, 1f);
                peekHint.anchoredPosition = new Vector2(0f, -CardTop);
                peekHint.sizeDelta = new Vector2(-2 * CardMargin, HintHeight);
                peekHint.gameObject.AddComponent<Image>().color = Theme.MomentShade;
                MomentHint(peekHint, presenter, Theme.BrandInk);
                return;
            }

            // La carta, centrada; si es más alta que la pantalla, se desliza por dentro.
            RectTransform frame = UiFactory.Child(layer, "Marco");
            frame.anchorMin = new Vector2(0f, 0f);
            frame.anchorMax = new Vector2(1f, 1f);
            frame.offsetMin = new Vector2(CardMargin, CardBottom);
            frame.offsetMax = new Vector2(-CardMargin, -CardTop);
            VerticalLayoutGroup frameLayout = frame.gameObject.AddComponent<VerticalLayoutGroup>();
            frameLayout.childAlignment = TextAnchor.MiddleCenter;
            frameLayout.childControlWidth = true;
            frameLayout.childControlHeight = true;
            frameLayout.childForceExpandWidth = true;
            frameLayout.childForceExpandHeight = false;

            RectTransform scroll = UiFactory.Child(frame, "Carta");
            LayoutElement scrollSize = scroll.gameObject.AddComponent<LayoutElement>();
            ScrollRect scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.movementType = ScrollRect.MovementType.Clamped;
            RectTransform viewport = UiFactory.Child(scroll, "Vista");
            UiFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform body = UiFactory.Column(viewport, "Carta por dentro", 36, 18, brand.Card);
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = new Vector2(1f, 1f);
            body.pivot = new Vector2(0.5f, 1f);
            body.offsetMin = Vector2.zero;
            body.offsetMax = Vector2.zero;
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scrollRect.viewport = viewport;
            scrollRect.content = body;

            // La foto del lugar va de borde a borde; el margen lo pone lo de adentro.
            // Si la carta es larga va sin foto: lo primero es ver la pregunta y las respuestas (Isaias, 27-12-2026).
            bool tooLong = _momentKey != null && _noPhotoKey == _momentKey;
            Texture2D? place = invitation == null && !_monthCardMode && card.Photo == null && !tooLong ? MomentPlacePhoto(presenter) : null;
            if (place != null)
            {
                DrawMomentPlace(body, presenter, pending, card, place);
            }

            DrawMomentTags(body, card, brand, pending.Origin);

            if (invitation != null)
            {
                DrawGroupIdentity(body, presenter, invitation, brand);
            }
            else
            {
                DrawMomentIdentity(body, presenter, pending, card, brand, place != null);
            }

            // La foto que se decide en la carta (la del carrete, D8-E2d-2): el bar en 3D con tu gente.
            if (card.Photo != null)
            {
                _cardPhotos ??= new YearPhotos(transform);
                Pieces.YearPhoto(body, _cardPhotos.Get(card.Photo), card.Photo.Caption);
            }

            // El pie con "Responder así" queda fijo bajo lo que se desliza: el botón siempre a la vista.
            RectTransform footer = UiFactory.Column(frame, "Pie de la carta", 24, 12, brand.Card);
            // La tira que une la carta con su pie: sin ella se ven dos cartas pegadas.
            RectTransform seam = UiFactory.Child(footer, "Unión");
            seam.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Image seamBack = seam.gameObject.AddComponent<Image>();
            seamBack.color = brand.Card;
            seamBack.raycastTarget = false;
            seam.anchorMin = new Vector2(0f, 1f);
            seam.anchorMax = Vector2.one;
            seam.pivot = new Vector2(0.5f, 0.5f);
            seam.sizeDelta = new Vector2(0f, 56f);
            seam.anchoredPosition = Vector2.zero;
            int firstChoice = body.childCount + 1; // después de "¿Qué haces?"
            DrawMomentChoices(body, footer, presenter, pending, card, brand, invitation);

            // Debajo de la carta, dentro del marco (así nunca tapa la barra de secciones).
            RectTransform hint = UiFactory.Child(frame, "Mirar la escena");
            LayoutElement hintSize = hint.gameObject.AddComponent<LayoutElement>();
            hintSize.minHeight = hintSize.preferredHeight = HintHeight;
            MomentHint(hint, presenter, Theme.BrandInk);

            // El alto: el de la carta. Si no cabe, el marco la achica (nunca bajo MinCardHeight) y
            // se desliza por dentro. Lo resuelve el marco al dibujarse, con el alto real de la pantalla.
            // Primero el marco (para que la carta sepa su ancho; sin ancho cada palabra iría en su línea).
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(frame);
            LayoutRebuilder.ForceRebuildLayoutImmediate(body);
            scrollSize.minHeight = MinCardHeight;
            scrollSize.preferredHeight = Mathf.Max(LayoutUtility.GetPreferredHeight(body), MinCardHeight);
            scrollSize.flexibleHeight = 0f;
            LayoutRebuilder.ForceRebuildLayoutImmediate(frame);
            if (place != null && !keptScroll.HasValue && _momentKey != null
                && LayoutUtility.GetPreferredHeight(body) + ChoiceGrowth > viewport.rect.height + SpareHeight(frame))
            {
                // Con la foto habría que deslizar para ver las respuestas: se arma otra vez sin ella. Se decide
                // una sola vez por carta, al abrirla, para que la foto no aparezca y desaparezca al tocar.
                string key = _momentKey;
                _noPhotoKey = key;
                CloseMomentCard();
                _momentKey = key;
                BuildMomentCard(presenter, pending, card, arriving);
                return;
            }

            if (keptScroll.HasValue)
            {
                // Ya en este cuadro, para que la carta no salte arriba y vuelva (nada parpadea).
                body.anchoredPosition = new Vector2(0f, keptScroll.Value);
            }

            StartCoroutine(ScrollToFirstChoice(body, viewport, firstChoice, keptScroll));

            if (arriving)
            {
                ReadMomentAloud(presenter, pending, card);

                // Idea 58: la carta baja un poco y aparece, como un aviso que llega. Una sola vez, corto.
                CanvasGroup fade = frame.gameObject.AddComponent<CanvasGroup>();
                Moves.Run(frame.gameObject, 0.3f, t =>
                {
                    fade.alpha = t;
                    frame.offsetMin = new Vector2(CardMargin, CardBottom - (1f - t) * 60f);
                    frame.offsetMax = new Vector2(-CardMargin, -CardTop - (1f - t) * 60f);
                });
            }
        }

        /// <summary>
        /// La foto 3D del lugar del momento: la misma escena que quedó detrás, con quien está ahí. Se dibuja una vez
        /// por carta; null si el momento no dice dónde pasa.
        /// </summary>
        private Texture2D? MomentPlacePhoto(LifePresenter presenter)
        {
            if (presenter.MomentScene() == null)
            {
                return null;
            }

            if (_placePhoto == null || _placePhotoKey != _momentKey)
            {
                FreePlacePhoto();
                _placePhoto = _home.RenderToTexture(PlacePhotoWidth, PlacePhotoHeight);
                _placePhotoKey = _momentKey;
            }

            return _placePhoto;
        }

        /// <summary>El nombre de un momento para saber si la carta abierta es la suya.</summary>
        private static string MomentKey(LifePresenter presenter, EventView pending) =>
            pending.EventId + "|" + pending.Text + "|" + presenter.Header().Date;

        /// <summary>
        /// Solo para las capturas: vuelve a armar la carta del momento con el tamaño final de la pantalla, en su mismo
        /// lugar entre las capas. Devuelve si había una carta que armar (no la hay si ya se respondió, ni si está
        /// escondida detrás de la portada con tu casa: armarla de nuevo la mostraría delante).
        /// </summary>
        public bool RefitMomentCardForCapture()
        {
            // Tu mesa reparte el alto del celular: con el tamaño ya puesto, se vuelve a armar.
            if (_money != null && _money.IsOpen)
            {
                _money.Refresh();
                return true;
            }

            LifePresenter? presenter = _presenter;
            EventView? pending = presenter?.Snapshot().PendingEvent;
            if (presenter == null || pending == null || _momentLayer == null || !_momentLayer.gameObject.activeInHierarchy || _monthCardMode || _momentPeek
                || _momentKey != MomentKey(presenter, pending) || presenter.MomentCard() == null)
            {
                return false;
            }

            string key = _momentKey!;
            int layer = _momentLayer.GetSiblingIndex();
            CloseMomentCard();
            _momentKey = key;
            _noPhotoKey = null;
            RebuildMomentCard(presenter);
            if (_momentLayer != null)
            {
                _momentLayer.SetSiblingIndex(layer);
            }

            return true;
        }

        /// <summary>De qué momento es la carta que resultó muy larga para llevar la foto del lugar.</summary>
        private string? _noPhotoKey;

        /// <summary>El alto del marco que la carta, su pie y el aviso de abajo no ocupan.</summary>
        private static float SpareHeight(RectTransform frame)
        {
            float used = 0f;
            foreach (RectTransform part in frame)
            {
                used += part.rect.height;
            }

            return Mathf.Max(0f, frame.rect.height - used);
        }

        private Texture2D? _placePhoto;
        private string? _placePhotoKey;

        private void FreePlacePhoto()
        {
            if (_placePhoto != null)
            {
                if (Application.isPlaying)
                {
                    Destroy(_placePhoto);
                }
                else
                {
                    DestroyImmediate(_placePhoto);
                }
            }

            _placePhoto = null;
            _placePhotoKey = null;
        }

        /// <summary>La foto del lugar arriba de la carta, con su sello, dónde es y, si es grave, "Última hora" con la hora.</summary>
        private void DrawMomentPlace(RectTransform body, LifePresenter presenter, EventView pending, MomentCardView card, Texture2D place)
        {
            RawImage photo = Pieces.Photo(body, place, false, PlacePhotoHeight);
            RectTransform over = UiFactory.Child(photo.transform, "Dónde");
            over.anchorMin = Vector2.zero;
            over.anchorMax = new Vector2(1f, 0f);
            over.pivot = new Vector2(0.5f, 0f);
            over.anchoredPosition = new Vector2(0f, 20f);
            over.sizeDelta = new Vector2(-40f, 72f);
            Across(over, 14, TextAnchor.LowerLeft);
            if (pending.IsGrave)
            {
                string hour = string.IsNullOrEmpty(pending.Hour) ? string.Empty : " · " + pending.Hour;
                Pieces.MomentTag(over, presenter.Text("ui.ultima_hora") + hour, Theme.Bad, Theme.BreakingInk);
            }

            if (!pending.IsGrave && card.Seal.Length > 0 && card.AppId.Length == 0)
            {
                // Una sola etiqueta: el dibujo y color del sello con el nombre del lugar ("Tu casa" no va dos veces).
                SealTag(over, card, pending.Place);
            }
            else if (pending.Place != null)
            {
                Pieces.MomentTag(over, pending.Place, Theme.Card, Theme.Ink);
            }
        }

        /// <summary>
        /// Lo que rodea a la pregunta, solo si hace falta: "2 de 4" si vienen varias (idea 61), el sello "Viene de" y
        /// cuándo fue, si no pasó recién. La fecha de hoy, tu plata y tu energía ya están en la pantalla principal.
        /// </summary>
        private void DrawMomentTags(RectTransform body, MomentCardView card, AppBrand brand, SeedOriginView? origin)
        {
            RectTransform row = Pieces.Line(body, "Tanda y origen");
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.spacing = 16;
            layout.childForceExpandWidth = false;
            // "2 de 4" cabe junto al origen; "2 de 4 decisiones del mes" no (la etiqueta no corta palabras).
            bool longBatch = card.Batch.Length > ShortBatch;
            if (card.Batch.Length > 0 && !longBatch)
            {
                Pieces.MomentTag(row, card.Batch, brand.Screen, brand.Ink);
            }

            if (origin != null)
            {
                DrawOriginSeal(row, origin, brand);
            }

            if (row.childCount == 0)
            {
                row.gameObject.SetActive(false);
            }

            if (longBatch)
            {
                Pieces.MomentTag(body, card.Batch, brand.Screen, brand.Ink);
            }
        }

        /// <summary>
        /// Quién y dónde, para un momento sin app: su cara de carnet, el titular y, si es grave, la
        /// franja "Última hora" con la ficha de cuándo, dónde y con quién. Si es un error que vuelve,
        /// el recorte del día en que empezó.
        /// </summary>
        private void DrawMomentIdentity(RectTransform body, LifePresenter presenter, EventView pending, MomentCardView card, AppBrand brand, bool photo)
        {
            if (photo)
            {
                // La foto de arriba ya dice dónde es y si es última hora.
            }
            else if (pending.IsGrave)
            {
                // Última hora: la franja roja y la hora grande del paquete ("hora"), en letra normal.
                RectTransform alert = Pieces.Line(body, "Ultima hora");
                HorizontalLayoutGroup alertLayout = alert.GetComponent<HorizontalLayoutGroup>();
                alertLayout.spacing = 20;
                alertLayout.childAlignment = TextAnchor.MiddleLeft;
                alertLayout.childForceExpandWidth = false;
                Pieces.MomentTag(alert, presenter.Text("ui.ultima_hora").ToUpperInvariant(), Theme.Bad, Theme.BreakingInk);
                if (!string.IsNullOrEmpty(pending.Hour))
                {
                    UiFactory.Label(alert, pending.Hour!, TextSize.Title, brand.Bad, FontStyles.Bold, Face.Mono);
                }
            }
            else if (card.Seal.Length > 0 && card.AppId.Length == 0)
            {
                // El sello del lugar: con su dibujo y su nombre se sabe de qué se trata sin leer.
                // Lleva el nombre del lugar, así no se repite al lado de la persona.
                SealTag(body, card, pending.Place);
            }
            else if (card.AppId.Length > 0 && pending.PersonId.HasValue && CardLogoId(card) is string appLogo)
            {
                // La carta de una app con alguien (pedirle permiso a tu mamá en Vitrina): su cara va abajo
                // y el logo de la app arriba, para saber de qué app se trata sin leer.
                RectTransform appLine = Pieces.Line(body, "App");
                appLine.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                CardLogo(appLine, card, appLogo, AppTagSize);
            }

            RectTransform head = Pieces.Line(body, "Quien y que");
            HorizontalLayoutGroup headLayout = head.GetComponent<HorizontalLayoutGroup>();
            headLayout.childAlignment = TextAnchor.UpperLeft;
            headLayout.spacing = 22;
            if (pending.PersonId.HasValue)
            {
                _courtPhotos ??= new PeoplePhotos(transform);
                Pieces.Carnet(head, _courtPhotos.Of(presenter, pending.PersonId.Value), CardFaceWidth);
            }
            else if (card.AppId.Length > 0 && CardLogoId(card) is string logoId)
            {
                // La carta de una app (crear la cuenta en Vitrina sin la edad): el logo de esa app la identifica.
                CardLogo(head, card, logoId, CardFaceWidth);
            }

            RectTransform words = Pieces.Stack(head, "Titular", 8);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            var where = new List<string>();
            bool placeInSeal = !pending.IsGrave && card.Seal.Length > 0 && card.AppId.Length == 0;
            if (pending.Place != null && !photo && !placeInSeal)
            {
                where.Add(pending.Place);
            }

            if (pending.HappenedEarlier)
            {
                // Una tanda junta lo de varios meses: ahí sí se dice cuándo fue.
                where.Add(card.Kicker.Split(new[] { " · " }, System.StringSplitOptions.None)[0]);
            }

            if (pending.Person != null)
            {
                where.Add(pending.Person);
            }

            if (where.Count > 0)
            {
                UiFactory.Label(words, string.Join(" · ", where), TextSize.Note, brand.MutedInk, FontStyles.Bold);
            }

            // La pregunta es lo más grande de la carta.
            UiFactory.Label(words, pending.Text, pending.Text.Length <= ShortQuestion ? TextSize.Title : pending.Text.Length <= LongQuestion ? TextSize.Subtitle : TextSize.Emphasis, brand.Ink, FontStyles.Normal, Face.Title);

            if (pending.Watching != null)
            {
                UiFactory.Label(body, pending.Watching, TextSize.Note, brand.MutedInk, FontStyles.Italic);
            }

            if (pending.Origin != null)
            {
                // El título ya va arriba, en el sello "Viene de": aquí solo el recorte (sin repetirlo).
                DrawOrigin(body, pending.Origin, withTitle: false);
            }
        }

        /// <summary>El logo de la app de la carta: el de tu banco si es su app, o el de la que imita si es falsa.</summary>
        private static string? CardLogoId(MomentCardView card) =>
            card.AppImitates.Length > 0 ? AppLogos.ForApp(card.AppImitates, card.AppBrand) : AppLogos.ForApp(card.AppId, card.AppBrand);

        /// <summary>Dibuja el logo de la carta; la app falsa (Vitrina, idea 4) con su logo casi igual.</summary>
        private static void CardLogo(Transform parent, MomentCardView card, string logoId, float size)
        {
            if (card.AppImitates.Length > 0)
            {
                Pieces.FakeAppLogo(parent, logoId, size);
            }
            else
            {
                Pieces.AppLogo(parent, logoId, size);
            }
        }

        /// <summary>El sello del lugar del momento (💼 Tu pega), con el color de su lugar.</summary>
        private static RectTransform SealTag(Transform parent, MomentCardView card, string? place = null)
        {
            RectTransform seal = Pieces.MomentTag(parent, place ?? card.Seal, Theme.Seal(card.SealKind), Theme.SealInk);
            HorizontalLayoutGroup layout = seal.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 10;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.padding = new RectOffset(14, 18, 8, 8);
            Pieces.EmojiIcon(seal, card.SealIcon, SealIcon).transform.SetAsFirstSibling();
            return seal;
        }

        /// <summary>
        /// La invitación del grupo como carta de Mensajito (carta A): el logo, el grupo con sus caras y
        /// la burbuja de quien invita. Con solo ver el verde, el logo y las caras se entiende que es el
        /// grupo que te invita a salir.
        /// </summary>
        private void DrawGroupIdentity(RectTransform body, LifePresenter presenter, NightInvitationView invitation, AppBrand brand)
        {
            _courtPhotos ??= new PeoplePhotos(transform);
            RectTransform head = Pieces.Line(body, "El grupo");
            HorizontalLayoutGroup row = head.GetComponent<HorizontalLayoutGroup>();
            row.spacing = 18;
            row.childAlignment = TextAnchor.MiddleLeft;
            Pieces.AppLogo(head, brand.Id, Pieces.AppBarLogo);
            RectTransform names = Pieces.Stack(head, "Nombre", 4);
            names.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(names, invitation.Group, TextSize.Body, brand.Ink, FontStyles.Bold);
            UiFactory.Label(names, invitation.Members, TextSize.Note, brand.FadedInk, FontStyles.Normal, Face.Mono);

            RectTransform faces = Pieces.Line(body, "Caras");
            faces.GetComponent<HorizontalLayoutGroup>().spacing = 12;
            faces.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            foreach (int id in invitation.FaceIds)
            {
                Pieces.Carnet(faces, _courtPhotos.Of(presenter, id), GroupFaceWidth);
            }

            Texture? face = invitation.FromId.HasValue ? _courtPhotos.Of(presenter, invitation.FromId.Value) : null;
            Pieces.ChatBubble(body, face, invitation.From, invitation.Message, Theme.ChatGreen, Theme.MensajitoCardBubble, Theme.MensajitoCardBubbleInk, false);

            if (invitation.MonthNights.Length > 0)
            {
                UiFactory.Label(body, invitation.MonthNights, TextSize.Note, brand.FadedInk, FontStyles.Normal, Face.Mono);
            }
        }

        /// <summary>
        /// Las respuestas: cada una en su caja con ícono, nombre corto y precio. La tocada se abre con
        /// lo que te cambia; la que te conviene lo dice. Abajo, "Responder así las próximas veces" (si
        /// se puede) y el botón que confirma: un toque equivocado no cuenta.
        /// </summary>
        private void DrawMomentChoices(RectTransform body, RectTransform footer, LifePresenter presenter, EventView pending, MomentCardView card, AppBrand brand,
            NightInvitationView? invitation)
        {
            // "Esto se recuerda" va pegado a la pregunta: habla de esta decisión. Suelto arriba parecía
            // el título de algo que no estaba.
            string question = presenter.Text("ui.carta.que_respondes");
            if (pending.Remembered)
            {
                question += " · " + presenter.Text("ui.evento.se_recuerda");
            }

            Color chosen = invitation != null ? brand.SectionInk : Theme.MomentChosen;
            UiFactory.Label(body, KeepTogether(question), TextSize.Body, brand.MutedInk, FontStyles.Bold);
            for (int i = 0; i < card.Choices.Count; i++)
            {
                int index = i;
                MomentChoiceView choice = card.Choices[i];
                bool open = i == _momentPick;
                RectTransform box = Pieces.MomentBox(body, open ? Color.Lerp(brand.Screen, chosen, 0.07f) : brand.Screen, open ? chosen : brand.Border,
                    choice.Recommended ? brand.Accent : (Color?)null);
                Button touch = box.gameObject.AddComponent<Button>();
                touch.transition = Selectable.Transition.None;
                touch.onClick.AddListener(() =>
                {
                    if (_momentPick == index)
                    {
                        return;
                    }

                    Sounds.Play(Sound.PencilTap);
                    _momentPick = index;
                    RebuildMomentCard(presenter);
                });

                RectTransform line = Pieces.Line(box, "Nombre y precio");
                HorizontalLayoutGroup lineLayout = line.GetComponent<HorizontalLayoutGroup>();
                lineLayout.spacing = 18;
                lineLayout.childAlignment = TextAnchor.MiddleLeft;
                if (choice.Icon.Length > 0)
                {
                    Pieces.EmojiIcon(line, choice.Icon, ChoiceIcon);
                }

                TextMeshProUGUI title = UiFactory.Label(line, choice.Title, TextSize.Body, brand.Ink, FontStyles.Bold);
                title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                // Lo que cuesta: el reloj rosa con el tiempo libre que pide y, al lado, la plata.
                if (choice.FreeTime.Length > 0)
                {
                    Pieces.FreeTimeChip(line, choice.FreeTime);
                }

                if (choice.Price.Length > 0)
                {
                    TextMeshProUGUI price = UiFactory.Label(line, choice.Price, TextSize.Body, brand.Ink, FontStyles.Bold, Face.Mono);
                    price.alignment = TextAlignmentOptions.Right;
                    price.textWrappingMode = TextWrappingModes.NoWrap;
                }

                var tags = new List<string>();
                if (choice.Intuition)
                {
                    tags.Add(presenter.Text("ui.carta.intuicion"));
                }

                if (choice.Urgent)
                {
                    tags.Add(presenter.Text("ui.urgente").ToUpperInvariant());
                }

                if (tags.Count > 0)
                {
                    UiFactory.Label(box, string.Join(" · ", tags), TextSize.Note, choice.Urgent ? brand.Bad : brand.SectionInk, FontStyles.Bold, Face.Mono);
                }

                if (choice.Risk.Length > 0)
                {
                    // Idea 16: si puede salir mal, se dice antes de elegir (con el signo escrito, no solo el color).
                    UiFactory.Label(box, "! " + choice.Risk, TextSize.Note, brand.Bad, FontStyles.Bold, Face.Mono);
                }

                if (!open)
                {
                    continue;
                }

                if (choice.Detail.Length > 0)
                {
                    UiFactory.Label(box, choice.Detail, TextSize.Note, brand.MutedInk);
                }

                Pieces.MomentChips(box, choice.Gains, choice.Losses);
                if (choice.NoticedBy.Length > 0)
                {
                    UiFactory.Label(box, choice.NoticedBy, TextSize.Note, brand.MutedInk, FontStyles.Italic);
                }

                if (choice.Quiz)
                {
                    UiFactory.Label(box, presenter.Text("ui.tarea.saber.preguntas"), TextSize.Note, brand.MutedInk, FontStyles.Italic);
                }
            }

            if (card.AllowsRule)
            {
                // Idea 63: responder así solo la próxima vez que pase. Se marca con ✓ escrito, no solo con color.
                // Una línea chica, del alto del dado (revisión crítica del 15-12-2026: como botón grande
                // ocupaba dos líneas y tapaba la primera respuesta).
                RectTransform alwaysRow = UiFactory.Child(footer, "Responder así siempre");
                alwaysRow.gameObject.AddComponent<LayoutElement>().minHeight = DiceHeight;
                HorizontalLayoutGroup alwaysLayout = alwaysRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                alwaysLayout.childAlignment = TextAnchor.MiddleCenter;
                alwaysLayout.childControlWidth = true;
                alwaysLayout.childControlHeight = true;
                alwaysLayout.childForceExpandWidth = true;
                alwaysLayout.childForceExpandHeight = false;
                Image alwaysBack = alwaysRow.gameObject.AddComponent<Image>();
                alwaysBack.color = Color.clear;
                Button always = alwaysRow.gameObject.AddComponent<Button>();
                always.targetGraphic = alwaysBack;
                always.onClick.AddListener(() =>
                {
                    _momentAlways = !_momentAlways;
                    RebuildMomentCard(presenter);
                });
                TextMeshProUGUI alwaysLabel = UiFactory.Label(alwaysRow, (_momentAlways ? "[✓] " : "[  ] ") + presenter.Text("ui.carta.siempre"), TextSize.Note, brand.MutedInk, FontStyles.Normal, Face.Mono);
                alwaysLabel.alignment = TextAlignmentOptions.Center;
                alwaysLabel.raycastTarget = false;
            }

            RectTransform act = UiFactory.Child(footer, "Dado y botón");
            Across(act, 24, TextAnchor.MiddleCenter);
            if (card.Choices.Count > 1)
            {
                // El dado (de BitLife): elige una al azar y la deja marcada; igual confirmas tú.
                Pieces.DiceSquare(act, brand.Ink, brand.Screen, () =>
                {
                    int rolled = _monthCardMode ? presenter.RollMonthCardDice() : presenter.RollDice();
                    if (rolled >= 0)
                    {
                        Sounds.Play(Sound.PencilTap);
                        _momentPick = rolled;
                        RebuildMomentCard(presenter);
                    }
                });
            }

            if (_momentPick < 0)
            {
                TextMeshProUGUI hint = UiFactory.Label(act, presenter.Text("ui.carta.elige"), TextSize.Body, brand.MutedInk);
                hint.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                return;
            }

            MomentChoiceView picked = card.Choices[_momentPick];
            Button confirm = Pieces.AppButton(act, brand, presenter.Text("ui.carta.responder"), true, () => AnswerMoment(presenter, pending, card, picked, invitation, footer, brand));
            confirm.GetComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>
        /// Une con espacios que no se cortan las palabras de cada parte ("29 años", "Tiempo libre 12"):
        /// la línea solo puede saltar en los " · " (revisión crítica del 15-12-2026: "29 / años" quedaba
        /// partido en dos líneas).
        /// </summary>
        private static string KeepTogether(string line) =>
            string.Join(" · ", line.Split(new[] { " · " }, System.StringSplitOptions.None).Select(part => part.Replace(' ', '\u00A0')));

        /// <summary>
        /// El sello "Viene de" (idea A de la tanda 3, aprobada por Isaias el 12-12-2026): arriba de la
        /// carta, con el logo de la app donde empezó (Instante, Flechazo) si fue en una, para que se
        /// entienda sin leer que esta decisión es consecuencia de algo que hiciste. El detalle (cuándo,
        /// con quién, qué pasó) va en el recorte de abajo.
        /// </summary>
        /// <summary>
        /// Si la primera respuesta no se ve entera sin bajar (texto largo, recorte con foto), la carta
        /// baja sola lo justo para mostrarla: arriba queda lo de menos (cuándo, el dado, lo que tienes).
        /// Al rearmarla por tocar otra respuesta, vuelve a donde la dejaste. Se mide un cuadro después,
        /// con la carta ya armada por Unity (antes las medidas aún no son las finales).
        /// </summary>
        private IEnumerator ScrollToFirstChoice(RectTransform body, RectTransform viewport, int firstChoice, float? keptScroll)
        {
            yield return null;
            if (body == null || viewport == null)
            {
                yield break; // La carta ya se cerró.
            }

            Canvas.ForceUpdateCanvases();
            float room = Mathf.Max(0f, body.rect.height - viewport.rect.height);
            if (keptScroll.HasValue)
            {
                body.anchoredPosition = new Vector2(0f, Mathf.Clamp(keptScroll.Value, 0f, room));
                yield break;
            }

            if (firstChoice >= body.childCount)
            {
                yield break;
            }

            var corners = new Vector3[4];
            ((RectTransform)body.GetChild(firstChoice)).GetWorldCorners(corners);
            float choiceBottom = corners[0].y;
            viewport.GetWorldCorners(corners);
            float viewBottom = corners[0].y;
            float scale = Mathf.Max(viewport.lossyScale.y, 0.0001f);
            float hidden = (viewBottom - choiceBottom) / scale + ChoicePeekMargin;
            if (hidden > 0f)
            {
                body.anchoredPosition = new Vector2(0f, Mathf.Min(body.anchoredPosition.y + hidden, room));
            }
        }

        private void DrawOriginSeal(RectTransform row, SeedOriginView origin, AppBrand brand)
        {
            RectTransform seal = Pieces.MomentTag(row, origin.Title, brand.Screen, brand.Ink);
            HorizontalLayoutGroup sealLayout = seal.GetComponent<HorizontalLayoutGroup>();
            sealLayout.spacing = 10;
            sealLayout.childAlignment = TextAnchor.MiddleLeft;
            string? logo = origin.AppId == null ? null : AppLogos.ForApp(origin.AppId);
            if (logo != null)
            {
                Pieces.AppLogo(seal, logo, OriginLogo).SetAsFirstSibling();
            }
        }

        /// <summary>
        /// La carta chica del mes que sigue, al centro como todas las decisiones (regla de Isaias del
        /// 11-12-2026): franja de la que te conviene, dado, lo que cambia cada respuesta y "2 de 4".
        /// Devuelve false si ya no quedan cartas.
        /// </summary>
        private bool ShowMonthCard(LifePresenter presenter)
        {
            IReadOnlyList<DecisionCardView> cards = presenter.DecisionCards();
            MomentCardView? card = presenter.MonthCard(_cardsAnswered, _cardsTotal);
            if (card == null || cards.Count == 0 || card.Choices.Count == 0)
            {
                _monthCardMode = false;
                return false;
            }

            CloseMomentCard();
            _monthCardMode = true;
            _momentKey = "carta|" + card.EventId + "|" + _cardsAnswered;
            _momentAlways = false;
            _momentPeek = false;
            _momentPick = -1;
            for (int i = 0; i < card.Choices.Count; i++)
            {
                if (card.Choices[i].Recommended)
                {
                    _momentPick = i;
                    break;
                }
            }

            BuildMomentCard(presenter, cards[0].Moment, card, true);
            return true;
        }

        /// <summary>Vuelve a armar la carta abierta con lo que cambió (la respuesta tocada, el dado, la casilla).</summary>
        private void RebuildMomentCard(LifePresenter presenter)
        {
            if (_monthCardMode)
            {
                IReadOnlyList<DecisionCardView> cards = presenter.DecisionCards();
                MomentCardView? monthCard = presenter.MonthCard(_cardsAnswered, _cardsTotal);
                if (monthCard == null || cards.Count == 0)
                {
                    CloseMomentCard();
                    return;
                }

                BuildMomentCard(presenter, cards[0].Moment, monthCard, false);
                return;
            }

            MomentCardView? card = presenter.MomentCard();
            EventView? pending = presenter.Snapshot().PendingEvent;
            if (card == null || pending == null)
            {
                CloseMomentCard();
                return;
            }

            BuildMomentCard(presenter, pending, card, false);
        }

        /// <summary>
        /// Responde: en la carta de Mensajito tu respuesta sale primero como burbuja tuya (idea 62) y
        /// la carta se va al rato; en las demás se va al tiro. Lo respondido queda para "Lo que pasó".
        /// </summary>
        private void AnswerMoment(LifePresenter presenter, EventView pending, MomentCardView card, MomentChoiceView picked, NightInvitationView? invitation,
            RectTransform footer, AppBrand brand)
        {
            if (picked.Quiz)
            {
                CloseMomentCard();
                OpenTaskQuiz();
                return;
            }

            if (_monthCardMode)
            {
                // Una carta chica del mes: se responde y llega la que sigue (o se cierra el mes).
                CloseMomentCard();
                Sounds.Play(Sound.PageTurn);
                presenter.ChooseCard(0, picked.Position);
                _cardsAnswered++;
                ShowNextCard(presenter);
                return;
            }

            _whatHappened.Add(new MomentDone(picked, pending, invitation, _momentAlways, presenter.MomentScene()));
            bool always = _momentAlways && card.AllowsRule;
            int option = picked.Position;
            if (invitation != null && Application.isPlaying && Moves.Enabled)
            {
                Sounds.Play(Sound.PencilTap);
                RectTransform mine = Pieces.ChatBubble(footer, null, string.Empty, (picked.Icon.Length > 0 ? picked.Icon + " " : string.Empty) + picked.Title,
                    brand.Accent, brand.Pay, brand.PayInk, true);
                mine.SetAsFirstSibling();
                Moves.FadeIn(mine.gameObject, 0.2f);
                Moves.Run(mine.gameObject, 0.01f, t =>
                {
                    if (t >= 1f && _momentLayer != null)
                    {
                        FinishAnswer(pending, option, always);
                    }
                }, 0.8f);
                return;
            }

            FinishAnswer(pending, option, always);
        }

        /// <summary>Responde la carta abierta con una opción, como si la tocaras, para las capturas de "Lo que pasó".</summary>
        public void AnswerMomentForCapture(int option)
        {
            LifePresenter presenter = _presenter!;
            MomentCardView? card = presenter.MomentCard();
            EventView? pending = presenter.Snapshot().PendingEvent;
            if (card == null || pending == null || option < 0 || option >= card.Choices.Count)
            {
                return;
            }

            _whatHappened.Add(new MomentDone(card.Choices[option], pending, presenter.NightInvitation(), false, presenter.MomentScene()));
            FinishAnswer(pending, card.Choices[option].Position, false);
        }

        /// <summary>Responde la carta abierta y la deja dada vuelta (idea 15), para la captura del reverso.</summary>
        public void FlipMomentForCapture(int option)
        {
            _flipForCapture = true;
            try
            {
                AnswerMomentForCapture(option);
            }
            finally
            {
                _flipForCapture = false;
            }
        }

        /// <summary>Si la carta se da vuelta aunque el juego no esté corriendo (solo para la captura).</summary>
        private bool _flipForCapture;

        private void FinishAnswer(EventView pending, int option, bool always)
        {
            // La tarea del mes que se responde, para saber después cómo salió (idea 16).
            string? taskId = _presenter!.PendingTaskId();
            bool flip = (_flipForCapture || (Application.isPlaying && Moves.Enabled)) && _momentLayer != null && _whatHappened.Count > 0;
            RectTransform? front = flip ? _momentLayer!.Find("Marco") as RectTransform : null;
            if (front == null)
            {
                CloseMomentCard();
                if (pending.IsGrave)
                {
                    ShowStamp();
                }
            }

            LifeSnapshot before = _presenter!.Snapshot();
            if (always)
            {
                _presenter.ChooseAlways(option);
                if (_whatHappened.Count > 0)
                {
                    _whatHappened[_whatHappened.Count - 1].RuleKey = _presenter.Rules().LastOrDefault()?.Key;
                }
            }
            else
            {
                _presenter.Choose(option);
            }

            if (taskId != null && _whatHappened.Count > 0)
            {
                _whatHappened[_whatHappened.Count - 1].Outcome = _presenter.TaskOutcome(taskId);
            }

            RememberStep(before, 0);
            _checkMonth = true;
            _monthWeeks = 0;
            Save();
            if (front != null)
            {
                // Idea 15: la carta gira una vez y por detrás dice lo que pasó, antes de volver al 3D.
                FlipMomentCard(front, _whatHappened[_whatHappened.Count - 1], pending);
                return;
            }

            Refresh();
            OpenWaitingApp();
        }

        /// <summary>Si la carta era por los permisos de una app que tocaste, la app se abre al responder.</summary>
        private void OpenWaitingApp()
        {
            string? app = _phone.WaitingApp;
            _phone.WaitingApp = null;
            if (app != null && !_capturing && _presenter!.Phase == LifePhase.Living)
            {
                _phone.ShowApp(_presenter, app, -1);
            }
        }

        /// <summary>
        /// Idea 15 (de las cartas de Reigns y Slay the Spire, aprobada por Isaias el 13-12-2026): al
        /// confirmar, la carta se cierra de lado, se da vuelta y por detrás muestra lo que pasó (la
        /// respuesta, cómo salió si podía salir mal, lo que te cambió y su timbre). Gira una sola vez
        /// y corto; con el movimiento apagado no gira y se pasa directo a "Lo que pasó" bajo el 3D.
        /// Se cierra con "Seguir" o tocando el fondo, sin apuro.
        /// </summary>
        private void FlipMomentCard(RectTransform front, MomentDone done, EventView pending)
        {
            Sounds.Play(Sound.PageTurn);
            Moves.Run(front.gameObject, FlipHalf, t =>
            {
                front.localScale = new Vector3(Mathf.Max(0.001f, 1f - t), 1f, 1f);
                if (t < 1f || _momentLayer == null)
                {
                    return;
                }

                RectTransform back = BuildMomentBack(done);
                back.localScale = new Vector3(0.001f, 1f, 1f);
                front.gameObject.SetActive(false);
                Moves.Run(back.gameObject, FlipHalf, u => back.localScale = new Vector3(Mathf.Max(0.001f, u), 1f, 1f));
            });

            void Leave()
            {
                CloseMomentCard();
                if (pending.IsGrave)
                {
                    ShowStamp();
                }

                Refresh();
                OpenWaitingApp();
            }

            Button shade = _momentLayer!.GetComponent<Button>();
            shade.onClick.RemoveAllListeners();
            shade.onClick.AddListener(Leave);
            _momentLeave = Leave;
        }

        /// <summary>Lo que hace "Seguir" en el reverso de la carta (cerrarla y volver al 3D).</summary>
        private System.Action? _momentLeave;

        /// <summary>El reverso de la carta: lo que pasó con la respuesta elegida.</summary>
        private RectTransform BuildMomentBack(MomentDone done)
        {
            LifePresenter presenter = _presenter!;
            AppBrand brand = Theme.MomentCard;
            RectTransform frame = UiFactory.Child(_momentLayer!, "Reverso");
            frame.anchorMin = new Vector2(0f, 0.5f);
            frame.anchorMax = new Vector2(1f, 0.5f);
            frame.pivot = new Vector2(0.5f, 0.5f);
            frame.offsetMin = new Vector2(CardMargin, 0f);
            frame.offsetMax = new Vector2(-CardMargin, 0f);
            RectTransform body = UiFactory.Column(frame, "Reverso por dentro", 40, 20, Theme.MomentBack);
            body.anchorMin = new Vector2(0f, 0.5f);
            body.anchorMax = new Vector2(1f, 0.5f);
            body.pivot = new Vector2(0.5f, 0.5f);
            body.offsetMin = Vector2.zero;
            body.offsetMax = Vector2.zero;
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TextMeshProUGUI title = UiFactory.Label(body, presenter.Text("ui.lo_que_paso.titulo").ToUpperInvariant(), TextSize.Note, brand.FadedInk, FontStyles.Bold, Face.Mono);
            title.characterSpacing = 4f;
            // La primera línea deja el alto del timbre, que va encima a la derecha: así no tapa a nadie.
            title.gameObject.AddComponent<LayoutElement>().minHeight = BackStampRow;
            title.alignment = TextAlignmentOptions.MidlineLeft;

            _courtPhotos ??= new PeoplePhotos(transform);
            RectTransform head = Pieces.Line(body, "Respuesta");
            HorizontalLayoutGroup headLayout = head.GetComponent<HorizontalLayoutGroup>();
            headLayout.spacing = 18;
            headLayout.childAlignment = TextAnchor.MiddleLeft;
            foreach (int id in done.FaceIds.Take(1))
            {
                Pieces.Carnet(head, _courtPhotos.Of(presenter, id), DoneFaceWidth);
            }

            if (done.Choice.Icon.Length > 0)
            {
                Pieces.EmojiIcon(head, done.Choice.Icon, ChoiceIcon);
            }

            RectTransform words = Pieces.Stack(head, "Que elegiste", 6);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (done.Where.Length > 0)
            {
                UiFactory.Label(words, done.Where, TextSize.Note, brand.FadedInk, FontStyles.Normal, Face.Mono);
            }

            UiFactory.Label(words, done.Choice.Title, TextSize.Emphasis, brand.Ink, FontStyles.Bold, Face.Title);
            if (done.Choice.Detail.Length > 0)
            {
                UiFactory.Label(body, done.Choice.Detail, TextSize.Body, brand.MutedInk);
            }

            DoneChips(body, done);

            string stamp = done.Outcome?.Stamp ?? (done.Choice.Price.Length > 0 ? presenter.Text("ui.lo_que_paso.timbre") : string.Empty);
            if (stamp.Length > 0)
            {
                bool bad = done.Outcome != null && !done.Outcome.Good;
                RectTransform hit = Pieces.Stamp(body, stamp, new Vector2(1f, 1f), new Vector2(-36f, -40f), bad ? Theme.Bad : Theme.Good, Theme.StampBack, Face.Mono);
                Moves.StampHit(hit, FlipHalf + 0.1f);
            }

            Pieces.AppButton(body, brand, presenter.Text("ui.carta.seguir"), true, () => _momentLeave?.Invoke());
            return frame;
        }
    }
}
