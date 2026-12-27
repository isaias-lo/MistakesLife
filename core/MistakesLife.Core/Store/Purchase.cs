using System;

namespace MistakesLife.Core.Store
{
    /// <summary>Una compra hecha, con lo que se muestra en su boleta.</summary>
    public sealed class Purchase
    {
        public Purchase(string order, string productId, string price, PurchaseState state)
        {
            Order = order ?? throw new ArgumentNullException(nameof(order));
            ProductId = productId ?? throw new ArgumentNullException(nameof(productId));
            Price = price ?? throw new ArgumentNullException(nameof(price));
            State = state;
        }

        /// <summary>El número de la compra que da Google: con él se sabe si un aviso repetido es la misma compra.</summary>
        public string Order { get; }

        public string ProductId { get; }

        /// <summary>Lo que se pagó, como lo escribió Google en la moneda del jugador.</summary>
        public string Price { get; }

        public PurchaseState State { get; internal set; }

        /// <summary>Si ya se gastó (solo lo que se compra por uso).</summary>
        public bool Used { get; internal set; }
    }
}
