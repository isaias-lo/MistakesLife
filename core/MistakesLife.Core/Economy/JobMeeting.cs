namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// D15-3f: la cita a una entrevista en persona en la oficina de la empresa, después de una
    /// llamada que salió bien en un puesto que pide experiencia o título. Te entrevista quien sería
    /// tu jefa o jefe (<see cref="InterviewerId"/>): si quedas, es esa misma persona.
    /// </summary>
    public sealed class JobMeeting
    {
        public JobMeeting(int interviewerId, int week, int day, int minuteOfDay, string sizeId)
        {
            InterviewerId = interviewerId;
            Week = week;
            Day = day;
            MinuteOfDay = minuteOfDay;
            SizeId = sizeId;
        }

        /// <summary>Quien te entrevista: sería tu jefa o jefe.</summary>
        public int InterviewerId { get; }

        /// <summary>Semana de la cita.</summary>
        public int Week { get; }

        /// <summary>Día hábil de la cita (0 lunes, 4 viernes).</summary>
        public int Day { get; }

        /// <summary>Hora de la cita, en minutos desde la medianoche.</summary>
        public int MinuteOfDay { get; }

        /// <summary>El tamaño de la empresa (empresa.tamano.*): decide si la oferta llega en persona o por correo.</summary>
        public string SizeId { get; }

        /// <summary>Los puntos de lo que respondió en la entrevista (null hasta que responde, o si fue sin preguntas).</summary>
        public double? Points { get; set; }

        /// <summary>Cuánto pidió de más (o de menos) sobre el sueldo del aviso, como fracción (0,1 = 10 % más).</summary>
        public double? AskedRaise { get; set; }

        /// <summary>Si ya fue a la entrevista.</summary>
        public bool Attended { get; set; }
    }
}
