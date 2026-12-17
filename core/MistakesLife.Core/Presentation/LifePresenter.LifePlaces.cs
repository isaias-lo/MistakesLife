using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu vida" por lugares (opción A elegida por Isaias el 16-12-2026, bocetos de la ronda 2). Reemplaza a los cinco
    /// grupos del 14-12: en vez de un menú de menús, cada lugar de tu vida (Cuidarte, Tu barrio, Tu pega, Tu casa,
    /// Papeles) muestra lo que puedes HACER ahí este mes, con verbo, su costo (tiempo libre y plata, idea 60) y las
    /// veces del mes (idea 61). Lo que todavía no puedes va apagado con su requisito real (idea 59), lo que pasa en
    /// una app lleva su logo (idea 63) y arriba van tus deseos de la etapa (idea 58) y tu tiempo libre (idea 65).
    /// Los módulos de la barra de abajo (Tu gente, Estudios, Dinero, Celular) no se repiten aquí.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Los lugares, en el orden en que se muestran cuando todos tienen algo que hacer.</summary>
        public static readonly string[] LifePlaceIds = { "cuidarte", "barrio", "pega", "casa", "papeles" };

        /// <summary>Cuántas actividades del barrio se ven en Tu vida; el resto está en el mapa (para no alargar la página).</summary>
        public const int BarrioRowsShown = 4;

        /// <summary>Tu vida hoy: tus deseos, tu tiempo libre y los lugares con lo que puedes hacer en cada uno.</summary>
        public LifePlacesView LifePlaces()
        {
            World world = Session.World;
            Character player = world.Player;
            var places = new List<LifePlaceView>
            {
                CarePlace(player),
                BarrioPlace(world, player),
                WorkPlace(world, player),
                HomePlace(),
                PapersPlace(player),
            };

            List<LifePlaceView> shown = places.Where(p => p.Rows.Count > 0).ToList();
            List<LifePlaceView> ordered = shown.Where(p => !p.AllLocked).Concat(shown.Where(p => p.AllLocked)).ToList();
            List<WishView> wishes = Wishes().Where(w => w.Open).OrderByDescending(w => w.Highlighted).Take(2).ToList();
            return new LifePlacesView(wishes, FreeTime(), ordered);
        }

        // ─── Cuidarte: tu salud, cómo estás y lo que haces por tu cuerpo ───

        private LifePlaceView CarePlace(Character player)
        {
            var rows = new List<LifeDoView>();
            string appointment = AppointmentLine(player);
            rows.Add(new LifeDoView(LifeDoView.DoorKind, "salud", T(appointment.Length > 0 ? "ui.vida.hacer.salud_hora" : "ui.vida.hacer.salud"),
                appointment.Length > 0 ? appointment : T("ui.vida.salud.linea"))
            {
                Badge = appointment.Length > 0 ? 1 : 0,
            });
            rows.AddRange(ActionRows(player, "salud"));
            List<StatusView> heavy = Statuses().Where(s => !s.Good).ToList();
            rows.Add(new LifeDoView(LifeDoView.DoorKind, "estados", T("ui.vida.hacer.estados"),
                heavy.Count == 0 ? T("ui.vida.estados.bien") : Text("ui.vida.estados.pesan", string.Join(", ", heavy.Take(2).Select(s => s.Title.ToLowerInvariant())))));
            // Lo que te pesa ya va en "Ver cómo estás": arriba no se repite.
            return new LifePlaceView("cuidarte", T("ui.vida.lugar.cuidarte"), T("ui.vida.lugar.cuidarte.bien"), rows);
        }

        /// <summary>Lo que se hace al tiro en un grupo (descansar, hacer deporte), sin lugar del barrio.</summary>
        private IEnumerable<LifeDoView> ActionRows(Character player, string group)
        {
            World world = Session.World;
            foreach (DoableActionView action in Actions(group))
            {
                ActionDefinition definition = Session.Content.Action(action.Id)!;
                Character? person = action.PersonId.HasValue ? world.GetCharacter(action.PersonId.Value) : null;
                yield return new LifeDoView(LifeDoView.ActionKind, action.Id, action.Title, action.Why)
                {
                    PersonId = action.PersonId,
                    Gives = action.Gives,
                    FreeTimeCost = action.FreeTimeCost,
                    Price = PriceLabel(world, player, definition),
                    Times = TimesLabel(world, player, definition, person),
                    CanAfford = action.CanAfford,
                    Blocked = action.CanAfford ? null : NotEnough(world, player, definition),
                };
            }
        }

        // ─── Tu barrio: los lugares y lo que se hace en ellos ───

        private LifePlaceView BarrioPlace(World world, Character player)
        {
            var rows = new List<LifeDoView>();
            NeighborhoodView? neighborhood = Neighborhood();
            string commune = player.Residence == null ? string.Empty : T(player.Residence.CommuneId);
            if (neighborhood == null)
            {
                return new LifePlaceView("barrio", T("ui.vida.lugar.barrio"), commune, rows);
            }

            int age = player.AgeInYears(world.Date);
            string? country = player.Residence?.CountryId;
            IReadOnlyList<ActionOption> options = ActionRules.Available(world, Session.Content, player, null);
            var open = new List<LifeDoView>();
            LifeDoView? firstLocked = null;
            foreach (MapPlaceView place in neighborhood.Places.Where(p => p.Opens == null))
            {
                foreach (ActionDefinition action in Session.Content.Actions.Where(a => a.Place == place.Id && (a.CountryId == null || a.CountryId == country)))
                {
                    if (age < action.MinAge)
                    {
                        firstLocked ??= new LifeDoView(LifeDoView.LockedKind, action.Id, T(action.Id), place.Name)
                        {
                            PlaceId = place.Id,
                            Locked = Text("ui.vida.bloqueo.desde_edad", action.MinAge),
                        };
                        continue;
                    }

                    if (!options.Any(o => o.Definition == action))
                    {
                        continue;
                    }

                    bool canAfford = ActionRules.CanAfford(world, Session.Content, player, action);
                    open.Add(new LifeDoView(LifeDoView.PlaceKind, action.Id, T(action.Id), place.Name)
                    {
                        PlaceId = place.Id,
                        Gives = action.Effects.Select(e => e.Key == "carino" ? new ChangeView(T("ui.barrio.relacion"), e.Value > 0) : Change(e.Key, e.Value, null)).ToList(),
                        FreeTimeCost = action.Afternoons,
                        Price = PriceLabel(world, player, action),
                        Times = TimesLabel(world, player, action, null),
                        CanAfford = canAfford,
                        Blocked = canAfford ? null : NotEnough(world, player, action),
                    });
                }
            }

            // Primero lo que alcanza; dentro de eso, el orden de los paquetes (los lugares de base primero).
            rows.AddRange(open.Where(r => r.CanAfford).Concat(open.Where(r => !r.CanAfford)).Take(BarrioRowsShown));
            if (firstLocked != null)
            {
                rows.Add(firstLocked);
            }

            int more = System.Math.Max(0, open.Count - BarrioRowsShown);
            rows.Add(new LifeDoView(LifeDoView.DoorKind, "barrio", T("ui.vida.hacer.barrio"),
                more > 1 ? Text("ui.vida.barrio.mas", more) : more == 1 ? T("ui.vida.barrio.una_mas") : T("ui.vida.barrio.linea")));
            return new LifePlaceView("barrio", T("ui.vida.lugar.barrio"), commune, rows);
        }

        // ─── Tu pega: tu trabajo o tu búsqueda ───

        private LifePlaceView WorkPlace(World world, Character player)
        {
            var rows = new List<LifeDoView>();
            string title = T("ui.vida.lugar.pega");
            if (!player.IsAlive)
            {
                return new LifePlaceView("pega", title, string.Empty, rows);
            }

            string? brand = JobPortalRules.Definition(Session.Content, player)?.Brand;
            if (player.Job != null)
            {
                bool searching = player.HasFlag(JobSearchRules.SearchingFlag);
                rows.Add(new LifeDoView(LifeDoView.DoorKind, "trabajo", T("ui.vida.hacer.trabajo"), T("ui.vida.trabajo.con_pega")));
                if (brand != null)
                {
                    rows.Add(new LifeDoView(LifeDoView.DoorKind, "trabajo", T(searching ? "ui.vida.hacer.buscar_pega_sigue" : "ui.vida.hacer.mirar_ofertas"),
                        T(searching ? "ui.vida.trabajo.buscando" : "ui.vida.trabajo.ofertas")) { App = brand });
                }

                var place = new LifePlaceView("pega", title, T("ui.vida.lugar.pega.con"), rows);
                Character? boss = Work.WorkRules.Boss(world, player);
                if (boss != null)
                {
                    place.PersonId = boss.Id;
                    place.PersonLine = Text("ui.vida.lugar.pega.jefe", boss.FirstName);
                }

                return place;
            }

            if (JobSearchPage() is JobSearchPageView search)
            {
                rows.Add(new LifeDoView(LifeDoView.DoorKind, "trabajo", T(search.Searching ? "ui.vida.hacer.buscar_pega_sigue" : "ui.vida.hacer.buscar_pega"),
                    T(search.Searching ? "ui.vida.trabajo.buscando" : "ui.vida.trabajo.sin_buscar")) { App = brand });
                return new LifePlaceView("pega", title, T("ui.vida.lugar.pega.sin"), rows);
            }

            if (Work.WorkRules.InTeam(player))
            {
                rows.Add(new LifeDoView(LifeDoView.DoorKind, "trabajo", T("ui.vida.hacer.trabajo"), T("ui.vida.trabajo.con_pega")));
                return new LifePlaceView("pega", title, T("ui.vida.lugar.pega.con"), rows);
            }

            rows.Add(new LifeDoView(LifeDoView.LockedKind, "trabajo", T("ui.vida.hacer.buscar_pega"), T("ui.vida.trabajo.linea"))
            {
                Locked = Text("ui.vida.bloqueo.desde_edad", SearchMinimumAge),
                App = brand,
            });
            return new LifePlaceView("pega", title, T("ui.vida.lugar.pega.sin"), rows);
        }

        // ─── Tu casa: dónde vives ───

        private LifePlaceView HomePlace()
        {
            var rows = new List<LifeDoView>();
            string title = T("ui.vida.lugar.casa");
            Character player = Session.World.Player;
            CountryDefinition? country = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId);
            string brand = country?.Economy?.Housing?.Purchase?.Brand ?? "mitecho";
            if (OwnedHome() != null)
            {
                rows.Add(new LifeDoView(LifeDoView.DoorKind, "donde_vives", T("ui.vida.hacer.casa_propia"), T("ui.vida.casa.linea")));
                return new LifePlaceView("casa", title, T("ui.vida.casa.propia"), rows);
            }

            if (CurrentLease() != null)
            {
                rows.Add(new LifeDoView(LifeDoView.DoorKind, "donde_vives", T("ui.vida.hacer.casa_arriendo"), T("ui.vida.casa.linea")));
                rows.Add(new LifeDoView(LifeDoView.DoorKind, "donde_vives", T("ui.vida.hacer.casa_buscar_otra"), T("ui.vida.casa.avisos")) { App = brand });
                return new LifePlaceView("casa", title, T("ui.vida.casa.arriendo"), rows);
            }

            if (HousingSearch() != null)
            {
                rows.Add(new LifeDoView(LifeDoView.DoorKind, "donde_vives", T("ui.vida.hacer.casa_buscar"), T("ui.vida.casa.avisos")) { App = brand });
                return new LifePlaceView("casa", title, T("ui.vida.casa.buscando"), rows);
            }

            rows.Add(new LifeDoView(LifeDoView.LockedKind, "donde_vives", T("ui.vida.hacer.casa_buscar"), T("ui.vida.casa.avisos"))
            {
                Locked = T("ui.vida.bloqueo.casa"),
                App = brand,
            });
            return new LifePlaceView("casa", title, T("ui.vida.lugar.casa.familia"), rows);
        }

        // ─── Papeles: tus causas y tu testamento ───

        private LifePlaceView PapersPlace(Character player)
        {
            var rows = new List<LifeDoView>();
            IReadOnlyList<CourtCaseView> cases = CourtCases();
            int openCases = cases.Count(c => c.IsOpen);
            if (cases.Count > 0)
            {
                rows.Add(new LifeDoView(LifeDoView.DoorKind, "tramites", T("ui.vida.hacer.tramites"),
                    openCases == 0 ? T("ui.vida.tramites.cerrados") : Text("ui.vida.tramites.abiertos", openCases)) { Badge = openCases });
            }

            InheritanceDefinition? rules = InheritanceRules(player);
            if (rules?.Will != null)
            {
                WillView? will = MyWill();
                if (will == null)
                {
                    rows.Add(new LifeDoView(LifeDoView.LockedKind, "testamento", T("ui.vida.hacer.testamento"), T("ui.vida.testamento.linea"))
                    {
                        Locked = Text("ui.vida.bloqueo.desde_edad", WillRules.MinAge),
                    });
                }
                else
                {
                    rows.Add(new LifeDoView(LifeDoView.DoorKind, "testamento", T(will.Signed ? "ui.vida.hacer.testamento_ver" : "ui.vida.hacer.testamento"),
                        T(will.Signed ? "ui.vida.testamento.firmado" : "ui.vida.testamento.sin")));
                }
            }

            string line = openCases > 0 ? Text("ui.vida.tramites.abiertos", openCases) : T("ui.vida.lugar.papeles.linea");
            return new LifePlaceView("papeles", T("ui.vida.lugar.papeles"), line, rows);
        }

        // ─── Piezas ───

        /// <summary>La plata a precios de hoy, "Gratis" o "Lo paga tu casa" (antes de los 18 paga tu casa).</summary>
        private string PriceLabel(World world, Character player, ActionDefinition action)
        {
            decimal price = ActionRules.ListPrice(world, player, action);
            if (price <= 0)
            {
                return T("ui.barrio.costo.gratis");
            }

            return ActionRules.Price(world, player, action) > 0 ? MoneyLabel(price) : T("ui.barrio.costo.tu_casa");
        }

        /// <summary>"1 DE 2" si se puede más de una vez al mes; null si es una vez.</summary>
        private string? TimesLabel(World world, Character player, ActionDefinition action, Character? person)
        {
            if (action.PerMonth <= 1)
            {
                return null;
            }

            // Sin hacerla todavía, dice cuántas veces se puede; después, cuántas llevas ("1 DE 2").
            int done = ActionRules.TimesDoneThisMonth(world, player, action, person);
            string most = action.PerMonth.ToString(CultureInfo.InvariantCulture);
            return done == 0 ? Text("ui.vida.veces_mes", most) : Text("ui.vida.veces", done.ToString(CultureInfo.InvariantCulture), most);
        }

        private string NotEnough(World world, Character player, ActionDefinition action) =>
            FreeTimeRules.Left(world, Session.Content, player) < action.Afternoons ? T("ui.barrio.no_alcanza.tardes") : T("ui.barrio.no_alcanza.plata");
    }
}
