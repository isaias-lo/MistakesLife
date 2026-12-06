using MistakesLife.Core.Content;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Dónde queda un sueldo frente al país (D15-3h4): qué parte de los que trabajan gana menos,
    /// según los tramos de la encuesta oficial del país (<see cref="IncomeDistributionDefinition"/>).
    /// </summary>
    public static class IncomeRankRules
    {
        /// <summary>
        /// Qué parte de los que trabajan gana menos que ese ingreso líquido al mes (en dinero de los
        /// paquetes), de 0 a 1. Dentro de un tramo se reparte parejo; en el último, que no tiene
        /// tope, se cuenta solo a los que están debajo de él (no se inventa cómo se reparte arriba).
        /// </summary>
        public static double ShareBelow(IncomeDistributionDefinition incomes, decimal monthlyNet)
        {
            double below = 0;
            double total = 0;
            decimal from = 0;
            foreach (IncomeBracketDefinition bracket in incomes.Brackets)
            {
                total += bracket.Percent;
            }

            foreach (IncomeBracketDefinition bracket in incomes.Brackets)
            {
                if (bracket.UpTo == null || monthlyNet < bracket.UpTo)
                {
                    if (bracket.UpTo != null && monthlyNet > from)
                    {
                        below += bracket.Percent * (double)((monthlyNet - from) / (bracket.UpTo.Value - from));
                    }

                    break;
                }

                below += bracket.Percent;
                from = bracket.UpTo.Value;
            }

            return total <= 0 ? 0 : below / total;
        }
    }
}
