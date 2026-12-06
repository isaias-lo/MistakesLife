using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// La junta ordinaria de accionistas ("junta" en "bolsa" del país): en qué semana del año la
    /// hacen las empresas, con cuánta anticipación citan, quién tiene los votos y cuántas sillas
    /// tiene el directorio. En Chile la junta ordinaria se hace dentro de los cuatro meses que
    /// siguen al balance (Ley 18.046) y se cita con aviso al menos diez días antes (art. 59). Las
    /// cifras sin fuente están marcadas como estimación en el SOURCES.md del país.
    /// </summary>
    public sealed class StockMeetingDefinition
    {
        /// <summary>Semana del año de la junta (1 a 52). Va antes de la semana del dividendo.</summary>
        [JsonProperty("semana", Required = Required.Always)]
        public int Week { get; set; }

        /// <summary>Cuántas semanas antes llega la citación por correo.</summary>
        [JsonProperty("aviso_semanas", Required = Required.Always)]
        public int NoticeWeeks { get; set; }

        /// <summary>Parte de las acciones del accionista controlador (0.52 = 52 %).</summary>
        [JsonProperty("controlador", Required = Required.Always)]
        public double Controller { get; set; }

        /// <summary>Parte de las acciones de las AFP y los fondos.</summary>
        [JsonProperty("fondos", Required = Required.Always)]
        public double Funds { get; set; }

        /// <summary>Hasta qué parte de los votos vota en contra el resto de los accionistas (se sortea entre 0 y esto).</summary>
        [JsonProperty("en_contra_max", Required = Required.Always)]
        public double MaxAgainst { get; set; }

        /// <summary>Cuántas personas tiene el directorio.</summary>
        [JsonProperty("sillas", Required = Required.Always)]
        public int Seats { get; set; }
    }
}
