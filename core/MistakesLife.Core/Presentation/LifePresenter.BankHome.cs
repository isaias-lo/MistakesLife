using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El banco por dentro (bocetos aprobados por Isaias el 26-12-2026,
    /// https://claude.ai/artifact/Epc8AxrzymsFmtKj2G7LHR): lo que puedes hacer hoy, lo que más conviene
    /// mirar y en qué se fue la plata de cada mes. Solo lee lo que el núcleo ya cobró y decidió.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Los grupos de la cartola: los de tu presupuesto y, aparte, las cuotas que pagas.</summary>
        private static readonly string[] StatementGroups = { "casa", "comida", "moverte", "tu", "deudas", "ahorro", "otros" };

        /// <summary>Movimientos de la casa que no dicen de qué vivienda son.</summary>
        private static readonly HashSet<string> HomeMovements = new HashSet<string>
        {
            ExpenseSystem.CommonFeesLine, ListingRules.AgencyFeeMovement, HomeKeysRules.CommonFeesDebtMovement, HomeKeysRules.DampMovement,
            PaperworkRules.DepositMovement, PaperworkRules.DeedMovement, SigningRules.DownPaymentMovement, SigningRules.CostMovement,
        };

        /// <summary>Lo que guardas o inviertes: sale de la cuenta, pero sigue siendo tuyo.</summary>
        private static readonly HashSet<string> SavedMovements = new HashSet<string>
        {
            SavingsRules.DepositMovement, SavingsRules.AsideMovement, StockMarketRules.BuyMovement,
        };

        /// <summary>A qué grupo va un movimiento que salió de tu cuenta.</summary>
        private string StatementGroupOf(BankMovement movement, EconomyDefinition? economy)
        {
            if (SavedMovements.Contains(movement.Id))
            {
                return "ahorro";
            }

            string? mortgage = PaperworkRules.Definition(Session.Content, Session.World.Player)?.MortgageDebt;
            if (movement.Id.StartsWith("vivienda.", StringComparison.Ordinal) || movement.Detail.StartsWith("vivienda.", StringComparison.Ordinal)
                || HomeMovements.Contains(movement.Id) || (mortgage != null && movement.Detail == mortgage))
            {
                return "casa";
            }

            if (movement.Id == ExpenseSystem.LateBillsLine || movement.Id == DebtPaymentMovement || movement.Id == CreditCardRules.PaymentMovement)
            {
                return "deudas";
            }

            if (economy?.Groceries?.Baskets.Any(b => b.Id == movement.Id) == true)
            {
                return "comida";
            }

            ServiceDefinition? service = economy?.Services?.FirstOrDefault(s => s.Options.Any(o => o.Id == movement.Id));
            return service?.BudgetGroup ?? "otros";
        }

        private const string DebtPaymentMovement = "movimiento.pago_deuda";

        /// <summary>En qué se fue la plata de un mes, del grupo más caro al más barato.</summary>
        private List<BankMonthGroupView> StatementGroupsOf(IEnumerable<BankMovement> month, ISet<string> changeable)
        {
            Character player = Session.World.Player;
            EconomyDefinition? economy = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).Economy;
            var spent = month.Where(m => m.Amount < 0).ToList();
            decimal total = -spent.Sum(m => m.Amount);
            if (total <= 0)
            {
                return new List<BankMonthGroupView>();
            }

            return spent
                .GroupBy(m => StatementGroupOf(m, economy))
                .Select(g => (Id: g.Key, Amount: -g.Sum(m => m.Amount), Lines: g.OrderBy(m => m.Amount).Select(MovementLine).ToList()))
                .OrderByDescending(g => g.Amount)
                .ThenBy(g => Array.IndexOf(StatementGroups, g.Id))
                .Select(g =>
                {
                    int percent = PercentOf(g.Amount, total);
                    return new BankMonthGroupView(
                        g.Id,
                        T("ui.banco.grupo." + g.Id),
                        MoneyLabel(g.Amount),
                        percent,
                        percent < 1 ? T("ui.banco.menos_de_cien") : Text("ui.banco.de_cada_cien", percent),
                        g.Lines,
                        changeable.Contains(g.Id) ? T("ui.banco.cambiar." + g.Id) : string.Empty);
                })
                .ToList();
        }

        /// <summary>Los grupos del presupuesto que hoy tienen algo que se pueda cambiar.</summary>
        private ISet<string> ChangeableGroups() =>
            new HashSet<string>((Budget()?.Groups ?? (IReadOnlyList<BudgetGroupView>)Array.Empty<BudgetGroupView>())
                .Where(g => HasText("ui.banco.cambiar." + g.Id) && g.Items.Any(i => i.Options.Count > 1))
                .Select(g => g.Id));

        /// <summary>
        /// Lo que más conviene mirar hoy: primero una cuota atrasada; si no, cómo cerró el último mes
        /// completo (te quedó plata, o salió más de lo que entró). Null si no hay nada que decir.
        /// </summary>
        private BankHighlightView? BankHighlight(Character player, BankAccount account)
        {
            Debt? late = player.Debts.Where(d => d.Balance > 0 && d.MonthsLate > 0).OrderByDescending(d => d.MonthsLate).FirstOrDefault();
            if (late != null)
            {
                bool home = HomeKeysRules.Mortgage(Session.Content, player) == late && DividendDoor(player) != null;
                return new BankHighlightView(
                    T("ui.banco.hoy.atrasada"),
                    MoneyLabel(late.Balance),
                    Text(late.MonthsLate == 1 ? "ui.banco.hoy.atrasada_nota_uno" : "ui.banco.hoy.atrasada_nota", T(late.TypeId), late.MonthsLate),
                    T("ui.banco.hoy.atrasada_boton"),
                    home ? BankDoorView.Dividend : BankDoorView.Score,
                    false);
            }

            // El último mes que ya cerró: el de ahora todavía puede tener el arriendo cobrado y el sueldo por llegar.
            int now = (Session.World.Date.Year * 100) + Session.World.Date.Month;
            IGrouping<int, BankMovement>? month = account.Movements
                .GroupBy(m => (m.Date.Year * 100) + m.Date.Month)
                .Where(g => g.Key < now)
                .OrderByDescending(g => g.Key)
                .FirstOrDefault();
            if (month == null || !month.Any(m => m.Amount > 0 && !NotIncome.Contains(m.Id)))
            {
                return null;
            }

            string name = T("ui.mes." + month.First().Date.Month);
            decimal left = month.Where(m => m.Amount < 0 || !NotIncome.Contains(m.Id)).Sum(m => m.Amount);
            if (left < 0)
            {
                return new BankHighlightView(Text("ui.banco.hoy.falto", name), MoneyLabel(-left), T("ui.banco.hoy.falto_nota"),
                    T("ui.banco.hoy.falto_boton"), BankDoorView.Statement, false);
            }

            // Nunca más de lo que hoy hay en la cuenta: lo que ya se gastó no se puede guardar.
            decimal free = Math.Min(left, player.Money);
            return free <= 0 || Savings() == null ? null
                : new BankHighlightView(Text("ui.banco.hoy.quedo", name), MoneyLabel(free), T("ui.banco.hoy.quedo_nota"),
                    T("ui.banco.hoy.quedo_boton"), BankDoorView.Savings, true);
        }

        /// <summary>
        /// Lo que puedes hacer en tu banco, cada cosa con su verbo y un dato de hoy. Lo que no te
        /// darían va apagado con lo que te falta.
        /// </summary>
        private List<BankActionView> BankActions(Character player, BankAccount account, IReadOnlyList<BankMonthView> months)
        {
            var actions = new List<BankActionView>();
            bool late = player.Debts.Any(d => d.Balance > 0 && d.MonthsLate > 0);

            if (DividendDoor(player) is BankDoorView dividend)
            {
                actions.Add(new BankActionView(BankDoorView.Dividend, "casa", T("ui.banco.hacer.dividendo"), dividend.Fact, dividend.Bad));
            }

            if (FraudClaim() is FraudClaimView claim)
            {
                actions.Add(new BankActionView(BankDoorView.Claim, "reclamo", T("ui.banco.hacer.reclamo"),
                    claim.Rest != null ? claim.RestStamp : claim.RefundedStamp, claim.Rest != null ? !claim.RestGood : claim.Unclaimed));
            }

            LoanView? loan = Loan();
            if (loan != null && loan.Amounts.Count > 0 && loan.Terms.Count > 0)
            {
                LoanQuoteView? quote = LoanQuote(loan.Amounts[0], loan.Terms[loan.Terms.Count - 1]);
                bool can = quote != null && quote.Approved;
                actions.Add(new BankActionView(BankDoorView.Credit, "pedir", T("ui.banco.hacer.credito"),
                    can ? Text("ui.banco.hacer.credito_dato", MoneyLabel(loan.Amounts[loan.Amounts.Count - 1])) : quote?.Reason ?? string.Empty,
                    late, !can));
            }

            CardsView? cards = Cards();
            if (cards != null)
            {
                if (account.Card != null)
                {
                    decimal owed = CreditCardRules.Debt(Session.Content, player) + account.CardUnbilled;
                    actions.Add(new BankActionView(BankDoorView.Cards, "tarjeta", T("ui.banco.hacer.tarjeta"),
                        CreditCardRules.Blocked(player) ? T("ui.banco.hacer.tarjeta_bloqueada") : owed > 0 ? Text("ui.banco.hacer.tarjeta_dato", MoneyLabel(owed)) : cards.Use?.AvailableLabel ?? string.Empty,
                        CreditCardRules.Blocked(player)));
                }

                // La que sigue: la que te darían hoy o, si no, la primera que te falta, con su requisito.
                int mine = cards.Cards.ToList().FindIndex(c => c.IsYours);
                CardOfferView? next = cards.Cards.Skip(mine + 1).LastOrDefault(c => c.Approved) ?? cards.Cards.Skip(mine + 1).FirstOrDefault();
                if (next != null)
                {
                    actions.Add(new BankActionView(BankDoorView.Cards, "tarjeta", next.RequestLabel, next.Approved ? next.LimitLabel : next.Reason, false, !next.Approved));
                }
            }

            CreditScoreView? score = CreditScore();
            if (score != null)
            {
                string? registry = player.Delinquent ? BankRules.BanksFor(Session.Content, player)?.Score?.Registry : null;
                actions.Add(new BankActionView(BankDoorView.Score, "puntaje", T("ui.banco.hacer.puntaje"),
                    score.Score + " · " + (registry != null ? Text("ui.banco.puerta.en_registro", T(registry)) : score.Phrase), score.Band == 0 || player.Delinquent));
            }

            if (months.Count > 0)
            {
                actions.Add(new BankActionView(BankDoorView.Statement, "gastos", T("ui.banco.hacer.cartola"),
                    months[0].OutLabel.Length > 0 ? Text("ui.banco.puerta.salio", months[0].OutLabel.TrimStart('-')) : T("ui.banco.nada_sale")));
            }

            SavingsView? savings = Savings();
            if (savings != null)
            {
                actions.Add(new BankActionView(BankDoorView.Savings, "guardar", T("ui.banco.hacer.ahorro"), savings.TotalLabel));
            }

            // Lo que hoy no puedes va al final: primero, lo que sí.
            return actions.Where(a => !a.Locked).Concat(actions.Where(a => a.Locked)).ToList();
        }

        /// <summary>Lo que pide un banco para abrirte la cuenta, y si ya lo tienes.</summary>
        private List<BankRequirementView> BankRequirements(BanksDefinition banks, BankDefinition bank, Character player)
        {
            double index = Session.World.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            var asks = new List<BankRequirementView>
            {
                new BankRequirementView(Text("ui.banco.pide.edad", banks.MinAge), player.AgeInYears(Session.World.Date) >= banks.MinAge),
            };
            if (bank.NeedsContract)
            {
                asks.Add(new BankRequirementView(T("ui.banco.pide.contrato"), player.Job?.Kind == JobKind.Employee));
            }

            if (bank.MinIncome > 0)
            {
                decimal min = PayrollCalculator.ToToday(bank.MinIncome, index);
                asks.Add(new BankRequirementView(Text("ui.banco.pide.sueldo", MoneyLabel(min)), player.Job != null && (player.LastPayslip?.Net ?? 0) >= min));
            }

            return asks;
        }

        /// <summary>Lo que tu puntaje te abre en tu banco, y lo que todavía no: el crédito y cada tarjeta.</summary>
        private List<BankRequirementView> ScoreOpens(Character player, int score)
        {
            var opens = new List<BankRequirementView>();
            BankDefinition? bank = BankRules.BankOf(Session.Content, player);
            if (bank != null && bank.LoanMax > 0 && bank.LoanMinScore > 0)
            {
                opens.Add(new BankRequirementView(Text("ui.puntaje.abre", T("ui.credito.titulo"), bank.LoanMinScore), score >= bank.LoanMinScore));
            }

            foreach (CardOffer card in (Session.CardOffers() ?? (IReadOnlyList<CardOffer>)Array.Empty<CardOffer>()).Where(c => c.MinScore > 0))
            {
                opens.Add(new BankRequirementView(Text("ui.puntaje.abre", Text("ui.banco.puerta.tarjeta", T(card.CardId)), card.MinScore), score >= card.MinScore));
            }

            return opens;
        }
    }
}
