using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "repactar" de "remate_casa" (D7b-3d-3, idea 2 aprobada por Isaias el 12-12-2026): pedirle al banco
    /// repactar el crédito atrasado. Lo que debes queda dentro del crédito y puedes alargarlo unos años para que la
    /// cuota baje (en Chile, la "reprogramación" del dividendo). El banco no está obligado a aceptar. Las cifras
    /// sin fuente son estimaciones marcadas en SOURCES.md.
    /// </summary>
    public sealed class MortgageRescheduleDefinition
    {
        /// <summary>Los años que se pueden sumar al crédito para elegir (0 = la cuota sube y el plazo sigue igual).</summary>
        [JsonProperty("anos_extra")]
        public List<int> ExtraYears { get; set; } = new List<int>();

        /// <summary>
        /// Hasta qué parte del plazo original se puede alargar (0.25 = un cuarto, lo que el Banco Central de
        /// Argentina puso para los créditos UVA), o 0 sin ese tope.
        /// </summary>
        [JsonProperty("tope_plazo")]
        public double MaxTermShare { get; set; }

        /// <summary>Probabilidad de que el banco acepte antes de demandar.</summary>
        [JsonProperty("acepta")]
        public double Accepts { get; set; }

        /// <summary>Probabilidad de que acepte ya demandado (el juicio se termina y las costas entran al crédito).</summary>
        [JsonProperty("acepta_demandado")]
        public double AcceptsSued { get; set; }

        /// <summary>Si el banco pide que tengas trabajo para repactar.</summary>
        [JsonProperty("con_trabajo")]
        public bool NeedsJob { get; set; } = true;

        /// <summary>La edad máxima con que debes terminar de pagar el crédito.</summary>
        [JsonProperty("edad_maxima_fin")]
        public int MaxAgeAtEnd { get; set; } = 80;

        /// <summary>Meses que deben pasar desde una repactación para pedir otra.</summary>
        [JsonProperty("meses_entre")]
        public int MonthsBetween { get; set; } = 12;
    }
}
