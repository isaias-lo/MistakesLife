namespace MistakesLife.Core.Saving
{
    /// <summary>Un año cerrado del libro de años (ideas 25 y 27).</summary>
    internal sealed class YearRecordData
    {
        public int Year { get; set; }

        public decimal Earned { get; set; }

        public decimal Spent { get; set; }

        public decimal MonthlyPay { get; set; }

        public double PriceIndex { get; set; }
    }
}
