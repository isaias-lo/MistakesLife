namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Una línea del chat de un directo de MiTubo: alguien de tu gente, un desconocido, un aporte,
    /// un canal que te manda a su gente, alguien pesado, o lo que hiciste tú (encuesta, gracias).
    /// Ver <see cref="MiTuboLiveRules"/>.
    /// </summary>
    public sealed class MiTuboLiveLine
    {
        public MiTuboLiveLine(string kind, string textKey)
        {
            Kind = kind;
            TextKey = textKey;
        }

        /// <summary>Qué es: una de las constantes <c>Line…</c> de <see cref="MiTuboLiveRules"/>.</summary>
        public string Kind { get; }

        /// <summary>La clave de lo que dice.</summary>
        public string TextKey { get; }

        /// <summary>La persona de tu gente que lo escribió, si fue alguien de tu vida.</summary>
        public int? AuthorId { get; internal set; }

        /// <summary>El canal que te mandó a su gente, si fue uno.</summary>
        public string? ChannelId { get; internal set; }

        /// <summary>Con qué se arma el nombre de usuario de un desconocido (vacío si es de tu gente).</summary>
        public string Seed { get; internal set; } = string.Empty;

        /// <summary>La plata del aporte, o cuánta gente te mandó otro canal.</summary>
        public decimal Amount { get; internal set; }
    }
}
