namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Lo que contesta el banco si pides una tarjeta de crédito (D6-2c): qué tarjeta, de cuánto
    /// sería el cupo y si te la da. Los montos van en dinero de hoy.
    /// </summary>
    public sealed class CardOffer
    {
        public CardOffer(string cardId, decimal limit, decimal minIncome, int minScore, decimal net, int score, CreditCardRules.Refusal refusal)
        {
            CardId = cardId;
            Limit = limit;
            MinIncome = minIncome;
            MinScore = minScore;
            Net = net;
            Score = score;
            Refusal = refusal;
        }

        /// <summary>La tarjeta (tarjeta.chile.gold).</summary>
        public string CardId { get; }

        /// <summary>El cupo que tendría: lo más que puede deber en ella.</summary>
        public decimal Limit { get; }

        /// <summary>El sueldo líquido que pide.</summary>
        public decimal MinIncome { get; }

        /// <summary>El puntaje que pide.</summary>
        public int MinScore { get; }

        /// <summary>Su sueldo líquido del último mes.</summary>
        public decimal Net { get; }

        /// <summary>Su puntaje en el banco.</summary>
        public int Score { get; }

        /// <summary>Por qué no se la da, o <see cref="CreditCardRules.Refusal.None"/> si se la da.</summary>
        public CreditCardRules.Refusal Refusal { get; }

        /// <summary>Si el banco se la da.</summary>
        public bool Approved => Refusal == CreditCardRules.Refusal.None;
    }
}
