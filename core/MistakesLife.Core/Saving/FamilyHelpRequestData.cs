namespace MistakesLife.Core.Saving
{
    /// <summary>Un pedido de ayuda para el pie guardado (D7b-1c2).</summary>
    public sealed class FamilyHelpRequestData
    {
        public int PersonId { get; set; }

        public string Role { get; set; } = string.Empty;

        public int AnswerWeek { get; set; }

        public decimal Asked { get; set; }

        public decimal? Amount { get; set; }
    }
}
