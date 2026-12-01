namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// D15-3e: la llamada de una empresa por una postulación del portal de empleo. Mientras
    /// existe, la entrevista (y la oferta) son por teléfono: suena el celular en vez del momento de
    /// la entrevista. Si no contestas, queda perdida y puedes devolverla hasta
    /// <see cref="CallbackUntilWeek"/>; después la empresa sigue con otra persona.
    /// </summary>
    public sealed class JobCall
    {
        public JobCall(string callerName, bool callerFemale, string postingId, int appliedWeek, int week, int day, int minuteOfDay)
        {
            CallerName = callerName;
            CallerFemale = callerFemale;
            PostingId = postingId;
            AppliedWeek = appliedWeek;
            Week = week;
            Day = day;
            MinuteOfDay = minuteOfDay;
        }

        /// <summary>Nombre y apellido de quien llama (de selección de la empresa).</summary>
        public string CallerName { get; }

        /// <summary>Si quien llama es mujer (para los textos: "la reclutadora").</summary>
        public bool CallerFemale { get; }

        /// <summary>El aviso por el que llaman.</summary>
        public string PostingId { get; }

        /// <summary>Semana en que postuló a ese aviso.</summary>
        public int AppliedWeek { get; }

        /// <summary>Semana en que sonó el celular.</summary>
        public int Week { get; }

        /// <summary>Día hábil en que sonó (0 lunes, 4 viernes).</summary>
        public int Day { get; }

        /// <summary>Hora en que sonó, en minutos desde la medianoche.</summary>
        public int MinuteOfDay { get; }

        /// <summary>Si no contestó: la empresa espera que devuelva la llamada.</summary>
        public bool Missed { get; set; }

        /// <summary>Hasta qué semana (incluida) puede devolver la llamada perdida.</summary>
        public int CallbackUntilWeek { get; set; }

        /// <summary>Si es una llamada que el jugador devolvió.</summary>
        public bool Returned { get; set; }

        /// <summary>Los puntos de cómo respondió las tres preguntas, o null si contestó sin preguntas (eligió sin mirar).</summary>
        public double? Points { get; set; }

        /// <summary>Cuánto lleva la llamada, en segundos (sube con cada pregunta).</summary>
        public int Seconds { get; set; }
    }
}
