using System.Collections.Generic;
using System.IO;
using System.Linq;
using MistakesLife.Core.Content;
using Newtonsoft.Json.Linq;
using Xunit;

namespace MistakesLife.Core.Tests
{
    /// <summary>
    /// Que los módulos se conecten (docs/conexiones.md, pedido de Isaias del 29-11-2026): lo que
    /// le pasa al jugador no puede quedar encerrado en su módulo. Todo momento dice dónde pasa,
    /// para que la escena 3D lo siga, y toda línea del diario llega a algún lado (un correo, un
    /// mensaje de Mensajito o un capítulo del año), o queda anotado a propósito que es solo un
    /// recuerdo. Los huecos que ya existían el 29-11-2026 están en docs/conexiones-pendientes.json:
    /// esa lista solo puede achicarse.
    /// </summary>
    public class ConnectionTests
    {
        /// <summary>Momentos sin lugar que había el 29-11-2026. Al arreglar huecos, baja este número; nunca lo subas.</summary>
        private const int MaxPendingMomentsWithoutPlace = 241;

        /// <summary>Líneas del diario sin correo, mensaje ni capítulo que había el 29-11-2026. Solo baja.</summary>
        private const int MaxPendingJournalWithoutNotice = 192;

        private static readonly string Root = Path.GetDirectoryName(RepoPacks.Directory)!;

        private static JObject Pending => JObject.Parse(File.ReadAllText(Path.Combine(Root, "docs", "conexiones-pendientes.json")));

        private static HashSet<string> List(JObject pending, string name) =>
            new HashSet<string>(((JArray)pending[name]!).Select(t => (string)t!));

        private static Dictionary<string, string> Reasons(JObject pending, string name) =>
            ((JObject)pending[name]!).Properties().ToDictionary(p => p.Name, p => (string)p.Value!);

        /// <summary>Los momentos (eventos con opciones, que detienen el tiempo) que no dicen dónde pasan.</summary>
        private static List<string> MomentsWithoutPlace(ContentDatabase content) =>
            content.Events
                .Where(e => (e.Options.Count > 0 || e.CareerOptions) && e.Place == null)
                .Select(e => e.Id)
                .OrderBy(id => id, System.StringComparer.Ordinal)
                .ToList();

        /// <summary>Todas las líneas del diario que existen (sus textos en español).</summary>
        private static List<string> JournalKeys() =>
            Directory.GetFiles(RepoPacks.Directory, "es.json", SearchOption.AllDirectories)
                .Where(f => f.Replace('\\', '/').Contains("/lang/"))
                .SelectMany(f => JObject.Parse(File.ReadAllText(f)).Properties().Select(p => p.Name))
                .Where(k => k.StartsWith("diario.", System.StringComparison.Ordinal))
                .Distinct()
                .OrderBy(k => k, System.StringComparer.Ordinal)
                .ToList();

        /// <summary>Si una línea del diario hace llegar un correo, un mensaje de Mensajito o da título a un capítulo.</summary>
        private static bool HasNotice(ContentDatabase content, string journalKey) =>
            content.MailsForJournal(journalKey).Count > 0
            || content.ChatsForJournal(journalKey).Count > 0
            || content.ChapterTitleFor(journalKey) != null;

        [Fact]
        public void TodoMomentoNuevo_DiceDondePasa()
        {
            JObject pending = Pending;
            HashSet<string> known = List(pending, "momentos_sin_lugar_pendientes");
            Dictionary<string, string> onPurpose = Reasons(pending, "momentos_sin_lugar_a_proposito");

            List<string> missing = MomentsWithoutPlace(RepoPacks.Content)
                .Where(id => !known.Contains(id) && !onPurpose.ContainsKey(id))
                .ToList();

            Assert.True(missing.Count == 0,
                "Estos momentos no dicen dónde pasan (\"lugar\"), así que la escena 3D no los puede mostrar. "
                + "Agrégales su lugar o, si de verdad no pasan en ningún lugar, anótalos con el porqué en "
                + "\"momentos_sin_lugar_a_proposito\" de docs/conexiones-pendientes.json (ver docs/conexiones.md):\n"
                + string.Join("\n", missing));
        }

        [Fact]
        public void TodaLineaNuevaDelDiario_LlegaAAlgunLadoOEsRecuerdoAProposito()
        {
            JObject pending = Pending;
            HashSet<string> known = List(pending, "diario_sin_aviso_pendientes");
            Dictionary<string, string> onPurpose = Reasons(pending, "diario_solo_recuerdo_a_proposito");

            List<string> missing = JournalKeys()
                .Where(k => !HasNotice(RepoPacks.Content, k) && !known.Contains(k) && !onPurpose.ContainsKey(k))
                .ToList();

            Assert.True(missing.Count == 0,
                "Estas líneas del diario no llegan a ningún lado: ningún correo, mensaje de Mensajito ni capítulo "
                + "las escucha. Pregúntate cómo se entera el jugador en la vida real (docs/conexiones.md) y conéctalas; "
                + "si de verdad son solo un recuerdo, anótalas con el porqué en \"diario_solo_recuerdo_a_proposito\" "
                + "de docs/conexiones-pendientes.json:\n"
                + string.Join("\n", missing));
        }

        [Fact]
        public void HuecosPendientes_SoloPuedenAchicarse()
        {
            JObject pending = Pending;
            HashSet<string> moments = List(pending, "momentos_sin_lugar_pendientes");
            HashSet<string> journal = List(pending, "diario_sin_aviso_pendientes");

            Assert.True(moments.Count <= MaxPendingMomentsWithoutPlace,
                "La lista de momentos sin lugar pendientes creció: nada nuevo entra ahí (docs/conexiones.md).");
            Assert.True(journal.Count <= MaxPendingJournalWithoutNotice,
                "La lista de líneas del diario sin aviso pendientes creció: nada nuevo entra ahí (docs/conexiones.md).");
        }

        [Fact]
        public void HuecosArreglados_SeSacanDeLaLista()
        {
            JObject pending = Pending;
            ContentDatabase content = RepoPacks.Content;
            HashSet<string> withoutPlace = new HashSet<string>(MomentsWithoutPlace(content));
            HashSet<string> journalKeys = new HashSet<string>(JournalKeys());

            List<string> stale = List(pending, "momentos_sin_lugar_pendientes")
                .Where(id => !withoutPlace.Contains(id))
                .Concat(List(pending, "diario_sin_aviso_pendientes")
                    .Where(k => !journalKeys.Contains(k) || HasNotice(content, k)))
                .ToList();

            Assert.True(stale.Count == 0,
                "Estos huecos ya están arreglados (o ya no existen): sácalos de docs/conexiones-pendientes.json "
                + "y baja el tope en ConnectionTests.cs:\n" + string.Join("\n", stale));
        }

        [Fact]
        public void LoAnotadoAProposito_DiceElPorque()
        {
            JObject pending = Pending;
            var reasons = Reasons(pending, "momentos_sin_lugar_a_proposito")
                .Concat(Reasons(pending, "diario_solo_recuerdo_a_proposito"));

            List<string> withoutReason = reasons.Where(r => string.IsNullOrWhiteSpace(r.Value)).Select(r => r.Key).ToList();

            Assert.True(withoutReason.Count == 0,
                "Todo lo que queda sin conexión a propósito dice por qué:\n" + string.Join("\n", withoutReason));
        }
    }
}
