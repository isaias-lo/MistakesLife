using System.Collections.Generic;

namespace MistakesLife.Core.Presentation
{
    /// <summary>El mapa de la ciudad para buscar dónde vivir (D7a-3): sus comunas con su clase y el arriendo más barato.</summary>
    public sealed class CityMapView
    {
        public CityMapView(string title, IReadOnlyList<CommuneRowView> communes, string cityId)
        {
            CityId = cityId;
            Title = title;
            Communes = communes;
        }

        /// <summary>"Buscar dónde vivir · Santiago".</summary>
        public string Title { get; }

        /// <summary>Las comunas del mapa, de la más cara a la más barata.</summary>
        public IReadOnlyList<CommuneRowView> Communes { get; }

        /// <summary>"ciudad.santiago" (para la maqueta 3D de la ciudad). Vacío si la comuna no tiene ciudad.</summary>
        public string CityId { get; }
    }
}
