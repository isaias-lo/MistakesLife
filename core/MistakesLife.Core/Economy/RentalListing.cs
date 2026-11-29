using System;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Un aviso de arriendo de este mes (D7a): una de las viviendas de una comuna, con su precio
    /// (cerca del típico de la comuna), sus gastos comunes y si lo publica una corredora o el dueño.
    /// Los avisos no se guardan: salen siempre iguales de la semilla de la partida y del mes
    /// (ver <see cref="ListingRules.Listings"/>).
    /// </summary>
    public sealed class RentalListing
    {
        public RentalListing(string id, string communeId, string typeId, decimal baseRent, decimal baseCommonFees, bool byAgency, int floor)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            CommuneId = communeId ?? throw new ArgumentNullException(nameof(communeId));
            TypeId = typeId ?? throw new ArgumentNullException(nameof(typeId));
            BaseRent = baseRent;
            BaseCommonFees = baseCommonFees;
            ByAgency = byAgency;
            Floor = floor;
        }

        /// <summary>Por ejemplo "aviso.maipu.depto_dos_dormitorios.24321.0".</summary>
        public string Id { get; }

        public string CommuneId { get; }

        /// <summary>La vivienda del aviso, por ejemplo "vivienda.depto_dos_dormitorios".</summary>
        public string TypeId { get; }

        /// <summary>Arriendo al mes en dinero de los paquetes.</summary>
        public decimal BaseRent { get; }

        /// <summary>Gastos comunes al mes en dinero de los paquetes (0 si no tiene).</summary>
        public decimal BaseCommonFees { get; }

        /// <summary>Si lo publica una corredora (pide más papeles y cobra comisión); si no, el dueño directo.</summary>
        public bool ByAgency { get; }

        /// <summary>En qué piso está, en los departamentos (0 en una casa o una pieza).</summary>
        public int Floor { get; }
    }
}
