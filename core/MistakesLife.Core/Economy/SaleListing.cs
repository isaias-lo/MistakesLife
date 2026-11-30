using System;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Un aviso de venta de este mes en la app de casas del celular (D7b): una de las viviendas de
    /// una comuna, con su precio en la unidad del país (UF en Chile), cerca del típico de la comuna.
    /// Los avisos no se guardan: salen siempre iguales de la semilla de la partida y del mes (ver
    /// <see cref="PurchaseRules.Listings"/>).
    /// </summary>
    public sealed class SaleListing
    {
        public SaleListing(string id, string communeId, string typeId, decimal unitPrice, decimal baseCommonFees, int floor)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            CommuneId = communeId ?? throw new ArgumentNullException(nameof(communeId));
            TypeId = typeId ?? throw new ArgumentNullException(nameof(typeId));
            UnitPrice = unitPrice;
            BaseCommonFees = baseCommonFees;
            Floor = floor;
        }

        /// <summary>Por ejemplo "venta.maipu.depto_dos_dormitorios.24321.0".</summary>
        public string Id { get; }

        public string CommuneId { get; }

        /// <summary>La vivienda del aviso, por ejemplo "vivienda.depto_dos_dormitorios".</summary>
        public string TypeId { get; }

        /// <summary>El precio en la unidad del país (UF 2.800). No cambia con la inflación: la unidad sí.</summary>
        public decimal UnitPrice { get; }

        /// <summary>Gastos comunes al mes en dinero de los paquetes (0 si no tiene).</summary>
        public decimal BaseCommonFees { get; }

        /// <summary>En qué piso está, en los departamentos (0 en una casa).</summary>
        public int Floor { get; }
    }
}
