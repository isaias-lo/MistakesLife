using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Trabajo en una sola pantalla (D16c, parte 3).</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>El momento de renunciar: lo único de la pega que va al final y en rojo.</summary>
        private const string QuitEvent = "evento.pega.renunciar";

        /// <summary>
        /// Tu trabajo en una pantalla: tu empresa, la tarea del mes, cómo te ve tu jefa y tu equipo. También si trabajas
        /// por tu cuenta (sin equipo). Null sin trabajo.
        /// </summary>
        public WorkHomeView? WorkHome()
        {
            World world = Session.World;
            Job? job = world.Player.Job;
            if (job == null || !world.Player.IsAlive)
            {
                return null;
            }

            TeamView? team = Team();
            Work.WorkTask? task = Work.WorkTaskRules.Next(world.Player);
            string story = string.Empty;
            if (task != null && Work.WorkTaskRules.MomentOf(Session.Content, task.Id) is EventDefinition moment)
            {
                Character? boss = Work.WorkRules.Boss(world, world.Player);
                story = WithTest(WithPerson(T(moment.TextKeyFor(world.TimesHappened(moment, world.Player.Id, boss?.Id))), boss == null ? null : PersonName(moment, boss)));
            }

            return new WorkHomeView(T("ui.lugar.titulo.pega"), CompanyLabel(job), RoleLabel(job), CompanyIcon(world.Player),
                team, task == null ? null : TaskRow(task), story, task != null && Session.Pending == null);
        }

        /// <summary>La ventanita de tu empresa, con todo lo que puedes hacer ahí. Null sin trabajo.</summary>
        public WorkCompanyView? WorkCompany()
        {
            World world = Session.World;
            Character player = world.Player;
            Job? job = player.Job;
            if (job == null || !player.IsAlive)
            {
                return null;
            }

            Company? company = OpenCompany(job);
            string about = company?.NameId == null ? string.Empty : Capital(T(company.SizeId));
            string? instrument = StockMarketRules.EmployerQuote(world, player)?.InstrumentId;
            if (instrument != null && Mercado() == null)
            {
                instrument = null;
            }

            return new WorkCompanyView(
                CompanyLabel(job),
                about,
                CompanyIcon(player),
                RoleLabel(job),
                Text("ui.trabajo.llevas", Duration(job.MonthsInJob)),
                ContractStatus(player),
                Payslip()?.NetLabel,
                instrument,
                instrument == null ? null : T("ui.trabajo.acciones"),
                WorkAsks(job),
                WorkDeeds(player));
        }

        /// <summary>
        /// Lo que se puede pedir en la pega. Lo cerrado también sale, con su motivo, si el paquete lo trae
        /// (<c>accion.pega.pedir_aumento.falta</c>, donde {0} es cuánto llevas ahí): así se sabe que existe.
        /// </summary>
        private IReadOnlyList<WorkAskView> WorkAsks(Job job)
        {
            World world = Session.World;
            var asks = Session.Requestable()
                .Where(e => e.Place == WorkplacePlace)
                .Select(e => (Event: e, Ask: new WorkAskView(e.Id, T(e.OnRequest!.TextKey), WorkDecision(e).Note ?? string.Empty, true, e.Id == QuitEvent, e.OnRequest.Icon)))
                .ToList();
            if (job.Kind == JobKind.Employee && !job.LeavingWeek.HasValue && Session.Pending == null)
            {
                foreach (EventDefinition e in Session.Content.Events.Where(e => e.Place == WorkplacePlace && e.OnRequest != null && e.Id != QuitEvent))
                {
                    string why = e.OnRequest!.TextKey + ".falta";
                    if (HasText(why) && asks.All(a => a.Event.Id != e.Id))
                    {
                        bool recent = Events.EventSystem.InCooldown(world, e, world.Player.Id);
                        asks.Add((e, new WorkAskView(e.Id, T(e.OnRequest.TextKey), recent ? T("ui.trabajo.pedir.hace_poco") : Text(why, Duration(job.MonthsInJob)), false, false, e.OnRequest.Icon)));
                    }
                }
            }

            // Primero lo que se puede; lo cerrado después, y renunciar al final.
            return asks.OrderBy(a => a.Ask.Serious ? 2 : a.Ask.Open ? 0 : 1).ThenBy(a => a.Event.Id, StringComparer.Ordinal).Select(a => a.Ask).ToList();
        }

        /// <summary>Lo que puede hacer en la pega con su tiempo libre; lo que no le alcanza, al final con su motivo.</summary>
        private IReadOnlyList<DoableActionView> WorkDeeds(Character player) =>
            FreeTime() == null || Session.Pending != null ? new List<DoableActionView>()
                : Life.ActionRules.Available(Session.World, Session.Content, player, "trabajo")
                    .Where(o => o.Definition.Place == null && !o.Definition.CardOnly)
                    .Select(o => Together(Session.World, player, o))
                    .OrderByDescending(a => a.CanAfford)
                    .ToList();

        /// <summary>
        /// El dibujo de tu empresa, según su rubro (pedido de Isaias del 27-12-2026: en vez de un logo por empresa): si
        /// está en la bolsa, el de su rubro (un árbol para la celulosa); si no, el de tu área u oficio.
        /// </summary>
        private string? CompanyIcon(Character player)
        {
            StockMarketDefinition? market = StockMarketRules.For(Session.Content, player);
            string? instrument = StockMarketRules.EmployerQuote(Session.World, player)?.InstrumentId;
            string? sector = market?.Instruments.FirstOrDefault(i => i.Id == instrument)?.SectorId;
            return market?.Sectors.FirstOrDefault(s => s.Id == sector)?.Icon ?? JobSeal(player).Icon;
        }

        /// <summary>Desde cuánto cariño un colega te quiere, le caes bien, o te evita (lo de al medio no se nota).</summary>
        private const int LovesYou = 75;

        private const int LikesYou = 55;

        private const int AvoidsYou = 20;

        /// <summary>Le pone cómo se siente contigo (lo que esa persona siente por ti, no al revés), solo si se nota.</summary>
        private ClassmateView WithFeeling(ClassmateView view, Character person)
        {
            Relationship toward = RelationshipRules.Feelings(Session.World, person, Session.World.Player);
            bool upset = MoodKind(toward) == MoodUpset;
            view.Feeling = upset ? PersonMood(person.Id)?.Word
                : toward.Affection >= LovesYou ? T("ui.trabajo.siente.te_quiere")
                : toward.Affection >= LikesYou ? T("ui.trabajo.siente.le_caes_bien")
                : toward.Affection < AvoidsYou ? T("ui.trabajo.siente.te_evita")
                : null;
            view.FeelsGood = !upset && toward.Affection >= LikesYou;
            return view;
        }

        /// <summary>
        /// Qué falta para que te asciendan, con las reglas de verdad (<see cref="CareerLadder"/>): en una carrera con
        /// tareas tu jefa lo ofrece al llegar a 100; en las demás basta el mínimo del cargo. Null sin cargo o si ya te vas.
        /// </summary>
        private string? NextStep(Character player)
        {
            Job? job = player.Job;
            if (job?.Position == null || job.LeavingWeek.HasValue || !Session.Content.TryGetCareerPosition(job.Position.PositionId, out CareerPositionDefinition? now))
            {
                return null;
            }

            if (now!.NextPositions.Count == 0)
            {
                return T("ui.trabajo.ascenso.cima");
            }

            // Con dos caminos cuenta el que está más cerca y cuyos requisitos ya cumple.
            var scope = new Events.EventScope(Session.World, Session.Content, player, null, readOnly: true);
            CareerPositionDefinition? next = now.NextPositions
                .Where(p => p.CompiledRequirements == null || p.CompiledRequirements.IsTrue(scope))
                .OrderBy(p => p.MinMonths).ThenBy(p => p.MinPerformance).FirstOrDefault();
            if (next == null)
            {
                return T("ui.trabajo.ascenso.requisito");
            }

            int goal = Work.WorkTaskRules.CareerWithTasks(Session.Content, job) != null ? 100 : next.MinPerformance;
            int months = next.MinMonths - job.MonthsInPosition;
            if (job.Performance >= goal)
            {
                return months > 0 ? Text("ui.trabajo.ascenso.tiempo", Duration(months)) : T("ui.trabajo.ascenso.ya");
            }

            return months > 0 ? Text("ui.trabajo.ascenso.ambos", goal, Duration(months)) : Text("ui.trabajo.ascenso.meta", goal);
        }

        private Company? OpenCompany(Job job) =>
            Session.World.CompanyById(job.CompanyId) is Company company && company.IsOpen ? company : null;

        private string CompanyLabel(Job job)
        {
            Company? company = OpenCompany(job);
            return company == null ? T(job.Kind == JobKind.Freelance ? "ui.trabajo.por_tu_cuenta" : "ui.trabajo.tu_trabajo")
                : company.NameId != null ? T(company.NameId)
                : Text("ui.trabajo.empresa_sin_nombre", T(company.SizeId));
        }

        private string RoleLabel(Job job) =>
            job.Position == null ? string.Empty : T(job.Position.PositionId) + " · " + T(job.Position.AreaId);
    }
}
