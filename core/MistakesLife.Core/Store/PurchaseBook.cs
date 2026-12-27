using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Game;
using Newtonsoft.Json.Linq;

namespace MistakesLife.Core.Store
{
    /// <summary>
    /// El cuaderno de compras de la persona que juega. No es de una vida: sirve para todas, así que se guarda
    /// aparte de la partida. Funciona sin internet (idea 17): lo que ya se pagó sigue abierto aunque Google no
    /// conteste. Una compra en espera no abre nada, y el mismo aviso repetido no cuenta dos veces.
    /// </summary>
    public sealed class PurchaseBook
    {
        private readonly List<Purchase> _purchases = new List<Purchase>();

        /// <summary>Todas las compras, de la más antigua a la más nueva.</summary>
        public IReadOnlyList<Purchase> Purchases => _purchases;

        /// <summary>
        /// Anota una compra que avisó Google. Si ya estaba, solo puede pasar de en espera a pagada.
        /// Devuelve true si con este aviso quedó pagada (y hay que mostrar su boleta).
        /// </summary>
        public bool Register(string order, string productId, string price, PurchaseState state)
        {
            StoreProduct? product = StoreCatalog.Find(productId);
            if (product == null || product.Kind == StoreProductKind.Included)
            {
                throw new ArgumentException($"'{productId}' no se vende en la Tienda.", nameof(productId));
            }

            Purchase? known = _purchases.FirstOrDefault(p => p.Order == order);
            if (known == null)
            {
                _purchases.Add(new Purchase(order, productId, price, state));
                return state == PurchaseState.Paid;
            }

            if (known.State == PurchaseState.Paid || state == PurchaseState.Pending)
            {
                return false;
            }

            known.State = PurchaseState.Paid;
            return true;
        }

        /// <summary>Saca una compra que Google devolvió o que nunca se pagó. Devuelve si estaba.</summary>
        public bool Remove(string order) => _purchases.RemoveAll(p => p.Order == order) > 0;

        /// <summary>Saca las compras cuyo número empieza así: el juego publicado no reconoce las que se hicieron de prueba.</summary>
        public void RemoveStartingWith(string prefix) => _purchases.RemoveAll(p => p.Order.StartsWith(prefix, StringComparison.Ordinal));

        /// <summary>Si es tuyo: ya viene en el juego, o está pagado y no se gasta.</summary>
        public bool Owns(string productId)
        {
            StoreProduct? product = StoreCatalog.Find(productId);
            return product != null && (product.Kind == StoreProductKind.Included
                || (product.Kind == StoreProductKind.Permanent && _purchases.Any(p => p.ProductId == productId && p.State == PurchaseState.Paid)));
        }

        /// <summary>Si Google todavía espera el pago de algo que no tienes.</summary>
        public bool IsPending(string productId) =>
            !Owns(productId) && _purchases.Any(p => p.ProductId == productId && p.State == PurchaseState.Pending);

        /// <summary>Cuántos quedan sin gastar de algo que se compra por uso.</summary>
        public int Unused(string productId) =>
            StoreCatalog.Find(productId)?.Kind == StoreProductKind.Consumable
                ? _purchases.Count(p => p.ProductId == productId && p.State == PurchaseState.Paid && !p.Used)
                : 0;

        /// <summary>Gasta uno de los que quedan. Devuelve false si no hay.</summary>
        public bool Use(string productId)
        {
            if (Unused(productId) == 0)
            {
                return false;
            }

            _purchases.First(p => p.ProductId == productId && p.State == PurchaseState.Paid && !p.Used).Used = true;
            return true;
        }

        /// <summary>
        /// Abre en la vida lo que compró la persona: se llama al cargarla, al crearla y después de cada compra.
        /// Volver a llamarla no regala nada de nuevo.
        /// </summary>
        public void ApplyTo(LifeSession session)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            session.SetOwnedPacks(StoreCatalog.All.Where(p => p.Kind == StoreProductKind.Permanent && Owns(p.Id)).Select(p => p.Id));
        }

        /// <summary>El cuaderno escrito, para guardarlo en el celular.</summary>
        public string ToText() => new JObject
        {
            ["version"] = 1,
            ["compras"] = new JArray(_purchases.Select(p => new JObject
            {
                ["orden"] = p.Order,
                ["producto"] = p.ProductId,
                ["precio"] = p.Price,
                ["pagada"] = p.State == PurchaseState.Paid,
                ["usada"] = p.Used,
            })),
        }.ToString(Newtonsoft.Json.Formatting.None);

        /// <summary>Lee un cuaderno guardado. Las compras de productos que esta versión no conoce se conservan.</summary>
        public static PurchaseBook FromText(string text)
        {
            var book = new PurchaseBook();
            foreach (JToken line in JObject.Parse(text)["compras"] as JArray ?? new JArray())
            {
                book._purchases.Add(new Purchase((string)line["orden"]!, (string)line["producto"]!, (string?)line["precio"] ?? string.Empty,
                    (bool?)line["pagada"] == true ? PurchaseState.Paid : PurchaseState.Pending)
                {
                    Used = (bool?)line["usada"] == true,
                });
            }

            return book;
        }
    }
}
