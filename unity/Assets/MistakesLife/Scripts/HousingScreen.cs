#nullable enable

using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Dónde vives (D7a-3b, bocetos aprobados por Isaias el 28-11-2026:
    /// https://claude.ai/artifact/HABn7tVsxU6HLBT2cBZMK7). Se abre desde "Más". Rearmada el 29-11
    /// con las piezas comunes (<see cref="Pieces"/>) y las reglas de forma de docs/diseno-juego.md:
    /// la franja Pacífico arriba con Volver, una idea por pantalla, primero una foto o un número
    /// grande, clasificados de dos líneas con foto (el detalle al tocar), listas de 5 como máximo,
    /// montos que no se cortan y rojo o verde solo para lo malo y lo bueno.
    /// Solo dibuja lo que da el núcleo (LifePresenter): nada se calcula aquí.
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
            Person,
            Rent,
        }

        /// <summary>Lo que se ve de una lista antes de "Ver más" (regla de forma 4).</summary>
        private const int ShortList = 5;

        /// <summary>Alto de la foto grande con que empieza una pantalla.</summary>
        private const int BigPhoto = 560;

        private static readonly string[] Filters = { "todos", "pieza", "departamento", "casa", "alcanza" };

        private readonly Transform _parent;
        private readonly Transform _studioOwner;
        private RectTransform? _layer;
        private RectTransform _top = null!;
        private RectTransform _body = null!;
        private HousingPhotos? _photos;
        private LifePresenter? _presenter;

        // Por dónde vas: la pila de páginas para volver atrás, y lo que se está mirando.
        private readonly Stack<Page> _history = new Stack<Page>();
        private Page _page;
        private string _communeId = string.Empty;
        private string _listingId = string.Empty;
        private string _filter = "todos";
        private bool _showAll;
        private RoommateRowView? _person;
        private string _personGroup = string.Empty;
        private HousingAnswerView? _answer;

        // Lo que vas eligiendo al publicar tu casa (D7b-3b): el precio (su posición), la garantía y el corredor.
        private int _rentPrice = 1;
        private int _rentDeposit = 1;
        private bool _rentBroker;

        /// <param name="parent">Dónde se dibuja la pantalla.</param>
        /// <param name="studioOwner">Dueño del estudio donde se sacan las fotos de las viviendas (fuera de la interfaz).</param>
        public HousingScreen(Transform parent, Transform studioOwner)
        {
            _parent = parent;
            _studioOwner = studioOwner;
        }

        /// <summary>Se llama cuando algo cambia la vida (te mudas, llega un roomie): la casa y las barras se redibujan.</summary>
        public System.Action? Changed { get; set; }

        public bool IsOpen => _layer != null && _layer.gameObject.activeSelf;

        /// <summary>Si hay algo que mostrar: tu casa propia, tu arriendo o, de adulto, el mapa para buscar.</summary>
        public static bool Has(LifePresenter presenter) => presenter.OwnedHome() != null || presenter.CurrentLease() != null || presenter.HousingSearch() != null;

        public void Show(LifePresenter presenter)
        {
            Ensure();
            _presenter = presenter;
            _history.Clear();
            _answer = null;
            _page = presenter.OwnedHome() != null || presenter.CurrentLease() != null || presenter.HousingSearch() == null ? Page.Home : Page.Map;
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

        /// <summary>Para las capturas: abre una página ("casa", "mapa", "comuna", "avisos", "aviso" o "roomies").</summary>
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
                case "arrendar":
                    Go(Page.Rent);
                    break;
                default:
                    Go(Page.Home);
                    break;
            }
        }

        /// <summary>Arma una sola vez: el fondo, la franja de arriba y el papel con scroll.</summary>
        private void Ensure()
        {
            if (_layer != null)
            {
                return;
            }

            _layer = UiFactory.Overlay(_parent, "Dónde vives", Theme.Background);
            RectTransform frame = UiFactory.Column(_layer, "Hoja", 0, 0);
            UiFactory.Stretch(frame);
            _top = UiFactory.Column(frame, "Arriba", 0, 0);
            _body = UiFactory.ScrollColumn(frame, "Contenido", 40, 28);
            _photos = new HousingPhotos(_studioOwner);
        }

        private void Go(Page page)
        {
            Sounds.Play(Sound.PageTurn);
            _history.Push(_page);
            _page = page;
            _showAll = false;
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
            _showAll = false;
            Redraw();
        }

        private void Redraw()
        {
            LifePresenter presenter = _presenter!;
            UiFactory.Clear(_top);
            UiFactory.Clear(_body);
            _body.anchoredPosition = Vector2.zero;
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
                case Page.Person:
                    DrawPerson(presenter);
                    break;
                case Page.Rent:
                    DrawRent(presenter);
                    break;
                default:
                    DrawHome(presenter);
                    break;
            }
        }

        /// <summary>La franja Pacífico de arriba, con el título de la página y Volver.</summary>
        private void Top(string title) => Pieces.TopBar(_top, title, Back);

        /// <summary>Tu casa (boceto 6): la foto, tu parte al mes en grande y tu contrato; o que vives con tu familia.</summary>
        private void DrawHome(LifePresenter presenter)
        {
            Top(presenter.Text("ui.grupo.donde_vives"));
            if (presenter.OwnedHome() is OwnedHomeView owned)
            {
                DrawOwned(presenter, owned);
                return;
            }

            LeaseView? lease = presenter.CurrentLease();
            bool canSearch = presenter.HousingSearch() != null;
            if (lease == null)
            {
                Pieces.Photo(_body, FamilyPhoto(presenter), false, BigPhoto);
                Pieces.Header(_body, string.Empty, presenter.Text("ui.vivienda.con_tu_familia_titulo"));
                UiFactory.Label(_body, presenter.Text("ui.vivienda.con_tu_familia"), TextSize.Body, Theme.MutedInk);
                if (canSearch)
                {
                    Pieces.Button(_body, presenter.Text("ui.vivienda.buscar_boton"), ButtonKind.Primary, () => Go(Page.Map));
                }

                return;
            }

            Pieces.Photo(_body, _photos!.Get(lease.TypeId, lease.FormId, lease.Class), false, BigPhoto);
            Pieces.Header(_body, string.Empty, lease.Title);
            Pieces.BigNumber(_body, presenter.Text("ui.vivienda.tu_parte_mes"), lease.ShareAmount);
            Pieces.Row(_body, lease.ContractLabel, null, lease.LeaveNote);
            if (lease.CommuteLabel.Length > 0)
            {
                Pieces.Row(_body, lease.CommuteLabel);
            }

            Pieces.Row(_body, presenter.Text("ui.vivienda.roomies_boton"), "›", null, RowTone.Normal, () => Go(Page.Roommates));
            if (lease.Neighbors.Count > 0)
            {
                // Tus vecinos (D7a-5c): gente con nombre que vive al lado; los momentos del barrio pasan con ellos.
                Section(presenter.Text("ui.vivienda.vecinos"));
                foreach (ProfileRowView neighbor in lease.Neighbors)
                {
                    Pieces.Row(_body, neighbor.Label, neighbor.Value, neighbor.Detail);
                }
            }

            if (canSearch)
            {
                Pieces.Button(_body, presenter.Text("ui.vivienda.buscar_otra"), ButtonKind.Secondary, () => Go(Page.Map));
            }
        }

        /// <summary>
        /// Tu casa (D7b-3a, sección Casa aprobada por Isaias el 06-12-2026): la foto 3D de tu casa por dentro,
        /// lo que vale hoy en grande con su rango, la barra de lo tuyo y lo del banco, y lo que paga un
        /// dueño (dividendo, contribuciones o ABL, avalúo) y cómo le fue al mercado. Si todavía arriendas
        /// mientras se cumple el aviso, se dice abajo.
        /// </summary>
        private void DrawOwned(LifePresenter presenter, OwnedHomeView owned)
        {
            Pieces.Photo(_body, _photos!.Get(owned.TypeId, owned.FormId, owned.Class), false, BigPhoto);
            Pieces.Header(_body, presenter.Text("ui.casa.titulo"), owned.Title);
            Pieces.BigNumber(_body, presenter.Text("ui.casa.vale"), owned.ValueLabel, owned.RangeLabel);
            Pieces.Equity(_body, owned.EquityShare, owned.MineLabel, owned.BankLabel);
            Pieces.Row(_body, owned.LivesLabel);
            foreach (ProfileRowView row in owned.Rows)
            {
                Pieces.Row(_body, row.Label, row.Value, row.Detail);
            }

            if (presenter.CurrentLease() is LeaseView lease)
            {
                Pieces.Row(_body, presenter.Text("ui.casa.arriendas", lease.Title), lease.ShareAmount, lease.ContractLabel);
            }

            // Arrendarla (D7b-3b): abre la página donde la publicas, eliges arrendatario o ves quién vive ahí.
            if (presenter.HomeRental() is HomeRentalView rental)
            {
                string? rentNote = rental.TenantName.Length > 0 ? rental.TenantName : rental.Stage == "postulantes" || rental.Stage == "esperando" ? rental.Note : null;
                Pieces.Row(_body, presenter.Text("ui.arrendar.titulo"), "›", rentNote, RowTone.Normal, () => Go(Page.Rent));
            }

            if (owned.Neighbors.Count > 0)
            {
                Section(presenter.Text("ui.vivienda.vecinos"));
                foreach (ProfileRowView neighbor in owned.Neighbors)
                {
                    Pieces.Row(_body, neighbor.Label, neighbor.Value, neighbor.Detail);
                }
            }

            UiFactory.Label(_body, presenter.Text("ui.casa.papeles"), TextSize.Note, Theme.MutedInk);
        }

        /// <summary>
        /// Arrendarla (D7b-3b, boceto "Publicar tu casa" de la sección Casa): las cuentas reales antes de
        /// publicar (lo que se arrienda en tu comuna frente a tu dividendo), el precio, la garantía y el
        /// corredor; después las fichas de los postulantes en papel (lo bueno con "+", lo que preocupa con
        /// "−", nunca solo color); y cuando ya la arrendaste, quién vive ahí, lo que te paga y cuándo se va.
        /// </summary>
        private void DrawRent(LifePresenter presenter)
        {
            Top(presenter.Text("ui.arrendar.titulo"));
            HomeRentalView? rental = presenter.HomeRental();
            OwnedHomeView? owned = presenter.OwnedHome();
            if (rental == null || owned == null)
            {
                return;
            }

            Pieces.Photo(_body, _photos!.Get(owned.TypeId, owned.FormId, owned.Class), false, BigPhoto);
            Pieces.Header(_body, presenter.Text("app.mi_techo"), owned.Title);
            if (rental.Stage == "arrendada")
            {
                Section(rental.TenantName);
                foreach (ProfileRowView row in rental.TenantRows)
                {
                    Pieces.Row(_body, row.Label, row.Value, row.Detail);
                }

                RentAccounts(rental);
                if (rental.CanAskForHome)
                {
                    Pieces.Button(_body, presenter.Text("ui.arrendar.boton.pedir"), ButtonKind.Secondary, () => Answer(presenter.AskForHome()));
                }

                return;
            }

            if (rental.MarketAmount.Length > 0)
            {
                Pieces.BigNumber(_body, rental.MarketTitle, rental.MarketAmount);
            }

            RentAccounts(rental);
            if (rental.Note.Length > 0)
            {
                UiFactory.Label(_body, rental.Note, TextSize.Body, Theme.MutedInk);
            }

            if (rental.Stage == "publicar")
            {
                Section(presenter.Text("ui.arrendar.precio_titulo"));
                _rentPrice = Mathf.Clamp(_rentPrice, 0, rental.Prices.Count - 1);
                Pieces.Tabs(_body, rental.Prices.Select(p => p.Label).ToList(), _rentPrice, i => { _rentPrice = i; Redraw(); });
                UiFactory.Label(_body, rental.Prices[_rentPrice].Detail, TextSize.Note, Theme.FadedInk);

                Section(presenter.Text("ui.arrendar.garantia_titulo"));
                int deposit = Mathf.Max(0, rental.Deposits.ToList().FindIndex(d => d.Value == _rentDeposit));
                Pieces.Tabs(_body, rental.Deposits.Select(d => d.Label).ToList(), deposit, i => { _rentDeposit = rental.Deposits[i].Value; Redraw(); });
                UiFactory.Label(_body, rental.Deposits[deposit].Detail, TextSize.Note, Theme.FadedInk);

                Section(presenter.Text("ui.arrendar.corredor_titulo"));
                Pieces.Tabs(_body, new[] { presenter.Text("ui.arrendar.sin_corredor"), presenter.Text("ui.arrendar.con_corredor") }, _rentBroker ? 1 : 0, i => { _rentBroker = i == 1; Redraw(); });
                UiFactory.Label(_body, rental.BrokerLabel, TextSize.Note, Theme.FadedInk);

                int price = rental.Prices[_rentPrice].Value;
                int months = rental.Deposits[deposit].Value;
                bool broker = _rentBroker;
                Pieces.Button(_body, presenter.Text("ui.arrendar.boton.publicar"), ButtonKind.Primary, () => Answer(presenter.ListHome(price, months, broker)));
            }

            foreach (TenantApplicantView applicant in rental.Applicants)
            {
                int id = applicant.PersonId;
                var gains = new List<string>();
                var losses = new List<string>();
                (applicant.IncomeBad ? losses : gains).Add(applicant.Income);
                (applicant.DebtsBad ? losses : gains).Add(applicant.Debts);
                (applicant.ReferenceBad ? losses : gains).Add(applicant.Reference);
                Pieces.OptionCard(_body, applicant.Name, string.Empty, applicant.Work, gains, losses,
                    presenter.Text("ui.arrendar.boton.elegir"), () => Answer(presenter.AcceptTenant(id)));
            }

            if (rental.Stage == "esperando" || rental.Stage == "postulantes")
            {
                Pieces.Button(_body, presenter.Text("ui.arrendar.boton.sacar"), ButtonKind.Secondary, () =>
                {
                    presenter.UnlistHome();
                    Changed?.Invoke();
                    Redraw();
                });
            }

            if (rental.CanMoveIn)
            {
                Pieces.Button(_body, presenter.Text("ui.arrendar.boton.mudarte"), ButtonKind.Secondary, () => Answer(presenter.MoveIntoOwnHome()));
            }
        }

        /// <summary>Las cuentas reales de arrendar tu casa: la rentabilidad, tu dividendo y si te sobra o te falta (con palabras, no solo color), y el impuesto.</summary>
        private void RentAccounts(HomeRentalView rental)
        {
            if (rental.YieldLabel.Length > 0)
            {
                Pieces.Row(_body, rental.YieldLabel);
            }

            if (rental.DividendLabel.Length > 0)
            {
                Pieces.Row(_body, rental.DividendLabel);
            }

            Pieces.Row(_body, rental.BalanceLabel, null, null, rental.BalanceGood ? RowTone.Good : RowTone.Bad);
            if (rental.TaxLabel.Length > 0)
            {
                Pieces.Row(_body, rental.TaxLabel);
            }
        }

        /// <summary>El mapa de la ciudad (boceto 1): una foto de la ciudad y sus comunas, cada una en dos líneas.</summary>
        private void DrawMap(LifePresenter presenter)
        {
            CityMapView? map = presenter.HousingSearch();
            Top(presenter.Text("ui.vivienda.buscar_boton"));
            if (map == null)
            {
                return;
            }

            // La maqueta 3D de la ciudad (D7a-4): ciudad.santiago, hecha en Blender.
            CommuneRowView first = map.Communes[0];
            Pieces.Photo(_body, _photos!.Get(map.CityId.Length > 0 ? map.CityId : "vivienda.ciudad." + first.Class, "vivienda.casa", first.Class), false, BigPhoto);
            Pieces.Header(_body, map.Title, presenter.Text("ui.vivienda.elige_comuna"));
            foreach (CommuneRowView commune in map.Communes.Take(ShortList))
            {
                string id = commune.Id;
                string note = commune.IsHere ? commune.ClassLabel + " · " + presenter.Text("ui.vivienda.aqui") : commune.ClassLabel;
                Pieces.Row(_body, commune.Name, commune.FromLabel, note, RowTone.Normal, () =>
                {
                    _communeId = id;
                    Go(Page.Commune);
                });
            }
        }

        /// <summary>La ficha de la comuna (boceto 2): la foto, desde cuánto arriendas en grande, el viaje y los avisos.</summary>
        private void DrawCommune(LifePresenter presenter)
        {
            CommuneProfileView? profile = presenter.CommuneProfile(_communeId);
            Top(profile?.Name ?? string.Empty);
            if (profile == null)
            {
                return;
            }

            // La foto de la comuna: una vivienda típica de sus avisos (la del medio, ni la más barata ni la más cara).
            IReadOnlyList<ListingRowView> typical = presenter.Listings(profile.Id);
            if (typical.Count > 0)
            {
                ListingRowView middle = typical[typical.Count / 2];
                Pieces.Photo(_body, _photos!.Get(middle.TypeId, middle.FormId, middle.Class), false, BigPhoto);
            }

            if (profile.FromAmount.Length > 0)
            {
                Pieces.BigNumber(_body, presenter.Text("ui.vivienda.desde_mes"), profile.FromAmount, profile.ClassLabel);
            }

            if (profile.CommuteLabel.Length > 0)
            {
                Pieces.Row(_body, profile.CommuteLabel, null, profile.CommuteNote);
            }

            Pieces.Row(_body, profile.RentsLabel, null, profile.RangeLabel);

            // Cómo es vivir aquí (D7a-5b): datos reales de la comuna, cada uno con su año.
            if (profile.Facts.Count > 0)
            {
                Section(presenter.Text("ui.vivienda.ficha.titulo"));
                foreach (ProfileRowView fact in profile.Facts)
                {
                    Pieces.Row(_body, fact.Label, fact.Value, fact.Detail);
                }
            }

            Pieces.Button(_body, presenter.Text("ui.vivienda.ver_avisos"), ButtonKind.Primary, () =>
            {
                _filter = "todos";
                Go(Page.Listings);
            });
        }

        /// <summary>Los avisos (boceto 3 A): clasificados con foto, del más barato al más caro; las pestañas filtran.</summary>
        private void DrawListings(LifePresenter presenter)
        {
            CommuneProfileView? profile = presenter.CommuneProfile(_communeId);
            Top(presenter.Text("ui.vivienda.avisos_en", profile?.Name ?? string.Empty));

            var labels = Filters.Select(f => presenter.Text("ui.vivienda.filtro." + f)).ToList();
            Pieces.Tabs(_body, labels, System.Array.IndexOf(Filters, _filter), index =>
            {
                Sounds.Play(Sound.PencilTap);
                _filter = Filters[index];
                _showAll = false;
                Redraw();
            });

            IReadOnlyList<ListingRowView> rows = presenter.Listings(_communeId, _filter);
            if (rows.Count == 0)
            {
                UiFactory.Label(_body, presenter.Text("ui.vivienda.sin_avisos"), TextSize.Body, Theme.MutedInk);
                return;
            }

            IEnumerable<ListingRowView> shown = _showAll ? rows : rows.Take(ShortList);
            foreach (ListingRowView row in shown)
            {
                string id = row.Id;
                string tag = presenter.Text(row.Affordable ? "ui.vivienda.te_alcanza" : "ui.vivienda.no_te_alcanza");
                Pieces.PhotoCard(_body, _photos!.Get(row.TypeId, row.FormId, row.Class), row.Title, row.RentLabel, tag, row.Affordable ? RowTone.Good : RowTone.Bad, () =>
                {
                    _listingId = id;
                    Go(Page.Listing);
                });
            }

            if (!_showAll && rows.Count > ShortList)
            {
                Pieces.Button(_body, presenter.Text("ui.vivienda.ver_mas", rows.Count - ShortList), ButtonKind.Secondary, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    _showAll = true;
                    Redraw();
                });
            }
        }

        /// <summary>El aviso abierto (boceto 4): la foto, el arriendo en grande, lo que te piden con ✓ o ✗, y postular o las salidas.</summary>
        private void DrawListing(LifePresenter presenter)
        {
            ListingDetailView? listing = presenter.Listing(_listingId);
            Top(presenter.Text("ui.vivienda.aviso_titulo"));
            if (listing == null)
            {
                return;
            }

            Pieces.Photo(_body, _photos!.Get(listing.TypeId, listing.FormId, listing.Class), false, BigPhoto);
            Pieces.Header(_body, listing.ByLabel, listing.Title);
            Pieces.BigNumber(_body, presenter.Text("ui.vivienda.arriendo_mes"), listing.RentLabel, listing.Details);
            if (listing.FeesLabel.Length > 0)
            {
                Pieces.Row(_body, presenter.Text("ui.vivienda.aviso.gastos_comunes"), listing.FeesLabel);
            }

            Pieces.Row(_body, presenter.Text("ui.vivienda.aviso.entrar"), listing.EntryLabel, listing.EntryNote);

            Section(presenter.Text("ui.vivienda.aviso.te_piden"));
            foreach (RequirementView requirement in listing.Requirements)
            {
                Pieces.Row(_body, requirement.Label, presenter.Text(requirement.Met ? "ui.vivienda.cumples" : "ui.vivienda.no_cumples"), null, requirement.Met ? RowTone.Good : RowTone.Bad);
            }

            if (listing.CanRent)
            {
                string id = listing.Id;
                // Ir a verla gasta una tarde libre, una sola vez por aviso (D7a-5).
                string label = presenter.Text(listing.Visited ? "ui.vivienda.postular" : "ui.vivienda.ir_a_verla");
                string hint = listing.Visited ? presenter.Text("ui.vivienda.ya_la_viste") : presenter.Text("ui.vivienda.ir_a_verla_nota", listing.AfternoonsLeft);
                Pieces.Button(_body, label, ButtonKind.Primary, () => Apply(presenter, id, null), hint);
                return;
            }

            if (listing.Outs.Count == 0)
            {
                return;
            }

            Section(presenter.Text("ui.vivienda.aviso.puedes"));
            foreach (HousingOutView way in listing.Outs)
            {
                string id = listing.Id;
                int? guarantor = way.PersonId;
                UnityAction pick;
                if (way.Kind == "aval")
                {
                    pick = () => Apply(presenter, id, guarantor);
                }
                else if (way.Kind == "roomie")
                {
                    pick = () => Go(Page.Roommates);
                }
                else
                {
                    pick = () =>
                    {
                        _filter = "todos";
                        Back();
                    };
                }

                Pieces.Row(_body, way.Title, "›", way.Message, RowTone.Normal, pick);
            }
        }

        /// <summary>Postula (solo o con aval) y muestra la respuesta.</summary>
        private void Apply(LifePresenter presenter, string listingId, int? guarantorId) => Answer(presenter.RentListing(listingId, guarantorId));

        /// <summary>La respuesta (boceto 4): la franja verde si te lo arriendan, la cifra en rojo si no.</summary>
        private void DrawAnswer(LifePresenter presenter)
        {
            Top(presenter.Text("ui.grupo.donde_vives"));
            if (_answer == null)
            {
                return;
            }

            if (_answer.Done)
            {
                LeaseView? lease = presenter.CurrentLease();
                if (lease != null)
                {
                    Pieces.Photo(_body, _photos!.Get(lease.TypeId, lease.FormId, lease.Class), false, BigPhoto);
                }

                Pieces.Band(_body, _answer.Title, BandKind.Good);
                UiFactory.Label(_body, _answer.Message, TextSize.Body, Theme.Ink);
                Pieces.Button(_body, presenter.Text("ui.vivienda.ver_tu_casa"), ButtonKind.Primary, () =>
                {
                    _history.Clear();
                    _page = Page.Home;
                    Sounds.Play(Sound.PageTurn);
                    Redraw();
                });
                return;
            }

            Pieces.Header(_body, string.Empty, _answer.Title);
            Pieces.Row(_body, _answer.Message, presenter.Text("ui.vivienda.no_cumples"), null, RowTone.Bad);
            Pieces.Button(_body, presenter.Text("ui.vivienda.volver"), ButtonKind.Secondary, Back);
        }

        /// <summary>Roomies (boceto 5): tu parte en grande, y quienes viven contigo, tu gente y quienes respondieron tu aviso, en dos líneas.</summary>
        private void DrawRoommates(LifePresenter presenter)
        {
            RoommatesView? view = presenter.Roommates();
            Top(presenter.Text("ui.vivienda.roomies_titulo"));
            if (view == null)
            {
                UiFactory.Label(_body, presenter.Text("ui.vivienda.roomies_sin_arriendo"), TextSize.Body, Theme.MutedInk);
                return;
            }

            Pieces.BigNumber(_body, presenter.Text("ui.vivienda.tu_parte_mes"), view.ShareAmount, view.RoomLabel);
            People(presenter, presenter.Text("ui.vivienda.roomies_viven"), view.Current, "viven");
            People(presenter, presenter.Text("ui.vivienda.roomies_tu_gente"), view.Candidates.OrderByDescending(c => c.WouldSayYes).ToList(), "gente");
            People(presenter, presenter.Text("ui.vivienda.roomies_desconocidos"), view.Applicants, "aviso");

            Section(presenter.Text("ui.vivienda.roomies_aviso"));
            UiFactory.Label(_body, view.AdNote, TextSize.Body, Theme.MutedInk);
            if (view.CanPostAd)
            {
                Pieces.Button(_body, presenter.Text("ui.vivienda.roomies_publicar"), ButtonKind.Secondary, () =>
                {
                    Sounds.Play(Sound.PencilTap);
                    presenter.PostRoommateAd();
                    Redraw();
                });
            }
        }

        /// <summary>Un grupo de personas: hasta 5, cada una en dos líneas; al tocarla se ve qué te diría.</summary>
        private void People(LifePresenter presenter, string title, IReadOnlyList<RoommateRowView> rows, string group)
        {
            if (rows.Count == 0)
            {
                return;
            }

            Section(title);
            foreach (RoommateRowView row in rows.Take(ShortList))
            {
                RoommateRowView person = row;
                string? value = group != "viven" && row.WouldSayYes ? presenter.Text("ui.vivienda.dice_si") : null;
                Pieces.Row(_body, row.Name, value, row.Line, row.WouldSayYes ? RowTone.Good : RowTone.Normal, () =>
                {
                    _person = person;
                    _personGroup = group;
                    Go(Page.Person);
                });
            }
        }

        /// <summary>Una persona: quién es, lo que te diría y lo que puedes hacer.</summary>
        private void DrawPerson(LifePresenter presenter)
        {
            RoommateRowView? row = _person;
            Top(presenter.Text("ui.vivienda.roomies_titulo"));
            if (row == null)
            {
                return;
            }

            Pieces.Header(_body, row.Line, row.Name);
            if (row.Answer.Length > 0)
            {
                UiFactory.Label(_body, row.Answer, TextSize.Subtitle, Theme.Ink, FontStyles.Italic);
            }

            int id = row.PersonId;
            switch (_personGroup)
            {
                case "viven":
                    Pieces.Button(_body, presenter.Text("ui.vivienda.roomies_que_se_vaya"), ButtonKind.Secondary, () =>
                    {
                        presenter.RemoveRoommate(id);
                        Changed?.Invoke();
                        Back();
                    });
                    break;
                case "gente" when row.WouldSayYes:
                    Pieces.Button(_body, presenter.Text("ui.vivienda.roomies_invitar"), ButtonKind.Primary, () => Answer(presenter.InviteRoommate(id)));
                    break;
                case "aviso" when row.WouldSayYes:
                    Pieces.Button(_body, presenter.Text("ui.vivienda.roomies_elegir"), ButtonKind.Primary, () => Answer(presenter.AcceptRoommateApplicant(id)));
                    break;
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

        /// <summary>La casa de tu familia: la del barrio según el nivel del hogar (las mismas que se ven en la calle).</summary>
        private Texture FamilyPhoto(LifePresenter presenter)
        {
            int level = presenter.Snapshot().Home.HouseholdLevel;
            string classId = level < 35 ? "baja" : level < 60 ? "media" : "alta";
            return _photos!.Get("vivienda.familia." + classId, "vivienda.casa", classId);
        }

        /// <summary>El nombre de una parte de la página, chico y en letra de máquina, con la cabecera de diario.</summary>
        private void Section(string text) => UiFactory.Label(_body, text, TextSize.Note, Theme.FadedInk, FontStyles.Bold | FontStyles.UpperCase, Face.Mono);
    }
}
