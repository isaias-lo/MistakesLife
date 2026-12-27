namespace MistakesLife.Core.Store
{
    /// <summary>Qué clase de compra es cada objeto de la repisa.</summary>
    public enum StoreProductKind
    {
        /// <summary>Se compra una vez y sirve para siempre, en todas tus vidas y para tus herederos.</summary>
        Permanent,

        /// <summary>Se gasta al usarlo y se puede volver a comprar.</summary>
        Consumable,

        /// <summary>Ya viene en el juego, gratis (Chile y Argentina).</summary>
        Included,
    }
}
