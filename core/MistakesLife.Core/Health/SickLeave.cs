using MistakesLife.Core.Time;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Una licencia médica (D8-2a): desde cuándo y cuántos días, por qué, en qué va el trámite y
    /// lo que ya se pagó del subsidio. Mientras dura, el jugador no va a la pega.
    /// </summary>
    public sealed class SickLeave
    {
        public SickLeave(GameDate start, int days, string causeId, int folio, bool privatePlan, decimal dailyPay, SickLeaveStatus status, bool workRelated = false)
        {
            WorkRelated = workRelated;
            Start = start;
            Days = days;
            CauseId = causeId;
            Folio = folio;
            PrivatePlan = privatePlan;
            DailyPay = dailyPay;
            Status = status;
        }

        public GameDate Start { get; }

        /// <summary>
        /// Si es por un accidente del trabajo o de trayecto (D8-2c): la paga la mutual de la empresa
        /// (Ley 16.744), desde el primer día y sin revisión de la COMPIN ni de la isapre.
        /// </summary>
        public bool WorkRelated { get; }

        /// <summary>Días de reposo.</summary>
        public int Days { get; }

        /// <summary>El diagnóstico que la causó (id de salud/, por ejemplo "diagnostico.cancer").</summary>
        public string CauseId { get; }

        /// <summary>El número de la licencia, como el folio de la licencia electrónica.</summary>
        public int Folio { get; }

        /// <summary>Si la revisa una isapre (plan privado); si no, Fonasa por la COMPIN.</summary>
        public bool PrivatePlan { get; }

        /// <summary>Lo que paga el subsidio por día, en la moneda del día en que empezó.</summary>
        public decimal DailyPay { get; }

        public SickLeaveStatus Status { get; internal set; }

        /// <summary>Cuándo la autorizaron o la rechazaron (la última vez), o null si sigue en trámite.</summary>
        public GameDate? DecidedDate { get; internal set; }

        /// <summary>Cuándo reclamó a la COMPIN, o null.</summary>
        public GameDate? AppealDate { get; internal set; }

        /// <summary>Si el reclamo fue con un informe de su médico.</summary>
        public bool AppealWithReport { get; internal set; }

        /// <summary>Días ya pagados del subsidio.</summary>
        public int PaidDays { get; internal set; }

        /// <summary>Si ya volvió a la pega (se anotó la vuelta).</summary>
        public bool Ended { get; internal set; }

        /// <summary>Semanas que dura (los días redondeados hacia arriba a semanas: el juego avanza por semana).</summary>
        public int Weeks => (Days + 6) / 7;

        /// <summary>La primera semana en que ya no está con licencia.</summary>
        public GameDate End => Start.AddWeeks(Weeks);

        /// <summary>Si esa semana está con licencia.</summary>
        public bool Covers(GameDate date) => date >= Start && date < End;

        /// <summary>Repone lo que el trámite ya avanzó, al cargar una partida.</summary>
        internal void Restore(GameDate? decided, GameDate? appeal, bool withReport, int paidDays, bool ended)
        {
            DecidedDate = decided;
            AppealDate = appeal;
            AppealWithReport = withReport;
            PaidDays = paidDays;
            Ended = ended;
        }
    }
}
