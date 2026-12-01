namespace MistakesLife.Core.Saving
{
    /// <summary>Una preaprobación de crédito hipotecario guardada (D7b-1c).</summary>
    public sealed class MortgageRequestData
    {
        public string BankId { get; set; } = string.Empty;

        public int AnswerWeek { get; set; }

        public string? Result { get; set; }

        public bool Seen { get; set; }
    }
}
