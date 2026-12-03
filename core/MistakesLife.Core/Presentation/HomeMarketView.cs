using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La app de casas del celular (D7b-1a): "Mi Techo" en Chile. Las comunas para elegir, los
    /// avisos de venta de la comuna elegida y la nota de cómo se calcula lo que pagarías al mes.
    /// </summary>
    public sealed class HomeMarketView
    {
        public HomeMarketView(string appId, string name, IReadOnlyList<HomeMarketCommuneView> communes, string communeId, string communeName,
            IReadOnlyList<HomeSaleRowView> listings, string note, string savingsLabel)
        {
            AppId = appId;
            Name = name;
            Communes = communes;
            CommuneId = communeId;
            CommuneName = communeName;
            Listings = listings;
            Note = note;
            SavingsLabel = savingsLabel;
        }

        /// <summary>"app.mi_techo".</summary>
        public string AppId { get; }

        /// <summary>"Mi Techo".</summary>
        public string Name { get; }

        /// <summary>La marca de la app en el país, para sus colores ("mitecho" o "mudate").</summary>
        public string Brand { get; set; } = "mitecho";

        /// <summary>Las comunas donde hay casas a la venta, para filtrar.</summary>
        public IReadOnlyList<HomeMarketCommuneView> Communes { get; }

        /// <summary>La comuna que se está mirando.</summary>
        public string CommuneId { get; }

        public string CommuneName { get; }

        /// <summary>Los avisos de venta de este mes en esa comuna, del más barato al más caro.</summary>
        public IReadOnlyList<HomeSaleRowView> Listings { get; }

        /// <summary>"Al mes con 20 % de pie, a 25 años y 4,1 % al año."</summary>
        public string Note { get; }

        /// <summary>"Tienes para el pie: $12.400.000 (UF 300)".</summary>
        public string SavingsLabel { get; }

        /// <summary>La casa que está viendo para comprar (D7b-1b), arriba de los avisos. Null si no está viendo ninguna.</summary>
        public HomeVisitView? Visit { get; set; }
    }
}
