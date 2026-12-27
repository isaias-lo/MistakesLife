using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Devices;

namespace MistakesLife.Core.Store
{
    /// <summary>
    /// Lo que hay en la Tienda del menú, el único lugar del juego que cobra plata real (ver
    /// docs/publicacion.md, sección 7). Nunca vende resultados de la vida: ni plata, ni salud, ni fama.
    /// Precios elegidos por Isaias el 11 y el 26-12-2026.
    /// </summary>
    public static class StoreCatalog
    {
        /// <summary>El paquete Creador de contenido.</summary>
        public const string Creator = MiTuboStudioRules.CreatorPack;

        /// <summary>Volver al pasado: el reloj de arena, con cargas en cada generación.</summary>
        public const string TimeMachine = "compra.volver_al_pasado";

        /// <summary>Segundo aliento: te reaniman una vez.</summary>
        public const string SecondWind = "compra.segundo_aliento";

        /// <summary>Quita los anuncios de pantalla completa.</summary>
        public const string NoAds = "compra.sin_anuncios";

        /// <summary>Chile y Argentina: ya vienen, gratis.</summary>
        public const string Countries = "incluido.paises";

        /// <summary>Lo de la repisa, de arriba abajo.</summary>
        public static readonly IReadOnlyList<StoreProduct> All = new[]
        {
            // No se vende hasta que MiTubo tenga directos, marcas y Fama, porque su ficha los promete (acuerdo del 26-12-2026).
            new StoreProduct(Creator, "ui.tienda.creador", StoreProductKind.Permanent, 3.99m, StoreProductStatus.Partial),
            new StoreProduct(TimeMachine, "ui.tienda.pasado", StoreProductKind.Permanent, 3.99m, StoreProductStatus.Ready),
            new StoreProduct(SecondWind, "ui.tienda.aliento", StoreProductKind.Consumable, 0.99m, StoreProductStatus.NotBuilt),
            new StoreProduct(NoAds, "ui.tienda.anuncios", StoreProductKind.Permanent, 2.99m, StoreProductStatus.NotBuilt),
            new StoreProduct(Countries, "ui.tienda.paises", StoreProductKind.Included, 0m, StoreProductStatus.Ready),
        };

        /// <summary>El producto con ese id, o null si no existe (por ejemplo, una compra de una versión más nueva).</summary>
        public static StoreProduct? Find(string id) => All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.Ordinal));
    }
}
