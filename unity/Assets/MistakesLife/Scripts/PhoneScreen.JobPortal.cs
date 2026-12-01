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
    /// El portal de empleo del celular (D15-3d, rediseño aprobado por Isaias el 30-11-2026):
    /// Vacante en Chile y Laburo en Argentina, cada una con su marca (colores, letras y forma de
    /// <see cref="Theme.JobPortalBrand"/>). Arriba la franja con el nombre, tu ficha y el buscador;
    /// después los rubros con su ícono para filtrar, y los avisos: los de tu carrera primero. Cada
    /// aviso trae el ícono de la pega, el logo con las iniciales de la empresa, el sueldo en su
    /// etiqueta y si cumples lo que piden, siempre dicho en palabras (el color solo acompaña).
    /// Regla: aquí no se decide nada; se dibuja lo que da LifePresenter.JobPortal y se le pasa el
    /// toque de Postular. Filtrar por rubro o buscar por texto solo cambia lo que se ve.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        private const int PortalPadding = 32;
        private const float PortalTile = 128f;
        /// <summary>El ancho de cada rubro en su fila (cabe Construcción sin cortarse).</summary>
        private const float RubroWidth = 236f;

        /// <summary>El rubro elegido para filtrar los avisos (null: todos).</summary>
        private string? _portalRubro;

        /// <summary>Lo escrito en el buscador del portal.</summary>
        private string _portalQuery = string.Empty;

        /// <summary>Donde van los avisos (se vuelve a llenar al escribir en el buscador, sin borrar el buscador).</summary>
        private RectTransform? _portalList;

        /// <summary>Abre el portal desde su ícono: sin filtros, en los avisos.</summary>
        private void OpenJobPortal()
        {
            _portalRubro = null;
            _portalQuery = string.Empty;
            DrawJobPortal(false);
        }

        private void DrawJobPortal(bool applications)
        {
            LifePresenter presenter = _presenter!;
            JobPortalView? portal = presenter.JobPortal();
            if (portal == null)
            {
                DrawHome();
                return;
            }

            AppBrand brand = Theme.JobPortalBrand(portal.Brand);
            Prepare(home: false, title: string.Empty, back: DrawHome);
            JobPortalTheme(brand, portal);

            RectTransform header = UiFactory.Column(_body, "Franja de la marca", PortalPadding, 20, brand.Header);
            header.GetComponent<VerticalLayoutGroup>().padding.top = 4;
            if (brand.ProfileCard)
            {
                PortalProfile(header, brand, portal.Profile);
            }
            else
            {
                BrandText(header, portal.Place, TextSize.Note, brand.HeaderInk, brand, Face.Mono);
            }

            if (!applications)
            {
                PortalSearch(header, brand, presenter.Text("ui.vacante.buscar"));
            }

            RectTransform page = UiFactory.Column(_body, "Portal", PortalPadding, 22);
            PortalTabs(page, brand, presenter, portal, applications);
            if (applications)
            {
                DrawJobApplications(page, brand, presenter, portal);
                return;
            }

            PortalRubros(page, brand, presenter, portal);
            BrandText(page, portal.BlockedNote ?? portal.LeftLabel, TextSize.Note, brand.MutedInk, brand, Face.Mono);
            _portalList = UiFactory.Column(page, "Avisos", 0, 22);
            FillPostings(brand, presenter, portal);
        }

        /// <summary>Los avisos que pasan el rubro elegido y lo escrito: primero los de tu carrera, después los demás.</summary>
        private void FillPostings(AppBrand brand, LifePresenter presenter, JobPortalView portal)
        {
            if (_portalList == null)
            {
                return;
            }

            UiFactory.Clear(_portalList);
            string query = _portalQuery.Trim().ToLowerInvariant();
            List<JobPostingView> shown = portal.Postings
                .Where(p => _portalRubro == null || p.RubroId == _portalRubro)
                .Where(p => query.Length == 0 || p.Title.ToLowerInvariant().Contains(query) || p.Company.ToLowerInvariant().Contains(query))
                .ToList();
            if (shown.Count == 0)
            {
                BrandText(_portalList, presenter.Text("ui.vacante.sin_resultados"), TextSize.Body, brand.MutedInk, brand);
                return;
            }

            List<JobPostingView> yours = shown.Where(p => p.Yours).ToList();
            List<JobPostingView> others = shown.Where(p => !p.Yours).ToList();
            if (yours.Count > 0)
            {
                PortalSection(_portalList, brand, presenter.Text("ui.vacante.nuevo_para_ti"), AdsCount(presenter, yours.Count));
                foreach (JobPostingView posting in yours)
                {
                    JobPostingCard(_portalList, brand, presenter, posting);
                }
            }

            if (others.Count > 0)
            {
                PortalSection(_portalList, brand, presenter.Text(yours.Count > 0 ? "ui.vacante.mas_avisos" : "ui.vacante.avisos"), AdsCount(presenter, others.Count));
                foreach (JobPostingView posting in others)
                {
                    JobPostingCard(_portalList, brand, presenter, posting);
                }
            }
        }

        private static string AdsCount(LifePresenter presenter, int count) =>
            count == 1 ? presenter.Text("ui.vacante.un_aviso") : presenter.Text("ui.vacante.n_avisos", count);

        /// <summary>Los colores de la marca en todo el celular: la franja de arriba, el fondo, la hora y la señal.</summary>
        private void JobPortalTheme(AppBrand brand, JobPortalView portal)
        {
            _screenImage.color = brand.Header;
            _scrollImage.color = brand.Screen;
            _appBarImage.color = brand.Header;
            _clock.color = brand.HeaderInk;
            foreach ((Image Mark, Color Normal) entry in _statusMarks)
            {
                entry.Mark.color = brand.HeaderInk;
            }

            _back.GetComponentInChildren<TextMeshProUGUI>().color = brand.HeaderInk;
            TMP_FontAsset? title = Fonts.Brand(brand.Id, true);
            if (title != null)
            {
                _appTitle.font = title;
            }

            // El logo: el nombre en minúscula con su punto de color ("laburo.").
            _appTitle.richText = true;
            _appTitle.fontSize = TextSize.ScreenTitle;
            _appTitle.fontStyle = FontStyles.Normal;
            _appTitle.color = brand.HeaderInk;
            _appTitle.text = portal.Name.ToLowerInvariant() + "<color=#" + ColorUtility.ToHtmlStringRGB(brand.LogoDot) + ">.</color>";
            BodyLayout(0, 0);
        }

        /// <summary>Tu ficha arriba (Vacante): el ícono de tu carrera, tu título y tu experiencia.</summary>
        private static void PortalProfile(RectTransform parent, AppBrand brand, JobPortalProfileView profile)
        {
            RectTransform card = UiFactory.Child(parent, "Tu ficha");
            UiFactory.RoundedImage(card.gameObject, brand.AccentInk);
            HorizontalLayoutGroup row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(24, 24, 22, 22);
            row.spacing = 22;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            Pieces.IconTile(card, profile.Icon, 96f, brand.Card);
            RectTransform texts = UiFactory.Column(card, "Lo tuyo", 0, 4);
            texts.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            BrandText(texts, profile.Title, TextSize.Body, brand.Ink, brand, title: true);
            BrandText(texts, profile.Detail, TextSize.Note, brand.MutedInk, brand);
        }

        /// <summary>El buscador: una caja con borde grueso para escribir un puesto o una empresa.</summary>
        private void PortalSearch(RectTransform parent, AppBrand brand, string placeholderText)
        {
            RectTransform box = UiFactory.Column(parent, "Buscar", 4, 0, brand.HeaderInk);
            RectTransform inside = UiFactory.Child(box, "Caja");
            Image back = UiFactory.RoundedImage(inside.gameObject, brand.Search);
            LayoutElement size = inside.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = UiFactory.MinButtonHeight;
            RawImage glass = Pieces.EmojiIcon(inside, "\U0001F50D", 48f);
            glass.GetComponent<LayoutElement>().ignoreLayout = true;
            RectTransform glassRect = glass.rectTransform;
            glassRect.anchorMin = glassRect.anchorMax = new Vector2(0f, 0.5f);
            glassRect.pivot = new Vector2(0f, 0.5f);
            glassRect.anchoredPosition = new Vector2(26f, 0f);

            RectTransform area = UiFactory.Child(inside, "Area del texto");
            UiFactory.Stretch(area);
            area.offsetMin = new Vector2(92f, 10f);
            area.offsetMax = new Vector2(-26f, -10f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = BrandText(area, placeholderText, TextSize.Body, brand.SearchInk, brand);
            UiFactory.Stretch(placeholder.rectTransform);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            TextMeshProUGUI text = BrandText(area, string.Empty, TextSize.Body, brand.Ink, brand);
            UiFactory.Stretch(text.rectTransform);
            text.alignment = TextAlignmentOptions.MidlineLeft;
            TMP_InputField input = inside.gameObject.AddComponent<TMP_InputField>();
            input.targetGraphic = back;
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = placeholder;
            input.fontAsset = text.font;
            input.pointSize = TextSize.Body;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.text = _portalQuery;
            input.onValueChanged.AddListener(value =>
            {
                _portalQuery = value;
                JobPortalView? portal = _presenter?.JobPortal();
                if (portal != null)
                {
                    FillPostings(Theme.JobPortalBrand(portal.Brand), _presenter!, portal);
                }
            });
        }

        /// <summary>Las dos pestañas: los avisos y tus postulaciones. La elegida va rellena y con su raya (no solo cambia el color).</summary>
        private void PortalTabs(RectTransform parent, AppBrand brand, LifePresenter presenter, JobPortalView portal, bool applications)
        {
            RectTransform tabs = UiFactory.Child(parent, "Pestañas");
            HorizontalLayoutGroup row = tabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 16;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = true;
            row.childForceExpandHeight = false;
            PortalTab(tabs, brand, presenter.Text("ui.vacante.avisos"), !applications, () => DrawJobPortal(false));
            PortalTab(tabs, brand, presenter.Text("ui.vacante.mis_postulaciones") + " · " + portal.Applications.Count, applications, () => DrawJobPortal(true));
        }

        private static void PortalTab(RectTransform parent, AppBrand brand, string text, bool chosen, Action open)
        {
            RectTransform holder = UiFactory.Column(parent, "Pestaña", 4, 0, brand.Border);
            Button tab = UiFactory.MakeButton(holder, text, chosen ? brand.Accent : brand.Card, chosen ? brand.AccentInk : brand.Ink, () => open(), TextSize.Note, 0, 18);
            TextMeshProUGUI label = tab.GetComponentInChildren<TextMeshProUGUI>();
            ApplyBrandFont(label, brand, chosen);
            label.text = chosen ? "<u>" + text + "</u>" : text;
            label.richText = true;
        }

        /// <summary>Los rubros con su ícono redondo en una fila que se desliza de lado: Todos y cada carrera u oficio con avisos. El elegido va relleno y en su color.</summary>
        private void PortalRubros(RectTransform parent, AppBrand brand, LifePresenter presenter, JobPortalView portal)
        {
            var all = new List<(string? Id, string Icon, string Name)> { (null, "\U0001F4BC", presenter.Text("ui.vacante.todos")) };
            all.AddRange(portal.Rubros.Select(r => ((string?)r.Id, r.Icon, r.Name)));
            RectTransform line = SideRow(parent, 210);
            for (int i = 0; i < all.Count; i++)
            {
                (string? id, string icon, string name) = all[i];
                bool chosen = _portalRubro == id;
                RectTransform cell = UiFactory.Column(line, "Rubro", 0, 8);
                LayoutElement share = cell.gameObject.AddComponent<LayoutElement>();
                share.minWidth = share.preferredWidth = RubroWidth;
                cell.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
                cell.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;

                RectTransform ring = UiFactory.Child(cell, "Circulo");
                LayoutElement ringSize = ring.gameObject.AddComponent<LayoutElement>();
                ringSize.minWidth = ringSize.preferredWidth = 132;
                ringSize.minHeight = ringSize.preferredHeight = 132;
                Circle(ring.gameObject, chosen ? brand.Accent : brand.Border, 132f);
                RectTransform fill = UiFactory.Child(ring, "Relleno");
                fill.anchorMin = fill.anchorMax = new Vector2(0.5f, 0.5f);
                fill.sizeDelta = new Vector2(chosen ? 132f : 122f, chosen ? 132f : 122f);
                Circle(fill.gameObject, chosen ? brand.Accent : brand.Card, chosen ? 132f : 122f);
                RawImage image = Pieces.EmojiIcon(ring, icon, 72f);
                image.GetComponent<LayoutElement>().ignoreLayout = true;
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                Button button = ring.gameObject.AddComponent<Button>();
                button.targetGraphic = fill.GetComponent<Image>();
                string? pick = id;
                button.onClick.AddListener(() =>
                {
                    _portalRubro = pick;
                    DrawJobPortal(false);
                });

                TextMeshProUGUI label = BrandText(cell, name, TextSize.Note, brand.Ink, brand, title: chosen);
                label.alignment = TextAlignmentOptions.Center;
                NoWrap(label);
                if (chosen)
                {
                    label.text = "<u>" + name + "</u>";
                    label.richText = true;
                }
            }

        }

        /// <summary>
        /// Una fila que se desliza de lado, como los rubros de los portales de verdad (asoma el
        /// siguiente para que se note que hay más). Devuelve donde van las cosas de la fila.
        /// </summary>
        private static RectTransform SideRow(RectTransform parent, float height)
        {
            RectTransform view = UiFactory.Child(parent, "Fila que se desliza");
            view.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            view.gameObject.AddComponent<Image>().color = Color.clear;
            SideScroll scroll = view.gameObject.AddComponent<SideScroll>();
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            RectTransform viewport = UiFactory.Child(view, "Vista");
            UiFactory.Stretch(viewport);
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform content = UiFactory.Child(viewport, "Fila");
            content.anchorMin = new Vector2(0f, 0f);
            content.anchorMax = new Vector2(0f, 1f);
            content.pivot = new Vector2(0f, 0.5f);
            content.offsetMin = content.offsetMax = Vector2.zero;
            HorizontalLayoutGroup layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 6;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;

            scroll.viewport = viewport;
            scroll.content = content;
            return content;
        }

        /// <summary>El título de una sección ("NUEVO PARA TI") con cuántos avisos tiene a la derecha.</summary>
        private static void PortalSection(RectTransform parent, AppBrand brand, string title, string? right)
        {
            RectTransform row = UiFactory.Child(parent, "Sección");
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 14, 0);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            TextMeshProUGUI label = BrandText(row, title.ToUpperInvariant(), TextSize.Note, brand.SectionInk, brand, title: true);
            label.characterSpacing = 6f;
            label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            if (right != null)
            {
                TextMeshProUGUI count = BrandText(row, right, TextSize.Note, brand.MutedInk, brand, Face.Mono);
                NoWrap(count);
            }
        }

        /// <summary>
        /// Un aviso: el ícono de la pega (en su cuadro de color en Vacante, suelto a la derecha en
        /// Laburo), el cargo, el logo y el nombre de la empresa, el sueldo en su etiqueta y, en
        /// palabras, si cumples lo que piden. Los que no te van a llamar se ven apagados, con la
        /// sombra gris, pero se pueden abrir.
        /// </summary>
        private void JobPostingCard(RectTransform parent, AppBrand brand, LifePresenter presenter, JobPostingView posting)
        {
            Color ink = posting.Blocked ? brand.FadedInk : brand.Ink;
            RectTransform card = Pieces.ShadowCard(parent, brand.Card, brand.Border, posting.Blocked ? brand.FadedShadow : brand.Shadow, 26, 16);
            Button tap = card.gameObject.AddComponent<Button>();
            tap.targetGraphic = card.GetComponent<Image>();
            tap.onClick.AddListener(() => DrawJobPosting(posting.Id));

            RectTransform top = HRow(card, "Cargo", 24, TextAnchor.UpperLeft);
            if (brand.IconTile)
            {
                Pieces.IconTile(top, posting.Icon, PortalTile, Theme.JobTile(posting.RubroId));
            }

            RectTransform texts = UiFactory.Column(top, "Cargo y empresa", 0, 10);
            texts.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            BrandText(texts, posting.Title, TextSize.Emphasis, ink, brand, title: true);
            CompanyLine(texts, brand, posting.CompanyInitials, posting.Company, posting.Blocked ? brand.FadedInk : brand.MutedInk);
            if (!brand.IconTile)
            {
                Pieces.EmojiIcon(top, posting.Icon, 112f);
            }

            RectTransform bottom = HRow(card, "Sueldo y lo que piden", 16, TextAnchor.MiddleLeft);
            Pill(bottom, brand, posting.Salary, brand.Pay, brand.PayInk, null);
            if (!brand.IconTile)
            {
                Pill(bottom, brand, posting.Experience, brand.Badge, brand.BadgeInk, brand.Border);
            }

            if (posting.Applied)
            {
                Pieces.Stamp(card, presenter.Text("ui.vacante.postulaste"), new Vector2(1f, 0f), new Vector2(-22f, 34f),
                    brand.Sent, brand.StampBack, Face.Title, Fonts.Brand(brand.Id, true));
                return;
            }

            RectTransform fitRow = brand.IconTile ? bottom : HRow(card, "Lo que piden", 12, TextAnchor.MiddleLeft);
            if (brand.IconTile)
            {
                FitBar(fitRow, brand, posting.Requirements);
            }

            TextMeshProUGUI fit = BrandText(fitRow, posting.Reasons[0], TextSize.Note, posting.Meets ? brand.Good : brand.Bad, brand, title: true);
            fit.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>La barrita de cuánto calzas: un trocito por cada cosa que piden, lleno si la cumples. Siempre va con palabras al lado.</summary>
        private static void FitBar(RectTransform parent, AppBrand brand, IReadOnlyList<JobRequirementView> requirements)
        {
            RectTransform bar = HRow(parent, "Cuanto calzas", 6, TextAnchor.MiddleLeft);
            foreach (JobRequirementView requirement in requirements)
            {
                RectTransform piece = UiFactory.Child(bar, requirement.Meets ? "Cumple" : "No cumple");
                LayoutElement size = piece.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = 34;
                size.minHeight = size.preferredHeight = 16;
                UiFactory.RoundedImage(piece.gameObject, requirement.Meets ? brand.Good : brand.Bad).pixelsPerUnitMultiplier = 3f;
            }
        }

        /// <summary>El logo cuadrado con las iniciales de la empresa y su nombre al lado.</summary>
        private static void CompanyLine(RectTransform parent, AppBrand brand, string initials, string company, Color ink)
        {
            RectTransform line = HRow(parent, "Empresa", 12, TextAnchor.MiddleLeft);
            RectTransform badge = UiFactory.Child(line, "Logo de la empresa");
            LayoutElement size = badge.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = 58;
            size.minHeight = size.preferredHeight = 52;
            UiFactory.RoundedImage(badge.gameObject, brand.Badge).pixelsPerUnitMultiplier = 2f;
            TextMeshProUGUI letters = BrandText(badge, initials, TextSize.Note, brand.BadgeInk, brand, title: true);
            letters.alignment = TextAlignmentOptions.Center;
            UiFactory.Stretch(letters.rectTransform);
            letters.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            TextMeshProUGUI name = BrandText(line, company, TextSize.Note, ink, brand);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>Una etiqueta redonda en una sola línea (el sueldo, la experiencia), con borde si se pide.</summary>
        private static void Pill(RectTransform parent, AppBrand brand, string text, Color fill, Color ink, Color? border)
        {
            RectTransform holder = border.HasValue ? UiFactory.Column(parent, "Borde de la etiqueta", 3, 0, border.Value) : parent;
            RectTransform pill = UiFactory.Child(holder, "Etiqueta");
            UiFactory.RoundedImage(pill.gameObject, fill).pixelsPerUnitMultiplier = 1.5f;
            HorizontalLayoutGroup layout = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 8, 8);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            TextMeshProUGUI label = BrandText(pill, text, TextSize.Note, ink, brand, Face.Mono);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>
        /// El aviso abierto: el ícono grande en el color de la pega, la empresa, el cargo, el sueldo
        /// en grande y lo que piden uno por uno, cada uno con "Sí" o "No" en su cuadro y lo que
        /// tienes tú. Abajo, el botón Postular y cuántas postulaciones te quedan.
        /// </summary>
        private void DrawJobPosting(string postingId)
        {
            LifePresenter presenter = _presenter!;
            JobPortalView? portal = presenter.JobPortal();
            JobPostingView? posting = portal?.Postings.FirstOrDefault(p => p.Id == postingId);
            if (portal == null || posting == null)
            {
                DrawJobPortal(false);
                return;
            }

            AppBrand brand = Theme.JobPortalBrand(portal.Brand);
            Prepare(home: false, title: string.Empty, back: () => DrawJobPortal(false));
            JobPortalTheme(brand, portal);

            RectTransform hero = UiFactory.Child(_body, "Icono grande");
            hero.gameObject.AddComponent<Image>().color = brand.IconTile ? Theme.JobTile(posting.RubroId) : brand.Header;
            hero.gameObject.AddComponent<LayoutElement>().preferredHeight = 340;
            RawImage big = Pieces.EmojiIcon(hero, posting.Icon, 220f);
            big.GetComponent<LayoutElement>().ignoreLayout = true;
            big.rectTransform.anchorMin = big.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            RectTransform page = UiFactory.Column(_body, "Aviso", PortalPadding, 16);
            CompanyLine(page, brand, posting.CompanyInitials, posting.Company, brand.Ink);
            BrandText(page, posting.Title, TextSize.Title, brand.Ink, brand, title: true);
            BrandText(page, posting.Experience, TextSize.Note, brand.MutedInk, brand);
            BrandText(page, posting.Salary, TextSize.Amount, brand.Ink, brand, Face.Mono).textWrappingMode = TextWrappingModes.NoWrap;
            BrandText(page, presenter.Text("ui.vacante.sueldo_mes"), TextSize.Note, brand.MutedInk, brand, Face.Mono);

            PortalSection(page, brand, presenter.Text("ui.vacante.lo_que_piden"), null);
            foreach (JobRequirementView requirement in posting.Requirements)
            {
                RectTransform row = HRow(page, "Lo que piden", 22, TextAnchor.MiddleLeft);
                RectTransform mark = UiFactory.Child(row, requirement.Meets ? "Cumple" : "No cumple");
                LayoutElement size = mark.gameObject.AddComponent<LayoutElement>();
                size.minWidth = size.preferredWidth = 88;
                size.minHeight = size.preferredHeight = 64;
                UiFactory.RoundedImage(mark.gameObject, requirement.Meets ? brand.Good : brand.Bad).pixelsPerUnitMultiplier = 1.5f;
                TextMeshProUGUI word = BrandText(mark, presenter.Text(requirement.Meets ? "ui.vacante.si" : "ui.vacante.no"), TextSize.Note,
                    brand.MarkInk, brand, title: true);
                word.alignment = TextAlignmentOptions.Center;
                UiFactory.Stretch(word.rectTransform);
                word.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                RectTransform texts = UiFactory.Column(row, "Qué y lo tuyo", 0, 4);
                texts.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                BrandText(texts, requirement.Label, TextSize.Body, brand.Ink, brand, title: true);
                BrandText(texts, requirement.Detail, TextSize.Note, brand.MutedInk, brand);
            }

            if (posting.Blocked)
            {
                BrandText(page, presenter.Text("ui.vacante.no_llaman"), TextSize.Note, brand.Bad, brand, Face.Mono);
            }

            Space(page, 12f);
            if (posting.Applied)
            {
                BrandText(page, presenter.Text("ui.vacante.postulaste"), TextSize.Emphasis, brand.Ink, brand, title: true).alignment = TextAlignmentOptions.Center;
                return;
            }

            if (!portal.CanApply)
            {
                BrandText(page, portal.BlockedNote ?? string.Empty, TextSize.Body, brand.MutedInk, brand);
                return;
            }

            Button apply = UiFactory.MakeButton(page, presenter.Text("ui.vacante.postular"), brand.Accent, brand.AccentInk, () =>
            {
                presenter.ApplyToPosting(posting.Id);
                if (presenter.Call() != null)
                {
                    // D15-3e: te llamaron al minuto de postular: suena el celular ahí mismo.
                    CallChanged?.Invoke();
                    DrawCall();
                    return;
                }

                Changed?.Invoke();
                DrawJobPortal(true);
            });
            ApplyBrandFont(apply.GetComponentInChildren<TextMeshProUGUI>(), brand, true);
            BrandText(page, portal.LeftLabel, TextSize.Note, brand.MutedInk, brand, Face.Mono).alignment = TextAlignmentOptions.Center;
        }

        /// <summary>
        /// Tus postulaciones: arriba en grande cuántas mandaste, cuántas te llamaron y cuántas te
        /// descartaron; después cada una por semana, con su timbre: TE LLAMARON, ENVIADA,
        /// DESCARTADA o SIN RESPUESTA (la palabra siempre; el color acompaña).
        /// </summary>
        private void DrawJobApplications(RectTransform page, AppBrand brand, LifePresenter presenter, JobPortalView portal)
        {
            RectTransform stats = UiFactory.Child(page, "Cifras");
            HorizontalLayoutGroup statsRow = stats.gameObject.AddComponent<HorizontalLayoutGroup>();
            statsRow.spacing = 16;
            statsRow.childControlWidth = true;
            statsRow.childControlHeight = true;
            statsRow.childForceExpandWidth = true;
            statsRow.childForceExpandHeight = false;
            Stat(stats, brand, portal.Applications.Count, presenter.Text("ui.vacante.enviadas"), brand.Ink);
            Stat(stats, brand, portal.Called, presenter.Text("ui.vacante.llamaron"), brand.Good);
            Stat(stats, brand, portal.Rejected, presenter.Text("ui.vacante.descartadas"), brand.Bad);

            if (portal.Applications.Count == 0)
            {
                BrandText(page, presenter.Text("ui.vacante.ninguna"), TextSize.Body, brand.MutedInk, brand);
                return;
            }

            string? when = null;
            foreach (JobApplicationView application in portal.Applications)
            {
                if (application.When != when)
                {
                    when = application.When;
                    PortalSection(page, brand, when, null);
                }

                JobApplicationCard(page, brand, application);
            }
        }

        private static void Stat(RectTransform parent, AppBrand brand, int number, string label, Color ink)
        {
            RectTransform box = Pieces.ShadowCard(parent, brand.Card, brand.Border, brand.FadedShadow, 18, 4, 3, 6);
            box.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            TextMeshProUGUI value = BrandText(box, number.ToString(), TextSize.BigTitle, ink, brand, Face.Mono);
            value.alignment = TextAlignmentOptions.Center;
            TextMeshProUGUI name = BrandText(box, label, TextSize.Note, brand.MutedInk, brand);
            name.alignment = TextAlignmentOptions.Center;
        }

        /// <summary>Una postulación: el ícono, el cargo, la empresa, el sueldo y el timbre de cómo va.</summary>
        private static void JobApplicationCard(RectTransform parent, AppBrand brand, JobApplicationView application)
        {
            bool closed = application.Kind == JobApplicationState.Rejected || application.Kind == JobApplicationState.NoAnswer;
            RectTransform card = Pieces.ShadowCard(parent, brand.Card, brand.Border, closed ? brand.FadedShadow : brand.Shadow, 24, 14);
            RectTransform top = HRow(card, "Postulación", 22, TextAnchor.UpperLeft);
            if (brand.IconTile)
            {
                Pieces.IconTile(top, application.Icon, 112f, Theme.JobTile(application.RubroId));
            }

            RectTransform texts = UiFactory.Column(top, "Cargo y empresa", 0, 10);
            texts.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            BrandText(texts, application.Title, TextSize.Body, closed ? brand.FadedInk : brand.Ink, brand, title: true);
            CompanyLine(texts, brand, application.CompanyInitials, application.Company, brand.MutedInk);
            if (!brand.IconTile)
            {
                Pieces.EmojiIcon(top, application.Icon, 96f);
            }

            RectTransform bottom = HRow(card, "Sueldo", 12, TextAnchor.MiddleLeft);
            Pill(bottom, brand, application.Salary, brand.Pay, brand.PayInk, null);
            Color ink = application.Kind switch
            {
                JobApplicationState.Called => brand.Good,
                JobApplicationState.Rejected => brand.Bad,
                JobApplicationState.Sent => brand.Sent,
                _ => brand.MutedInk,
            };
            Pieces.Stamp(card, application.State, new Vector2(1f, 0f), new Vector2(-22f, 32f), ink, brand.StampBack, Face.Title, Fonts.Brand(brand.Id, true));
        }

        /// <summary>Una fila de cosas lado a lado.</summary>
        private static RectTransform HRow(RectTransform parent, string name, int spacing, TextAnchor align)
        {
            RectTransform row = UiFactory.Child(parent, name);
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = align;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            return row;
        }

        /// <summary>Un texto con la letra de la marca (de titular o de texto), o la del juego si se pide otra cara.</summary>
        private static TextMeshProUGUI BrandText(Transform parent, string text, int size, Color color, AppBrand brand, Face face = Face.Body, bool title = false)
        {
            TextMeshProUGUI label = UiFactory.Label(parent, text, size, color, FontStyles.Normal, face);
            if (face == Face.Body)
            {
                ApplyBrandFont(label, brand, title);
            }

            return label;
        }

        private static void ApplyBrandFont(TextMeshProUGUI label, AppBrand brand, bool title)
        {
            TMP_FontAsset? font = Fonts.Brand(brand.Id, title);
            if (font != null)
            {
                label.font = font;
                label.fontStyle = FontStyles.Normal;
            }
            else if (title)
            {
                label.fontStyle = FontStyles.Bold;
            }
        }

        /// <summary>El margen y el espacio entre cosas de lo que se ve (el portal dibuja sus propios márgenes).</summary>
        private void BodyLayout(int padding, int spacing)
        {
            VerticalLayoutGroup layout = _body.GetComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(padding, padding, padding, padding);
            layout.spacing = spacing;
        }
    }
}
