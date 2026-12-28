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
    /// gratis y se baja si cumples lo que pide la app. Rediseño de las apps del celular (opción A,
    /// aprobada el 27-12-2026, https://claude.ai/artifact/9YMkJQdqZcbPKzzGZxq9H8): se vive como una
    /// tienda real, con barra abajo (Para ti, Categorías, Tus apps). "Para ti" abre con la portada
    /// "La vida te la pide" (la foto en 3D de tu vida, la app y Bajar), las categorías, lo que usa tu
    /// gente (estrellas y 2 o 3 caras) y "Cuando cumplas 18" con candado; Categorías filtra; y la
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

            /// <summary>Categorías: las pastillas arriba y las apps de la categoría elegida (o todas).</summary>
            All,
            App,

            /// <summary>Tus apps: las que tienes en el celular.</summary>
            Mine,
        }

        /// <summary>La categoría elegida en Categorías (vacía = todas).</summary>
        private static string _category = string.Empty;

        /// <summary>Lo que el celular le presta a Vitrina para dibujarse.</summary>
        public sealed class Frame
        {
            public Frame(RectTransform body, RectTransform nav, LifePresenter presenter, Action<string, bool> prepare, Action<Page, string> open,
                Action downloaded, Action<string> askToLie, Action<string> askParent, Action<string> downloadFake, Func<HomeMemberView, Texture> photo,
                Func<Texture?> cover)
            {
                Nav = nav;
                Cover = cover;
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

            /// <summary>La barra de abajo de la app (Para ti, Categorías, Tus apps), fuera del scroll.</summary>
            public RectTransform Nav { get; }

            /// <summary>La foto en 3D de tu vida para la portada "La vida te la pide"; null si no hay.</summary>
            public Func<Texture?> Cover { get; }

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

            Nav(frame, page);
            if (page == Page.All)
            {
                DrawAll(frame, view);
            }
            else if (page == Page.Mine)
            {
                DrawMine(frame, view);
            }
            else
            {
                DrawForYou(frame, view);
            }

            Space(frame.Body, 20f);
            Muted(frame.Body, presenter.Text("ui.vitrina.todas_gratis")).alignment = TextAlignmentOptions.Center;
        }

        private const float CoverHeight = 420f;
        private const float CoverLogo = 120f;
        private const float CategoryIcon = 56f;
        private const float CardLogo = 112f;
        private const float SmallFace = 56f;
        private const float LockedLogo = 88f;
        private const int CategoriesPerRow = 4;

        /// <summary>
        /// La barra de abajo, como en las tiendas de verdad (opción A del 27-12-2026): Para ti, Categorías y Tus
        /// apps. La abierta va con su raya de color arriba y en negrita (nunca solo el color).
        /// </summary>
        private static void Nav(Frame frame, Page page)
        {
            LifePresenter presenter = frame.Presenter;
            RectTransform nav = frame.Nav;
            nav.gameObject.SetActive(true);
            RectTransform line = UiFactory.Child(nav, "Raya");
            line.gameObject.AddComponent<Image>().color = Theme.VitrinaLine;
            line.gameObject.AddComponent<LayoutElement>().preferredHeight = Border;
            RectTransform row = Row(nav, "Botones", 0f);
            row.gameObject.AddComponent<Image>().color = Theme.VitrinaTop;
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(6, 6, 0, 8);
            NavItem(row, "mitubo.inicio", presenter.Text("ui.vitrina.para_ti"), page == Page.ForYou, () => frame.Open(Page.ForYou, string.Empty));
            NavItem(row, "vitrina.categorias", presenter.Text("ui.vitrina.categorias"), page == Page.All, () =>
            {
                _category = string.Empty;
                frame.Open(Page.All, string.Empty);
            });
            NavItem(row, "vitrina.bajar", presenter.Text("ui.vitrina.tus_apps"), page == Page.Mine, () => frame.Open(Page.Mine, string.Empty));
        }

        private static void NavItem(RectTransform row, string icon, string text, bool on, UnityAction onClick)
        {
            RectTransform item = UiFactory.Child(row, text);
            Image hit = item.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            Button button = item.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PencilTap);
                onClick();
            });
            LayoutElement size = item.gameObject.AddComponent<LayoutElement>();
            size.minHeight = 128f;
            size.minWidth = 0f;
            size.preferredWidth = 1f;
            size.flexibleWidth = 1f;
            VerticalLayoutGroup column = item.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childAlignment = TextAnchor.UpperCenter;
            column.spacing = 4;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = false;
            column.childForceExpandHeight = false;
            RectTransform mark = UiFactory.Child(item, "Raya");
            LayoutElement markSize = mark.gameObject.AddComponent<LayoutElement>();
            markSize.minWidth = markSize.preferredWidth = 72f;
            markSize.minHeight = markSize.preferredHeight = 6f;
            Image markImage = mark.gameObject.AddComponent<Image>();
            markImage.color = on ? Theme.VitrinaAccent : Color.clear;
            markImage.raycastTarget = false;
            Color ink = on ? Theme.VitrinaAccent : Theme.VitrinaMuted;
            Icons.Place(item, icon, 58f, ink);
            TextMeshProUGUI label = UiFactory.Label(item, text, TextSize.Note, on ? Theme.VitrinaInk : Theme.VitrinaMuted, on ? FontStyles.Bold : FontStyles.Normal);
            label.alignment = TextAlignmentOptions.Top;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
        }

        /// <summary>
        /// "Para ti" (opción A del 27-12-2026): la portada "La vida te la pide" con la foto de tu vida, las
        /// categorías, lo que usa tu gente (con estrellas y caras) y lo que se abre cuando cumplas la edad.
        /// </summary>
        private static void DrawForYou(Frame frame, VitrinaView view)
        {
            LifePresenter presenter = frame.Presenter;
            List<VitrinaAppView> fromLife = view.ForYou.Where(a => a.FromLife).ToList();
            if (fromLife.Count > 0)
            {
                Cover(frame, fromLife[0]);
                foreach (VitrinaAppView app in fromLife.Skip(1))
                {
                    LifeRow(frame, app);
                }
            }
            else
            {
                RectTransform empty = Card(frame.Body, "Nada nuevo", 28);
                Muted(empty, presenter.Text("ui.vitrina.nada"));
            }

            CategoryTiles(frame, view);

            // Lo que usa tu gente: las apps con caras que no son de la portada (las que bajas primero, luego las tuyas).
            List<VitrinaAppView> social = view.All
                .Where(a => a.People.Count > 0 && !fromLife.Any(f => f.AppId == a.AppId) && a.Status != AppStoreStatus.TooYoung)
                .Take(4).ToList();
            if (social.Count > 0)
            {
                SectionTitle(frame, presenter.Text("ui.vitrina.tu_gente"), presenter.Text("ui.vitrina.todas_categorias"), () =>
                {
                    _category = string.Empty;
                    frame.Open(Page.All, string.Empty);
                });
                for (int i = 0; i < social.Count; i += 2)
                {
                    RectTransform row = Row(frame.Body, "Fila de tu gente", 16f);
                    SocialCard(frame, row, social[i]);
                    if (i + 1 < social.Count)
                    {
                        SocialCard(frame, row, social[i + 1]);
                    }
                    else
                    {
                        UiFactory.Child(row, "Hueco").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                    }
                }
            }

            // Lo que todavía no puedes bajar por edad, con candado y la edad en palabras ("Cuando cumplas 18").
            foreach (IGrouping<int, VitrinaAppView> group in view.All.Where(a => a.Status == AppStoreStatus.TooYoung && a.MinAge > 0)
                .GroupBy(a => a.MinAge).OrderBy(g => g.Key))
            {
                SectionTitle(frame, presenter.Text("ui.vitrina.cuando_cumplas", group.Key), null, null);
                foreach (VitrinaAppView app in group)
                {
                    LockedRow(frame, app);
                }
            }
        }

        /// <summary>
        /// La portada: la foto en 3D de tu vida, la etiqueta "LA VIDA TE LA PIDE", el logo, el nombre, por qué
        /// (lo que dijo tu banco, tu búsqueda) y Bajar. Tocarla abre la ficha.
        /// </summary>
        private static void Cover(Frame frame, VitrinaAppView app)
        {
            RectTransform cover = UiFactory.Child(frame.Body, "Portada " + app.AppId);
            LayoutElement height = cover.gameObject.AddComponent<LayoutElement>();
            height.minHeight = height.preferredHeight = CoverHeight;
            Image back = UiFactory.RoundedImage(cover.gameObject, Theme.VitrinaAccent);
            back.pixelsPerUnitMultiplier = 0.7f;
            cover.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Button open = cover.gameObject.AddComponent<Button>();
            open.targetGraphic = back;
            open.transition = Selectable.Transition.None;
            open.onClick.AddListener(() => frame.Open(Page.App, app.AppId));

            Texture? photo = frame.Cover();
            if (photo != null)
            {
                RectTransform picture = UiFactory.Child(cover, "Foto de tu vida");
                UiFactory.Stretch(picture);
                RawImage image = picture.gameObject.AddComponent<RawImage>();
                image.texture = photo;
                // La foto es casi cuadrada: se toma la franja del medio, donde están las personas.
                image.uvRect = new Rect(0f, 0.55f, 1f, 0.42f);
                image.raycastTarget = false;
            }

            RectTransform veil = UiFactory.Child(cover, "Velo");
            UiFactory.Stretch(veil);
            Image shade = veil.gameObject.AddComponent<Image>();
            shade.color = Theme.VitrinaCoverShade;
            shade.raycastTarget = false;

            RectTransform flag = UiFactory.Child(cover, "La vida te la pide");
            flag.anchorMin = flag.anchorMax = flag.pivot = new Vector2(0f, 1f);
            flag.anchoredPosition = new Vector2(24f, -24f);
            UiFactory.RoundedImage(flag.gameObject, Theme.VitrinaFlag).raycastTarget = false;
            HorizontalLayoutGroup flagLayout = flag.gameObject.AddComponent<HorizontalLayoutGroup>();
            flagLayout.padding = new RectOffset(18, 18, 8, 8);
            flagLayout.childControlWidth = true;
            flagLayout.childControlHeight = true;
            flag.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            flag.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            TextMeshProUGUI flagText = UiFactory.Label(flag, frame.Presenter.Text("ui.vitrina.la_vida_te_la_pide").ToUpperInvariant(), TextSize.Note, Theme.VitrinaFlagInk, FontStyles.Bold, Face.Mono);
            flagText.textWrappingMode = TextWrappingModes.NoWrap;

            RectTransform bottom = UiFactory.Child(cover, "Abajo");
            bottom.anchorMin = new Vector2(0f, 0f);
            bottom.anchorMax = new Vector2(1f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.offsetMin = new Vector2(24f, 24f);
            bottom.offsetMax = new Vector2(-24f, 24f);
            HorizontalLayoutGroup layout = bottom.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 18;
            layout.childAlignment = TextAnchor.LowerLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            bottom.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Logo(bottom, app, CoverLogo);
            RectTransform words = UiFactory.Column(bottom, "Nombre y motivo", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, app.Name, TextSize.Body, Theme.VitrinaCoverInk, FontStyles.Bold, Face.Title);
            TextMeshProUGUI reason = UiFactory.Label(words, app.Reason, TextSize.Note, Theme.VitrinaCoverInk);
            reason.maxVisibleLines = 3;
            reason.overflowMode = TextOverflowModes.Ellipsis;
            if (app.CanDownload || app.NeedsPermission)
            {
                RectTransform action = UiFactory.Column(bottom, "Bajar", 0, 0);
                LayoutElement actionSize = action.gameObject.AddComponent<LayoutElement>();
                actionSize.minWidth = actionSize.preferredWidth = ActionWidth;
                Download(frame, action, app);
                NoWrapButtons(action);
            }
        }

        /// <summary>
        /// Otra app que la vida te pide, bajo la portada: en una fila (logo, por qué y Bajar al lado), para que
        /// las categorías y tu gente se vean sin deslizar tanto (crítica de las capturas del PR).
        /// </summary>
        private static void LifeRow(Frame frame, VitrinaAppView app)
        {
            RectTransform card = Card(frame.Body, app.AppId, 18);
            Button open = card.gameObject.AddComponent<Button>();
            open.transition = Selectable.Transition.None;
            open.onClick.AddListener(() => frame.Open(Page.App, app.AppId));
            RectTransform row = Row(card, "Fila", 16f);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Logo(row, app, LockedLogo);
            RectTransform words = UiFactory.Column(row, "Motivo", 0, 4);
            LayoutElement wordsSize = words.gameObject.AddComponent<LayoutElement>();
            wordsSize.flexibleWidth = 1;
            wordsSize.minWidth = 0;
            TextMeshProUGUI name = UiFactory.Label(words, app.Name, TextSize.Body, Theme.VitrinaInk, FontStyles.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            TextMeshProUGUI reason = Muted(words, app.Reason);
            reason.maxVisibleLines = 2;
            reason.overflowMode = TextOverflowModes.Ellipsis;
            RectTransform action = UiFactory.Column(row, "Bajar", 0, 0);
            LayoutElement actionSize = action.gameObject.AddComponent<LayoutElement>();
            actionSize.minWidth = actionSize.preferredWidth = ActionWidth;
            Download(frame, action, app);
            NoWrapButtons(action);
        }

        /// <summary>Ancho del botón Bajar al lado de una app (con su ícono, sin partir la palabra).</summary>
        private const float ActionWidth = 270f;

        /// <summary>El texto de los botones de una caja chica no se parte en dos líneas ("Baja / r" en las capturas).</summary>
        private static void NoWrapButtons(RectTransform parent)
        {
            foreach (TextMeshProUGUI label in parent.GetComponentsInChildren<TextMeshProUGUI>())
            {
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }

            foreach (HorizontalLayoutGroup layout in parent.GetComponentsInChildren<HorizontalLayoutGroup>())
            {
                layout.padding = new RectOffset(16, 16, layout.padding.top, layout.padding.bottom);
            }
        }

        /// <summary>
        /// Las categorías en cuadros de cuatro, con su ícono y su nombre: tocar una abre Categorías con esa
        /// elegida. Cuadros y no una fila que se corre: así ninguna queda cortada (crítica del boceto).
        /// </summary>
        private static void CategoryTiles(Frame frame, VitrinaView view)
        {
            if (view.Categories.Count == 0)
            {
                return;
            }

            SectionTitle(frame, frame.Presenter.Text("ui.vitrina.categorias"), null, null);
            for (int i = 0; i < view.Categories.Count; i += CategoriesPerRow)
            {
                RectTransform row = Row(frame.Body, "Fila de categorías", 12f);
                for (int j = i; j < i + CategoriesPerRow; j++)
                {
                    if (j >= view.Categories.Count)
                    {
                        UiFactory.Child(row, "Hueco").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                        continue;
                    }

                    VitrinaCategoryView category = view.Categories[j];
                    RectTransform tile = Card(row, category.Id, 14);
                    tile.parent.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
                    tile.parent.gameObject.GetComponent<LayoutElement>().minWidth = 0;
                    tile.parent.gameObject.GetComponent<LayoutElement>().preferredWidth = 0;
                    VerticalLayoutGroup tileLayout = tile.GetComponent<VerticalLayoutGroup>();
                    tileLayout.childAlignment = TextAnchor.MiddleCenter;
                    tileLayout.childForceExpandWidth = false;
                    tileLayout.spacing = 6;
                    tile.gameObject.AddComponent<LayoutElement>().minHeight = TapHeight;
                    Button open = tile.gameObject.AddComponent<Button>();
                    open.transition = Selectable.Transition.None;
                    open.onClick.AddListener(() =>
                    {
                        _category = category.Id;
                        Sounds.Play(Sound.PencilTap);
                        frame.Open(Page.All, string.Empty);
                    });
                    Icons.Place(tile, CategoryIconOf(category.Id), CategoryIcon, Theme.VitrinaAccent);
                    TextMeshProUGUI name = UiFactory.Label(tile, category.Label, TextSize.Note, Theme.VitrinaInk, FontStyles.Bold);
                    name.alignment = TextAlignmentOptions.Center;
                    name.textWrappingMode = TextWrappingModes.NoWrap;
                    name.overflowMode = TextOverflowModes.Ellipsis;
                }
            }
        }

        /// <summary>El ícono de cada categoría (los mismos dibujos de las acciones con tu gente).</summary>
        private static string CategoryIconOf(string category)
        {
            switch (category)
            {
                case "tu_gente":
                    return "accion.charla";
                case "plata":
                    return "accion.plata";
                case "trabajo":
                    return "accion.pega";
                case "casa":
                    return "accion.casa";
                case "videos":
                    return "accion.cine";
                case "musica":
                    return Icons.Music;
                case "citas":
                    return "accion.corazon";
                default:
                    return "vitrina.categorias";
            }
        }

        /// <summary>Un título de sección y, a la derecha, un enlace ("Todas") si se pide.</summary>
        private static void SectionTitle(Frame frame, string title, string? link, UnityAction? onLink)
        {
            Space(frame.Body, 8f);
            RectTransform row = Row(frame.Body, title, 12f);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            TextMeshProUGUI label = UiFactory.Label(row, title, TextSize.Subtitle, Theme.VitrinaInk, FontStyles.Bold, Face.Title);
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (link == null || onLink == null)
            {
                return;
            }

            RectTransform tap = UiFactory.Child(row, link);
            Image hit = tap.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            Button button = tap.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.onClick.AddListener(onLink);
            LayoutElement size = tap.gameObject.AddComponent<LayoutElement>();
            size.minHeight = TapHeight;
            VerticalLayoutGroup center = tap.gameObject.AddComponent<VerticalLayoutGroup>();
            center.childAlignment = TextAnchor.MiddleRight;
            center.childControlWidth = true;
            center.childControlHeight = true;
            center.childForceExpandWidth = false;
            TextMeshProUGUI text = UiFactory.Label(tap, link.ToUpperInvariant() + " \u203A", TextSize.Note, Theme.VitrinaAccent, FontStyles.Bold, Face.Mono);
            text.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>
        /// Una app que usa tu gente, en su tarjeta: el logo, el nombre, las estrellas de tu gente, sus caras
        /// ("la usan") y Bajar o "La tienes". Tocarla abre la ficha.
        /// </summary>
        private static void SocialCard(Frame frame, RectTransform row, VitrinaAppView app)
        {
            RectTransform card = Card(row, app.AppId, 22);
            LayoutElement share = card.parent.gameObject.GetComponent<LayoutElement>();
            share.flexibleWidth = 1;
            share.minWidth = 0;
            card.GetComponent<VerticalLayoutGroup>().spacing = 10;
            Button open = card.gameObject.AddComponent<Button>();
            open.transition = Selectable.Transition.None;
            open.onClick.AddListener(() => frame.Open(Page.App, app.AppId));
            RectTransform head = Row(card, "Logo", 0f);
            head.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Logo(head, app, CardLogo);
            TextMeshProUGUI name = UiFactory.Label(card, app.Name, TextSize.Body, Theme.VitrinaInk, FontStyles.Bold);
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            Stars(card, app.Rating, app.CategoryLabel);

            RectTransform faces = Row(card, "La usan", 0f);
            HorizontalLayoutGroup facesLayout = faces.GetComponent<HorizontalLayoutGroup>();
            facesLayout.childForceExpandWidth = false;
            facesLayout.childAlignment = TextAnchor.MiddleLeft;
            facesLayout.spacing = -14f;
            foreach (HomeMemberView person in app.People)
            {
                SmallAvatar(frame, faces, person);
            }

            UiFactory.Child(faces, "Separacion").gameObject.AddComponent<LayoutElement>().minWidth = 30f;
            Muted(faces, frame.Presenter.Text("ui.vitrina.la_usan"));

            if (app.Status == AppStoreStatus.Installed)
            {
                RectTransform have = Row(card, "La tienes", 8f);
                have.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
                have.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
                have.gameObject.AddComponent<LayoutElement>().minHeight = UiFactory.MinButtonHeight;
                Mark(have, true, MarkSize * 0.8f);
                UiFactory.Label(have, frame.Presenter.Text("ui.vitrina.la_tienes_corto"), TextSize.Note, Theme.VitrinaGood, FontStyles.Bold, Face.Mono);
                return;
            }

            Download(frame, card, app);
        }

        /// <summary>"★ 4,1 · Tu gente": las estrellas de tu gente (si alguien la reseñó) y la categoría.</summary>
        private static void Stars(RectTransform parent, double rating, string category)
        {
            RectTransform row = Row(parent, "Estrellas", 6f);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            string text = category;
            if (rating > 0)
            {
                Icons.Place(row, "vitrina.estrella", StarSize, Theme.VitrinaAccent);
                text = rating.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("es-CL")) + (category.Length > 0 ? " · " + category : string.Empty);
            }

            TextMeshProUGUI label = UiFactory.Label(row, text, TextSize.Note, Theme.VitrinaMuted, FontStyles.Normal, Face.Mono);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>Una app que pide más edad: su logo, su nombre, "Citas · Desde los 18" y el candado. Tocarla abre la ficha.</summary>
        private static void LockedRow(Frame frame, VitrinaAppView app)
        {
            RectTransform card = Card(frame.Body, app.AppId, 18);
            Button open = card.gameObject.AddComponent<Button>();
            open.transition = Selectable.Transition.None;
            open.onClick.AddListener(() => frame.Open(Page.App, app.AppId));
            RectTransform row = Row(card, "Fila", 18f);
            HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();
            layout.childForceExpandWidth = false;
            layout.childAlignment = TextAnchor.MiddleLeft;
            Logo(row, app, LockedLogo);
            RectTransform words = UiFactory.Column(row, "Nombre", 0, 4);
            words.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(words, app.Name, TextSize.Body, Theme.VitrinaInk, FontStyles.Bold);
            Muted(words, app.CategoryLabel.Length > 0 ? app.CategoryLabel + " · " + app.StatusLabel : app.StatusLabel);
            Mark(row, false, MarkSize);
        }

        /// <summary>Categorías: las pastillas (Todas y cada categoría) y las apps de la elegida.</summary>
        private static void DrawAll(Frame frame, VitrinaView view)
        {
            LifePresenter presenter = frame.Presenter;
            if (_category.Length > 0 && !view.Categories.Any(c => c.Id == _category))
            {
                _category = string.Empty;
            }

            var pills = new List<(string Id, string Label)> { (string.Empty, presenter.Text("ui.vitrina.todas_categorias")) };
            pills.AddRange(view.Categories.Select(c => (c.Id, c.Label)));
            for (int i = 0; i < pills.Count; i += CategoriesPerRow)
            {
                RectTransform row = Row(frame.Body, "Pastillas", 12f);
                for (int j = i; j < i + CategoriesPerRow; j++)
                {
                    if (j >= pills.Count)
                    {
                        UiFactory.Child(row, "Hueco").gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                        continue;
                    }

                    string id = pills[j].Id;
                    Pill(row, pills[j].Label, _category == id, () =>
                    {
                        _category = id;
                        frame.Open(Page.All, string.Empty);
                    });
                }
            }

            Space(frame.Body, 8f);
            Grid(frame, view.All.Where(a => _category.Length == 0 || a.Category == _category).ToList());
        }

        /// <summary>Tus apps: las que tienes en el celular, con su ficha (para borrarlas o cambiar permisos).</summary>
        private static void DrawMine(Frame frame, VitrinaView view)
        {
            List<VitrinaAppView> mine = view.All.Where(a => a.Status == AppStoreStatus.Installed).ToList();
            if (mine.Count == 0)
            {
                RectTransform empty = Card(frame.Body, "Ninguna", 28);
                Muted(empty, frame.Presenter.Text("ui.vitrina.ninguna_tuya"));
                return;
            }

            Grid(frame, mine);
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
            LayoutElement share = card.parent.gameObject.GetComponent<LayoutElement>();
            share.flexibleWidth = 1;
            // Las dos del mismo ancho, aunque un nombre sea más largo (en las capturas se veían disparejas).
            share.minWidth = share.preferredWidth = 0;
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
                    Outlined(permissions, presenter.Text("ui.vitrina.cambiar_permisos"), Icons.Gear, () =>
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
                    Outlined(frame.Body, presenter.Text("ui.vitrina.borrar"), "vitrina.borrar", () =>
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
                Outlined(frame.Body, presenter.Text("ui.vitrina.crear_igual"), "mitubo.tu", () => frame.AskToLie(app.AppId));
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
                Pieces.WithIcon(UiFactory.MakeButton(parent, frame.Presenter.Text("ui.vitrina.pedir_permiso", app.Parent), Theme.VitrinaAccent, Theme.VitrinaAccentInk, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    frame.AskParent(app.AppId);
                }), "accion.charla");
                return;
            }

            if (!app.CanDownload)
            {
                StatusLine(parent, app);
                return;
            }

            Button download = UiFactory.MakeButton(parent, frame.Presenter.Text("ui.vitrina.bajar"), Theme.VitrinaAccent, Theme.VitrinaAccentInk, () =>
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
            Pieces.WithIcon(download, "vitrina.bajar");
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
        private static void Avatar(Frame frame, RectTransform parent, HomeMemberView figure) => Avatar(frame, parent, figure, FaceSize);

        /// <summary>Una cara chica, para las tarjetas de "Lo que usa tu gente".</summary>
        private static void SmallAvatar(Frame frame, RectTransform parent, HomeMemberView figure) => Avatar(frame, parent, figure, SmallFace);

        private static void Avatar(Frame frame, RectTransform parent, HomeMemberView figure, float size)
        {
            RectTransform ring = UiFactory.Child(parent, "Cara");
            LayoutElement layout = ring.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = layout.minHeight = layout.preferredHeight = size;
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
            // Todas las pastillas de una fila del mismo ancho (en las capturas quedaban disparejas).
            size.minWidth = size.preferredWidth = 0;
            size.flexibleWidth = 1;
            VerticalLayoutGroup center = tap.gameObject.AddComponent<VerticalLayoutGroup>();
            center.childAlignment = TextAnchor.MiddleCenter;
            center.childControlWidth = true;
            center.childControlHeight = true;
            center.childForceExpandWidth = true;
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
        private static void Outlined(RectTransform parent, string text, string icon, UnityAction onClick)
        {
            RectTransform edge = UiFactory.Column(parent, text, Border, 0, Theme.VitrinaAccent);
            RectTransform inside = UiFactory.Column(edge, "Dentro", 0, 0, Theme.VitrinaBack);
            inside.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(24, 24, 24, 24);
            inside.gameObject.AddComponent<LayoutElement>().minHeight = TapHeight - 2 * Border;
            // Acciones con íconos (regla del 27-12-2026): el ícono a la izquierda, del color del texto.
            RectTransform line = Row(inside, "Icono y texto", 14f);
            HorizontalLayoutGroup lineLayout = line.GetComponent<HorizontalLayoutGroup>();
            lineLayout.childForceExpandWidth = false;
            lineLayout.childAlignment = TextAnchor.MiddleCenter;
            Icons.Place(line, icon, 46f, Theme.VitrinaAccent);
            TextMeshProUGUI label = UiFactory.Label(line, text, TextSize.Body, Theme.VitrinaAccent, FontStyles.Bold);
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
