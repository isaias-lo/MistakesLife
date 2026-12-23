namespace MistakesLife.Core.Saving
{
    /// <summary>La plata que te prestó tu gente para la casa, guardada (D7b-3d-3).</summary>
    internal sealed class HomeLoanData
    {
        public int PersonId { get; set; }

        public decimal Amount { get; set; }

        public int Week { get; set; }
    }
}
