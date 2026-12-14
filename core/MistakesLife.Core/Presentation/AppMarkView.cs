namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// El sello de una app en Tu vida (idea 14 de los logos, aprobada por Isaias el 07-12-2026): en qué
    /// app pasó algo y su marca, para que Unity dibuje su logo. Ejemplo: "app.banco" con la marca
    /// "banco.chile.tapp" (tu banco), o "app.flechazo" sin marca.
    /// </summary>
    public sealed class AppMarkView
    {
        public AppMarkView(string appId, string brand)
        {
            AppId = appId;
            Brand = brand;
        }

        /// <summary>La app ("app.mercado").</summary>
        public string AppId { get; }

        /// <summary>Su marca, como <see cref="AppView.Brand"/>; vacía si la app es igual en todos los países.</summary>
        public string Brand { get; }
    }
}
