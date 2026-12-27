#nullable enable

using System;
using System.IO;
using MistakesLife.Core.Store;
using UnityEngine;

namespace MistakesLife.Unity
{
    /// <summary>
    /// Dónde queda el cuaderno de compras en el celular: un archivo aparte de la partida, porque lo comprado
    /// sirve para todas las vidas. Las reglas están en el núcleo (<see cref="PurchaseBook"/>); aquí solo se
    /// escribe, se lee y se dice si la Tienda puede vender.
    /// El cobro de verdad (Google Play) llega en P8. Mientras tanto hay dos casos: el APK de prueba y el
    /// editor venden de mentira, sin cobrar; el armado para Google Play tiene la Tienda cerrada.
    /// </summary>
    public static class PurchaseStore
    {
        /// <summary>Cómo empieza el número de una compra de prueba: el juego publicado las ignora.</summary>
        private const string TestOrder = "prueba-";

        private const string FileName = "compras.json";

        private static PurchaseBook? _book;

        /// <summary>Si se puede comprar de mentira, para probar.</summary>
        public static bool IsTest =>
#if UNITY_EDITOR || TIENDA_DE_PRUEBA
            true;
#else
            false;
#endif

        /// <summary>Las compras de la persona que juega.</summary>
        public static PurchaseBook Book => _book ??= Read();

        /// <summary>Un número nuevo para una compra de prueba.</summary>
        public static string NewTestOrder() => TestOrder + DateTime.UtcNow.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);

        /// <summary>Si algo se puede comprar ahora: está completo, o tiene una parte hecha y es el armado de prueba.</summary>
        public static bool CanBuy(StoreProduct product) =>
            IsTest && product.Kind != StoreProductKind.Included && product.Status != StoreProductStatus.NotBuilt;

        /// <summary>El precio para mostrar: el de referencia en dólares hasta que Google dé el suyo (P8).</summary>
        public static string PriceOf(StoreProduct product) =>
            "US$" + product.Dollars.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        /// <summary>Usa un cuaderno armado para las capturas, sin tocar el archivo.</summary>
        public static void UseForCapture(PurchaseBook? book) => _book = book ?? new PurchaseBook();

        /// <summary>Guarda el cuaderno: primero un archivo temporal y después lo cambia por el bueno.</summary>
        public static void Save()
        {
            try
            {
                string path = FilePath;
                File.WriteAllText(path + ".tmp", Book.ToText());
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                File.Move(path + ".tmp", path);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
            }
        }

        private static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        private static PurchaseBook Read()
        {
            try
            {
                // Si se cortó justo al cambiar un archivo por otro, lo último está en el temporal.
                string path = File.Exists(FilePath) ? FilePath : FilePath + ".tmp";
                if (!File.Exists(path))
                {
                    return new PurchaseBook();
                }

                PurchaseBook book = PurchaseBook.FromText(File.ReadAllText(path));
                if (!IsTest)
                {
                    book.RemoveStartingWith(TestOrder);
                }

                return book;
            }
            catch (Exception ex)
            {
                // Un archivo dañado no puede impedir jugar: las compras de verdad vuelven desde Google.
                Debug.LogException(ex);
                return new PurchaseBook();
            }
        }
    }
}
