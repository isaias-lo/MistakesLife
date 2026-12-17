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
    /// El portal de empleo en la web (boceto aprobado por Isaias el 14-12-2026, ideas 1, 2 y 3):
    /// sin la app, "Tu búsqueda" abre los avisos en el navegador del celular, como una página
    /// sencilla. Arriba la barra gris con la dirección (vacante.cl/empleos), el logo chico con la
    /// dirección y el enlace a tus postulaciones, la franja "Mejor en la app" (una sola vez), el
    /// buscador y una lista simple: enlaces azules subrayados, empresa y sueldo, rayas entre avisos.
    /// Es la misma cuenta que la app (idea 3): lo que postulas aquí sale allá. La web no avisa
    /// (idea 2): sin app no hay ícono ni globo de lo nuevo. Regla: aquí no se decide nada; se
    /// dibuja lo que da LifePresenter.JobPortal y se le pasa el toque de Postular.
    /// </summary>
    public sealed partial class PhoneScreen
    {
        private const int WebPadding = 30;

        /// <summary>Los avisos de la página web (se vuelven a llenar al escribir en el buscador).</summary>
        private RectTransform? _webList;

        /// <summary>La página web del portal: la lista de avisos o tus postulaciones.</summary>
        private void DrawJobPortalWeb(JobPortalView portal, bool applications)
        {
            LifePresenter presenter = _presenter!;
            WebPage(portal, applications ? "ui.portal_web.postulaciones" : "ui.portal_web.empleos");
            WebNav(portal, applications
                ? (presenter.Text("ui.portal_web.ver_avisos"), () => DrawJobPortal(false))
                : (presenter.Text("ui.portal_web.mis_postulaciones"), () => DrawJobPortal(true)));
            if (portal.ShowAppBanner)
            {
                WebBanner(portal);
            }

            RectTransform page = UiFactory.Column(_body, "Página", WebPadding, 18);
            if (applications)
            {
                WebApplications(page, portal);
                WebFooter();
                return;
            }

            WebText(page, presenter.Text("ui.portal_web.titulo", portal.Place), TextSize.Subtitle, Theme.WebInk, true);
            WebSearch(page, portal);
            WebText(page, portal.BlockedNote ?? portal.LeftLabel, TextSize.Note, Theme.WebMuted, false);
            _webList = UiFactory.Column(page, "Avisos", 0, 0);
            FillWebPostings(portal);
            WebFooter();
        }

        /// <summary>La lista: un enlace por aviso con la empresa y el sueldo debajo, separados por una raya.</summary>
        private void FillWebPostings(JobPortalView portal)
        {
            if (_webList == null)
            {
                return;
            }

            LifePresenter presenter = _presenter!;
            UiFactory.Clear(_webList);
            string query = _portalQuery.Trim().ToLowerInvariant();
            List<JobPostingView> shown = portal.Postings
                .Where(p => query.Length == 0 || p.Title.ToLowerInvariant().Contains(query) || p.Company.ToLowerInvariant().Contains(query))
                .ToList();
            WebText(_webList, shown.Count == 1 ? presenter.Text("ui.portal_web.cuantos_uno") : presenter.Text("ui.portal_web.cuantos", shown.Count),
                TextSize.Note, Theme.WebMuted, false);
            if (shown.Count == 0)
            {
                WebText(_webList, presenter.Text("ui.vacante.sin_resultados"), TextSize.Body, Theme.WebMuted, false);
                return;
            }

            foreach (JobPostingView posting in shown)
            {
                WebLine(_webList);
                RectTransform row = UiFactory.Column(_webList, "Aviso", 0, 6);
                row.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 20, 20);
                row.gameObject.AddComponent<LayoutElement>().minHeight = UiFactory.MinButtonHeight;
                Image hit = row.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                Button tap = row.gameObject.AddComponent<Button>();
                tap.targetGraphic = hit;
                string id = posting.Id;
                tap.onClick.AddListener(() =>
                {
                    Sounds.Play(Sound.PencilTap);
                    DrawJobPosting(id);
                });

                RectTransform top = HRow(row, "Cargo", 12, TextAnchor.MiddleLeft);
                // Lo que no te van a llamar se ve apagado, con lo que te falta en palabras (no solo el color).
                TextMeshProUGUI link = WebText(top, posting.Title, TextSize.Body, posting.Blocked ? Theme.WebMuted : Theme.WebLink, true);
                link.fontStyle |= FontStyles.Underline;
                if (posting.Applied || posting.Yours)
                {
                    WebTag(top, presenter.Text(posting.Applied ? "ui.vacante.postulaste" : "ui.vacante.nuevo_para_ti"));
                }

                WebText(row, posting.Company + " · " + posting.Salary, TextSize.Note, Theme.WebMuted, false);
                if (posting.Blocked && posting.Reasons.Count > 0)
                {
                    WebText(row, posting.Reasons[0], TextSize.Note, Theme.WebMuted, false).fontStyle |= FontStyles.Italic;
                }
            }

            WebLine(_webList);
        }

        /// <summary>El aviso en la web: texto con el sueldo, la experiencia, lo que piden y el botón para postular.</summary>
        private void DrawJobPostingWeb(JobPortalView portal, JobPostingView posting)
        {
            LifePresenter presenter = _presenter!;
            WebPage(portal, "ui.portal_web.aviso");
            WebNav(portal, (presenter.Text("ui.portal_web.mis_postulaciones"), () => DrawJobPortal(true)));
            RectTransform page = UiFactory.Column(_body, "Aviso", WebPadding, 16);
            WebText(page, posting.Title, TextSize.Subtitle, Theme.WebInk, true);
            WebText(page, posting.Company + " · " + portal.Place, TextSize.Body, Theme.WebMuted, false);
            WebLine(page);
            WebField(page, presenter.Text("ui.portal_web.sueldo"), posting.Salary + " " + presenter.Text("ui.vacante.sueldo_mes"));
            WebField(page, presenter.Text("ui.portal_web.experiencia"), posting.Experience);
            WebField(page, presenter.Text("ui.portal_web.piden"), string.Join(" · ", posting.Requirements.Select(r => r.Label)));
            WebLine(page);
            if (posting.Blocked)
            {
                WebText(page, presenter.Text("ui.vacante.no_llaman"), TextSize.Note, Theme.WebMuted, false);
            }

            if (posting.Applied)
            {
                WebText(page, presenter.Text("ui.vacante.postulaste"), TextSize.Emphasis, Theme.WebInk, true).alignment = TextAlignmentOptions.Center;
                WebFooter();
                return;
            }

            if (!portal.CanApply)
            {
                WebText(page, portal.BlockedNote ?? string.Empty, TextSize.Body, Theme.WebMuted, false);
                WebFooter();
                return;
            }

            Button apply = UiFactory.MakeButton(page, presenter.Text("ui.portal_web.enviar"), Theme.WebButton, Theme.WebButtonInk, () =>
            {
                presenter.ApplyToPosting(posting.Id);
                if (presenter.Call() != null)
                {
                    // Te llamaron al minuto de postular: suena el celular ahí mismo (como en la app).
                    CallChanged?.Invoke();
                    DrawCall();
                    return;
                }

                Changed?.Invoke();
                DrawJobPortal(true);
            });
            WebFont(apply.GetComponentInChildren<TextMeshProUGUI>(), true);
            WebText(page, portal.LeftLabel, TextSize.Note, Theme.WebMuted, false).alignment = TextAlignmentOptions.Center;
            WebFooter();
        }

        /// <summary>Tus postulaciones en la web: la misma cuenta que la app, cada una con su estado en palabras.</summary>
        private void WebApplications(RectTransform page, JobPortalView portal)
        {
            LifePresenter presenter = _presenter!;
            WebText(page, presenter.Text("ui.portal_web.mis_postulaciones"), TextSize.Subtitle, Theme.WebInk, true);
            WebText(page, presenter.Text("ui.portal_web.misma_cuenta"), TextSize.Note, Theme.WebMuted, false);
            if (portal.Applications.Count == 0)
            {
                WebText(page, presenter.Text("ui.portal_web.ninguna"), TextSize.Body, Theme.WebMuted, false);
                return;
            }

            foreach (JobApplicationView application in portal.Applications)
            {
                WebLine(page);
                RectTransform row = UiFactory.Column(page, "Postulación", 0, 6);
                RectTransform top = HRow(row, "Cargo", 12, TextAnchor.MiddleLeft);
                TextMeshProUGUI title = WebText(top, application.Title, TextSize.Body, Theme.WebInk, true);
                title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                WebTag(top, application.State);
                WebText(row, application.Company + " · " + application.Salary + " · " + application.When, TextSize.Note, Theme.WebMuted, false);
            }

            WebLine(page);
        }

        /// <summary>Los colores del navegador y la dirección arriba, en letra de máquina ("vacante.cl/empleos").</summary>
        private void WebPage(JobPortalView portal, string pathKey)
        {
            Prepare(home: false, title: string.Empty, back: DrawHome);
            _screenImage.color = Theme.WebChrome;
            _scrollImage.color = Theme.WebBack;
            _appBarImage.color = Theme.WebChrome;
            _clock.color = Theme.WebChromeInk;
            foreach ((Image Mark, Color Normal) entry in _statusMarks)
            {
                entry.Mark.color = Theme.WebChromeInk;
            }

            _back.GetComponentInChildren<TextMeshProUGUI>().color = Theme.WebLink;
            TMP_FontAsset? mono = Fonts.Get(Face.Mono);
            if (mono != null)
            {
                _appTitle.font = mono;
            }

            _appTitle.fontSize = TextSize.Note;
            _appTitle.fontStyle = FontStyles.Normal;
            _appTitle.color = Theme.WebChromeInk;
            _appTitle.text = portal.WebAddress + _presenter!.Text(pathKey);
            BodyLayout(0, 0);
        }

        /// <summary>La cabecera del sitio: el logo chico con la dirección y un enlace a la derecha.</summary>
        private void WebNav(JobPortalView portal, (string Text, Action Open) link)
        {
            RectTransform nav = UiFactory.Child(_body, "Cabecera del sitio");
            HorizontalLayoutGroup row = nav.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(WebPadding, WebPadding, 18, 18);
            row.spacing = 16;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            string? logo = AppLogos.ForApp(portal.AppId, portal.Brand);
            if (logo != null)
            {
                Pieces.AppLogo(nav, logo, 64f);
            }

            TextMeshProUGUI site = WebText(nav, portal.WebAddress, TextSize.Body, Theme.WebInk, true);
            site.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            WebLink(nav, link.Text, link.Open);
            WebLine(_body);
        }

        /// <summary>La franja "Mejor en la app" (idea 1): cerrarla con la × la quita para siempre; Bajar abre la app en Vitrina.</summary>
        private void WebBanner(JobPortalView portal)
        {
            LifePresenter presenter = _presenter!;
            RectTransform banner = UiFactory.Child(_body, "Mejor en la app");
            banner.gameObject.AddComponent<Image>().color = Theme.WebBanner;
            HorizontalLayoutGroup row = banner.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(10, WebPadding, 10, 10);
            row.spacing = 12;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;

            Button close = UiFactory.MakeButton(banner, "×", Theme.WebBanner, Theme.WebMuted, () =>
            {
                Sounds.Play(Sound.PencilTap);
                presenter.CloseJobPortalWebBanner();
                DrawJobPortal(false);
            }, TextSize.Subtitle, UiFactory.MinButtonHeight, 0);
            LayoutElement closeSize = close.GetComponent<LayoutElement>() ?? close.gameObject.AddComponent<LayoutElement>();
            closeSize.minWidth = closeSize.preferredWidth = UiFactory.MinButtonHeight;

            TextMeshProUGUI text = WebText(banner, presenter.Text("ui.portal_web.franja"), TextSize.Note, Theme.WebInk, false);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;

            AppBrand brand = Theme.JobPortalBrand(portal.Brand);
            Button download = UiFactory.MakeButton(banner, presenter.Text("ui.portal_web.bajar"), brand.Accent, brand.AccentInk, () =>
            {
                Sounds.Play(Sound.PencilTap);
                DrawVitrina(VitrinaScreen.Page.App, portal.AppId);
            }, TextSize.Note, UiFactory.MinButtonHeight, 28);
            TextMeshProUGUI downloadText = download.GetComponentInChildren<TextMeshProUGUI>();
            ApplyBrandFont(downloadText, brand, true);
            downloadText.textWrappingMode = TextWrappingModes.NoWrap;
            LayoutElement downloadSize = download.GetComponent<LayoutElement>();
            downloadSize.minWidth = downloadSize.preferredWidth = 190;
            downloadSize.flexibleWidth = 0;
        }

        /// <summary>El buscador de la página: una caja con borde y el botón Buscar al lado.</summary>
        private void WebSearch(RectTransform parent, JobPortalView portal)
        {
            LifePresenter presenter = _presenter!;
            RectTransform box = UiFactory.Child(parent, "Buscar");
            box.gameObject.AddComponent<Image>().color = Theme.WebLine;
            HorizontalLayoutGroup row = box.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(3, 3, 3, 3);
            row.spacing = 0;
            row.childControlWidth = true;
            row.childControlHeight = true;
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = true;

            RectTransform inside = UiFactory.Child(box, "Caja");
            Image back = inside.gameObject.AddComponent<Image>();
            back.color = Theme.WebBack;
            LayoutElement size = inside.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = UiFactory.MinButtonHeight;
            size.flexibleWidth = 1;
            RectTransform area = UiFactory.Child(inside, "Area del texto");
            UiFactory.Stretch(area);
            area.offsetMin = new Vector2(24f, 10f);
            area.offsetMax = new Vector2(-24f, -10f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI placeholder = WebText(area, presenter.Text("ui.portal_web.buscar"), TextSize.Body, Theme.WebMuted, false);
            UiFactory.Stretch(placeholder.rectTransform);
            placeholder.alignment = TextAlignmentOptions.MidlineLeft;
            TextMeshProUGUI text = WebText(area, string.Empty, TextSize.Body, Theme.WebInk, false);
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
                JobPortalView? now = _presenter?.JobPortal();
                if (now != null)
                {
                    FillWebPostings(now);
                }
            });

            // Buscar ya filtra al escribir; el botón está porque así se ve una página (y cierra el teclado).
            Button go = UiFactory.MakeButton(box, presenter.Text("ui.portal_web.boton_buscar"), Theme.WebButton, Theme.WebButtonInk, () =>
            {
                input.DeactivateInputField();
                FillWebPostings(portal);
            }, TextSize.Note, UiFactory.MinButtonHeight, 28);
            TextMeshProUGUI goText = go.GetComponentInChildren<TextMeshProUGUI>();
            WebFont(goText, true);
            goText.textWrappingMode = TextWrappingModes.NoWrap;
            LayoutElement goSize = go.GetComponent<LayoutElement>();
            goSize.minWidth = goSize.preferredWidth = 220;
            goSize.flexibleWidth = 0;
        }

        /// <summary>Un dato del aviso: el nombre apagado a la izquierda y el valor a la derecha.</summary>
        private static void WebField(RectTransform parent, string name, string value)
        {
            RectTransform row = HRow(parent, name, 20, TextAnchor.UpperLeft);
            TextMeshProUGUI label = WebText(row, name, TextSize.Note, Theme.WebMuted, false);
            LayoutElement labelSize = label.gameObject.AddComponent<LayoutElement>();
            labelSize.minWidth = labelSize.preferredWidth = 230;
            labelSize.flexibleWidth = 0;
            TextMeshProUGUI text = WebText(row, value, TextSize.Body, Theme.WebInk, true);
            text.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        }

        /// <summary>Un enlace azul subrayado, con alto de botón para tocarlo fácil.</summary>
        private static void WebLink(RectTransform parent, string text, Action open)
        {
            TextMeshProUGUI label = WebText(parent, text, TextSize.Note, Theme.WebLink, true);
            label.fontStyle |= FontStyles.Underline;
            label.alignment = TextAlignmentOptions.MidlineRight;
            LayoutElement size = label.gameObject.AddComponent<LayoutElement>();
            size.minHeight = UiFactory.MinButtonHeight;
            Button tap = label.gameObject.AddComponent<Button>();
            tap.targetGraphic = label;
            tap.onClick.AddListener(() =>
            {
                Sounds.Play(Sound.PencilTap);
                open();
            });
        }

        /// <summary>Una etiqueta chica en una caja ("Nuevo para ti", "Postulaste", el estado de una postulación).</summary>
        private static void WebTag(RectTransform parent, string text)
        {
            RectTransform tag = UiFactory.Child(parent, "Etiqueta");
            UiFactory.RoundedImage(tag.gameObject, Theme.WebTag).pixelsPerUnitMultiplier = 3f;
            HorizontalLayoutGroup layout = tag.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.padding = new RectOffset(14, 14, 4, 4);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            TextMeshProUGUI label = WebText(tag, text, TextSize.Note, Theme.WebLink, true);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>La raya fina entre avisos.</summary>
        private static void WebLine(RectTransform parent)
        {
            RectTransform line = UiFactory.Child(parent, "Raya");
            line.gameObject.AddComponent<Image>().color = Theme.WebLine;
            LayoutElement size = line.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 2;
            size.flexibleWidth = 1;
        }

        /// <summary>El pie de la página: la dirección y los enlaces de siempre, en gris.</summary>
        private void WebFooter()
        {
            RectTransform foot = UiFactory.Column(_body, "Pie de página", WebPadding, 0, Theme.WebSoft);
            WebText(foot, _presenter!.Text("ui.portal_web.pie"), TextSize.Note, Theme.WebMuted, false);
        }

        /// <summary>Un texto con la letra común de página web.</summary>
        private static TextMeshProUGUI WebText(Transform parent, string text, int size, Color color, bool strong)
        {
            TextMeshProUGUI label = UiFactory.Label(parent, text, size, color);
            WebFont(label, strong);
            return label;
        }

        private static void WebFont(TextMeshProUGUI label, bool strong)
        {
            TMP_FontAsset? font = Fonts.Brand("web", strong);
            if (font != null)
            {
                // La letra ya es gruesa o semigruesa: sin negrita encima (TextMeshPro la cambiaría por la del juego).
                label.font = font;
                label.fontStyle = FontStyles.Normal;
            }
            else if (strong)
            {
                label.fontStyle = FontStyles.Bold;
            }
        }
    }
}
