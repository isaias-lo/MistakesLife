using System.Linq;
using MistakesLife.Core.Content;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>P5: idiomas listos para crecer (informe, huecos, idioma estirado, elegir idioma).</summary>
    public class TranslationTests
    {
        private static ContentDatabase Texts(string es, string? en = null)
        {
            var content = new ContentDatabase();
            content.AddTextsJson("pack.prueba", "lang/es.json", "es", es);
            if (en != null)
            {
                content.AddTextsJson("pack.prueba", "lang/en.json", "en", en);
            }

            return content;
        }

        [Fact]
        public void Traduccion_QuePierdeUnHueco_SeDetectaAlCargar()
        {
            ContentDatabase content = RepoContentWith(@"{ ""ui.mes.1"": ""January {0}"" }");

            var ex = Assert.Throws<ContentLoadException>(() => content.Build());

            Assert.Contains(ex.Errors, e => e.Message.Contains("ui.mes.1") && e.Message.Contains("huecos"));
        }

        [Fact]
        public void Traduccion_DeUnTextoQueNoExisteEnEspanol_SeDetectaAlCargar()
        {
            ContentDatabase content = RepoContentWith(@"{ ""ui.no_existe.nunca"": ""Never"" }");

            var ex = Assert.Throws<ContentLoadException>(() => content.Build());

            Assert.Contains(ex.Errors, e => e.Message.Contains("ui.no_existe.nunca"));
        }

        [Fact]
        public void Traduccion_PuedeCambiarElOrdenDeLosHuecos()
        {
            ContentDatabase content = RepoContentWith(@"{ ""ui.mes.1"": ""January"" }");

            content.Build();

            Assert.Equal("January", content.Text("ui.mes.1", "en"));
            Assert.Equal(TextHoles.Of("{1} de {0} con {persona}"), TextHoles.Of("{persona}: {0}, {1}"));
        }

        [Fact]
        public void Informe_CuentaTextosYPalabrasQueFaltanPorCapa()
        {
            ContentDatabase content = Texts(
                @"{ ""ui.boton.seguir"": ""Seguir viviendo"", ""ui.boton.volver"": ""Volver"", ""evento.a"": ""Algo pasa hoy {0}."", ""pregunta.x"": ""¿Cuánto es dos más dos?"" }",
                @"{ ""ui.boton.seguir"": ""Keep living"" }");

            TranslationCoverage coverage = TranslationCoverage.Measure(content, "en");

            LayerCoverage screens = coverage.Layer(TextLayer.Screens);
            Assert.Equal(2, screens.Keys);
            Assert.Equal(1, screens.Translated);
            Assert.Equal(3, screens.Words);
            Assert.Equal(1, screens.MissingWords);
            Assert.Equal(3, coverage.Layer(TextLayer.Life).MissingWords);
            Assert.Equal(5, coverage.Layer(TextLayer.Questions).MissingWords);
            Assert.Equal(new[] { "evento.a", "pregunta.x", "ui.boton.volver" }, coverage.Missing);
            Assert.False(coverage.Ready);
        }

        [Fact]
        public void Idioma_SoloSeOfreceConCadaCapaCasiCompleta()
        {
            ContentDatabase half = Texts(@"{ ""ui.a"": ""Uno"", ""evento.b"": ""Dos"" }", @"{ ""ui.a"": ""One"" }");
            ContentDatabase full = Texts(@"{ ""ui.a"": ""Uno"", ""evento.b"": ""Dos"" }", @"{ ""ui.a"": ""One"", ""evento.b"": ""Two"" }");

            Assert.Equal(new[] { "es" }, LanguageChoice.Ready(half));
            Assert.Equal(new[] { "es", "en" }, LanguageChoice.Ready(full));
        }

        [Fact]
        public void Idioma_UsaElDelCelularSiEstaListo_YSiNoEspanol()
        {
            ContentDatabase content = Texts(@"{ ""ui.a"": ""Uno"" }", @"{ ""ui.a"": ""One"" }");

            Assert.Equal("en", LanguageChoice.Choose(content, null, "en_US"));
            Assert.Equal("es", LanguageChoice.Choose(content, null, "pt-BR"));
            Assert.Equal("es", LanguageChoice.Choose(content, "es", "en"));
            Assert.Equal("en", LanguageChoice.Choose(content, "fr", "en"));
            Assert.Equal("es", LanguageChoice.Choose(content, null, null));
        }

        [Fact]
        public void IdiomaEstirado_ConservaLosHuecos_YAlargaElTexto()
        {
            string stretched = StretchedLanguage.Stretch("Hola {persona}, tienes {0} años");

            Assert.StartsWith("[Hôlâ {persona}, tîênês {0} âñôs", stretched);
            Assert.EndsWith("]", stretched);
            Assert.True(stretched.Length >= "Hola {persona}, tienes {0} años".Length * 1.2);
            Assert.Equal(TextHoles.Of("Hola {persona}, tienes {0} años"), TextHoles.Of(stretched));
        }

        [Fact]
        public void IdiomaEstirado_SeUsaSoloSiSeEligeAMano()
        {
            ContentDatabase content = Texts(@"{ ""ui.a"": ""Uno"" }");
            StretchedLanguage.AddTo(content);

            Assert.Equal(new[] { "es" }, LanguageChoice.Ready(content));
            Assert.Equal("es", LanguageChoice.Choose(content, null, "qps"));
            Assert.Equal(StretchedLanguage.Code, LanguageChoice.Choose(content, StretchedLanguage.Code, null));
            Assert.Equal("[Ûnô~]", content.Text("ui.a", StretchedLanguage.Code));
        }

        [Fact]
        public void PaquetesReales_TodasLasTraduccionesConservanSusHuecos()
        {
            ContentDatabase content = RepoPacks.Content;

            foreach (string language in content.Languages.Where(l => l != ContentDatabase.BaseLanguage))
            {
                foreach (var entry in content.TextsOf(language))
                {
                    string original = content.Text(entry.Key, ContentDatabase.BaseLanguage);
                    if (ContentDatabase.GeneralLanguage(language) == language)
                    {
                        Assert.Equal(TextHoles.Of(original), TextHoles.Of(entry.Value));
                    }
                    else
                    {
                        Assert.Empty(TextHoles.Of(entry.Value).Except(TextHoles.Of(original)));
                    }
                }
            }
        }

        /// <summary>Los paquetes reales más un archivo en inglés de prueba (sin cerrar con Build).</summary>
        private static ContentDatabase RepoContentWith(string englishJson)
        {
            var content = new ContentDatabase();
            foreach (var entry in RepoPacks.Content.TextsOf("es"))
            {
                content.AddTexts("es", new[] { entry });
            }

            content.AddTextsJson("pack.prueba", "lang/en.json", "en", englishJson);
            return content;
        }
    }
}
