using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Fase de personajes, justo después de las licencias (D8-3a): avanza la invalidez del jugador.
    /// La semana en que termina una licencia por algo grave, a veces queda una secuela y su médico le
    /// propone pedir la pensión. Con la pensión pedida: la citación de la comisión a las semanas del
    /// país, el dictamen semanas después, el plazo para reclamar y la respuesta del reclamo. Mientras
    /// dura el trámite, su médico le renueva la licencia. Con la invalidez aprobada, la pensión llega
    /// al empezar cada mes.
    /// </summary>
    public sealed class DisabilitySystem : IWeeklySystem
    {
        public const string SystemId = "sistema.invalidez";

        private readonly ContentDatabase _content;

        public DisabilitySystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Characters;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            DisabilityRulesDefinition? rules = player.Residence == null ? null : _content.DisabilityRules(player.Residence.CountryId);
            if (rules == null || !player.IsAlive)
            {
                return;
            }

            SickLeave? last = SickLeaveRules.Last(player);
            if (last != null && last.Ended && last.End.TotalWeeks == context.Date.TotalWeeks && player.Disability?.InProcess != true)
            {
                DisabilityRules.Propose(world, _content, player, last);
            }

            Disability? disability = player.Disability;
            if (disability == null)
            {
                return;
            }

            Advance(world, player, disability, rules);
            DisabilityAidRules.Advance(world, _content, player);
            if (DisabilityRules.KeepsOnLeave(player) && last != null && player.Job != null
                && !SickLeaveRules.OnLeave(player, context.Date))
            {
                // Mientras dura el trámite no puede volver a la pega: su médico le renueva la licencia.
                SickLeaveRules.Give(world, _content, player, disability.CauseId, rules.RenewalDays, last.WorkRelated);
            }

            CountryEconomy? economy = world.EconomyOf(player.Residence!.CountryId);
            if (context.Date.IsFirstWeekOfMonth && disability.Status == DisabilityStatus.Approved && disability.Pension > 0 && economy != null
                && disability.Decided.HasValue && disability.Decided.Value.TotalWeeks < context.Date.TotalWeeks)
            {
                player.Move(context.Date, DisabilityRules.PensionMovement, PayrollCalculator.ToToday(disability.Pension, economy.PriceIndex), disability.Payer);
            }
        }

        private void Advance(World world, Character player, Disability disability, DisabilityRulesDefinition rules)
        {
            switch (disability.Status)
            {
                case DisabilityStatus.Proposed when disability.Step.Length == 0 && disability.ProposalDate.HasValue && world.Date >= disability.ProposalDate.Value:
                    disability.Step = DisabilityRules.ProposalStep;
                    break;
                case DisabilityStatus.Applied when disability.Step.Length == 0 && world.Date.WeeksSince(disability.Applied!.Value) >= rules.HearingWeeks:
                    disability.Step = DisabilityRules.HearingStep;
                    DisabilityRules.CallBoard(world, _content, player);
                    break;
                case DisabilityStatus.Applied when disability.Step == DisabilityRules.HearingStep && disability.BoardDoctorId == null:
                    // Partida guardada antes de la versión 80: ya estaba citada, pero sin quien preside.
                    DisabilityRules.CallBoard(world, _content, player);
                    break;
                case DisabilityStatus.Evaluated when world.Date.WeeksSince(disability.Hearing!.Value) >= rules.RulingWeeks:
                    DisabilityRules.Decide(world, _content, player, rules);
                    break;
                case DisabilityStatus.Rejected when world.Date.WeeksSince(disability.Decided!.Value) >= rules.AppealWindowWeeks:
                    // Pasaron los 15 días hábiles sin reclamo: el rechazo queda firme.
                    DisabilityRules.AcceptRejection(player);
                    break;
                case DisabilityStatus.Appealed when world.Date.WeeksSince(disability.AppealDate!.Value) >= rules.AppealResponseWeeks:
                    DisabilityRules.DecideAppeal(world, _content, player, rules);
                    break;
            }
        }
    }
}
