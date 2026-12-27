namespace MistakesLife.Core.Presentation
{
    /// <summary>Qué estación es en un mes, según el hemisferio del país.</summary>
    public static class SeasonRules
    {
        /// <summary>
        /// La estación de un mes (1 a 12), por meses enteros: en el sur, el verano es diciembre, enero y
        /// febrero; en el norte es al revés.
        /// </summary>
        public static Season Of(int month, bool northern)
        {
            int inSouth = northern ? month + 6 : month;
            return (Season)((inSouth % 12) / 3);
        }
    }
}
