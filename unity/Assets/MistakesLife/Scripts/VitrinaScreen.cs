#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Vitrina, la tienda de apps del celular (parte 2, bocetos aprobados por Isaias el 12-12-2026:
    /// https://claude.ai/artifact/52sCEe9ziauLT9QDYc5xXk). Funciona como una tienda real: todo es
    /// gratis y se baja si cumples lo que pide la app. Dos páginas y la ficha:
    /// "Para ti" (lo que tu vida te pide bajar, en grande, y lo que usa tu gente, con 2 o 3 caras en
    /// círculo, pedido de Isaias), "Todas las apps" (cuadros con su logo y lo que les falta) y la
    /// ficha de una app (lo que pide con ✓ o candado, tu gente y Bajar). Querer bajar una app sin la
    /// edad abre la carta al centro común (la decide la vida, no esta pantalla). Regla: aquí no se
    /// decide nada; se dibuja lo que da <see cref="LifePresenter.Vitrina"/>. Accesible: lo que
    /// cumples lleva ✓ y lo que falta un candado (nunca solo el color), todo lo tocable tiene el alto
    /// de un botón, nada parpadea.
    /// </summary>
    public static class VitrinaScreen
    {
        /// <summary>Id de la app.</summary>
        public const string AppId = AppStoreRules.AppId;

        /// <summary>Id de su logo (<see cref="AppLogos"/>).</summary>
        public const string LogoId = "vitrina";

        private const float BigLogo = 112f;
        private const float TileLogo = 104f;
        private const float FichaLogo = 156f;
        private const float FaceSize = 76f;
        private const float TapHeight = 104f;
        private const int Border = 3;

        /// <summary>Las páginas de Vitrina.</summary>
        public enum Page
        {
            ForYou,
            All,
            App,
        }

        /// <summary>Lo que el celular le presta a Vitrina para dibujarse.</summary>
        public sealed class Frame
        {
            public Frame(RectTransform body, LifePresenter presenter, Action<string, bool> prepare, Action<Page, string> open,
                Action downloaded, Action<string> askToLie, Action<string> askParent, Action<string> downloadFake, Func<HomeMemberView, Texture> photo)
            {
                AskParent = askParent;
                DownloadFake = downloadFake;
                Body = body;
                Presenter = presenter;
                Prepare = prepare;
                Open = open;
                Downloaded = downloaded;
                AskToLie = askToLie;
                Photo = photo;
            }

            /// <summary>Donde va lo que se ve (con scroll).</summary>
            public RectTransform Body { get; }

            public LifePresenter Presenter { get; }

            /// <summary>Limpia la pantalla y pone la barra con el logo. Con true, Volver lleva a "Para ti"; con false, al celular.</summary>
            public Action<string, bool> Prepare { get; }

            /// <summary>Abre otra página (con el id de la app, si es su ficha).</summary>
            public Action<Page, string> Open { get; }

            /// <summary>Después de bajar una app: vuelve al celular, donde la app nueva se descarga a la vista.</summary>
            public Action Downloaded { get; }

            /// <summary>Quiere bajarla sin la edad: se cierra el celular y la vida abre la carta.</summary>
            public Action<string> AskToLie { get; }

            /// <summary>Con control parental: se cierra el celular y la vida abre la carta para pedirle permiso a tu mamá o tu papá.</summary>
            public Action<string> AskParent { get; }

            /// <summary>Bajar la app falsa: se cierra el celular y la vida abre la carta que te pide tu clave.</summary>
            public Action<string> DownloadFake { get; }

            /// <summary>La foto carnet de una figura, para las caras redondas.</summary>
            public Func<HomeMemberView, Texture> Photo { get; }
        }

        /// <summary>Dibuja una página de Vitrina.</summary>
        public static void Draw(Frame frame, Page page, string appId)
        {
            LifePresenter presenter = frame.Presenter;
            VitrinaView? view = presenter.Vitrina();
            VitrinaAppView? app = page == Page.App ? view?.All.FirstOrDefault(a => a.AppId == appId) : null;
            frame.Prepare(app != null ? app.Name : string.Empty, app != null);
            if (view == null)
            {
                return;
            }

            if (app != null)
            {
                DrawApp(frame, app);
                return;
            }

            Tabs(frame, page);
            if (page == Page.All)
            {
                DrawAll(frame, view);
            }
            else
            {
                DrawForYou(frame, view);
            }

            Space(frame.Body, 20f);
            Muted(frame.Body, presenter.Text("ui.vitrina.todas_gratis")).alignment = TextAlignmentOptions.Center;
        }

        /// <summary>Las dos pestañas, finas con borde; la abierta va rellena y en negrita.</summary>
        private static void Tabs(Frame frame, Page page)
        {
            RectTransform row = Row(frame.Body, "Pestañas", 16f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Pill(row, frame.Presenter.Text("ui.vitrina.para_ti"), page == Page.ForYou, () => frame.Open(Page.ForYou, string.Empty));
            Pill(row, frame.Presenter.Text("ui.vitrina.todas"), page == Page.All, () => frame.Open(Page.All, string.Empty));
            Space(frame.Body, 8f);
        }

        /// <summary>"Para ti": arriba lo que tu vida te pide (grande, con su motivo y Bajar) y abajo lo que usa tu gente.</summary>
        private static void DrawForYou(Frame frame, VitrinaView view)
        {
            LifePresenter presenter = frame.Presenter;
            Kicker(frame.Body, presenter.Text("ui.vitrina.lo_que_vives"));
            List<VitrinaAppView> fromLife = view.ForYou.Where(a => a.FromLife).ToList();
            if (fromLife.Count == 0)
            {
                RectTransform empty = Card(frame.Body, "Nada nuevo", 28);
                Muted(empty, presenter.Text("ui.vitrina.nada"));
            }

            foreach (VitrinaAppView app in fromLife)
            {
                BigSuggestion(frame, app);
            }

            // Lo que usa tu gente: la app con caras que más te toca (la sugerida primero, si hay).
            VitrinaAppView? social = view.ForYou.FirstOrDefault(a => !a.FromLife && a.People.Count > 0)
                ?? view.All.FirstOrDefault(a => a.People.Count > 0);
            List<VitrinaAppView> tiles = view.All.Where(a => !fromLife.Any(f => f.AppId == a.AppId) && a.Status != AppStoreStatus.Installed).Take(4).ToList();
            if (social == null && tiles.Count == 0)
            {
                return;
            }

            Space(frame.Body, 12f);
            Kicker(frame.Body, presenter.Text("ui.vitrina.tu_gente"));
            if (social != null)
            {
                PeopleLine(frame, frame.Body, social, () => frame.Open(Page.App, social.AppId));
            }

            Grid(frame, tiles);
        }

        /// <summary>Todas las apps: primero las que puedes bajar, luego las tuyas y al final las que te faltan.</summary>
        private static void DrawAll(Frame frame, VitrinaView view)
        {
            Grid(frame, view.All);
        }

        /// <summary>Una sugerencia grande de tu vida: el logo, el motivo en negrita, qué es y Bajar.</summary>
        private static void BigSuggestion(Frame frame, VitrinaAppView app)
        {
            RectTransform card = Card(frame.Body, app.AppId, 26);
            Button open = card.gameObject.AddComponent<Button>();
            open.transition = Selectable.Transition.None;
            open.onClick.AddListener(() => frame.Open(Page.App, app.AppId));
            RectTransform row = Row(card, "Logo y motivo", 22f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            Logo(row, app, BigLogo);
            RectTransform words = UiFactory.Column(row, "Motivo", 0, 6);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, app.Reason, TextSize.Body, Theme.VitrinaInk, FontStyles.Bold);
            Muted(words, app.Name + " · " + app.Description);
            Download(frame, card, app);
        }

        /// <summary>Las 2 o 3 caras en círculo y "Emma y Leonor usan Instante" (pedido de Isaias: solo las caras).</summary>
        private static void PeopleLine(Frame frame, RectTransform parent, VitrinaAppView app, UnityAction? onClick)
        {
            RectTransform card = Card(parent, "Tu gente", 22);
            if (onClick != null)
            {
                Button open = card.gameObject.AddComponent<Button>();
                open.transition = Selectable.Transition.None;
                open.onClick.AddListener(onClick);
            }

            RectTransform row = Row(card, "Caras", 18f);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            RectTransform faces = Row(row, "Círculos", -18f);
            faces.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            foreach (HomeMemberView person in app.People)
            {
                Avatar(frame, faces, person);
            }

            var names = app.People.Select(p => FirstName(p.Name)).ToList();
            string text = names.Count == 1 ? frame.Presenter.Text("ui.vitrina.usa", names[0], app.Name)
                : names.Count == 2 ? frame.Presenter.Text("ui.vitrina.usan", names[0], names[1], app.Name)
                : frame.Presenter.Text("ui.vitrina.usan_varios", names[0], names[1], names[2], app.Name);
            TextMeshProUGUI label = UiFactory.Label(row, text, TextSize.Note, Theme.VitrinaInk);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>Cuadros de dos en dos: el logo, el nombre y lo que dice la tienda (✓ o candado).</summary>
        private static void Grid(Frame frame, IReadOnlyList<VitrinaAppView> apps)
        {
            for (int i = 0; i < apps.Count; i += 2)
            {
                RectTransform row = Row(frame.Body, "Fila de apps", 16f);
                Tile(frame, row, apps[i]);
                if (i + 1 < apps.Count)
                {
                    Tile(frame, row, apps[i + 1]);
                }
                else
                {
                    UiFactory.Child(row, "Hueco").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                }
            }
        }

        private static void Tile(Frame frame, RectTransform row, VitrinaAppView app)
        {
            RectTransform card = Card(row, app.AppId, 22);
            card.parent.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
            card.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            card.GetComponent<VerticalLayoutGroup>().childControlWidth = true;
            Button open = card.gameObject.AddComponent<Button>();
            open.transition = Selectable.Transition.None;
            open.onClick.AddListener(() => frame.Open(Page.App, app.AppId));
            RectTransform center = Row(card, "Logo", 0f);
            center.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            center.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Logo(center, app, TileLogo);
            TextMeshProUGUI name = UiFactory.Label(card, app.Name, TextSize.Body, Theme.VitrinaInk, FontStyles.Bold);
            name.alignment = TextAlignmentOptions.Center;
            StatusLine(card, app);
        }

        /// <summary>La ficha: el logo grande, qué es, Gratis, lo que pide, tu gente y Bajar (o lo que falta).</summary>
        private static void DrawApp(Frame frame, VitrinaAppView app)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform head = Row(frame.Body, "Cabeza", 26f);
            head.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            head.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            Logo(head, app, FichaLogo);
            RectTransform words = UiFactory.Column(head, "Nombre", 0, 8);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, app.Name, TextSize.BigTitle, Theme.VitrinaInk, FontStyles.Bold, Face.Title);
            Muted(words, app.Description);
            UiFactory.Label(words, presenter.Text("ui.vitrina.gratis").ToUpperInvariant(), TextSize.Note, Theme.VitrinaAccent, FontStyles.Bold, Face.Mono).characterSpacing = 4f;

            if (app.Reason.Length > 0)
            {
                UiFactory.Label(frame.Body, app.Reason, TextSize.Body, Theme.VitrinaInk, FontStyles.Bold);
            }

            // Lo que puedes hacer va arriba, como en una tienda real: bajar, pedir permiso, crear la cuenta igual o borrarla.
            AppAction(frame, app);

            RectTransform asks = Card(frame.Body, "Lo que pide", 26);
            Kicker(asks, presenter.Text("ui.vitrina.lo_que_pide"));
            foreach (VitrinaRequirementView requirement in app.Requirements)
            {
                RectTransform line = Row(asks, "Requisito", 14f);
                line.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                line.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
                // Marca dibujada (las letras no traen el candado): listo o candado, nunca solo el color.
                Mark(line, requirement.Met, MarkSize);
                TextMeshProUGUI text = UiFactory.Label(line, requirement.Text, TextSize.Body, requirement.Met ? Theme.VitrinaInk : Theme.VitrinaLocked);
                text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            if (app.People.Count > 0)
            {
                Kicker(frame.Body, presenter.Text("ui.vitrina.tu_gente"));
                PeopleLine(frame, frame.Body, app, null);
            }

            if (app.Reviews.Count > 0)
            {
                Kicker(frame.Body, presenter.Text("ui.vitrina.resenas"));
                foreach (VitrinaReviewView review in app.Reviews)
                {
                    Review(frame, review);
                }
            }
        }

        /// <summary>Lo que puedes hacer con la app, según lo que dice la tienda.</summary>
        private static void AppAction(Frame frame, VitrinaAppView app)
        {
            LifePresenter presenter = frame.Presenter;
            if (app.Status == AppStoreStatus.Installed)
            {
                // Solo "La tienes" con su marca: la frase larga repetía lo mismo (revisión crítica, punto 7).
                StatusLine(frame.Body, app);
                if (app.PermissionsNote.Length > 0)
                {
                    // Idea 5: lo que le diste a la app, y cambiarlo (te lo vuelve a pedir al abrirla).
                    RectTransform permissions = Card(frame.Body, "Permisos", 18);
                    Kicker(permissions, presenter.Text("ui.vitrina.permisos"));
                    UiFactory.Label(permissions, app.PermissionsNote, TextSize.Body, Theme.VitrinaInk);
                    Outlined(permissions, presenter.Text("ui.vitrina.cambiar_permisos"), () =>
                    {
                        presenter.ResetAppPermissions(app.AppId);
                        Sounds.Play(Sound.PencilTap);
                        frame.Open(Page.App, app.AppId);
                    });
                }

                if (app.CanUninstall)
                {
                    // Lo que cambia se lee antes de tocar (idea 10): borrar una red da ánimo y tiempo libre.
                    Muted(frame.Body, app.UninstallNote);
                    Outlined(frame.Body, presenter.Text("ui.vitrina.borrar"), () =>
                    {
                        presenter.UninstallApp(app.AppId);
                        Sounds.Play(Sound.PencilTap);
                        frame.Downloaded();
                    });
                }
            }
            else if (app.CanDownload || app.NeedsPermission)
            {
                Download(frame, frame.Body, app);
                if (app.ParentNote.Length > 0)
                {
                    Muted(frame.Body, app.ParentNote).alignment = TextAlignmentOptions.Center;
                }
            }
            else if (app.CanLie)
            {
                // Le falta edad y la app no la revisa: la decisión va en la carta al centro.
                StatusLine(frame.Body, app);
                Outlined(frame.Body, presenter.Text("ui.vitrina.crear_igual"), () => frame.AskToLie(app.AppId));
            }
            else
            {
                StatusLine(frame.Body, app);
                string why = app.Status == AppStoreStatus.NeedsAccount ? presenter.Text("ui.vitrina.abre_cuenta")
                    : app.ParentNote.Length > 0 ? app.ParentNote
                    : presenter.Text("ui.vitrina.revisa_edad");
                Muted(frame.Body, why).alignment = TextAlignmentOptions.Center;
            }
        }

        /// <summary>Una reseña de tu gente: su cara, quién es, sus estrellas (llenas y vacías) y lo que dice.</summary>
        private static void Review(Frame frame, VitrinaReviewView review)
        {
            RectTransform card = Card(frame.Body, "Reseña", 22);
            RectTransform row = Row(card, "Cara y estrellas", 18f);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Avatar(frame, row, review.Person);
            RectTransform who = UiFactory.Column(row, "Quién", 0, 6);
            who.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            string name = review.Person.Relation.Length > 0 ? review.Person.Relation : FirstName(review.Person.Name);
            UiFactory.Label(who, name, TextSize.Body, Theme.VitrinaInk, FontStyles.Bold);
            RectTransform stars = Row(who, "Estrellas", 4f);
            stars.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            for (int i = 1; i <= 5; i++)
            {
                Icons.Place(stars, i <= review.Stars ? "vitrina.estrella" : "vitrina.estrella.vacia", StarSize, i <= review.Stars ? Theme.VitrinaAccent : Theme.VitrinaMuted);
            }

            UiFactory.Label(card, "\u201C" + review.Text + "\u201D", TextSize.Body, Theme.VitrinaInk);
        }

        private const float StarSize = 30f;

        /// <summary>El botón Bajar, en el color de Vitrina. Al bajarla vuelve al celular, donde se descarga a la vista.</summary>
        private static void Download(Frame frame, RectTransform parent, VitrinaAppView app)
        {
            if (app.NeedsPermission && !app.Refused)
            {
                // Control parental (idea 7): la descarga le llega a tu mamá o tu papá; se pide en una carta.
                UiFactory.MakeButton(parent, frame.Presenter.Text("ui.vitrina.pedir_permiso", app.Parent), Theme.VitrinaAccent, Theme.VitrinaAccentInk, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    frame.AskParent(app.AppId);
                });
                return;
            }

            if (!app.CanDownload)
            {
                StatusLine(parent, app);
                return;
            }

            UiFactory.MakeButton(parent, frame.Presenter.Text("ui.vitrina.bajar"), Theme.VitrinaAccent, Theme.VitrinaAccentInk, () =>
            {
                if (app.IsFake)
                {
                    // La app falsa se ve igual que cualquiera: nada avisa antes de tocar (así engaña de verdad).
                    Sounds.Play(Sound.PencilTap);
                    frame.DownloadFake(app.AppId);
                    return;
                }

                frame.Presenter.DownloadApp(app.AppId);
                Sounds.Play(Sound.PencilTap);
                frame.Downloaded();
            });
        }

        private const float MarkSize = 34f;

        /// <summary>"La tienes" con su marca, "Bajar" o "Desde los 13" con candado: lo que dice la tienda, centrado.</summary>
        private static TextMeshProUGUI StatusLine(Transform parent, VitrinaAppView app)
        {
            bool locked = app.Status == AppStoreStatus.TooYoung || app.Status == AppStoreStatus.NeedsAccount || app.Status == AppStoreStatus.NoPhone || app.Refused;
            bool installed = app.Status == AppStoreStatus.Installed;
            Color ink = installed ? Theme.VitrinaGood : locked ? Theme.VitrinaLocked : Theme.VitrinaAccent;
            RectTransform row = Row(parent, "Estado", 8f);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childForceExpandWidth = false;
            if (installed || locked)
            {
                Mark(row, installed, MarkSize * 0.8f);
            }

            return UiFactory.Label(row, app.StatusLabel, TextSize.Note, ink, FontStyles.Bold, Face.Mono);
        }

        /// <summary>La marca dibujada: listo en verde o candado en el color de lo que falta.</summary>
        private static void Mark(Transform parent, bool met, float size)
        {
            Icons.Place(parent, met ? "mitubo.listo" : "mitubo.candado", size, met ? Theme.VitrinaGood : Theme.VitrinaLocked);
        }

        private static void Logo(RectTransform parent, VitrinaAppView app, float size)
        {
            if (app.IsFake && AppLogos.ForApp(app.Imitates, app.Brand) is string imitated)
            {
                // Idea 4: el logo casi igual (otro tono, el símbolo un poco más chico y corrido).
                Pieces.FakeAppLogo(parent, imitated, size);
                return;
            }

            string? logoId = AppLogos.ForApp(app.AppId, app.Brand);
            if (logoId != null)
            {
                Pieces.AppLogo(parent, logoId, size);
                return;
            }

            // Una app sin logo todavía: su cuadro con la inicial.
            RectTransform box = UiFactory.Child(parent, "Logo " + app.AppId);
            LayoutElement layout = box.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = layout.minHeight = layout.preferredHeight = size;
            UiFactory.RoundedImage(box.gameObject, Theme.App(app.AppId)).raycastTarget = false;
            TextMeshProUGUI letter = UiFactory.Label(box, app.Name.Substring(0, 1), TextSize.Title, Color.white, FontStyles.Bold, Face.Title);
            UiFactory.Stretch(letter.rectTransform);
            letter.alignment = TextAlignmentOptions.Center;
        }

        /// <summary>Una cara redonda (solo la cara, sin nombre), con un borde del fondo para que se monten.</summary>
        private static void Avatar(Frame frame, RectTransform parent, HomeMemberView figure)
        {
            RectTransform ring = UiFactory.Child(parent, "Cara");
            LayoutElement layout = ring.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = layout.minHeight = layout.preferredHeight = FaceSize;
            Image edge = ring.gameObject.AddComponent<Image>();
            edge.sprite = Icons.Get(Icons.Disc);
            edge.color = Theme.VitrinaCard;
            edge.raycastTarget = false;
            RectTransform inner = UiFactory.Child(ring, "Dentro");
            UiFactory.Stretch(inner);
            inner.offsetMin = new Vector2(Border + 1, Border + 1);
            inner.offsetMax = new Vector2(-Border - 1, -Border - 1);
            Image disc = inner.gameObject.AddComponent<Image>();
            disc.sprite = Icons.Get(Icons.Disc);
            disc.raycastTarget = false;
            inner.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            RectTransform photo = UiFactory.Child(inner, "Foto");
            UiFactory.Stretch(photo);
            RawImage picture = photo.gameObject.AddComponent<RawImage>();
            picture.texture = frame.Photo(figure);
            // La foto carnet es 3 por 4: se toma el cuadrado de arriba, donde está la cara.
            picture.uvRect = new Rect(0f, 0.2f, 1f, 0.75f);
            picture.raycastTarget = false;
        }

        /// <summary>Una pestaña fina con borde; la abierta va rellena con el color de Vitrina y en negrita.</summary>
        private static void Pill(RectTransform parent, string text, bool on, UnityAction onClick)
        {
            RectTransform tap = UiFactory.Child(parent, text);
            Image hit = tap.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            Button button = tap.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.onClick.AddListener(onClick);
            LayoutElement size = tap.gameObject.AddComponent<LayoutElement>();
            size.minHeight = TapHeight;
            VerticalLayoutGroup center = tap.gameObject.AddComponent<VerticalLayoutGroup>();
            center.childAlignment = TextAnchor.MiddleCenter;
            center.childControlWidth = true;
            center.childControlHeight = true;
            center.childForceExpandWidth = false;
            center.childForceExpandHeight = false;
            RectTransform edge = UiFactory.Column(tap, "Borde", Border, 0, on ? Theme.VitrinaAccent : Theme.VitrinaLine);
            edge.GetComponent<Image>().raycastTarget = false;
            RectTransform inside = UiFactory.Column(edge, "Dentro", 0, 0, on ? Theme.VitrinaAccent : Theme.VitrinaCard);
            inside.GetComponent<Image>().raycastTarget = false;
            inside.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(30, 30, 12, 12);
            TextMeshProUGUI label = UiFactory.Label(inside, text, TextSize.Note, on ? Theme.VitrinaAccentInk : Theme.VitrinaInk, on ? FontStyles.Bold : FontStyles.Normal);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>Un botón secundario con borde (crear la cuenta igual): no se ve como Bajar.</summary>
        private static void Outlined(RectTransform parent, string text, UnityAction onClick)
        {
            RectTransform edge = UiFactory.Column(parent, text, Border, 0, Theme.VitrinaAccent);
            RectTransform inside = UiFactory.Column(edge, "Dentro", 0, 0, Theme.VitrinaBack);
            inside.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(24, 24, 24, 24);
            inside.gameObject.AddComponent<LayoutElement>().minHeight = TapHeight - 2 * Border;
            TextMeshProUGUI label = UiFactory.Label(inside, text, TextSize.Body, Theme.VitrinaAccent, FontStyles.Bold);
            label.alignment = TextAlignmentOptions.Center;
            Button button = edge.gameObject.AddComponent<Button>();
            button.targetGraphic = edge.GetComponent<Image>();
            button.onClick.AddListener(onClick);
        }

        /// <summary>Una tarjeta con borde fino. Devuelve donde va lo de adentro.</summary>
        private static RectTransform Card(RectTransform parent, string name, int padding)
        {
            RectTransform edge = UiFactory.Column(parent, name, Border, 0, Theme.VitrinaLine);
            edge.gameObject.AddComponent<LayoutElement>();
            edge.GetComponent<Image>().raycastTarget = false;
            RectTransform inside = UiFactory.Column(edge, "Dentro", padding, 14, Theme.VitrinaCard);
            return inside;
        }

        private static TextMeshProUGUI Muted(Transform parent, string text) => UiFactory.Label(parent, text, TextSize.Note, Theme.VitrinaMuted);

        /// <summary>Un rótulo chico en mayúsculas, en la letra de máquina.</summary>
        private static void Kicker(Transform parent, string text)
        {
            UiFactory.Label(parent, text.ToUpperInvariant(), TextSize.Note, Theme.VitrinaMuted, FontStyles.Bold, Face.Mono).characterSpacing = 4f;
        }

        private static RectTransform Row(Transform parent, string name, float spacing)
        {
            RectTransform row = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return row;
        }

        private static void Space(RectTransform parent, float height)
        {
            UiFactory.Child(parent, "Espacio").gameObject.AddComponent<LayoutElement>().preferredHeight = height;
        }

        private static string FirstName(string name)
        {
            int space = name.IndexOf(' ');
            return space > 0 ? name.Substring(0, space) : name;
        }
    }
}
