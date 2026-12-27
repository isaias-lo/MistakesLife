using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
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

            return new WorkHomeView(T("ui.lugar.titulo.pega"), FreeTime(), CompanyLabel(job), RoleLabel(job), JobSeal(world.Player).Icon,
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
                JobSeal(player).Icon,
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
                .Select(e => (Event: e, Ask: new WorkAskView(e.Id, T(e.OnRequest!.TextKey), WorkDecision(e).Note ?? string.Empty, true, e.Id == QuitEvent)))
                .ToList();
            if (job.Kind == JobKind.Employee && !job.LeavingWeek.HasValue && Session.Pending == null)
            {
                foreach (EventDefinition e in Session.Content.Events.Where(e => e.Place == WorkplacePlace && e.OnRequest != null && e.Id != QuitEvent))
                {
                    string why = e.OnRequest!.TextKey + ".falta";
                    if (HasText(why) && asks.All(a => a.Event.Id != e.Id))
                    {
                        bool recent = Events.EventSystem.InCooldown(world, e, world.Player.Id);
                        asks.Add((e, new WorkAskView(e.Id, T(e.OnRequest.TextKey), recent ? T("ui.trabajo.pedir.hace_poco") : Text(why, Duration(job.MonthsInJob)), false, false)));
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
