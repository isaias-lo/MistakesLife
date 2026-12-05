using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Pedir una tarjeta de crédito en tu banco (D6-2c), con las reglas de
    /// "economia.bancos.tarjetas". El banco mira lo mismo que en la vida real, en este orden: si
    /// estás en el registro de morosos, si tienes cuotas atrasadas, si tienes un sueldo que se pueda
    /// demostrar, si tu sueldo llega a lo que pide esa tarjeta y tu puntaje. El cupo es tu sueldo
    /// líquido por las veces que diga la tarjeta. Si ya tienes una, puedes pedir una más alta (el
    /// banco la cambia y te sube el cupo), nunca una igual o más baja.
    /// </summary>
    public static class CreditCardRules
    {
        /// <summary>Marca que queda en el personaje con una tarjeta (la miran los eventos y los avisos).</summary>
        public const string Flag = "tarjeta_credito";

        /// <summary>Clave de "gastos" para la compra del supermercado del mes.</summary>
        public const string GroceriesKey = "supermercado";

        /// <summary>Clave de "gastos" para el plan de salud privado que pagas tú.</summary>
        public const string HealthPlanKey = "plan_salud";

        /// <summary>El movimiento de la cartola cuando pagas el total de la tarjeta.</summary>
        public const string PaymentMovement = "movimiento.pago_tarjeta";

        /// <summary>Lo que se compra con la tarjeta en un evento (jugador.cargar_tarjeta).</summary>
        public const string PurchaseMovement = "movimiento.compra_tarjeta";

        /// <summary>A cuánto se redondean hacia abajo el cupo y el sueldo que pide.</summary>
        public const decimal LimitStep = 10000;

        /// <summary>Por qué el banco no da la tarjeta (o <see cref="None"/> si la da).</summary>
        public enum Refusal
        {
            None,

            /// <summary>Está en el registro de morosos (DICOM).</summary>
            Registry,

            /// <summary>Tiene alguna cuota atrasada.</summary>
            Late,

            /// <summary>No tiene un sueldo que pueda demostrar (sin trabajo o informal).</summary>
            NoIncome,

            /// <summary>Su sueldo es menor del que pide esa tarjeta.</summary>
            Income,

            /// <summary>Su puntaje es más bajo del que pide esa tarjeta.</summary>
            Score,

            /// <summary>Su banco no da esa tarjeta.</summary>
            NotOffered,

            /// <summary>Ya tiene esa tarjeta o una más alta.</summary>
            AlreadyHas,
        }

        /// <summary>
        /// Lo que contestaría el banco por cada tarjeta que da, de la más simple a la más alta.
        /// Null si no tiene cuenta o su país no tiene tarjetas cargadas.
        /// </summary>
        public static IReadOnlyList<CardOffer>? Offers(World world, ContentDatabase content, Character character)
        {
            BankDefinition? bank = BankRules.BankOf(content, character);
            CreditCardsDefinition? cards = BankRules.BanksFor(content, character)?.Cards;
            if (bank == null || cards == null)
            {
                return null;
            }

            return cards.Cards.Where(c => bank.Cards.Contains(c.Id)).Select(c => Check(world, content, character, c.Id)!).ToList();
        }

        /// <summary>
        /// Lo que contestaría el banco si pide esa tarjeta hoy (no cambia nada). Null si no tiene
        /// cuenta, su país no tiene tarjetas o la tarjeta no existe.
        /// </summary>
        public static CardOffer? Check(World world, ContentDatabase content, Character character, string cardId)
        {
            BanksDefinition? banks = BankRules.BanksFor(content, character);
            BankDefinition? bank = BankRules.BankOf(content, character);
            CreditCardsDefinition? cards = banks?.Cards;
            CreditCardDefinition? card = cards?.Card(cardId);
            if (bank == null || card == null || character.Account == null)
            {
                return null;
            }

            double index = world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1;
            decimal net = ConsumerLoanRules.Net(character);
            // Lo que pide va en dinero de hoy, redondeado como lo publica un banco ($1.080.000, no $1.083.412).
            decimal minIncome = Math.Floor(PayrollCalculator.ToToday(card.MinIncome, index) / LimitStep) * LimitStep;
            int score = ConsumerLoanRules.CreditScoreOf(banks!, character);
            decimal limit = Math.Floor(net * (decimal)card.LimitTimesIncome / LimitStep) * LimitStep;
            CreditCardDefinition? current = character.Account.Card == null ? null : cards!.Card(character.Account.Card);

            Refusal refusal = Refusal.None;
            if (current != null && cards!.Cards.IndexOf(current) >= cards.Cards.IndexOf(card))
            {
                refusal = Refusal.AlreadyHas;
            }
            else if (!bank.Cards.Contains(card.Id))
            {
                refusal = Refusal.NotOffered;
            }
            else if (character.Delinquent)
            {
                refusal = Refusal.Registry;
            }
            else if (character.Debts.Any(d => d.MonthsLate > 0))
            {
                refusal = Refusal.Late;
            }
            else if (character.Job == null || character.Job.Kind == JobKind.Informal || net <= 0)
            {
                refusal = Refusal.NoIncome;
            }
            else if (net < minIncome)
            {
                refusal = Refusal.Income;
            }
            else if (score < card.MinScore)
            {
                refusal = Refusal.Score;
            }

            return new CardOffer(card.Id, limit, minIncome, card.MinScore, net, score, refusal);
        }

        /// <summary>
        /// Pide la tarjeta: si el banco dice que sí, queda en su cuenta con ese cupo (si tenía una
        /// más simple, se cambia por esta). Devuelve lo que contestó.
        /// </summary>
        public static CardOffer Request(World world, ContentDatabase content, Character character, string cardId)
        {
            CardOffer offer = Check(world, content, character, cardId)
                ?? throw new InvalidOperationException("No tiene cuenta, en su país no hay tarjetas o la tarjeta no existe.");
            if (!offer.Approved)
            {
                return offer;
            }

            character.Account!.Card = offer.CardId;
            character.Account.CardLimit = offer.Limit;
            character.SetFlag(Flag);
            string? journal = BankRules.BanksFor(content, character)!.Cards!.ApprovedJournal;
            if (journal != null)
            {
                world.WriteJournal(character.Id, journal);
            }

            return offer;
        }
        /// <summary>Lo que debe en la tarjeta (lo facturado que no pagó completo, con su interés).</summary>
        public static decimal Debt(ContentDatabase content, Character character)
        {
            string? debt = BankRules.BanksFor(content, character)?.Cards?.Debt;
            return debt == null ? 0 : character.Debts.Where(d => d.TypeId == debt).Sum(d => d.Balance);
        }

        /// <summary>Lo que le queda de cupo: el cupo menos lo que debe y lo cargado este mes.</summary>
        public static decimal Available(ContentDatabase content, Character character)
        {
            BankAccount? account = character.Account;
            if (account?.Card == null)
            {
                return 0;
            }

            return Math.Max(0, account.CardLimit - Debt(content, character) - account.CardUnbilled);
        }

        /// <summary>
        /// Si puede cargar ese monto a la tarjeta hoy: tiene una, le alcanza el cupo y el banco no se
        /// la bloqueó (en el registro de morosos o con una cuota atrasada, la tarjeta no pasa).
        /// </summary>
        public static bool CanCharge(ContentDatabase content, Character character, decimal amount) =>
            character.Account?.Card != null && amount > 0 && !Blocked(character) && amount <= Available(content, character);

        /// <summary>Si el banco le tiene bloqueada la tarjeta: está en el registro de morosos o tiene una cuota atrasada.</summary>
        public static bool Blocked(Character character) =>
            character.Account?.Card != null && (character.Delinquent || character.Debts.Any(d => d.MonthsLate > 0));

        /// <summary>
        /// Carga ese monto a la tarjeta (queda para el estado de cuenta del mes que viene). Si no se
        /// puede (<see cref="CanCharge"/>), no hace nada y devuelve false: se paga de la cuenta.
        /// </summary>
        public static bool Charge(GameDate date, ContentDatabase content, Character character, string id, decimal amount, string detail = "")
        {
            if (!CanCharge(content, character, amount))
            {
                return false;
            }

            character.Account!.CardUnbilled += amount;
            character.Account.AddCardMovement(new BankMovement(date, id, amount, detail));
            return true;
        }

        /// <summary>
        /// La clave de "gastos" de una línea de los gastos del mes (el id del servicio, la compra del
        /// supermercado o el plan de salud), o null si no es un gasto que se pague con tarjeta.
        /// </summary>
        public static string? ExpenseKey(ContentDatabase content, Character character, string lineId)
        {
            CreditCardsDefinition? cards = BankRules.BanksFor(content, character)?.Cards;
            if (cards == null)
            {
                return null;
            }

            string? key = lineId == character.GroceryBasketId ? GroceriesKey
                : lineId == character.HealthPlanId ? HealthPlanKey
                : ServiceRules.ServiceOf(content, character, lineId)?.Id;
            return key != null && cards.Expenses.Contains(key) ? key : null;
        }

        /// <summary>Paga un gasto del mes: con la tarjeta si lo eligió y le alcanza el cupo; si no, de la cuenta.</summary>
        public static void PayExpense(GameDate date, ContentDatabase content, Character character, string lineId, decimal amount)
        {
            string? key = character.Account == null ? null : ExpenseKey(content, character, lineId);
            if (key != null && character.Account!.CardExpenses.Contains(key) && Charge(date, content, character, lineId, amount, key))
            {
                return;
            }

            character.Move(date, lineId, -amount);
        }

        /// <summary>Elige si ese gasto del mes (su clave) se paga con la tarjeta.</summary>
        public static void SetExpense(ContentDatabase content, Character character, string key, bool onCard)
        {
            CreditCardsDefinition? cards = BankRules.BanksFor(content, character)?.Cards;
            if (character.Account?.Card == null || cards == null || !cards.Expenses.Contains(key))
            {
                throw new InvalidOperationException($"'{key}' no se puede pagar con la tarjeta (o no tiene tarjeta).");
            }

            character.Account.SetCardExpense(key, onCard);
        }

        /// <summary>Elige si cada mes paga el total de la tarjeta o solo el mínimo.</summary>
        public static void SetPaysFull(Character character, bool full)
        {
            if (character.Account?.Card == null)
            {
                throw new InvalidOperationException("No tiene tarjeta de crédito.");
            }

            character.Account.CardPaysFull = full;
        }

        /// <summary>
        /// El estado de cuenta, al empezar cada mes: lo cargado el mes pasado más lo que ya debía en la
        /// tarjeta. Si eligió pagar el total y le alcanza, sale de su cuenta y queda en cero, sin
        /// interés. Si no (eligió el mínimo o no le alcanza), lo cargado pasa a la deuda de la
        /// tarjeta, que cobra su interés y su pago mínimo como toda deuda rotativa.
        /// </summary>
        public static void Bill(World world, ContentDatabase content, Character character)
        {
            BankAccount? account = character.Account;
            CreditCardsDefinition? cards = BankRules.BanksFor(content, character)?.Cards;
            DebtTypeDefinition? type = cards == null || character.Residence == null
                ? null
                : content.GetCountry(character.Residence.CountryId).Economy?.Debts?.Type(cards.Debt);
            if (account == null || cards == null || type == null)
            {
                return;
            }

            decimal unbilled = account.CardUnbilled;
            Debt? debt = character.Debts.FirstOrDefault(d => d.TypeId == type.Id);
            decimal statement = unbilled + (debt?.Balance ?? 0);
            account.CardUnbilled = 0;
            account.CardStatement = statement;
            account.CardStatementPaid = 0;
            if (statement <= 0)
            {
                return;
            }

            if (account.CardPaysFull && character.Money >= statement)
            {
                character.Move(world.Date, PaymentMovement, -statement, account.Card ?? type.Id);
                if (debt != null)
                {
                    character.RemoveDebt(debt);
                }

                account.CardStatementPaid = statement;
                return;
            }

            if (unbilled > 0)
            {
                double index = world.EconomyOf(character.Residence!.CountryId)?.PriceIndex ?? 1;
                DebtSystem.Borrow(world.Date, character, type, unbilled, index);
            }

            if (account.CardPaysFull && cards.MinimumJournal != null)
            {
                // Quería pagar el total y no le alcanzó: el banco cobra el mínimo y lo demás cobra interés.
                world.WriteJournal(character.Id, cards.MinimumJournal);
            }
        }
    }
}
