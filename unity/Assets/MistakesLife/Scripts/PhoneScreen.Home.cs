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
    /// El inicio del celular (apps del celular, PR 1, opción A aprobada por Isaias el 27-12-2026:
    /// https://claude.ai/artifact/9YMkJQdqZcbPKzzGZxq9H8, "Celular A"). Antes era un fondo liso con
    /// la fecha y las apps; ahora es un celular de verdad: de fondo la foto en 3D de lo que más te
    /// marcó este año (o tu casa), arriba quién te escribió en Mensajito con su cara y el último
    /// correo, y las apps con su nombre en blanco sobre la foto. El ícono de Vitrina lleva una
    /// flecha de bajar (idea 7) y el globo llega hasta "9+" (idea 22). En tu primer celular sale una
    /// vez la carta de Vitrina ("aquí bajas tus apps"). Aquí no se decide nada de la vida: solo se
    /// dibuja lo que da <see cref="LifePresenter.PhoneHome"/>. Accesible: la letra blanca va sobre
    /// un velo oscuro (4,5:1), lo tocable tiene el alto de un botón y nada parpadea.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        private const float WidgetLogo = 52f;
        private const float WidgetFace = 104f;
        private const float WidgetSmallFace = 60f;
        private const float MailLogo = 88f;
        private const float StoreArrow = 60f;
        private const float WelcomeLogo = 96f;
        private const float WelcomeBigLogo = 150f;

        /// <summary>El fondo con la foto de tu vida y su velo (solo en el inicio).</summary>
        private RectTransform? _wall;

        /// <summary>La carta de la primera vez de Vitrina, encima de todo (solo en el inicio).</summary>
        private RectTransform? _welcome;

        /// <summary>El estudio de la foto del fondo: casi cuadrada, como las de Tus 17 años; se recorta a lo alto del celular.</summary>
        private YearPhotos? _wallPhotos;

        /// <summary>
        /// La pantalla de inicio: la foto de tu vida de fondo, el mes y dónde es la foto, los avisos de
        /// Mensajito y del correo, las apps en filas de cuatro y las primeras cuatro en el dock.
        /// </summary>
        private void DrawHome()
        {
            LifePresenter presenter = _presenter!;
            PhoneView phone = presenter.Phone();
            PhoneHomeView? home = presenter.PhoneHome();
            Prepare(home: true, title: string.Empty, back: null);
            Image dockImage = _dock.GetComponent<Image>();
            dockImage.color = home != null ? Theme.PhoneWallGlass : Theme.PhoneDock;

            if (home == null)
            {
                DrawHomeWithoutPhone(presenter, phone);
                return;
            }

            Wallpaper(home);
            HomeHeading(presenter, home);
            if (home.Writer != null)
            {
                ChatWidget(presenter, home);
            }

            if (home.Mail != null)
            {
                MailWidget(presenter, home);
            }

            Space(_body, 12f);

            // Las primeras cuatro van al dock; las demás, en filas sobre la foto.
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

            // Ordenar queda abajo y chico: se usa poco, y arriba tapaba los avisos.
            if (phone.Apps.Count > 1)
            {
                Space(_body, 8f);
                ArrangeBar(phone);
            }
            else
            {
                _arranging = false;
                _picked = null;
            }

            if (home.WelcomeVitrina && !_arranging)
            {
                WelcomeVitrina(presenter);
            }
        }

        /// <summary>Sin celular: la fecha y, si tienes correo, solo el correo (se lee en el computador de la casa).</summary>
        private void DrawHomeWithoutPhone(LifePresenter presenter, PhoneView phone)
        {
            _arranging = false;
            _picked = null;
            TextMeshProUGUI date = UiFactory.Label(_body, presenter.Snapshot().DateLabel, TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
            date.alignment = TextAlignmentOptions.Center;
            Space(_body, 40f);
            TextMeshProUGUI note = UiFactory.Label(_body, presenter.Text(phone.HasMail ? "ui.celular.solo_correo" : "ui.celular.sin_nada"), TextSize.Body, Theme.Ink);
            note.alignment = TextAlignmentOptions.Center;
            if (!phone.HasMail)
            {
                _dock.gameObject.SetActive(false);
                return;
            }

            string? mailLogo = AppLogos.ForApp(AppView.MailAppId);
            Icon(_dock, AppView.MailAppId, presenter.Text(AppView.MailAppId), phone.UnreadMail, DrawInbox, logoId: mailLogo,
                opening: (icon, go) => OpenWithEntrance(icon, mailLogo, go));
            FillRow(_dock, 1);
        }

        /// <summary>Una app del inicio; la de Vitrina lleva además la flecha de bajar (idea 7: se entiende que es la tienda).</summary>
        private void AddApp(RectTransform row, AppView app)
        {
            RectTransform icon = AppIcon(row, app);
            if (app.AppId == VitrinaScreen.AppId && !_arranging)
            {
                StoreArrowBadge(icon);
            }
        }

        /// <summary>La flecha de bajar en la esquina de abajo a la derecha del ícono de Vitrina, en un cuadrito amarillo.</summary>
        private static void StoreArrowBadge(RectTransform icon)
        {
            RectTransform badge = UiFactory.Child(icon, "Flecha de bajar");
            badge.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(1f, 0f);
            badge.sizeDelta = new Vector2(StoreArrow, StoreArrow);
            badge.anchoredPosition = new Vector2(14f, -10f);
            Image back = UiFactory.RoundedImage(badge.gameObject, Theme.PhoneStoreArrow);
            back.raycastTarget = false;
            Outline edge = badge.gameObject.AddComponent<Outline>();
            edge.effectColor = Theme.PhoneWallInk;
            edge.effectDistance = new Vector2(3f, -3f);
            Icons.Center(badge, "mitubo.abajo", StoreArrow * 0.8f, Theme.PhoneStoreArrowInk);
        }

        /// <summary>La foto de tu vida detrás de todo, recortada a lo alto del celular, con su velo oscuro encima.</summary>
        private void Wallpaper(PhoneHomeView home)
        {
            _wallPhotos ??= new YearPhotos(_parent, WallWidth, WallHeight, Theme.PhoneWallPhotoBack, WallLower) { ShowMark = false };
            _wall = UiFactory.Child(_screen, "Foto de tu vida");
            _wall.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            _wall.SetAsFirstSibling();
            UiFactory.Stretch(_wall);
            Image wallBack = _wall.gameObject.AddComponent<Image>();
            wallBack.color = Theme.PhoneWallPhotoBack;
            wallBack.raycastTarget = false;

            RectTransform photo = UiFactory.Child(_wall, "Foto");
            photo.anchorMin = photo.anchorMax = photo.pivot = new Vector2(0.5f, 0.5f);
            RawImage picture = photo.gameObject.AddComponent<RawImage>();
            picture.texture = _wallPhotos.Get(home.Wallpaper);
            picture.raycastTarget = false;
            // Toma todo el ancho y queda al centro: si llenara todo el alto, la persona salía gigante y cortada
            // (comparación con el boceto, 28-12). Arriba y abajo sigue el color del fondo de la foto.
            AspectRatioFitter fit = photo.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (float)WallWidth / WallHeight;

            RectTransform shade = UiFactory.Child(_wall, "Velo");
            UiFactory.Stretch(shade);
            Image veil = shade.gameObject.AddComponent<Image>();
            veil.color = Theme.PhoneWallShade;
            veil.raycastTarget = false;

            // Sobre la foto, la hora y la batería en blanco.
            _clock.color = Theme.PhoneWallInk;
            foreach ((Image Mark, Color Normal) entry in _statusMarks)
            {
                entry.Mark.color = Theme.PhoneWallInk;
            }
        }

        /// <summary>La foto de tu vida para la portada de Vitrina ("La vida te la pide"): la misma del fondo del celular.</summary>
        private Texture? VitrinaCover()
        {
            PhoneHomeView? home = _presenter?.PhoneHome();
            if (home == null)
            {
                return null;
            }

            _wallPhotos ??= new YearPhotos(_parent, WallWidth, WallHeight, Theme.PhoneWallPhotoBack, WallLower) { ShowMark = false };
            return _wallPhotos.Get(home.Wallpaper);
        }

        private const int WallWidth = 1080;
        private const int WallHeight = 1240;
        private const float WallLower = 0.25f;

        /// <summary>El mes grande a la izquierda y, a la derecha, dónde es la foto ("La plaza · con Tomás").</summary>
        private void HomeHeading(LifePresenter presenter, PhoneHomeView home)
        {
            RectTransform row = UiFactory.Child(_body, "Mes y foto");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16;
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            TextMeshProUGUI month = UiFactory.Label(row, presenter.Snapshot().DateLabel, TextSize.Title, Theme.PhoneWallInk, FontStyles.Bold, Face.Title);
            NoWrap(month);
            TextMeshProUGUI where = UiFactory.Label(row, home.Where, TextSize.Note, Theme.PhoneWallInk, FontStyles.Bold, Face.Mono);
            where.alignment = TextAlignmentOptions.BottomRight;
            NoWrap(where);
            where.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>
        /// El aviso de Mensajito: el logo y cuántos te esperan, la cara grande de quien te escribió con su
        /// mensaje y, abajo, las caras de los demás. Tocarlo abre esa conversación.
        /// </summary>
        private void ChatWidget(LifePresenter presenter, PhoneHomeView home)
        {
            ChatSummaryView writer = home.Writer!;
            PeoplePhotos photos = _peoplePhotos ??= new PeoplePhotos(_parent);
            RectTransform card = Widget("Aviso de Mensajito", Theme.PhoneWidget, () =>
                OpenWithEntrance(null, AppLogos.ForApp(ChatAppId), () => DrawConversation(writer.OtherId)));

            RectTransform top = WidgetRow(card, "Rotulo", 14f);
            string? logo = AppLogos.ForApp(ChatAppId);
            if (logo != null)
            {
                Pieces.AppLogo(top, logo, WidgetLogo);
            }

            string waiting = home.WaitingChats == 1 ? presenter.Text("ui.celular.widget.te_espera") : presenter.Text("ui.celular.widget.te_esperan", home.WaitingChats);
            TextMeshProUGUI kicker = UiFactory.Label(top, waiting.ToUpperInvariant(), TextSize.Note, Theme.PhoneWidgetChat, FontStyles.Bold, Face.Mono);
            NoWrap(kicker);
            kicker.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            RectTransform who = WidgetRow(card, "Quien escribe", 20f);
            Pieces.FaceShape(who, photos.Of(presenter, writer.OtherId), WidgetFace);
            RectTransform words = UiFactory.Column(who, "Mensaje", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            TextMeshProUGUI name = UiFactory.Label(words, writer.Name, TextSize.Body, Theme.PhoneWidgetInk, FontStyles.Bold);
            NoWrap(name);
            TextMeshProUGUI message = UiFactory.Label(words, writer.LastMessage, TextSize.Body, Theme.PhoneWidgetInk);
            message.maxVisibleLines = 2;
            message.overflowMode = TextOverflowModes.Ellipsis;

            if (home.OtherWriters.Count == 0)
            {
                return;
            }

            RectTransform others = WidgetRow(card, "Tambien te escribieron", 8f);
            foreach (ChatSummaryView other in home.OtherWriters)
            {
                Pieces.FaceShape(others, photos.Of(presenter, other.OtherId), WidgetSmallFace);
            }

            string also = home.OtherWriters.Count == 1 ? presenter.Text("ui.celular.widget.tambien_uno", FirstName(home.OtherWriters[0].Name))
                : presenter.Text("ui.celular.widget.tambien_dos", FirstName(home.OtherWriters[0].Name), FirstName(home.OtherWriters[1].Name));
            TextMeshProUGUI alsoLabel = UiFactory.Label(others, also, TextSize.Note, Theme.PhoneWidgetMuted);
            alsoLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            NoWrap(alsoLabel);
        }

        /// <summary>El aviso del correo: quién manda (su logo), cuántos sin leer, el asunto y Leer. Tocarlo abre ese correo.</summary>
        private void MailWidget(LifePresenter presenter, PhoneHomeView home)
        {
            MailView mail = home.Mail!;
            Action open = () => OpenWithEntrance(null, AppLogos.ForApp(AppView.MailAppId), () => DrawMessage(mail));
            RectTransform card = Widget("Aviso del correo", Theme.PhoneWidgetWarm, open);
            RectTransform row = WidgetRow(card, "Correo", 20f);
            Avatar(row, mail, YourBankId(), MailLogo);
            RectTransform words = UiFactory.Column(row, "Asunto", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            string count = home.UnreadMail == 1 ? presenter.Text("ui.celular.widget.correo_uno") : presenter.Text("ui.celular.widget.correo", home.UnreadMail);
            TextMeshProUGUI kicker = UiFactory.Label(words, count.ToUpperInvariant(), TextSize.Note, Theme.PhoneWidgetMuted, FontStyles.Bold, Face.Mono);
            NoWrap(kicker);
            TextMeshProUGUI subject = UiFactory.Label(words, mail.Subject, TextSize.Body, Theme.PhoneWidgetInk, FontStyles.Bold);
            subject.maxVisibleLines = 2;
            subject.overflowMode = TextOverflowModes.Ellipsis;
            TextMeshProUGUI sender = UiFactory.Label(words, mail.Sender, TextSize.Note, Theme.PhoneWidgetMuted);
            NoWrap(sender);

            Button read = UiFactory.MakeButton(row, presenter.Text("ui.celular.widget.leer"), Theme.PhoneWidgetButton, Theme.PhoneWidgetButtonInk, () => open(),
                TextSize.Note, UiFactory.MinButtonHeight, 24);
            Pieces.WithIcon(read, "celular.leer");
            LayoutElement readSize = read.GetComponent<LayoutElement>();
            readSize.flexibleWidth = 0;
            readSize.minWidth = readSize.preferredWidth = 220;
        }

        /// <summary>Una tarjeta de aviso sobre la foto: redondeada, de su color, toda tocable.</summary>
        private RectTransform Widget(string name, Color color, Action onClick)
        {
            RectTransform card = UiFactory.Column(_body, name, 26, 16, color);
            card.GetComponent<Image>().pixelsPerUnitMultiplier = 0.7f;
            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PencilTap);
                onClick();
            });
            return card;
        }

        private static RectTransform WidgetRow(RectTransform parent, string name, float spacing)
        {
            RectTransform row = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        /// <summary>
        /// La carta de la primera vez de Vitrina (idea del boceto "Vitrina primera vez"): sale una sola vez,
        /// en tu primer celular, encima del inicio con el fondo bloqueado. Dice qué es la tienda, con los
        /// logos de lo que hay y una cara de tu gente si alguien ya usa algo. "Entrar" abre Vitrina; "Ahora
        /// no" la cierra. Las dos la dan por vista.
        /// </summary>
        private void WelcomeVitrina(LifePresenter presenter)
        {
            _welcome = UiFactory.Child(_screen, "Carta de Vitrina");
            _welcome.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiFactory.Stretch(_welcome);
            Image block = _welcome.gameObject.AddComponent<Image>();
            block.color = Theme.Shade;

            RectTransform card = UiFactory.Column(_welcome, "Carta", 0, 0, Theme.VitrinaCard);
            card.anchorMin = new Vector2(0.05f, 0.5f);
            card.anchorMax = new Vector2(0.95f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.GetComponent<Image>().pixelsPerUnitMultiplier = 0.6f;
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform band = UiFactory.Child(card, "Logos");
            UiFactory.RoundedImage(band.gameObject, Theme.VitrinaAccent).pixelsPerUnitMultiplier = 0.6f;
            HorizontalLayoutGroup logos = band.gameObject.AddComponent<HorizontalLayoutGroup>();
            logos.padding = new RectOffset(24, 24, 36, 36);
            logos.spacing = 18;
            logos.childAlignment = TextAnchor.MiddleCenter;
            logos.childControlWidth = true;
            logos.childControlHeight = true;
            logos.childForceExpandWidth = false;
            logos.childForceExpandHeight = false;
            foreach (string appId in new[] { "app.instante", "app.mitubo", VitrinaScreen.AppId, "app.banco", "app.mensajito" })
            {
                string? logo = AppLogos.ForApp(appId);
                if (logo != null)
                {
                    Pieces.AppLogo(band, logo, appId == VitrinaScreen.AppId ? WelcomeBigLogo : WelcomeLogo);
                }
            }

            RectTransform inside = UiFactory.Column(card, "Dentro", 40, 22);
            UiFactory.Label(inside, presenter.Text("ui.vitrina.bienvenida.antetitulo").ToUpperInvariant(), TextSize.Note, Theme.VitrinaAccent, FontStyles.Bold, Face.Mono).characterSpacing = 4f;
            UiFactory.Label(inside, presenter.Text("ui.vitrina.bienvenida.titulo"), TextSize.Title, Theme.VitrinaInk, FontStyles.Bold, Face.Title);
            UiFactory.Label(inside, presenter.Text("ui.vitrina.bienvenida.texto"), TextSize.Body, Theme.VitrinaInk);

            // Una cara de tu gente si alguien ya usa algo de la tienda (lo que más mueve a bajar una app).
            VitrinaAppView? social = presenter.Vitrina()?.All.FirstOrDefault(a => a.People.Count > 0);
            if (social != null)
            {
                PeoplePhotos photos = _peoplePhotos ??= new PeoplePhotos(_parent);
                RectTransform people = UiFactory.Child(inside, "Tu gente");
                RoundedBack(people, Theme.VitrinaBack);
                HorizontalLayoutGroup line = people.gameObject.AddComponent<HorizontalLayoutGroup>();
                line.padding = new RectOffset(20, 20, 16, 16);
                line.spacing = 16;
                line.childAlignment = TextAnchor.MiddleLeft;
                line.childControlWidth = true;
                line.childControlHeight = true;
                line.childForceExpandWidth = false;
                line.childForceExpandHeight = false;
                Pieces.FaceShape(people, photos.Of(social.People[0]), WidgetSmallFace + 8f);
                List<string> names = social.People.Select(p => FirstName(p.Name)).ToList();
                string text = names.Count == 1 ? presenter.Text("ui.vitrina.usa", names[0], social.Name)
                    : names.Count == 2 ? presenter.Text("ui.vitrina.usan", names[0], names[1], social.Name)
                    : presenter.Text("ui.vitrina.usan_varios", names[0], names[1], names[2], social.Name);
                TextMeshProUGUI usesLabel = UiFactory.Label(people, text, TextSize.Note, Theme.VitrinaInk);
                usesLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            Pieces.WithIcon(UiFactory.MakeButton(inside, presenter.Text("ui.vitrina.bienvenida.entrar"), Theme.VitrinaAccent, Theme.VitrinaAccentInk, () =>
            {
                presenter.OpenedApp(VitrinaScreen.AppId);
                Sounds.Play(Sound.PencilTap);
                OpenWithEntrance(null, VitrinaScreen.LogoId, () => DrawVitrina(VitrinaScreen.Page.ForYou, string.Empty));
            }), "vitrina.bajar");
            Button later = UiFactory.MakeButton(inside, presenter.Text("ui.vitrina.bienvenida.ahora_no"), Theme.VitrinaBack, Theme.VitrinaAccent, () =>
            {
                presenter.OpenedApp(VitrinaScreen.AppId);
                DrawHome();
            }, TextSize.Body, UiFactory.MinButtonHeight, 24);
            later.GetComponentInChildren<TextMeshProUGUI>().fontStyle = FontStyles.Bold;
            Pieces.WithIcon(later, Icons.GoBack);
            TextMeshProUGUI once = UiFactory.Label(inside, presenter.Text("ui.vitrina.bienvenida.una_vez"), TextSize.Note, Theme.VitrinaMuted, FontStyles.Normal, Face.Mono);
            once.alignment = TextAlignmentOptions.Center;
        }

        private static void RoundedBack(RectTransform target, Color color)
        {
            UiFactory.RoundedImage(target.gameObject, color).raycastTarget = false;
        }

        /// <summary>Quita la foto de fondo y la carta de Vitrina: van solo en el inicio.</summary>
        private void ClearHomeLayers()
        {
            if (_wall != null)
            {
                UnityEngine.Object.Destroy(_wall.gameObject);
                _wall = null;
            }

            if (_welcome != null)
            {
                UnityEngine.Object.Destroy(_welcome.gameObject);
                _welcome = null;
            }
        }

        private static string FirstName(string name)
        {
            int space = name.IndexOf(' ');
            return space > 0 ? name.Substring(0, space) : name;
        }
    }
}
