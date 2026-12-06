using System.Linq;
using MistakesLife.Core.Content;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// El tono de un día clave (D15-2b): "grave" se cuenta como expediente y "buena" con la franja
    /// verde. Solo cambia cómo se ve el momento, no lo que pasa.
    /// </summary>
    public class EventToneTests
    {
        private static ContentLoadException Fails(string events)
        {
            var content = new ContentDatabase();
            content.AddEventsJson("pack.prueba", "events/prueba.json", events);
            return Assert.Throws<ContentLoadException>(() => content.Build());
        }

        [Fact]
        public void TonoDesconocido_EsUnErrorDelPaquete()
        {
            ContentLoadException ex = Fails(@"[ { ""id"": ""evento.x"", ""dia_clave"": true, ""tono"": ""triste"" } ]");

            Assert.Contains(ex.Errors, e => e.Source.Contains("evento.x") && e.Message.Contains("tono"));
        }

        [Fact]
        public void TonoEnUnMomentoDeRutina_EsUnErrorDelPaquete()
        {
            ContentLoadException ex = Fails(@"[ { ""id"": ""evento.x"", ""tono"": ""grave"" } ]");

            Assert.Contains(ex.Errors, e => e.Source.Contains("evento.x") && e.Message.Contains("dia_clave"));
        }

        [Fact]
        public void HoraMalEscrita_EsUnErrorDelPaquete()
        {
            ContentLoadException ex = Fails(@"[ { ""id"": ""evento.x"", ""dia_clave"": true, ""hora"": ""3 am"" } ]");

            Assert.Contains(ex.Errors, e => e.Source.Contains("evento.x") && e.Message.Contains("hora"));
        }

        [Fact]
        public void HoraEnUnMomentoDeRutina_EsUnErrorDelPaquete()
        {
            ContentLoadException ex = Fails(@"[ { ""id"": ""evento.x"", ""hora"": ""03:00"" } ]");

            Assert.Contains(ex.Errors, e => e.Source.Contains("evento.x") && e.Message.Contains("dia_clave"));
        }

        [Fact]
        public void ElTerremoto_EsALasTres_YTratarseElCancer_EsUrgente()
        {
            ContentDatabase content = RepoPacks.Content;

            Assert.Equal("03:00", content.GetEvent("evento.terremoto").Hour);
            EventDefinition cancer = content.GetEvent("evento.diagnostico_cancer");
            Assert.True(cancer.Options.Single(o => o.TextKey == "opcion.cancer.tratamiento").Urgent);
            Assert.False(cancer.Options.Single(o => o.TextKey == "opcion.cancer.sin_tratamiento").Urgent);
        }

        [Fact]
        public void PerderLaPega_EsGrave_YTitularse_EsBuenaNoticia()
        {
            ContentDatabase content = RepoPacks.Content;

            Assert.Equal(EventDefinition.ToneGrave, content.GetEvent("evento.perder_trabajo").Tone);
            Assert.Equal(EventDefinition.ToneGrave, content.GetEvent("evento.diagnostico_cancer").Tone);
            Assert.Equal(EventDefinition.ToneGood, content.GetEvent("evento.software.titulacion").Tone);
            Assert.Equal(EventDefinition.ToneGood, content.GetEvent("evento.nace_hijo").Tone);
        }

        [Fact]
        public void Evento_DiceSiEsGraveOBuenaNoticia_ComoEnSuPaquete()
        {
            int checkedEvents = 0;
            foreach (ulong seed in new ulong[] { 1, 7, 42 })
            {
                var presenter = new LifePresenter(new LifeSession(RepoPacks.Content, seed));
                for (int step = 0; step < 60 && presenter.Phase != LifePhase.Over && presenter.Phase != LifePhase.ChoosingHeir; step++)
                {
                    if (presenter.Phase == LifePhase.Choosing)
                    {
                        EventView view = presenter.Snapshot().PendingEvent!;
                        EventDefinition definition = presenter.Session.Content.GetEvent(view.EventId);
                        Assert.Equal(definition.KeyDay && definition.Tone == EventDefinition.ToneGrave, view.IsGrave);
                        Assert.Equal(definition.KeyDay && definition.Tone == EventDefinition.ToneGood, view.IsGoodNews);
                        Assert.False(view.IsGrave && view.IsGoodNews);
                        Assert.Equal(definition.KeyDay ? presenter.DayPartLabel(definition.Hour) : null, view.Hour);
                        Assert.Equal(view.Options.Count, view.UrgentOptions.Count);
                        checkedEvents++;
                        presenter.Choose(0);
                    }
                    else
                    {
                        presenter.AdvanceUntilSomething();
                    }
                }
            }

            Assert.True(checkedEvents > 0);
        }
    }
}
