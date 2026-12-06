using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// La invalidez de una persona (D8-3a): la secuela que le quedó, en qué va el trámite de la
    /// pensión, lo que dijo el dictamen y la pensión que recibe.
    /// </summary>
    public sealed class Disability
    {
        /// <summary>Lo que contó delante de la comisión: la verdad, haciéndose el fuerte o exagerando.</summary>
        public const string Truth = "verdad";
        public const string Downplayed = "fuerte";
        public const string Exaggerated = "exagera";

        public static readonly string[] Statements = { Truth, Downplayed, Exaggerated };

        public Disability(GameDate proposed, string causeId, string sequelId, DisabilityStatus status)
        {
            Proposed = proposed;
            CauseId = causeId;
            SequelId = sequelId;
            Status = status;
        }

        /// <summary>Cuándo su médico se lo dijo.</summary>
        public GameDate Proposed { get; }

        /// <summary>El diagnóstico que la causó (id de salud/).</summary>
        public string CauseId { get; }

        /// <summary>La secuela que le quedó ("secuela.movilidad_reducida").</summary>
        public string SequelId { get; }

        public DisabilityStatus Status { get; internal set; }

        public DisabilityDegree Degree { get; internal set; }

        /// <summary>Si ya pidió otra opinión (solo se puede una vez).</summary>
        public bool SecondOpinion { get; internal set; }

        /// <summary>Cuándo vuelve a tocar el momento con su médico después de pedir otra opinión, o null.</summary>
        public GameDate? ProposalDate { get; internal set; }

        /// <summary>Cuándo la pidió en la AFP, o null.</summary>
        public GameDate? Applied { get; internal set; }

        /// <summary>Lo que contó en la comisión (<see cref="Statements"/>), o null si todavía no va.</summary>
        public string? Statement { get; internal set; }

        /// <summary>Cuándo fue a la comisión, o null.</summary>
        public GameDate? Hearing { get; internal set; }

        /// <summary>Cuándo llegó el dictamen (el último), o null.</summary>
        public GameDate? Decided { get; internal set; }

        /// <summary>Cuándo reclamó, o null.</summary>
        public GameDate? AppealDate { get; internal set; }

        /// <summary>Si el reclamo fue con un examen nuevo.</summary>
        public bool AppealWithExam { get; internal set; }

        /// <summary>El número del dictamen.</summary>
        public int Folio { get; internal set; }

        /// <summary>La pérdida de capacidad de trabajo que fijó el dictamen, de 0 a 100.</summary>
        public int LossPercent { get; internal set; }

        /// <summary>La pensión al mes, en dinero de los paquetes (al pagarla se lleva a precios de hoy).</summary>
        public decimal Pension { get; internal set; }

        /// <summary>Quién la paga (clave de texto: la AFP con el seguro, tu ahorro o el Estado).</summary>
        public string Payer { get; internal set; } = string.Empty;

        /// <summary>
        /// El paso que espera su momento (<see cref="DisabilityRules.ProposalStep"/> y los demás), o
        /// vacío: el momento pasa esa semana o la siguiente y lo borra.
        /// </summary>
        public string Step { get; internal set; } = string.Empty;

        /// <summary>
        /// Quien preside la comisión médica que la evalúa (D8-3b parte 2), o null si todavía no la
        /// citan: es la persona que se ve en la sala cuando va a contar su caso.
        /// </summary>
        public int? BoardDoctorId { get; internal set; }

        /// <summary>Sus ayudas técnicas: las que tiene y las que postuló (D8-3b parte 3).</summary>
        public List<DisabilityAid> Aids { get; } = new List<DisabilityAid>();

        /// <summary>Si ya resolvió qué pasa con su pega después del dictamen.</summary>
        public bool JobSettled { get; internal set; }

        /// <summary>Si el trámite sigue abierto (pedida, evaluada o reclamada).</summary>
        public bool InProcess => Status == DisabilityStatus.Applied || Status == DisabilityStatus.Evaluated || Status == DisabilityStatus.Appealed;

        /// <summary>Si terminó sin pensión y se puede volver a empezar con otra licencia.</summary>
        public bool Closed => Status == DisabilityStatus.Declined || Status == DisabilityStatus.FinalRejected;
    }
}
