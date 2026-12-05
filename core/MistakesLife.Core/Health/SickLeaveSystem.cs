using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Fase de personajes (D8-2a): avanza el trámite de la licencia del jugador. A las semanas de
    /// respuesta del país la autorizan o la rechazan (con la tasa real de su previsión); un rechazo
    /// sin reclamo queda firme al terminar el plazo; un reclamo se responde semanas después. El
    /// subsidio se paga al autorizarla y cada comienzo de mes. Al terminar, se anota la vuelta a la pega.
    /// </summary>
    public sealed class SickLeaveSystem : IWeeklySystem
    {
        public const string SystemId = "sistema.licencias";

        private readonly ContentDatabase _content;

        public SickLeaveSystem(ContentDatabase content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public string Id => SystemId;

        public WeekPhase Phase => WeekPhase.Characters;

        public void Tick(World world, WeekContext context)
        {
            Character player = world.Player;
            SickLeave? leave = SickLeaveRules.Last(player);
            SickLeaveRulesDefinition? rules = player.Residence == null ? null : _content.SickLeaveRules(player.Residence.CountryId);
            if (leave == null || rules == null || !player.IsAlive)
            {
                return;
            }

            bool decided = Advance(world, player, leave, rules);
            if (decided || context.Date.IsFirstWeekOfMonth)
            {
                SickLeaveRules.Pay(player, leave, rules, context.Date);
            }

            if (!leave.Ended && context.Date >= leave.End)
            {
                leave.Ended = true;
                // Con la pensión de invalidez en trámite no vuelve: su médico le renueva la licencia (D8-3a).
                if (player.Job != null && !DisabilityRules.KeepsOnLeave(player))
                {
                    world.WriteJournal(player.Id, SickLeaveRules.BackJournal);
                }
            }
        }

        /// <summary>Avanza el trámite. Devuelve true si esta semana la autorizaron.</summary>
        private static bool Advance(World world, Character player, SickLeave leave, SickLeaveRulesDefinition rules)
        {
            switch (leave.Status)
            {
                case SickLeaveStatus.Pending when world.Date.WeeksSince(leave.Start) >= rules.ResponseWeeks:
                    {
                        GameRandom random = world.Random.Fork($"licencia.revision.{player.Id}.{leave.Folio}");
                        bool rejected = random.Chance(leave.PrivatePlan ? rules.PrivateRejection : rules.PublicRejection);
                        leave.Status = rejected ? SickLeaveStatus.Rejected : SickLeaveStatus.Approved;
                        leave.DecidedDate = world.Date;
                        world.WriteJournal(player.Id, rejected
                            ? (leave.PrivatePlan ? SickLeaveRules.RejectedPrivateJournal : SickLeaveRules.RejectedPublicJournal)
                            : (leave.PrivatePlan ? SickLeaveRules.ApprovedPrivateJournal : SickLeaveRules.ApprovedPublicJournal));
                        return !rejected;
                    }

                case SickLeaveStatus.Rejected when leave.DecidedDate.HasValue && world.Date.WeeksSince(leave.DecidedDate.Value) >= rules.AppealWindowWeeks:
                    // Pasaron los 15 días hábiles sin reclamo: el rechazo queda firme.
                    leave.Status = SickLeaveStatus.FinalRejected;
                    return false;

                case SickLeaveStatus.Appealed when leave.AppealDate.HasValue && world.Date.WeeksSince(leave.AppealDate.Value) >= rules.AppealResponseWeeks:
                    {
                        GameRandom random = world.Random.Fork($"licencia.reclamo.{player.Id}.{leave.Folio}");
                        bool won = random.Chance(leave.AppealWithReport ? rules.AppealWinWithReport : rules.AppealWin);
                        leave.Status = won ? SickLeaveStatus.Approved : SickLeaveStatus.FinalRejected;
                        leave.DecidedDate = world.Date;
                        world.WriteJournal(player.Id, won ? SickLeaveRules.AppealWonJournal : SickLeaveRules.AppealLostJournal);
                        return won;
                    }

                default:
                    return false;
            }
        }
    }
}
