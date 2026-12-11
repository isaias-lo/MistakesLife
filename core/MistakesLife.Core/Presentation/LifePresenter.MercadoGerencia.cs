using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Llegar a gerente general en Mercado (parte 4c): el camino en la ficha de tu empresa y el candado de tus acciones.</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// Tu camino a gerente general en la ficha de esa empresa: solo si trabajas ahí en una carrera
        /// que tiene el cargo (o ya eres su gerente general). Null si no.
        /// </summary>
        private MercadoCareerView? MercadoCareerOf(StockQuote quote)
        {
            World world = Session.World;
            Character player = world.Player;
            ContentDatabase content = Session.Content;
            GeneralManagerDefinition? rules = player.Residence == null ? null : ManagerSuccessionRules.Definition(content, player.Residence.CountryId);
            Job? job = player.Job;
            if (rules == null || job?.Position == null || job.CompanyId != quote.CompanyId || !content.TryGetCareerArea(job.Position.AreaId, out CareerAreaDefinition? area) || area!.BoardPosition == null)
            {
                return null;
            }

            CareerPositionDefinition position = content.GetCareerPosition(job.Position.PositionId);
            CareerPositionDefinition from = area.BoardPosition.Previous!;
            string g = player.Sex == Sex.Female ? ".f" : ".m";
            bool locked = ManagerSuccessionRules.Blackout(world, content, player, quote.InstrumentId);
            string lockLabel = !ManagerSuccessionRules.Leads(content, player, quote) ? string.Empty
                : locked ? T("ui.mercado.gerencia.bloqueo_ahora")
                : Text("ui.mercado.gerencia.bloqueo_proximo", T("ui.mes." + NextResultsMonth(rules, world.Date)));
            if (position.ByBoard)
            {
                ManagerSuccession? won = quote.Succession != null && quote.Succession.Decided && quote.Succession.Won && quote.Succession.CandidateId == player.Id ? quote.Succession : null;
                string since = won == null ? T("ui.mercado.gerencia.nombrado") : Text("ui.mercado.gerencia.nombrado_en", MonthLabel(won.DecisionDate));
                return new MercadoCareerView(T("ui.mercado.gerencia.eres" + g), since, true, new List<MercadoCheckView>(), string.Empty, null, locked, lockLabel);
            }

            var checks = new List<MercadoCheckView>
            {
                position.Id == from.Id
                    ? new MercadoCheckView(true, Text("ui.mercado.gerencia.cargo_alto", T(from.Id)))
                    : new MercadoCheckView(false, Text("ui.mercado.gerencia.cargo_falta", T(position.Id), T(from.Id))),
                new MercadoCheckView(job.MonthsInPosition >= rules.MinMonths, Text("ui.mercado.gerencia.meses", job.MonthsInPosition, rules.MinMonths)),
                new MercadoCheckView(job.Performance >= rules.MinPerformance, Text("ui.mercado.gerencia.desempeno", job.Performance, rules.MinPerformance)),
                ManagerSuccessionRules.BoardTrusts(world, player, quote, rules)
                    ? new MercadoCheckView(true, T("ui.mercado.gerencia.te_conoce"))
                    : new MercadoCheckView(false, T("ui.mercado.gerencia.no_te_conoce")),
            };
            Character? manager = world.CompanyById(quote.CompanyId) is Company company ? StockMarketRules.ManagerOf(world, company) : null;
            ManagerSuccession? succession = quote.Succession != null && quote.Succession.CandidateId == player.Id ? quote.Succession : null;
            if (succession == null || succession.Decided)
            {
                checks.Add(manager == null
                    ? new MercadoCheckView(true, T("ui.mercado.gerencia.vacante"))
                    : new MercadoCheckView(false, Text("ui.mercado.gerencia.libre", FullName(manager), manager.AgeInYears(world.Date), StockMarketRules.ManagerRetirementAge)));
            }

            string status = string.Empty;
            MercadoPersonView? rivalView = null;
            if (succession != null && world.TryGetCharacter(succession.RivalId, out Character? rival))
            {
                string role = T("ui.mercado.gerencia.rival" + (rival.Sex == Sex.Female ? ".f" : ".m"));
                rivalView = new MercadoPersonView(rival.Id, FullName(rival), Text("ui.mercado.gerencia.rival_rol", role, rival.AgeInYears(world.Date)), Member(rival, role, isPlayer: false));
                status = succession.Decided
                    ? Text(succession.Won ? "ui.mercado.gerencia.ganaste" : "ui.mercado.gerencia.eligieron", rival.FirstName, MonthLabel(succession.DecisionDate))
                    : succession.Answer == null
                        ? Text("ui.mercado.gerencia.entrevista", MonthLabel(succession.InterviewDate))
                        : Text("ui.mercado.gerencia.esperando", MonthLabel(succession.DecisionDate));
            }

            return new MercadoCareerView(T("ui.mercado.gerencia.camino"), Text("ui.mercado.gerencia.hoy", T(position.Id)), false, checks, status, rivalView, locked, lockLabel);
        }

        /// <summary>El próximo mes de publicación de resultados (el del bloqueo), contando desde el que viene.</summary>
        private static int NextResultsMonth(GeneralManagerDefinition rules, GameDate today)
        {
            for (int i = 1; i <= 12; i++)
            {
                int month = ((today.Month - 1 + i) % 12) + 1;
                if (rules.ResultsMonths.Contains(month))
                {
                    return month;
                }
            }

            return today.Month;
        }
    }
}
