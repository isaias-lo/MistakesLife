using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MistakesLife.Core.Content;
using Newtonsoft.Json.Linq;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// El candado "nace_de" (regla de Isaias del 21-12-2026: el juego es un simulador, pero lo simula el jugador).
    /// Todo momento que llega solo, sin que el jugador lo pida, y que cambia algo grande de su vida (perder la pega,
    /// terminar o empezar una pareja, un hijo, un diagnóstico, un rival) dice de dónde nace: del mundo, de una
    /// consecuencia de lo que hizo o de su familia al nacer. Así ningún hilo mete un dado igual para todos sin darse
    /// cuenta. Los que ya existían el 21-12-2026 están en docs/nace-de-pendientes.json: esa lista solo se achica.
    /// </summary>
    public class NaceDeTests
    {
        /// <summary>Momentos pendientes que había el 23-12-2026. Al arreglar uno, baja este número; nunca lo subas.</summary>
        private const int MaxPending = 38;

        /// <summary>Los efectos que cambian algo grande de la vida del jugador.</summary>
        private static readonly Regex BigChange = new Regex(
            @"jugador\.(dejar_trabajo|terminar_pareja|terminar_union|tener_hijo|adoptar|unirse|anotar_ficha|dar_licencia[a-z_]*)\(|jugador\.conocer\('rival'\)",
            RegexOptions.CultureInvariant);

        private static readonly string Root = Path.GetDirectoryName(RepoPacks.Directory)!;

        private static HashSet<string> Pending() =>
            new HashSet<string>(((JArray)JObject.Parse(File.ReadAllText(Path.Combine(Root, "docs", "nace-de-pendientes.json")))["sin_nace_de_pendientes"]!)
                .Select(t => (string)t!));

        /// <summary>
        /// Llega solo: no lo despierta una semilla, no nace de un módulo ("viene_de"), no lo pide el jugador
        /// ("a_pedido") ni sale de su horario o de una fecha que él agendó.
        /// </summary>
        internal static bool ArrivesAlone(EventDefinition e) =>
            e.SeedType == null && e.ComesFrom == null && !e.IsScheduled && !e.FollowsAnother;

        internal static bool ChangesLife(EventDefinition e) =>
            e.Effects.Concat(e.Options.SelectMany(o => o.Effects)).Any(x => BigChange.IsMatch(x));

        private static List<string> WithoutBornFrom(ContentDatabase content) =>
            content.Events
                .Where(e => ArrivesAlone(e) && ChangesLife(e) && e.BornFrom == null)
                .Select(e => e.Id)
                .OrderBy(id => id, System.StringComparer.Ordinal)
                .ToList();

        [Fact]
        public void MomentoNuevoQueLlegaSolo_ConUnCambioGrande_DiceDeDondeNace()
        {
            HashSet<string> pending = Pending();
            List<string> missing = WithoutBornFrom(RepoPacks.Content).Where(id => !pending.Contains(id)).ToList();

            Assert.True(missing.Count == 0,
                "Estos momentos llegan solos y cambian algo grande de la vida, pero no dicen de dónde nacen. "
                + "Agrégales \"nace_de\" (\"mundo\", \"consecuencia\" o \"familia_al_nacer\"; ver docs/content-language.md). "
                + "Si es un dado igual para todos, dale una causa: una marca de algo que hizo el jugador, su desempeño, "
                + "un rumor antes, o que lo pida él con un botón (\"a_pedido\"):\n" + string.Join("\n", missing));
        }

        [Fact]
        public void NaceDe_SoloUsaLosValoresQueExisten()
        {
            Assert.All(RepoPacks.Content.Events.Where(e => e.BornFrom != null),
                e => Assert.Contains(e.BornFrom, EventDefinition.BornFromKinds));
        }

        [Fact]
        public void Pendientes_SoloPuedenAchicarse_YLosArregladosSeSacan()
        {
            HashSet<string> pending = Pending();
            HashSet<string> stillMissing = new HashSet<string>(WithoutBornFrom(RepoPacks.Content));

            Assert.True(pending.Count <= MaxPending,
                "La lista de docs/nace-de-pendientes.json creció: nada nuevo entra ahí.");
            List<string> stale = pending.Where(id => !stillMissing.Contains(id)).ToList();
            Assert.True(stale.Count == 0,
                "Estos momentos ya dicen de dónde nacen (o ya no existen): sácalos de docs/nace-de-pendientes.json "
                + "y baja el tope en NaceDeTests.cs:\n" + string.Join("\n", stale));
        }

        [Fact]
        public void PerderLaPega_NaceDeUnRumorYDeTuDesempeno_NuncaDeUnDadoParaTodos()
        {
            EventDefinition fired = RepoPacks.Content.Events.Single(e => e.Id == "evento.perder_trabajo");

            Assert.Equal("consecuencia", fired.BornFrom);
            Assert.Contains("rumor_recorte", fired.Conditions);
            Assert.Contains("jugador.desempeno", fired.ProbabilityFactor);
            Assert.Contains(RepoPacks.Content.Events, e => e.Id == "evento.pega.rumor_recorte"
                && e.Options.All(o => o.Effects.Contains("jugador.marcar('rumor_recorte')")));
        }

        [Fact]
        public void VolverOdejarDeBuscarPega_LoDecideElJugador()
        {
            string[] ids =
            {
                "evento.volver_a_buscar_trabajo", "evento.volver_a_trabajar_tras_cuidar_familiar",
                "evento.volver_a_trabajar_tras_salud", "evento.dejar_de_buscar_jubilado",
            };

            Assert.All(ids, id =>
            {
                EventDefinition e = RepoPacks.Content.Events.Single(x => x.Id == id);
                Assert.True(e.Options.Count >= 2, id + " debe dejar decidir al jugador");
                Assert.Empty(e.Effects);
            });
        }
    }
}
