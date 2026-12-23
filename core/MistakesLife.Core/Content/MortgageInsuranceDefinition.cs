using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "seguro_cesantia" de "remate_casa" (D7b-3d-3, idea 3 aprobada por Isaias el 12-12-2026): el seguro
    /// de desempleo del crédito hipotecario. Se paga una prima cada mes junto con el dividendo; si te despiden (no
    /// si renuncias) después de la carencia y llevabas unos meses en esa pega, la aseguradora paga tus dividendos
    /// unos meses. Las cifras sin fuente son estimaciones marcadas en SOURCES.md.
    /// </summary>
    public sealed class MortgageInsuranceDefinition
    {
        /// <summary>La prima de cada mes, como parte del dividendo.</summary>
        [JsonProperty("prima")]
        public double Premium { get; set; }

        /// <summary>Cuántos dividendos paga por cada vez que quedas sin pega.</summary>
        [JsonProperty("dividendos")]
        public int Dividends { get; set; } = 6;

        /// <summary>Meses desde que lo contratas en que todavía no cubre.</summary>
        [JsonProperty("carencia_meses")]
        public int WaitingMonths { get; set; } = 3;

        /// <summary>Meses que debías llevar en la pega que perdiste.</summary>
        [JsonProperty("meses_en_pega")]
        public int MonthsInJob { get; set; } = 6;

        /// <summary>Las marcas que dicen que te despidieron sin culpa tuya (sin una de ellas no paga).</summary>
        [JsonProperty("marcas")]
        public List<string> Flags { get; set; } = new List<string>();
    }
}
