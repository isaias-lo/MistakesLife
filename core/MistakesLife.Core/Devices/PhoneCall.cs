namespace MistakesLife.Core.Devices
{
    /// <summary>
    /// Una línea del historial de la app Llamadas (D15-3e): quién llamó (o a quién devolviste la
    /// llamada), de qué empresa y por qué aviso, cuándo y cómo quedó. Los nombres de personas son
    /// nombres propios (no se traducen); la empresa y el cargo son claves de lang/.
    /// </summary>
    public sealed class PhoneCall
    {
        public PhoneCall(string callerName, string companyNameId, string? positionId, int week, int day, int minuteOfDay, PhoneCallStatus status, int seconds)
        {
            CallerName = callerName;
            CompanyNameId = companyNameId;
            PositionId = positionId;
            Week = week;
            Day = day;
            MinuteOfDay = minuteOfDay;
            Status = status;
            Seconds = seconds;
        }

        /// <summary>Nombre y apellido de quien llamó.</summary>
        public string CallerName { get; }

        /// <summary>La empresa ("empresa." con su nombre en lang/).</summary>
        public string CompanyNameId { get; }

        /// <summary>El cargo del aviso por el que llamaron, o null.</summary>
        public string? PositionId { get; }

        /// <summary>Semana (TotalWeeks) de la llamada.</summary>
        public int Week { get; }

        /// <summary>Día hábil de esa semana: 0 es lunes, 4 es viernes.</summary>
        public int Day { get; }

        /// <summary>A qué hora: minutos desde la medianoche.</summary>
        public int MinuteOfDay { get; }

        public PhoneCallStatus Status { get; }

        /// <summary>Cuánto duró (0 si no la contestaste).</summary>
        public int Seconds { get; }
    }
}
