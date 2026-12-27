namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Una salida de Tu gente (D16c): un lugar del barrio con su foto 3D, lo que se hace ahí y lo que cuesta.
    /// Al tocarla se elige con quién (<see cref="LifePresenter.Companions"/>).
    /// </summary>
    public sealed class OutingOfferView
    {
        public OutingOfferView(string placeId, string activityId, string place, string title, string price, int freeTimeCost, bool canAfford, string icon, YearPhotoView photo)
        {
            PlaceId = placeId;
            ActivityId = activityId;
            Place = place;
            Title = title;
            Price = price;
            FreeTimeCost = freeTimeCost;
            CanAfford = canAfford;
            Icon = icon;
            Photo = photo;
        }

        /// <summary>El lugar ("lugar.barrio.mall").</summary>
        public string PlaceId { get; }

        /// <summary>Lo que se hace ahí (el id de la acción).</summary>
        public string ActivityId { get; }

        /// <summary>"Mall y cine".</summary>
        public string Place { get; }

        /// <summary>"Ver una película".</summary>
        public string Title { get; }

        /// <summary>"$6.000", "Gratis" o "Lo paga tu casa".</summary>
        public string Price { get; }

        /// <summary>Cuántos tiempos libres gasta.</summary>
        public int FreeTimeCost { get; }

        /// <summary>Si te alcanza el tiempo libre y la plata.</summary>
        public bool CanAfford { get; }

        /// <summary>Su dibujo (ver <see cref="Content.ActionDefinition.Icons"/>).</summary>
        public string Icon { get; }

        /// <summary>El lugar en 3D, contigo.</summary>
        public YearPhotoView Photo { get; }
    }
}
