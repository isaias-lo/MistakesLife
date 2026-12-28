using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Life;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La barra de abajo y adónde ir para cada cosa (D16c-B2, tercera vuelta de bocetos aprobada por Isaias el
    /// 27-12-2026). Reemplaza a "Tu vida": cada necesidad tiene un solo lugar, dicho con un verbo, y se llega por la
    /// barra, tocando una estadística o tocando tu casa.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas salidas muestra la ventanita de una estadística.</summary>
        public const int MaxStatExits = 3;

        /// <summary>
        /// Los botones de hoy. Antes de los 18: tu gente, tu tiempo libre y el colegio. Desde los 18 se suman Dinero y
        /// Ciudad; al jubilar, Salud toma el lugar de la pega. Tiempo libre queda siempre al medio.
        /// </summary>
        public IReadOnlyList<BarButtonView> BottomBar()
        {
            Character player = Session.World.Player;
            bool adult = IsAdult(player);
            CityView city = City();
            var buttons = new List<BarButtonView> { new BarButtonView(BarButtonView.People, T("ui.grupo.tu_gente")) };

            BarButtonView? daily = null;
            DailyButtonView today = DailyButton();
            if (IsRetired(player))
            {
                daily = new BarButtonView(BarButtonView.Health, T("ui.grupo.salud")) { Waiting = player.Appointment != null };
            }
            else if (today.Enabled)
            {
                bool failing = today.Group == "estudios" && (ReportCard()?.Subjects.Any(s => s.Failing) ?? false);
                daily = new BarButtonView(BarButtonView.Daily, today.Label) { Waiting = failing };
            }

            BarButtonView? free = FreeTime() is FreeTimeView time ? new BarButtonView(BarButtonView.FreeTime, T("ui.ocio.titulo")) { Count = time.Left } : null;
            if (adult && daily != null)
            {
                buttons.Add(daily);
            }

            if (free != null)
            {
                buttons.Add(free);
            }

            if (!adult && daily != null)
            {
                buttons.Add(daily);
            }

            if (adult)
            {
                buttons.Add(new BarButtonView(BarButtonView.Money, T("ui.grupo.dinero")) { Waiting = Money().Debts.Count > 0 });
            }

            // Ciudad se estrena a los 18, o antes si ya tienes una causa abierta.
            if (adult || CourtCases().Any(c => c.IsOpen))
            {
                buttons.Add(new BarButtonView(BarButtonView.City, T("ui.ciudad.titulo")) { Waiting = city.Badge > 0 });
            }

            return buttons;
        }

        private bool IsAdult(Character player) => player.AgeInYears(Session.World.Date) >= CustodyRules.AdultAge;

        /// <summary>Si ya vive de su pensión: sin pega, sin estudiar y sin andar buscando.</summary>
        private static bool IsRetired(Character player) =>
            player.Pension != null && player.Job == null && player.Studies == null && !player.HasFlag(JobSearchRules.SearchingFlag);

        // ─── Ciudad ───

        /// <summary>Lo que puedes resolver en la ciudad. Lo legal solo sale si te toca: sin causas no hay un cuadro vacío.</summary>
        public CityView City()
        {
            Character player = Session.World.Player;
            string appointment = AppointmentLine(player);
            var needs = new List<CityNeedView>
            {
                new CityNeedView("salud", "🩺", T(appointment.Length > 0 ? "ui.ciudad.hora" : "ui.ciudad.medico"),
                    appointment.Length > 0 ? appointment : T("ui.ciudad.medico.linea")) { Badge = appointment.Length > 0 ? 1 : 0 },
            };
            if (Bank() != null)
            {
                needs.Add(new CityNeedView("banco", "🏦", T("ui.ciudad.banco"), T("ui.ciudad.banco.linea")));
            }
            else if (IsAdult(player) && CanOpenAccount(player))
            {
                // Sin cuenta, el mismo lugar muestra los bancos para elegir uno.
                needs.Add(new CityNeedView("banco", "🏦", T("ui.ciudad.abrir_cuenta"), T("ui.ciudad.abrir_cuenta.linea")));
            }

            if (OwnedHome() != null)
            {
                needs.Add(new CityNeedView("donde_vives", "🏠", T("ui.ciudad.casa_propia"), T("ui.ciudad.casa_propia.linea")));
            }
            else if (CurrentLease() != null)
            {
                needs.Add(new CityNeedView("donde_vives", "🏠", T("ui.ciudad.arriendo"), T("ui.ciudad.arriendo.linea")));
            }
            else if (HousingSearch() != null)
            {
                needs.Add(new CityNeedView("donde_vives", "🏠", T("ui.ciudad.vivir"), T("ui.ciudad.vivir.linea")));
            }

            if (Neighborhood() != null)
            {
                needs.Add(new CityNeedView("barrio", "🌳", T("ui.ciudad.barrio"), T("ui.ciudad.barrio.linea")));
            }

            IReadOnlyList<CourtCaseView> cases = CourtCases();
            if (cases.Count > 0)
            {
                int open = cases.Count(c => c.IsOpen);
                needs.Add(new CityNeedView("tramites", "⚖️", T("ui.ciudad.causas"),
                    open == 0 ? T("ui.ciudad.causas.cerradas") : Text("ui.ciudad.causas.abiertas", open)) { Badge = open });
            }

            if (InheritanceRules(player)?.Will != null && MyWill() is WillView will)
            {
                needs.Add(new CityNeedView("testamento", "📜", T(will.Signed ? "ui.ciudad.testamento_ver" : "ui.ciudad.testamento"), T("ui.ciudad.testamento.linea")));
            }

            string commune = player.Residence == null ? string.Empty : T(player.Residence.CommuneId);
            return new CityView(commune, needs);
        }

        // ─── Las estadísticas son puertas (idea 17) ───

        /// <summary>
        /// Qué puedes hacer hoy para subir esa barra y dónde: primero la actividad de Tiempo libre que más la sube y
        /// que te alcanza; después, el otro lugar del juego donde se arregla.
        /// </summary>
        public IReadOnlyList<StatExitView> StatExits(string bar)
        {
            Character player = Session.World.Player;
            var exits = new List<StatExitView>();
            int activities = bar == "apariencia" ? 2 : 1;
            foreach ((LeisureActivityView activity, int points) in LeisureActivities().Select(a => (a, Session.Content.Action(a.Id)!.Change(bar)))
                .Where(a => a.Item2 > 0 && a.a.CanAfford).OrderByDescending(a => a.Item2).Take(activities))
            {
                exits.Add(new StatExitView("accion", activity.Icon, activity.Label, Change(bar, points, null).Label, T("ui.ocio.titulo")) { Activity = activity });
            }

            if (bar == "felicidad" && People().Close.Any(p => p.IsAlive))
            {
                exits.Add(new StatExitView("gente", "👥", T("ui.salida.gente"), T("ui.salida.gente.linea"), T("ui.grupo.tu_gente")));
            }

            // Tu Salud siempre lleva al médico; tu energía, solo si ya no está bien.
            if (bar == "salud" || (bar == "energia" && LifeBarView.LevelOf(player.Stats.Energy) != LifeBarLevel.Good))
            {
                string where = IsAdult(player) && !IsRetired(player) ? T("ui.ciudad.titulo") : T("ui.grupo.salud");
                exits.Add(new StatExitView("salud", "🩺", T("ui.ciudad.medico"), T(bar == "energia" ? "ui.salida.medico.energia" : "ui.ciudad.medico.linea"), where));
            }

            DailyButtonView daily = DailyButton();
            if (bar == "inteligencia" && daily.Enabled && daily.Group == "estudios")
            {
                exits.Add(new StatExitView("estudios", "📚", T("ui.salida.estudiar"), T("ui.salida.estudiar.linea"), daily.Label));
            }

            if (bar == "energia" && player.Job != null && LifeBarView.LevelOf(player.Stats.Energy) == LifeBarLevel.Low)
            {
                exits.Add(new StatExitView("trabajo", "💼", T("ui.salida.otra_pega"), T("ui.salida.otra_pega.linea"), T("ui.grupo.trabajo")));
            }

            return exits.Take(MaxStatExits).ToList();
        }
    }
}
