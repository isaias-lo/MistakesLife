using System.Collections.Generic;
using MistakesLife.Core.Time;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// La venta de tu casa propia (D7b-3c): el aviso que publicaste, las ofertas que llegaron y, cuando
    /// aceptas una, en qué paso va la venta. Ver <see cref="HomeSaleRules"/>.
    /// </summary>
    public sealed class HomeSale
    {
        /// <summary>Lo que pides, en la unidad del país (UF, dólares).</summary>
        public decimal AskedUnits { get; set; }

        /// <summary>Qué precio elegiste (posición en "precios": 0 el más barato).</summary>
        public int PriceStep { get; set; }

        /// <summary>Si la publica un corredor (cobra comisión y llegan antes las ofertas).</summary>
        public bool ByBroker { get; set; }

        /// <summary>Semana en que publicaste (o bajaste el precio), o null si no hay aviso esperando ofertas.</summary>
        public int? ListedWeek { get; set; }

        /// <summary>Semana en que llegaron las últimas ofertas (para sugerir bajar el precio, idea 4), o null.</summary>
        public int? OffersWeek { get; set; }

        /// <summary>Si bajaste el precio (el aviso dice "bajó de precio", idea 4).</summary>
        public bool Lowered { get; set; }

        /// <summary>Lo que pedías antes de bajarlo, en la unidad del país (0 si nunca lo bajaste).</summary>
        public decimal FirstAskedUnits { get; set; }

        /// <summary>Si es una oferta que te llegó sin publicar (idea 9).</summary>
        public bool Unsolicited { get; set; }

        /// <summary>Los compradores que te ofrecieron y todavía puedes aceptar (ids de personaje).</summary>
        public List<int> OfferIds { get; } = new List<int>();

        /// <summary>El comprador con quien cerraste trato (id de personaje), o null.</summary>
        public int? BuyerId { get; set; }

        /// <summary>El precio acordado, en la unidad del país.</summary>
        public decimal AgreedUnits { get; set; }

        /// <summary>Desde qué semana tienes trato, o null.</summary>
        public GameDate? AgreedOn { get; set; }

        /// <summary>En qué paso de la venta va (posición en "pasos"; vale -1 sin trato).</summary>
        public int Step { get; set; } = -1;

        /// <summary>La semana en que termina el paso en que va, o null sin trato.</summary>
        public GameDate? StepEndsOn { get; set; }

        /// <summary>Si la venta se cae al terminar el paso que puede caerse (se decide al aceptar, de la semilla).</summary>
        public bool WillFall { get; set; }

        /// <summary>La seña que te dejaron (Argentina), en pesos de ese día: se descuenta del precio al final.</summary>
        public decimal DepositReceived { get; set; }

        /// <summary>Cuántas veces se te cayó una venta de esta casa.</summary>
        public int Falls { get; set; }

        /// <summary>Si hay trato (aceptaste una oferta).</summary>
        public bool HasBuyer => BuyerId != null;
    }
}
