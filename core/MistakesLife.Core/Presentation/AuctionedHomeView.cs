using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La liquidación del remate de tu casa (D7b-3d, pantalla F): el papel con timbre REMATADA, el precio, lo que
    /// se pagó al banco (el crédito, la mora y las costas) y lo que te quedó (el sobrante) o lo que sigues
    /// debiendo (el saldo), lo que valía, y la última foto.
    /// </summary>
    public sealed class AuctionedHomeView
    {
        public string Title { get; internal set; } = string.Empty;

        /// <summary>"NOVIEMBRE · CASA PAREADA · MAIPÚ".</summary>
        public string Heading { get; internal set; } = string.Empty;

        public string Stamp { get; internal set; } = string.Empty;

        public IReadOnlyList<SellLineView> Lines { get; internal set; } = new List<SellLineView>();

        /// <summary>"Sobrante a tu cuenta" o "Sigues debiendo al banco".</summary>
        public string NetTitle { get; internal set; } = string.Empty;

        public string Net { get; internal set; } = string.Empty;

        public bool NetGood { get; internal set; }

        /// <summary>Lo que valía tu casa, para comparar con lo que se pagó.</summary>
        public string ValueTitle { get; internal set; } = string.Empty;

        public string Value { get; internal set; } = string.Empty;

        public string ValueNote { get; internal set; } = string.Empty;

        /// <summary>Cuándo la entregas (mientras no la entregas) o vacío.</summary>
        public string Handover { get; internal set; } = string.Empty;

        public string LastTitle { get; internal set; } = string.Empty;

        public string TypeId { get; internal set; } = string.Empty;

        public string FormId { get; internal set; } = string.Empty;

        public string Class { get; internal set; } = string.Empty;

        /// <summary>Si fue hace menos de un año (para mostrar su puerta en Dónde vives).</summary>
        public bool Recent { get; internal set; }
    }
}
