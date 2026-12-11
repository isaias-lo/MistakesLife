using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.vivienda.comprar.valor_casa" de country.json (D7b-3a, bocetos de la sección Casa
    /// aprobados por Isaias el 06-12-2026): cuánto vale tu casa con los años. Sigue el índice real de
    /// precios de vivienda del país (en la unidad en que se venden las casas: la UF en Chile, el dólar en
    /// Argentina), con un año mejor o peor que otro para todo el país, y se muestra como un rango porque el
    /// valor de una casa solo se sabe al venderla. Fuentes en SOURCES.md de cada país.
    /// </summary>
    public sealed class HomeValueDefinition
    {
        /// <summary>Cuánto suben las casas al año en la unidad del país (0.029 = 2,9 %; Chile: IPV del Banco Central).</summary>
        [JsonProperty("alza_anual")]
        public double AnnualRise { get; set; }

        /// <summary>Cuánto puede alejarse un año del alza típica, para todo el país (0.03 = entre 3 puntos menos y 3 más).</summary>
        [JsonProperty("variacion_anual")]
        public double AnnualSpread { get; set; }

        /// <summary>El ancho del rango que se muestra (0.05 = 5 % más o menos de lo que vale).</summary>
        [JsonProperty("rango")]
        public double Range { get; set; } = 0.05;
    }
}
