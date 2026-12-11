using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Un momento de la noche con su pantalla propia (D8-E2c, bocetos aprobados por Isaias el
    /// 09-12-2026). Según <see cref="Kind"/> trae las cajas de la vuelta, los pasos del robo, el
    /// recibo del seguro o la línea de lo que hicieron con tu celular. Las opciones se eligen por su
    /// posición en el momento, como siempre.
    /// </summary>
    public sealed class NightCardView
    {
        public NightCardKind Kind { get; internal set; }

        /// <summary>Lo que va en la ficha sobre la escena ("Este mes: 2 noches").</summary>
        public string Chip { get; internal set; } = string.Empty;

        /// <summary>La vuelta: las formas de volver que puedes elegir.</summary>
        public IReadOnlyList<NightRideView> Rides { get; internal set; } = new List<NightRideView>();

        /// <summary>El robo: lo que puedes hacer, con sus fichas.</summary>
        public IReadOnlyList<NightTheftOptionView> TheftOptions { get; internal set; } = new List<NightTheftOptionView>();

        /// <summary>El robo: qué se apaga sin celular y, si tienes seguro, que pide la denuncia.</summary>
        public IReadOnlyList<string> TheftNotes { get; internal set; } = new List<string>();

        /// <summary>El seguro: lo que pagas (el deducible) o, si no cubre, "$0".</summary>
        public string Amount { get; internal set; } = string.Empty;

        /// <summary>El seguro: si te dan otro (timbre "Cubierto") o no ("Rechazado").</summary>
        public bool Covered { get; internal set; }

        /// <summary>El seguro: por qué ("Pusiste la denuncia a tiempo." o "Sin denuncia, el seguro no paga.").</summary>
        public string Reason { get; internal set; } = string.Empty;

        /// <summary>El fraude: el logo del banco (la app donde se ve).</summary>
        public string BankLogoId { get; internal set; } = string.Empty;

        /// <summary>El fraude: cada cosa que hicieron, en orden.</summary>
        public IReadOnlyList<FraudLineView> Lines { get; internal set; } = new List<FraudLineView>();

        /// <summary>El fraude: todo lo que se llevaron ("-$3.780.000").</summary>
        public string Total { get; internal set; } = string.Empty;

        /// <summary>El fraude: la deuda que quedó a tu nombre, o null si no pidieron crédito.</summary>
        public string? LoanNote { get; internal set; }

        /// <summary>El fraude: lo que la ley obliga al banco a devolver al tiro ("Hasta 35 UF: $1.446.900").</summary>
        public string LawNote { get; internal set; } = string.Empty;

        /// <summary>El fraude: tus cuidados, que el banco va a mirar.</summary>
        public IReadOnlyList<CareChipView> Cares { get; internal set; } = new List<CareChipView>();
    }
}
