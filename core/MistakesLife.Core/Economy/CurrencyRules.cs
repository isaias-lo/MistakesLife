using MistakesLife.Core.Content;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La moneda de un país que le quita ceros. Por dentro los montos no cambian (así ninguna cuenta se mueve):
    /// los ceros se quitan al escribirlos. Cuántos van sale del índice de precios, que nunca baja, así que no
    /// hay nada nuevo que guardar en la partida.
    /// </summary>
    public static class CurrencyRules
    {
        /// <summary>Cuántas veces el país le quitó ceros a su moneda, con los precios en ese índice.</summary>
        public static int Reforms(InflationDefinition? inflation, double priceIndex)
        {
            if (inflation?.CurrencyReform is not CurrencyReformDefinition reform)
            {
                return 0;
            }

            int times = 0;
            for (double index = priceIndex; index >= reform.Threshold; index /= PerReform(reform))
            {
                times++;
            }

            return times;
        }

        /// <summary>Por cuánto se divide un monto de la partida para escribirlo en la moneda del momento (1 si nunca cambió).</summary>
        public static decimal Divisor(InflationDefinition? inflation, double priceIndex)
        {
            decimal divisor = 1;
            for (int i = Reforms(inflation, priceIndex); i > 0; i--)
            {
                divisor *= PerReform(inflation!.CurrencyReform!);
            }

            return divisor;
        }

        /// <summary>Cuántas unidades viejas hacen una nueva: 1.000 si se quitan tres ceros.</summary>
        private static int PerReform(CurrencyReformDefinition reform)
        {
            int units = 1;
            for (int i = 0; i < reform.Zeros; i++)
            {
                units *= 10;
            }

            return units;
        }
    }
}
