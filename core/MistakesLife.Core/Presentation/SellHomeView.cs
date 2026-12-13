using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Venderla (D7b-3c), dentro de Mi Techo o Mudate. <see cref="Stage"/> dice qué se ve: "no_puede",
    /// "publicar" (eliges precio y corredor), "esperando" (tu aviso, las visitas del mes), "ofertas" (cartas de
    /// compradores), "sin_publicar" (alguien te ofrece sin que la vendas, idea 9) o "venta" (el seguimiento
    /// paso a paso hasta que te pagan).
    /// </summary>
    public sealed class SellHomeView
    {
        public string Stage { get; set; } = "publicar";

        /// <summary>La app de casas del país ("mitecho", "mudate"): sus colores y su logo.</summary>
        public string Brand { get; set; } = "mitecho";

        /// <summary>El letrero 3D frente a la casa ("letrero.mitecho"), o vacío.</summary>
        public string SignModel { get; set; } = string.Empty;

        /// <summary>"SE VENDE".</summary>
        public string Sign { get; set; } = string.Empty;

        public string Note { get; set; } = string.Empty;

        public string SeenAs { get; set; } = string.Empty;

        /// <summary>El precio del aviso en grande y chico.</summary>
        public string Price { get; set; } = string.Empty;

        public string PriceSmall { get; set; } = string.Empty;

        /// <summary>"Casa pareada · Maipú · 3 dormitorios".</summary>
        public string ListingLine { get; set; } = string.Empty;

        /// <summary>"Bajó de precio · antes …" (idea 4), o vacío.</summary>
        public string Lowered { get; set; } = string.Empty;

        public IReadOnlyList<SellPriceView> Prices { get; set; } = new List<SellPriceView>();

        /// <summary>La posición del precio de tasación (el que se elige al abrir).</summary>
        public int MarketIndex { get; set; } = 1;

        public string PriceTitle { get; set; } = string.Empty;

        public string BrokerTitle { get; set; } = string.Empty;

        public string WithBroker { get; set; } = string.Empty;

        public string WithoutBroker { get; set; } = string.Empty;

        public string BrokerNote { get; set; } = string.Empty;

        public string ListLabel { get; set; } = string.Empty;

        public string UnlistLabel { get; set; } = string.Empty;

        /// <summary>Lo que se ve del precio si lo publicas con corredor y sin él (para el papel "te queda").</summary>
        public IReadOnlyList<SellPriceView> PricesWithoutBroker { get; set; } = new List<SellPriceView>();

        /// <summary>"5 personas pidieron visitarla este mes" (idea 1), o vacío.</summary>
        public string Visits { get; set; } = string.Empty;

        public string VisitsNote { get; set; } = string.Empty;

        /// <summary>Casas como la tuya que se vendieron cerca (idea 2).</summary>
        public string NearbyTitle { get; set; } = string.Empty;

        public IReadOnlyList<SellLineView> Nearby { get; set; } = new List<SellLineView>();

        /// <summary>Lo que valió tu casa cada año (idea 3): alturas de la línea y sus extremos.</summary>
        public string HistoryTitle { get; set; } = string.Empty;

        public IReadOnlyList<double> History { get; set; } = new List<double>();

        public string HistoryFirst { get; set; } = string.Empty;

        public string HistoryLast { get; set; } = string.Empty;

        public string HistoryNote { get; set; } = string.Empty;

        /// <summary>Si la app sugiere bajar el precio (idea 4) y el botón.</summary>
        public bool SuggestLower { get; set; }

        public string LowerNote { get; set; } = string.Empty;

        public string LowerLabel { get; set; } = string.Empty;

        public IReadOnlyList<BuyerOfferView> Offers { get; set; } = new List<BuyerOfferView>();

        public string PassLabel { get; set; } = string.Empty;

        /// <summary>El comprador con trato (id de personaje, 0 sin trato), su nombre corto y el precio acordado.</summary>
        public int BuyerId { get; set; }

        public string BuyerLine { get; set; } = string.Empty;

        public string Agreed { get; set; } = string.Empty;

        public string TrackTitle { get; set; } = string.Empty;

        public IReadOnlyList<RentStepView> Steps { get; set; } = new List<RentStepView>();

        /// <summary>"Si vives ahí, en noviembre te mudas: busca dónde vivir antes", o vacío.</summary>
        public string MoveNote { get; set; } = string.Empty;

        /// <summary>El último mensaje del comprador (Mensajito), o vacío.</summary>
        public string BuyerMessage { get; set; } = string.Empty;

        public string BuyerMessageWhen { get; set; } = string.Empty;

        public string BackOutLabel { get; set; } = string.Empty;

        public string BackOutNote { get; set; } = string.Empty;

        /// <summary>La nota de la unidad del país (qué es la UF), o vacío.</summary>
        public string UnitNote { get; set; } = string.Empty;
    }
}
