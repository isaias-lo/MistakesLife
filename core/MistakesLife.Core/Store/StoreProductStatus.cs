namespace MistakesLife.Core.Store
{
    /// <summary>Si algo de la repisa ya se puede vender. No se cobra por nada que todavía no exista completo.</summary>
    public enum StoreProductStatus
    {
        /// <summary>Está completo: se puede vender.</summary>
        Ready,

        /// <summary>Hay una parte hecha: solo se puede probar en el armado de prueba, sin cobrar.</summary>
        Partial,

        /// <summary>Todavía no existe en el juego: se ve en la repisa con lo que falta.</summary>
        NotBuilt,
    }
}
