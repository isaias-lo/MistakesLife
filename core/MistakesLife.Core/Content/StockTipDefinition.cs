using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Los datos de la bolsa que cuenta tu gente ("datos" en "bolsa" del país): cuánto te
    /// tienen que querer para contarte algo, cuán seguido corre un rumor y qué tan seguido es
    /// verdad, y qué hace la CMF con quien usa información privilegiada. Las cifras sin fuente
    /// están marcadas como estimación en el SOURCES.md del país.
    /// </summary>
    public sealed class StockTipDefinition
    {
        /// <summary>Cuánto cariño (0 a 100) te tiene que tener alguien para contarte un dato.</summary>
        [JsonProperty("carino_minimo")]
        public int MinAffection { get; set; } = 60;

        /// <summary>Probabilidad de que alguien de tu gente que trabaja en la empresa te cuente un hecho que viene.</summary>
        [JsonProperty("adentro", Required = Required.Always)]
        public double Inside { get; set; }

        /// <summary>Probabilidad de que un amigo te pase un rumor una semana cualquiera.</summary>
        [JsonProperty("rumor_semana", Required = Required.Always)]
        public double RumorPerWeek { get; set; }

        /// <summary>Probabilidad de que el rumor sea verdad (que de verdad venga un hecho que la mueve así).</summary>
        [JsonProperty("rumor_cierto", Required = Required.Always)]
        public double RumorTrue { get; set; }

        /// <summary>Probabilidad de que la CMF note que compraste o vendiste con un dato de adentro.</summary>
        [JsonProperty("cmf_probabilidad", Required = Required.Always)]
        public double WatchdogChance { get; set; }

        /// <summary>Semanas desde el hecho hasta que te llega el oficio de la CMF pidiendo que expliques.</summary>
        [JsonProperty("cmf_oficio_semanas", Required = Required.Always)]
        public int QuestionWeeks { get; set; }

        /// <summary>Semanas desde el hecho hasta la multa.</summary>
        [JsonProperty("cmf_multa_semanas", Required = Required.Always)]
        public int FineWeeks { get; set; }

        /// <summary>La multa, en veces lo que ganaste (o dejaste de perder) con el dato.</summary>
        [JsonProperty("cmf_multa_veces", Required = Required.Always)]
        public double FineTimesGain { get; set; }
    }
}
