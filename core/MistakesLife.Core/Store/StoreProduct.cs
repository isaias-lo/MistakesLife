using System;

namespace MistakesLife.Core.Store
{
    /// <summary>Un objeto de la repisa de la Tienda del menú.</summary>
    public sealed class StoreProduct
    {
        internal StoreProduct(string id, string textKey, StoreProductKind kind, decimal dollars, StoreProductStatus status)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            TextKey = textKey ?? throw new ArgumentNullException(nameof(textKey));
            Kind = kind;
            Dollars = dollars;
            Status = status;
        }

        /// <summary>El id, el mismo que tendrá el producto en Google Play. Un id publicado no cambia nunca.</summary>
        public string Id { get; }

        /// <summary>El comienzo de sus textos (<c>ui.tienda.creador</c> + <c>.nombre</c>, <c>.titulo</c>, <c>.que_es</c>...).</summary>
        public string TextKey { get; }

        public StoreProductKind Kind { get; }

        /// <summary>El precio de referencia en dólares. Google cobra el suyo, en la moneda del jugador.</summary>
        public decimal Dollars { get; }

        public StoreProductStatus Status { get; }
    }
}
