using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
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
    }
}
