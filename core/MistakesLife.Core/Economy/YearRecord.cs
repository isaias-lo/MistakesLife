namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Cómo te fue con la plata en un año que ya cerró (ideas 25 y 27, aprobadas por Isaias el
    /// 06-12-2026): lo que ganaste y gastaste en el año, tu sueldo líquido de diciembre y el índice
    /// de precios de entonces, para comparar tu sueldo de hace años con el de hoy sin que la
    /// inflación engañe.
    /// </summary>
    public sealed class YearRecord
    {
        public YearRecord(int year, decimal earned, decimal spent, decimal monthlyPay, double priceIndex)
        {
            Year = year;
            Earned = earned;
            Spent = spent;
            MonthlyPay = monthlyPay;
            PriceIndex = priceIndex;
        }

        /// <summary>El año del juego (1, 2, 3...).</summary>
        public int Year { get; }

        /// <summary>Lo que te entró en el año (sueldo, pensión, lo que vendiste...), sin préstamos ni lo que sacaste de tus ahorros.</summary>
        public decimal Earned { get; }

        /// <summary>Lo que gastaste en el año, sin lo que guardaste, invertiste ni el pie de una casa.</summary>
        public decimal Spent { get; }

        /// <summary>Tu último sueldo líquido del año; 0 si no tenías trabajo con sueldo.</summary>
        public decimal MonthlyPay { get; }

        /// <summary>El índice de precios de tu país al cerrar el año (1 si no se sabe).</summary>
        public double PriceIndex { get; }
    }
}
