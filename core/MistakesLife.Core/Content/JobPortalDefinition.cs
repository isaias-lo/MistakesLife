using System.Collections.Generic;
using Newtonsoft.Json;

namespace MistakesLife.Core.Content
{
    /// <summary>
    /// Campo "economia.busqueda_trabajo.portal" de country.json: el portal de empleo del
    /// país (D15-3d), la app del celular donde se ven los avisos y se postula a cada uno.
    /// Los avisos salen de las carreras y oficios del juego y de las empresas del país;
    /// la probabilidad de que te llamen sale de la forma de buscar "portales" del país,
    /// repartida entre las postulaciones de una semana, así que el equilibrio no cambia.
    /// </summary>
    public sealed class JobPortalDefinition
    {
        /// <summary>Id de la app (su nombre va en lang/, distinto por país: Vacante, Laburo).</summary>
        [JsonProperty("app", Required = Required.Always)]
        public string AppId { get; set; } = string.Empty;

        /// <summary>
        /// La marca de la app en el país: su color, su letra y su forma ("vacante" en Chile,
        /// "laburo" en Argentina). Unity la busca por este nombre en Theme.cs.
        /// </summary>
        [JsonProperty("marca")]
        public string Brand { get; set; } = "vacante";

        /// <summary>La forma de buscar cuyas cifras usa el portal (postulaciones por semana y llamados).</summary>
        [JsonProperty("forma", Required = Required.Always)]
        public string MethodId { get; set; } = string.Empty;

        /// <summary>Cuántos avisos nuevos se ven cada semana.</summary>
        [JsonProperty("avisos_semana")]
        public int PostingsPerWeek { get; set; } = 12;

        /// <summary>De los avisos, cuántos son de trabajos sin carrera (de las empresas del país), de 0 a 1.</summary>
        [JsonProperty("sin_carrera")]
        public double GeneralShare { get; set; } = 0.3;

        /// <summary>
        /// Cómo se reparten los avisos de una carrera u oficio por altura del cargo: el primero
        /// es el de entrada, el segundo el siguiente de la escalera, etc. Si falta, todos de entrada.
        /// </summary>
        [JsonProperty("cargos")]
        public List<double> PositionShares { get; set; } = new List<double>();

        /// <summary>Edad mínima que piden los avisos.</summary>
        [JsonProperty("edad_minima")]
        public int MinAge { get; set; } = 18;

        /// <summary>
        /// Cuánto te llaman si te falta la experiencia que pide el aviso (0.25 = la cuarta
        /// parte). Sin el título o los requisitos del área no te llaman nunca: la ley o la
        /// empresa los exigen.
        /// </summary>
        [JsonProperty("factor_sin_experiencia")]
        public double MissingExperienceFactor { get; set; } = 0.25;

        /// <summary>De quienes llaman, cuántos llaman al minuto de postular (0 a 1).</summary>
        [JsonProperty("llamado_al_minuto")]
        public double ImmediateCall { get; set; } = 0.3;

        /// <summary>Si no llaman al minuto, a más tardar en cuántas semanas llaman.</summary>
        [JsonProperty("semanas_llamado")]
        public int CallWeeks { get; set; } = 3;

        /// <summary>De quienes no llaman, cuántos avisan por correo que quedaste fuera (0 a 1).</summary>
        [JsonProperty("descarte_con_aviso")]
        public double NotifiedRejection { get; set; } = 0.4;

        /// <summary>A más tardar en cuántas semanas llega el correo de descarte.</summary>
        [JsonProperty("semanas_descarte")]
        public int RejectionWeeks { get; set; } = 4;

        /// <summary>Semanas sin noticias desde las que la postulación queda "sin respuesta".</summary>
        [JsonProperty("semanas_sin_respuesta")]
        public int SilenceWeeks { get; set; } = 6;

        /// <summary>
        /// D15-3e: si no contestas la llamada, cuántas semanas más tienes para devolverla antes de
        /// que la empresa siga con otra persona (0 = solo la semana en que llamaron).
        /// </summary>
        [JsonProperty("semanas_para_devolver")]
        public int CallbackWeeks { get; set; } = 1;
    }
}
