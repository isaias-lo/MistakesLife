using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Tu dividendo atrasado (D7b-3d, pantalla A de los bocetos aprobados el 12-12-2026): el recibo con timbre
    /// ATRASADO apilado, lo que necesitas para ponerte al día, el camino Atraso → Cobranza → Demanda → Aviso →
    /// Remate como un envío que sigues, cuántos meses faltan (idea 1), quién te llamó o te notificó, y la salida:
    /// pagar todo. Lo arma <c>LifePresenter.HomeForeclosure()</c>.
    /// </summary>
    public sealed class HomeForeclosureView
    {
        /// <summary>El timbre: "ATRASADO", "EN JUICIO", "REMATE FIJADO" o "REMATADA". Siempre es malo.</summary>
        public string Stamp { get; internal set; } = string.Empty;

        /// <summary>El dato corto para la puerta del banco o de tu casa: "3 dividendos atrasados · En juicio".</summary>
        public string DoorFact { get; internal set; } = string.Empty;

        public string ReceiptTitle { get; internal set; } = string.Empty;

        public string ReceiptMonth { get; internal set; } = string.Empty;

        public string ReceiptFrom { get; internal set; } = string.Empty;

        public string ReceiptAmount { get; internal set; } = string.Empty;

        /// <summary>Cuántos recibos atrasados hay debajo del de arriba.</summary>
        public int OlderReceipts { get; internal set; }

        /// <summary>"Para ponerte al día".</summary>
        public string OwedTitle { get; internal set; } = string.Empty;

        public string Owed { get; internal set; } = string.Empty;

        /// <summary>De qué está hecho lo que debes: los dividendos, la mora y las costas.</summary>
        public string OwedNote { get; internal set; } = string.Empty;

        /// <summary>La ley con que te demandaron, o vacío antes de la demanda.</summary>
        public string Law { get; internal set; } = string.Empty;

        /// <summary>Los pasos, cada uno con su estado ("hecho", "ahora" o "falta").</summary>
        public IReadOnlyList<RentStepView> Steps { get; internal set; } = new List<RentStepView>();

        /// <summary>Qué cuenta la cuenta regresiva ("Faltan para la demanda" o "Faltan para el remate").</summary>
        public string CountdownTitle { get; internal set; } = string.Empty;

        /// <summary>Idea 1: cuántos meses faltan para la demanda o el remate, en grande.</summary>
        public string Countdown { get; internal set; } = string.Empty;

        public string CountdownNote { get; internal set; } = string.Empty;

        /// <summary>Quien te llamó de cobranza o el receptor que te notificó (para su cara), o null.</summary>
        public int? PersonId { get; internal set; }

        public string PersonName { get; internal set; } = string.Empty;

        public string PersonLine { get; internal set; } = string.Empty;

        /// <summary>Si te alcanza para ponerte al día hoy.</summary>
        public bool CanCatchUp { get; internal set; }

        /// <summary>"Pagar $1.234.000 y salvar tu casa".</summary>
        public string CatchUpLabel { get; internal set; } = string.Empty;

        /// <summary>Por qué no puedes (no te alcanza) o qué pasa si pagas.</summary>
        public string CatchUpNote { get; internal set; } = string.Empty;

        /// <summary>Si ya se remató (solo falta entregarla).</summary>
        public bool Auctioned { get; internal set; }
    }
}
