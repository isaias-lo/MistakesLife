using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu vida" (opción A para ordenar "Más", aprobada por Isaias el 14-12-2026; bocetos MA2 y MA2b): los módulos
    /// del jugador en cinco grupos fijos, como las secciones de actividades de BitLife, para que quepan muchos sin
    /// agobiar. Arriba, "Te espera" junta lo pendiente de todos (idea 46); cada módulo dice cómo vas (idea 47) y,
    /// si todavía no lo tienes, lo que pide la vida real (idea 49). Los módulos de la barra de abajo (Tu gente,
    /// Estudios, Dinero, Celular) no se repiten aquí, salvo Trabajo, que abajo cede su lugar a Estudios.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Los grupos, en orden. Un módulo nuevo del juego se agrega a uno de ellos.</summary>
        public static readonly string[] LifeGroupIds = { "cuerpo", "casa", "pega", "tiempo", "papeles" };

        /// <summary>Tu vida hoy: lo que te espera y los cinco grupos con sus módulos.</summary>
        public LifeGroupsView LifeGroups()
        {
            World world = Session.World;
            Character player = world.Player;
            var waiting = new List<LifeWaitingView>();
            var groups = new Dictionary<string, List<LifeModuleView>>();
            foreach (string id in LifeGroupIds)
            {
                groups[id] = new List<LifeModuleView>();
            }

            // Cuerpo y mente: tu salud y cómo estás.
            string appointment = AppointmentLine(player);
            if (appointment.Length > 0)
            {
                waiting.Add(new LifeWaitingView("salud", T("ui.vida.espera.hora"), appointment));
            }

            groups["cuerpo"].Add(Module("salud", "cuidarte", appointment.Length > 0 ? appointment : T("ui.vida.salud.linea"), null, appointment.Length > 0 ? 1 : 0));
            List<StatusView> heavy = Statuses().Where(s => !s.Good).ToList();
            groups["cuerpo"].Add(Module("estados", "cuidarte",
                heavy.Count == 0 ? T("ui.vida.estados.bien") : Text("ui.vida.estados.pesan", heavy.Count), null, 0));
            foreach (StatusView status in heavy.Take(2))
            {
                waiting.Add(new LifeWaitingView("estados", status.Title, status.Cause));
            }

            // Tu casa y tus cosas: dónde vives (desde que vives por tu cuenta o buscas dónde).
            string? home = OwnedHome() != null ? T("ui.vida.casa.propia")
                : CurrentLease() != null ? T("ui.vida.casa.arriendo")
                : HousingSearch() != null ? T("ui.vida.casa.buscando") : null;
            groups["casa"].Add(Module("donde_vives", "hogar", home ?? T("ui.vida.casa.linea"), home == null ? T("ui.vida.bloqueo.casa") : null, 0));

            // Pega y negocios: tu pega o tu búsqueda.
            string? work = player.Job != null ? T("ui.vida.trabajo.con_pega")
                : JobSearchPage() is JobSearchPageView search ? (search.Searching ? T("ui.vida.trabajo.buscando") : T("ui.vida.trabajo.sin_buscar")) : null;
            groups["pega"].Add(Module("trabajo", "tu_pega", work ?? T("ui.vida.trabajo.linea"), work == null ? T("ui.vida.bloqueo.trabajo") : null, 0));

            // Tiempo libre: tus tiempos libres del mes y tu barrio.
            FreeTimeView? free = FreeTime();
            groups["tiempo"].Add(Module("tiempo_libre", "tu_tiempo", free?.Label ?? T("ui.vida.tiempo.linea"), free == null ? T("ui.vida.bloqueo.tiempo") : null, 0));
            if (Neighborhood() != null)
            {
                groups["tiempo"].Add(Module("barrio", "tu_tiempo", T("ui.vida.barrio.linea"), null, 0));
            }

            // Papeles y ley: tus causas y tu testamento.
            IReadOnlyList<CourtCaseView> cases = CourtCases();
            if (cases.Count > 0)
            {
                List<CourtCaseView> open = cases.Where(c => c.IsOpen).ToList();
                groups["papeles"].Add(Module("tramites", "tramites",
                    open.Count == 0 ? T("ui.vida.tramites.cerrados") : Text("ui.vida.tramites.abiertos", open.Count), null, open.Count));
                foreach (CourtCaseView @case in open.Take(2))
                {
                    waiting.Add(new LifeWaitingView("tramites", @case.Name, @case.Court));
                }
            }

            InheritanceDefinition? rules = InheritanceRules(player);
            if (rules?.Will != null)
            {
                WillView? will = MyWill();
                groups["papeles"].Add(Module("testamento", "lo_que_dejas",
                    will == null ? T("ui.vida.testamento.linea") : T(will.Signed ? "ui.vida.testamento.firmado" : "ui.vida.testamento.sin"),
                    will == null ? Text("ui.vida.bloqueo.desde_edad", WillRules.MinAge) : null, 0));
            }

            return new LifeGroupsView(waiting, LifeGroupIds.Select(id => new LifeGroupView(id, T("ui.vida.grupo." + id), groups[id])).ToList());
        }

        private LifeModuleView Module(string id, string section, string line, string? locked, int badge) =>
            new LifeModuleView(id, T("ui.vida.modulo." + id), line, T("ui.vida.seccion." + section), locked, badge);
    }
}
