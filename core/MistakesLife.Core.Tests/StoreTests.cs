using System;
using System.Linq;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Store;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>La Tienda del menú: el cuaderno de compras y lo que abre en cada vida.</summary>
    public class StoreTests
    {
        private static PurchaseBook Bought(string productId)
        {
            var book = new PurchaseBook();
            Assert.True(book.Register("orden-1", productId, "$3.990", PurchaseState.Paid));
            return book;
        }

        [Fact]
        public void Precios_SonLosElegidosPorIsaias()
        {
            Assert.Equal(3.99m, StoreCatalog.Find(StoreCatalog.Creator)!.Dollars);
            Assert.Equal(3.99m, StoreCatalog.Find(StoreCatalog.TimeMachine)!.Dollars);
            Assert.Equal(2.99m, StoreCatalog.Find(StoreCatalog.NoAds)!.Dollars);
            Assert.Equal(0.99m, StoreCatalog.Find(StoreCatalog.SecondWind)!.Dollars);
            Assert.Equal(StoreProductKind.Included, StoreCatalog.Find(StoreCatalog.Countries)!.Kind);
        }

        [Fact]
        public void PagoEnEspera_NoAbreNada_HastaQueGoogleLoConfirma()
        {
            var book = new PurchaseBook();
            Assert.False(book.Register("orden-1", StoreCatalog.Creator, "$3.990", PurchaseState.Pending));
            Assert.True(book.IsPending(StoreCatalog.Creator));
            var session = new LifeSession(RepoPacks.Content, 5);
            book.ApplyTo(session);
            Assert.False(session.OwnsCreatorPack);

            Assert.True(book.Register("orden-1", StoreCatalog.Creator, "$3.990", PurchaseState.Paid));
            book.ApplyTo(session);
            Assert.True(session.OwnsCreatorPack);
            Assert.False(book.IsPending(StoreCatalog.Creator));
            Assert.Single(book.Purchases);
        }

        [Fact]
        public void AvisoRepetidoDeGoogle_NoCuentaDosVeces()
        {
            PurchaseBook book = Bought(StoreCatalog.SecondWind);
            Assert.False(book.Register("orden-1", StoreCatalog.SecondWind, "$990", PurchaseState.Paid));
            Assert.False(book.Register("orden-1", StoreCatalog.SecondWind, "$990", PurchaseState.Pending));
            Assert.Equal(1, book.Unused(StoreCatalog.SecondWind));
            Assert.True(book.Register("orden-2", StoreCatalog.SecondWind, "$990", PurchaseState.Paid));
            Assert.Equal(2, book.Unused(StoreCatalog.SecondWind));
        }

        [Fact]
        public void SegundoAliento_SeGastaAlUsarlo_YNoQuedaComoTuyo()
        {
            PurchaseBook book = Bought(StoreCatalog.SecondWind);
            Assert.False(book.Owns(StoreCatalog.SecondWind));
            Assert.True(book.Use(StoreCatalog.SecondWind));
            Assert.False(book.Use(StoreCatalog.SecondWind));
            Assert.False(book.Use(StoreCatalog.Creator));
        }

        [Fact]
        public void LoQueNoSeVende_NoSePuedeAnotar()
        {
            var book = new PurchaseBook();
            Assert.Throws<ArgumentException>(() => book.Register("o", StoreCatalog.Countries, "$0", PurchaseState.Paid));
            Assert.Throws<ArgumentException>(() => book.Register("o", "compra.no_existe", "$0", PurchaseState.Paid));
            Assert.True(book.Owns(StoreCatalog.Countries));
        }

        [Fact]
        public void Devolucion_CierraLoQueAbrioLaCompra()
        {
            PurchaseBook book = Bought(StoreCatalog.Creator);
            var session = new LifeSession(RepoPacks.Content, 5);
            book.ApplyTo(session);
            Assert.True(book.Remove("orden-1"));
            book.ApplyTo(session);
            Assert.False(session.OwnsCreatorPack);
        }

        [Fact]
        public void ComprasDePrueba_NoValenEnElJuegoPublicado()
        {
            var book = new PurchaseBook();
            book.Register("prueba-1", StoreCatalog.Creator, "US$3,99", PurchaseState.Paid);
            book.Register("GPA.1", StoreCatalog.TimeMachine, "$3.990", PurchaseState.Paid);
            book.RemoveStartingWith("prueba-");
            Assert.False(book.Owns(StoreCatalog.Creator));
            Assert.True(book.Owns(StoreCatalog.TimeMachine));
        }

        [Fact]
        public void Cuaderno_SeGuardaYSeLeeIgual_InclusoConComprasDeOtraVersion()
        {
            PurchaseBook book = Bought(StoreCatalog.Creator);
            book.Register("orden-2", StoreCatalog.SecondWind, "$990", PurchaseState.Paid);
            book.Use(StoreCatalog.SecondWind);
            book.Register("orden-3", StoreCatalog.NoAds, "$2.990", PurchaseState.Pending);
            string text = book.ToText();
            PurchaseBook read = PurchaseBook.FromText(text);
            Assert.Equal(text, read.ToText());
            Assert.True(read.Owns(StoreCatalog.Creator));
            Assert.Equal(0, read.Unused(StoreCatalog.SecondWind));
            Assert.True(read.IsPending(StoreCatalog.NoAds));

            string newer = text.Replace(StoreCatalog.NoAds, "paquete.musico");
            Assert.Equal(newer, PurchaseBook.FromText(newer).ToText());
        }

        [Fact]
        public void VolverAlPasado_DaTresCargasPorGeneracion_YNoSeRegalanOtraVezAlCargar()
        {
            PurchaseBook book = Bought(StoreCatalog.TimeMachine);
            var session = new LifeSession(RepoPacks.Content, 5);
            book.ApplyTo(session);
            Assert.Equal(TimeMachine.PurchasedChargesPerGeneration, session.TimeMachine.Charges);

            session.TimeMachine.SetCharges(1); // gastó dos
            LifeSession loaded = LifeSession.LoadFromBytes(RepoPacks.Content, session.SaveToBytes());
            book.ApplyTo(loaded);
            Assert.Equal(1, loaded.TimeMachine.Charges);

            loaded.TimeMachine.StartNewGeneration();
            book.ApplyTo(loaded);
            Assert.Equal(TimeMachine.PurchasedChargesPerGeneration, loaded.TimeMachine.Charges);
        }

        [Fact]
        public void SinComprarVolverAlPasado_NoLlegaNingunaCarga()
        {
            var session = new LifeSession(RepoPacks.Content, 5);
            new PurchaseBook().ApplyTo(session);
            Assert.Equal(TimeMachine.StartingCharges, session.TimeMachine.Charges);
        }

        [Fact]
        public void EnLaVidaDeAlguien_DiceLoQueLeFaltaParaAbrirSuCanal()
        {
            var session = new LifeSession(RepoPacks.Content, 5);
            var life = new LifePresenter(session);
            StoreFitView baby = life.StoreFit(StoreCatalog.Creator)!;
            Assert.False(baby.Today);
            Assert.Contains(session.World.Player.FirstName, baby.Title);
            Assert.Contains(MiTuboRules.AccountAge.ToString(System.Globalization.CultureInfo.InvariantCulture), baby.Line);
            Assert.Null(life.StoreFit(StoreCatalog.NoAds));
            Assert.NotNull(life.StoreFit(StoreCatalog.TimeMachine));
        }

        [Fact]
        public void TodoLoDeLaRepisa_TieneSusTextos()
        {
            var life = new LifePresenter(new LifeSession(RepoPacks.Content, 5));
            foreach (StoreProduct product in StoreCatalog.All)
            {
                var keys = new[] { ".nombre", ".titulo", ".que_es", ".caja1", ".caja1.linea", ".caja2", ".caja2.linea" }.ToList();
                if (product.Status != StoreProductStatus.Ready)
                {
                    keys.Add(".falta");
                }

                if (product.Kind != StoreProductKind.Included)
                {
                    keys.Add(".abre");
                }

                Assert.All(keys, k => Assert.NotEqual(product.TextKey + k, life.Text(product.TextKey + k)));
            }
        }
    }
}
