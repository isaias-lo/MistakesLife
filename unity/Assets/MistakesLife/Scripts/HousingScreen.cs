#nullable enable

using System.Collections.Generic;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Dónde vives (D7a-3b, bocetos aprobados por Isaias el 28-11-2026:
    /// https://claude.ai/artifact/HABn7tVsxU6HLBT2cBZMK7). Se abre desde "Más". Muestra tu arriendo
    /// (o que vives con tu familia), el mapa de la ciudad con sus comunas, la ficha de cada comuna,
    /// los avisos como clasificados de un diario, el aviso abierto con lo que te piden y sus salidas,
    /// la respuesta y los roomies. Usa la identidad aprobada el 29-11: título de diario con doble
    /// raya, montos en letra mono, amarillo solo para lo tuyo, verde para lo bueno y rojo para lo
    /// malo. Solo dibuja lo que da el núcleo (LifePresenter): nada se calcula aquí.
    /// La maqueta 3D de la ciudad y las fotos 3D de cada vivienda llegan con sus modelos de Blender (D7a-4).
    /// </summary>
    public sealed class HousingScreen
    {
        private enum Page
        {
            Home,
            Map,
            Commune,
            Listings,
            Listing,
            Answer,
            Roommates,
        }

        private static readonly string[] Filters = { "todos", "pieza", "departamento", "casa", "alcanza" };

        private readonly Transform _parent;
        private RectTransform? _layer;
        private RectTransform _body = null!;
        private TextMeshProUGUI _backLabel = null!;
        private LifePresenter? _presenter;

        // Por dónde vas: la pila de páginas para volver atrás, y lo que se está mirando.
        private readonly Stack<Page> _history = new Stack<Page>();
        private Page _page;
        private string _communeId = string.Empty;
        private string _listingId = string.Empty;
        private string _filter = "todos";
        private HousingAnswerView? _answer;

        public HousingScreen(Transform parent)
        {
            _parent = parent;
        }

        /// <summary>Se llama cuando algo cambia la vida (te mudas, llega un roomie): la casa y las barras se redibujan.</summary>
        public System.Action? Changed { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Si hay algo que mostrar: tu arriendo o, de adulto, el mapa para buscar.</summary>
        public static bool Has(LifePresenter presenter) => presenter.CurrentLease() != null || presenter.HousingSearch() != null;

        public void Show(LifePresenter presenter)
        {
            Ensure();
            _presenter = presenter;
            _history.Clear();
            _answer = null;
            _page = presenter.CurrentLease() != null || presenter.HousingSearch() == null ? Page.Home : Page.Map;
            _layer!.gameObject.SetActive(true);
            _layer.SetAsLastSibling();
            Redraw();
        }

        public void Close()
        {
            if (_layer != null)
            {
                _layer.gameObject.SetActive(false);
            }
        }

        /// <summary>Para las capturas: abre una página ("mapa", "comuna", "avisos", "aviso", "roomies" o "casa").</summary>
        public void OpenForCapture(LifePresenter presenter, string page, string communeId)
        {
            Show(presenter);
            _communeId = communeId;
            switch (page)
            {
                case "mapa":
                    Go(Page.Map);
                    break;
                case "comuna":
                    Go(Page.Commune);
                    break;
                case "avisos":
                    Go(Page.Listings);
                    break;
                case "aviso":
                    IReadOnlyList<ListingRowView> rows = presenter.Listings(communeId);
                    if (rows.Count > 0)
                    {
                        _listingId = rows[rows.Count - 1].Id;
                        Go(Page.Listing);
                    }

                    break;
                case "roomies":
                    Go(Page.Roommates);
                    break;
                default:
                    Go(Page.Home);
                    break;
            }
        }

        /// <summary>Arma una sola vez: el fondo, el papel con scroll y el botón de volver abajo.</summary>
        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Dónde vives", Theme.Background);
            RectTransform frame = UiFactory.Column(_layer, "Hoja", 28, 20);
            UiFactory.Stretch(frame);
            _body = UiFactory.ScrollColumn(frame, "Contenido", 36, 18);
            Button back = UiFactory.MakeButton(frame, string.Empty, Theme.Option, Theme.Ink, Back);
            _backLabel = back.GetComponentInChildren<TextMeshProUGUI>();
        }

        private void Go(Page page)
        {
            Sounds.Play(Sound.PageTurn);
            _history.Push(_page);
            _page = page;
            Redraw();
        }

        /// <summary>Vuelve a la página anterior; desde la primera, cierra.</summary>
        private void Back()
        {
            if (_history.Count == 0)
            {
                Close();
                return;
            }

            Sounds.Play(Sound.PageTurn);
            _page = _history.Pop();
            Redraw();
        }

        private void Redraw()
        {
            LifePresenter presenter = _presenter!;
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
            _backLabel.text = presenter.Text(_history.Count == 0 ? "ui.boton.cerrar" : "ui.vivienda.volver");
            switch (_page)
            {
                case Page.Map:
                    DrawMap(presenter);
                    break;
                case Page.Commune:
                    DrawCommune(presenter);
                    break;
                case Page.Listings:
                    DrawListings(presenter);
                    break;
                case Page.Listing:
                    DrawListing(presenter);
                    break;
                case Page.Answer:
                    DrawAnswer(presenter);
                    break;
                case Page.Roommates:
                    DrawRoommates(presenter);
                    break;
                default:
                    DrawHome(presenter);
                    break;
            }
        }

        /// <summary>Tu casa (boceto 6): lo que arriendas, tu contrato, tu parte y el viaje; o que vives con tu familia.</summary>
        private void DrawHome(LifePresenter presenter)
        {
            Header(presenter.Text("ui.grupo.donde_vives"));
            LeaseView? lease = presenter.CurrentLease();
            if (lease == null)
            {
                UiFactory.Label(_body, presenter.Text("ui.vivienda.con_tu_familia"), TextSize.Body, Theme.MutedInk);
            }
            else
            {
                RectTransform card = Card("Tu arriendo");
                UiFactory.Label(card, lease.Title, TextSize.Subtitle, Theme.Ink, FontStyles.Bold, Face.Title);
                UiFactory.Label(card, lease.ContractLabel, TextSize.Body, Theme.Ink);
                UiFactory.Label(card, lease.ShareLabel, TextSize.Body, Theme.Ink, FontStyles.Bold, Face.Mono);
                if (lease.CommuteLabel.Length > 0)
                {
                    UiFactory.Label(card, lease.CommuteLabel, TextSize.Body, Theme.Ink);
                }

                UiFactory.Label(card, lease.LeaveNote, TextSize.Note, Theme.MutedInk, FontStyles.Italic);
            }

            if (presenter.HousingSearch() != null)
            {
                UiFactory.MakeButton(_body, presenter.Text(lease == null ? "ui.vivienda.buscar_boton" : "ui.vivienda.buscar_otra"), Theme.Accent, Theme.AccentText, () => Go(Page.Map));
            }

            if (presenter.Roommates() != null)
            {
                UiFactory.MakeButton(_body, presenter.Text("ui.vivienda.roomies_boton"), Theme.Option, Theme.Ink, () => Go(Page.Roommates));
            }
        }

        /// <summary>El mapa de la ciudad (boceto 1): cada comuna con su nombre, su clase y desde cuánto, grandes.</summary>
        private void DrawMap(LifePresenter presenter)
        {
            CityMapView? map = presenter.HousingSearch();
            if (map == null)
            {
                return;
            }

            Header(map.Title);
            UiFactory.Label(_body, presenter.Text("ui.vivienda.mapa_nota"), TextSize.Note, Theme.MutedInk, FontStyles.Italic);
            foreach (CommuneRowView commune in map.Communes)
            {
                string id = commune.Id;
                RectTransform card = TappableCard(commune.Name, () =>
                {
                    _communeId = id;
                    Go(Page.Commune);
                });
                RectTransform top = Row(card, "Nombre", 16);
                TextMeshProUGUI name = UiFactory.Label(top, commune.Name, TextSize.Title, Theme.Ink, FontStyles.Normal, Face.Title);
                name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                if (commune.IsHere)
                {
                    UiFactory.Label(top, presenter.Text("ui.vivienda.vives_aqui"), TextSize.Note, Theme.Accent, FontStyles.Bold);
                }

                RectTransform bottom = Row(card, "Clase y precio", 16);
                TextMeshProUGUI kind = UiFactory.Label(bottom, commune.ClassLabel, TextSize.Body, Theme.MutedInk);
                kind.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(bottom, commune.FromLabel, TextSize.Body, Theme.Ink, FontStyles.Bold, Face.Mono);
            }
        }

        /// <summary>La ficha de la comuna (boceto 2): el viaje a tu pega primero, después los arriendos.</summary>
        private void DrawCommune(LifePresenter presenter)
        {
            CommuneProfileView? profile = presenter.CommuneProfile(_communeId);
            if (profile == null)
            {
                return;
            }

            Header(profile.Name);
            UiFactory.Label(_body, profile.ClassLabel, TextSize.Body, Theme.MutedInk);
            if (profile.CommuteLabel.Length > 0)
            {
                RectTransform commute = Card("Viaje");
                UiFactory.Label(commute, presenter.Text("ui.vivienda.ficha.viaje"), TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
                UiFactory.Label(commute, profile.CommuteLabel, TextSize.Emphasis, Theme.Ink, FontStyles.Bold);
                if (profile.CommuteNote.Length > 0)
                {
                    UiFactory.Label(commute, profile.CommuteNote, TextSize.Note, Theme.MutedInk);
                }
            }

            RectTransform rents = Card("Arriendos");
            UiFactory.Label(rents, presenter.Text("ui.vivienda.ficha.arriendos"), TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
            UiFactory.Label(rents, profile.RentsLabel, TextSize.Body, Theme.Ink);
            if (profile.RangeLabel.Length > 0)
            {
                UiFactory.Label(rents, profile.RangeLabel, TextSize.Emphasis, Theme.Ink, FontStyles.Bold, Face.Mono);
            }

            UiFactory.Label(_body, presenter.Text("ui.vivienda.ficha.mas_datos"), TextSize.Note, Theme.MutedInk, FontStyles.Italic);
            UiFactory.MakeButton(_body, presenter.Text("ui.vivienda.ver_avisos"), Theme.Accent, Theme.AccentText, () =>
            {
                _filter = "todos";
                Go(Page.Listings);
            });
        }

        /// <summary>Los avisos (boceto 3 A): como clasificados de diario, del más barato al más caro; lo que no te alcanza, apagado y con el porqué.</summary>
        private void DrawListings(LifePresenter presenter)
        {
            CommuneProfileView? profile = presenter.CommuneProfile(_communeId);
            Header(presenter.Text("ui.vivienda.avisos_en", profile?.Name ?? string.Empty));

            // Los filtros: el que está puesto en tinta oscura.
            RectTransform chips = Row(_body, "Filtros", 10);
            foreach (string filter in Filters)
            {
                string f = filter;
                bool on = _filter == filter;
                Button chip = UiFactory.MakeButton(chips, presenter.Text("ui.vivienda.filtro." + filter), on ? Theme.Ink : Theme.Option, on ? Theme.Background : Theme.Ink, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    _filter = f;
                    Redraw();
                }, TextSize.Note, 0, 14);
                chip.gameObject.GetComponent<LayoutElement>().flexibleWidth = 1;
            }

            IReadOnlyList<ListingRowView> rows = presenter.Listings(_communeId, _filter);
            UiFactory.Label(_body, presenter.Text("ui.vivienda.avisos_cuantos", rows.Count), TextSize.Note, Theme.MutedInk, FontStyles.Normal, Face.Mono);
            foreach (ListingRowView row in rows)
            {
                string id = row.Id;
                RectTransform card = TappableCard(row.Title, () =>
                {
                    _listingId = id;
                    Go(Page.Listing);
                });
                Color ink = row.Affordable ? Theme.Ink : Theme.FadedInk;
                RectTransform top = Row(card, "Título y precio", 16);
                TextMeshProUGUI title = UiFactory.Label(top, row.Title, TextSize.Emphasis, ink, FontStyles.Bold, Face.Title);
                title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
                UiFactory.Label(top, row.RentLabel, TextSize.Emphasis, ink, FontStyles.Bold, Face.Mono);
                UiFactory.Label(card, row.Details, TextSize.Note, ink);
                UiFactory.Label(card, row.Extra, TextSize.Note, Theme.MutedInk);
                if (!row.Affordable && row.WhyNot.Length > 0)
                {
                    UiFactory.Label(card, row.WhyNot, TextSize.Note, Theme.Bad, FontStyles.Italic);
                }
            }
        }

        /// <summary>El aviso abierto (boceto 4): la vivienda, lo que cuesta entrar, lo que te piden con ✓ y ✗, y las salidas.</summary>
        private void DrawListing(LifePresenter presenter)
        {
            ListingDetailView? listing = presenter.Listing(_listingId);
            if (listing == null)
            {
                return;
            }

            Header(listing.Title);
            UiFactory.Label(_body, listing.Details, TextSize.Body, Theme.Ink);
            UiFactory.Label(_body, listing.ByLabel, TextSize.Note, Theme.MutedInk);

            RectTransform money = Card("Lo que cuesta");
            Amount(money, presenter.Text("ui.vivienda.aviso.arriendo"), listing.RentLabel);
            if (listing.FeesLabel.Length > 0)
            {
                Amount(money, presenter.Text("ui.vivienda.aviso.gastos_comunes"), listing.FeesLabel);
            }

            Amount(money, presenter.Text("ui.vivienda.aviso.entrar"), listing.EntryLabel);
            UiFactory.Label(money, listing.EntryNote, TextSize.Note, Theme.MutedInk, FontStyles.Italic);

            UiFactory.Label(_body, presenter.Text("ui.vivienda.aviso.te_piden").ToUpperInvariant(), TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
            foreach (RequirementView requirement in listing.Requirements)
            {
                RectTransform line = Row(_body, "Requisito", 14);
                UiFactory.Label(line, requirement.Met ? "✓" : "✗", TextSize.Body, requirement.Met ? Theme.Good : Theme.Bad, FontStyles.Bold);
                TextMeshProUGUI label = UiFactory.Label(line, requirement.Label, TextSize.Body, Theme.Ink);
                label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            }

            if (listing.CanRent)
            {
                string id = listing.Id;
                UiFactory.MakeButton(_body, presenter.Text("ui.vivienda.postular"), Theme.Accent, Theme.AccentText, () => Apply(presenter, id, null));
                return;
            }

            if (listing.Outs.Count > 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.vivienda.aviso.puedes").ToUpperInvariant(), TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
            }

            foreach (HousingOutView way in listing.Outs)
            {
                RectTransform card = Card(way.Title);
                UiFactory.Label(card, way.Title, TextSize.Body, Theme.Ink, FontStyles.Bold);
                UiFactory.Label(card, way.Message, TextSize.Note, Theme.MutedInk);
                string id = listing.Id;
                switch (way.Kind)
                {
                    case "aval":
                        int? guarantor = way.PersonId;
                        UiFactory.MakeButton(card, presenter.Text("ui.vivienda.postular_aval"), Theme.Option, Theme.Ink, () => Apply(presenter, id, guarantor), TextSize.Body, 0, 18);
                        break;
                    case "roomie":
                        UiFactory.MakeButton(card, presenter.Text("ui.vivienda.ver_roomies"), Theme.Option, Theme.Ink, () => Go(Page.Roommates), TextSize.Body, 0, 18);
                        break;
                    default:
                        UiFactory.MakeButton(card, presenter.Text("ui.vivienda.ver_dueno"), Theme.Option, Theme.Ink, () =>
                        {
                            _filter = "todos";
                            Back();
                        }, TextSize.Body, 0, 18);
                        break;
                }
            }
        }

        /// <summary>Postula (solo o con aval) y muestra la respuesta.</summary>
        private void Apply(LifePresenter presenter, string listingId, int? guarantorId)
        {
            _answer = presenter.RentListing(listingId, guarantorId);
            Sounds.Play(_answer.Done ? Sound.Approved : Sound.RedMark);
            Haptics.Light();
            if (_answer.Done)
            {
                Changed?.Invoke();
            }

            Go(Page.Answer);
        }

        /// <summary>La respuesta (boceto 4): "Te lo arriendan" en verde o "No te lo arriendan" en rojo, con las cifras.</summary>
        private void DrawAnswer(LifePresenter presenter)
        {
            if (_answer == null)
            {
                return;
            }

            Header(_answer.Title);
            UiFactory.Label(_body, _answer.Message, TextSize.Body, _answer.Done ? Theme.Good : Theme.Bad);
            if (_answer.Done)
            {
                UiFactory.MakeButton(_body, presenter.Text("ui.vivienda.ver_tu_casa"), Theme.Accent, Theme.AccentText, () =>
                {
                    _history.Clear();
                    _page = Page.Home;
                    Sounds.Play(Sound.PageTurn);
                    Redraw();
                });
            }
        }

        /// <summary>Roomies (boceto 5): quienes viven contigo, tu gente con lo que te diría y el aviso de "busco roomie".</summary>
        private void DrawRoommates(LifePresenter presenter)
        {
            RoommatesView? view = presenter.Roommates();
            Header(presenter.Text("ui.vivienda.roomies_titulo"));
            if (view == null)
            {
                UiFactory.Label(_body, presenter.Text("ui.vivienda.roomies_sin_arriendo"), TextSize.Body, Theme.MutedInk);
                return;
            }

            UiFactory.Label(_body, view.Title, TextSize.Body, Theme.Ink, FontStyles.Bold);
            UiFactory.Label(_body, view.RoomLabel, TextSize.Note, Theme.MutedInk);
            UiFactory.Label(_body, view.ShareLabel, TextSize.Body, Theme.Ink, FontStyles.Bold, Face.Mono);

            if (view.Current.Count > 0)
            {
                Section(presenter.Text("ui.vivienda.roomies_viven"));
                foreach (RoommateRowView row in view.Current)
                {
                    int id = row.PersonId;
                    PersonRow(row, presenter.Text("ui.vivienda.roomies_que_se_vaya"), Theme.Option, () =>
                    {
                        presenter.RemoveRoommate(id);
                        Changed?.Invoke();
                        Redraw();
                    });
                }
            }

            if (view.Candidates.Count > 0)
            {
                Section(presenter.Text("ui.vivienda.roomies_tu_gente"));
                foreach (RoommateRowView row in view.Candidates)
                {
                    int id = row.PersonId;
                    PersonRow(row, row.WouldSayYes ? presenter.Text("ui.vivienda.roomies_invitar") : null, Theme.Accent, () => Answer(presenter.InviteRoommate(id)));
                }
            }

            Section(presenter.Text("ui.vivienda.roomies_desconocidos"));
            foreach (RoommateRowView row in view.Applicants)
            {
                int id = row.PersonId;
                PersonRow(row, row.WouldSayYes ? presenter.Text("ui.vivienda.roomies_elegir") : null, Theme.Accent, () => Answer(presenter.AcceptRoommateApplicant(id)));
            }

            UiFactory.Label(_body, view.AdNote, TextSize.Note, Theme.MutedInk, FontStyles.Italic);
            if (view.CanPostAd)
            {
                UiFactory.MakeButton(_body, presenter.Text("ui.vivienda.roomies_publicar"), Theme.Option, Theme.Ink, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    presenter.PostRoommateAd();
                    Redraw();
                });
            }
        }

        private void Answer(HousingAnswerView answer)
        {
            _answer = answer;
            Sounds.Play(answer.Done ? Sound.Approved : Sound.RedMark);
            Haptics.Light();
            if (answer.Done)
            {
                Changed?.Invoke();
            }

            Go(Page.Answer);
        }

        /// <summary>Una persona: su nombre, en qué anda y lo que gana, lo que te diría y, si se puede, un botón.</summary>
        private void PersonRow(RoommateRowView row, string? action, Color actionColor, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform card = Card(row.Name);
            UiFactory.Label(card, row.Name, TextSize.Body, Theme.Ink, FontStyles.Bold);
            if (row.Line.Length > 0)
            {
                UiFactory.Label(card, row.Line, TextSize.Note, Theme.MutedInk);
            }

            if (row.Answer.Length > 0)
            {
                UiFactory.Label(card, row.Answer, TextSize.Note, row.WouldSayYes ? Theme.Good : Theme.MutedInk, FontStyles.Italic);
            }

            if (action != null)
            {
                UiFactory.MakeButton(card, action, actionColor, actionColor == Theme.Accent ? Theme.AccentText : Theme.Ink, onClick, TextSize.Body, 0, 18);
            }
        }

        /// <summary>El título de la página como cabecera de diario: grande y con doble raya debajo.</summary>
        private void Header(string text)
        {
            UiFactory.Label(_body, text, TextSize.ScreenTitle, Theme.Ink, FontStyles.Normal, Face.Title);
            Rule(4);
            Rule(2);
        }

        /// <summary>El nombre de un grupo, en mayúsculas y letra mono, con su raya.</summary>
        private void Section(string text)
        {
            Rule(2);
            UiFactory.Label(_body, text.ToUpperInvariant(), TextSize.Note, Theme.MutedInk, FontStyles.Bold, Face.Mono);
        }

        /// <summary>Una tarjeta del fondo cálido.</summary>
        private RectTransform Card(string name) => UiFactory.Column(_body, name, 28, 8, Theme.Card);

        /// <summary>Una tarjeta que se toca entera (una comuna, un aviso).</summary>
        private RectTransform TappableCard(string name, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform card = Card(name);
            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card.GetComponent<Image>();
            button.onClick.AddListener(onClick);
            return card;
        }

        /// <summary>Un monto con su nombre a la izquierda y la cifra en letra mono a la derecha.</summary>
        private static void Amount(Transform parent, string label, string amount)
        {
            RectTransform row = Row(parent, label, 16);
            TextMeshProUGUI name = UiFactory.Label(row, label, TextSize.Body, Theme.Ink);
            name.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
            UiFactory.Label(row, amount, TextSize.Body, Theme.Ink, FontStyles.Bold, Face.Mono);
        }

        /// <summary>Una raya del alto pedido, en tinta.</summary>
        private void Rule(int height)
        {
            RectTransform rule = UiFactory.Child(_body, "Raya");
            rule.gameObject.AddComponent<Image>().color = Theme.Ink;
            LayoutElement size = rule.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = height;
        }

        /// <summary>Una fila horizontal que reparte a sus hijos de izquierda a derecha.</summary>
        private static RectTransform Row(Transform parent, string name, int spacing)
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
    }
}
