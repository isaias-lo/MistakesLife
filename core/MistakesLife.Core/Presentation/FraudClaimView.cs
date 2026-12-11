using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu reclamo por fraude en la app de tu banco (D8-E2c, pantalla F): dos recibos apilados (lo
    /// que la ley te devolvió al tiro y el resto) con su timbre, los descuidos que usa el banco y qué
    /// pasa ahora.
    /// </summary>
    public sealed class FraudClaimView
    {
        /// <summary>"Reclamo por fraude · Ley 21.673".</summary>
        public string Law { get; internal set; } = string.Empty;

        /// <summary>El logo del banco.</summary>
        public string BankLogoId { get; internal set; } = string.Empty;

        /// <summary>Lo que te devolvieron ("$1.446.900").</summary>
        public string Refunded { get; internal set; } = string.Empty;

        /// <summary>La etiqueta del primer recibo ("Hasta 35 UF" o "Todo").</summary>
        public string RefundedLabel { get; internal set; } = string.Empty;

        /// <summary>El timbre del primer recibo ("Devuelto").</summary>
        public string RefundedStamp { get; internal set; } = string.Empty;

        /// <summary>El resto que el banco no devolvió, o null si devolvió todo.</summary>
        public string? Rest { get; internal set; }

        /// <summary>Por qué el banco no lo devuelve (o qué pasó en el juicio).</summary>
        public string RestReason { get; internal set; } = string.Empty;

        /// <summary>El timbre del resto ("Suspendido", "Ganaste", "Perdiste", "Aceptaste").</summary>
        public string RestStamp { get; internal set; } = string.Empty;

        /// <summary>Si el timbre del resto es bueno (verde con ✓) o malo (rojo con ✕).</summary>
        public bool RestGood { get; internal set; }

        /// <summary>Los cuidados que mira el banco para alegar culpa grave.</summary>
        public IReadOnlyList<CareChipView> Cares { get; internal set; } = new List<CareChipView>();

        /// <summary>Si no reclamaste (el banco no te devolvió nada porque no lo pediste).</summary>
        public bool Unclaimed { get; internal set; }

        /// <summary>Qué viene ahora ("Te llega la citación del Juzgado de Policía Local por correo."), o vacío.</summary>
        public string Next { get; internal set; } = string.Empty;
    }
}
