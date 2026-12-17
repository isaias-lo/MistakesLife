using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Events;
using MistakesLife.Core.Game;
using MistakesLife.Core.Presentation;
using MistakesLife.Core.Simulation;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// "Viene de" (tanda 3 de cartas, ley de Isaias del 11-12-2026): un momento con "viene_de" nace
    /// de algo que el jugador hizo en un módulo, y solo una vez por cada cosa que hizo.
    /// </summary>
    public class ComesFromTests
    {
        private const string Moroso = @"[ { ""id"": ""evento.limpiar"", ""probabilidad_anual"": 1,
            ""viene_de"": { ""de"": [""diario.deudas.moroso""], ""desde_meses"": 0, ""hasta_meses"": 6 } } ]";

        private static ContentDatabase Content(string events)
        {
            var content = new ContentDatabase();
            content.AddEventsJson("pack.prueba", "events/prueba.json", events);
            return content.Build();
        }

        private static (World World, WeekCycle Cycle) Life(ContentDatabase content)
        {
            World world = WorldFactory.CreateNewLife(11);
            WeekCycle cycle = new WeekCycle().Register(new EventSystem(content, new EventRules { WeeklyRandomEventChance = 0 }));
            return (world, cycle);
        }

        private static void Finish(World world)
        {
            // Sin opciones el momento se anota solo; si quedara esperando, se cierra para seguir.
            foreach (PendingEvent pending in world.PendingEvents.ToList())
            {
                world.RemovePendingEvent(pending);
            }
        }

        [Fact]
        public void VieneDe_SinHaberloHecho_NuncaPasa()
        {
            var (world, cycle) = Life(Content(Moroso));

            cycle.AdvanceWeeks(world, 3 * GameDate.WeeksPerYear);

            Assert.DoesNotContain(world.EventHistory, r => r.EventId == "evento.limpiar");
        }

        [Fact]
        public void VieneDe_DespuesDeHacerlo_PasaUnaSolaVezPorCadaVez()
        {
            var (world, cycle) = Life(Content(Moroso));
            world.WriteJournal(world.PlayerId, "diario.deudas.moroso");

            cycle.AdvanceWeeks(world, 2 * GameDate.WeeksPerYear);
            Finish(world);

            Assert.Single(world.EventHistory, r => r.EventId == "evento.limpiar");

            // Vuelve a caer en morosidad: el momento puede volver, una vez más.
            world.WriteJournal(world.PlayerId, "diario.deudas.moroso");
            cycle.AdvanceWeeks(world, GameDate.WeeksPerYear);

            Assert.Equal(2, world.EventHistory.Count(r => r.EventId == "evento.limpiar"));
        }

        [Fact]
        public void VieneDe_PasadoSuPlazo_SeOlvida()
        {
            var (world, cycle) = Life(Content(@"[ { ""id"": ""evento.limpiar"", ""probabilidad_anual"": 1, ""condiciones"": ""jugador.edad >= 5"",
                ""viene_de"": { ""de"": [""diario.deudas.moroso""], ""hasta_meses"": 6 } } ]"));
            world.WriteJournal(world.PlayerId, "diario.deudas.moroso");

            // A los 5 años ya pasaron más de 6 meses desde que lo anotó: no pasa.
            cycle.AdvanceWeeks(world, 6 * GameDate.WeeksPerYear);

            Assert.DoesNotContain(world.EventHistory, r => r.EventId == "evento.limpiar");
        }

        [Fact]
        public void VieneDe_UnaFoto_SoloSiLaSubioParaTodos()
        {
            var content = new ContentDatabase();
            content.AddInstantPhotosJson("pack.prueba", "instante/f.json", @"[ { ""id"": ""foto.vacaciones"", ""al_anotar"": [""diario.pega.vacaciones""], ""textos"": [""a"", ""b"", ""c""] } ]");
            content.AddEventsJson("pack.prueba", "events/prueba.json", @"[ { ""id"": ""evento.casa_sola"", ""probabilidad_anual"": 1,
                ""viene_de"": { ""de"": [""foto.vacaciones""], ""hasta_meses"": 1 } } ]");
            var (world, cycle) = Life(content.Build());
            Character player = world.Player;
            player.Instante = new InstantAccount(0);
            player.Instante.Add(new InstantPost("foto.vacaciones", world.Date, 0, isPublic: false));

            cycle.AdvanceWeeks(world, 4);
            Assert.DoesNotContain(world.EventHistory, r => r.EventId == "evento.casa_sola");

            player.Instante.Add(new InstantPost("foto.vacaciones", world.Date, 0, isPublic: true));
            cycle.AdvanceWeeks(world, 4);
            Assert.Contains(world.EventHistory, r => r.EventId == "evento.casa_sola");
        }

        [Fact]
        public void VieneDe_LoQueNoExiste_SeRechazaAlCargar()
        {
            var content = new ContentDatabase();
            content.AddEventsJson("pack.prueba", "events/prueba.json", @"[
              { ""id"": ""evento.foto"", ""viene_de"": { ""de"": [""foto.que_no_existe""] } },
              { ""id"": ""evento.otro"", ""viene_de"": { ""de"": [""cualquier.cosa""] } },
              { ""id"": ""evento.plazo"", ""viene_de"": { ""de"": [""diario.x""], ""desde_meses"": 6, ""hasta_meses"": 2 } } ]");

            var ex = Assert.Throws<ContentLoadException>(() => content.Build());

            Assert.Contains(ex.Errors, e => e.Source.Contains("evento.foto") && e.Message.Contains("viene_de"));
            Assert.Contains(ex.Errors, e => e.Source.Contains("evento.otro") && e.Message.Contains("viene_de"));
            Assert.Contains(ex.Errors, e => e.Source.Contains("evento.plazo") && e.Message.Contains("viene_de"));
        }

        [Fact]
        public void EventoDeSemilla_ConAlguienQueNoEsElTestigo_SeRechazaAlCargar()
        {
            // Al despertar la semilla el evento no sabe quién es "tu jefe": la persona quedaba vacía.
            var content = new ContentDatabase();
            content.AddSeedsJson("pack.prueba", "seeds/prueba.json", @"[ { ""id"": ""semilla.prueba"", ""tipo"": ""negativa"", ""fuerza"": 30 } ]");
            content.AddEventsJson("pack.prueba", "events/prueba.json", @"[
              { ""id"": ""evento.se_sabe"", ""semilla"": ""semilla.prueba"", ""con"": ""jefe"", ""opciones"": [ { ""texto"": ""a"", ""efectos"": [""persona.confianza -= 4""] } ] } ]");

            var ex = Assert.Throws<ContentLoadException>(() => content.Build());

            Assert.Contains(ex.Errors, e => e.Source.Contains("evento.se_sabe") && e.Message.Contains("testigo"));
        }

        [Fact]
        public void Semanas_DeUnAno_SonLas52()
        {
            Assert.Equal(GameDate.WeeksPerYear, ComesFromRules.Weeks(12));
            Assert.Equal(4, ComesFromRules.Weeks(1));
        }

        [Fact]
        public void LaCartaQueNaceDeUnaFoto_LlevaElSelloVieneDe_ConLaAppDeLaFoto()
        {
            var session = new LifeSession(RepoPacks.Content, 5, "pais.chile");
            session.TimeMachine.Enabled = false;
            World world = session.World;
            new WeekCycle().AdvanceWeeks(world, (30 * GameDate.WeeksPerYear) - world.Player.AgeInWeeks(world.Date), out _);
            Character player = world.Player;
            foreach (PendingEvent old in world.PendingEvents.ToList())
            {
                world.RemovePendingEvent(old);
            }

            player.Instante = new InstantAccount(0);
            player.Instante.Add(new InstantPost("foto.vacaciones", world.Date, 0, isPublic: true));
            Character neighbor = world.Characters.First(c => c.IsAlive && c.Id != player.Id);
            EventDefinition casaSola = RepoPacks.Content.GetEvent("evento.nace.casa_sola");
            world.AddPendingEvent(new PendingEvent(casaSola.Id, player.Id, world.Date, null, Enumerable.Range(0, casaSola.Options.Count).ToList(), neighbor.Id));

            SeedOriginView origin = new LifePresenter(session).Snapshot().PendingEvent!.Origin!;

            Assert.Equal("Viene de", origin.Title);
            Assert.Equal("app.instante", origin.AppId);
            Assert.Contains("Subiste tu foto para todos", origin.Moment);
        }
    }
}
