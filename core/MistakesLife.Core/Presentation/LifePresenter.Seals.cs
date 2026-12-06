using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Los sellos de una vida (D15-5f, idea 16 aprobada por Isaias el 05-12-2026): al cerrar una
    /// vida, su expediente se timbra con lo que logró de verdad (pareja, hijos, nietos, título,
    /// casa propia, morir sin deudas, jubilar, llegar a los 80). Nada inventado: cada sello mira
    /// cómo quedó su vida. Lo que faltó dice "no logrado", no solo va en gris.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Los sellos que puede tener una vida, en orden.</summary>
        public static readonly string[] SealIds = { "pareja", "hijos", "nietos", "titulo", "casa", "sin_deudas", "jubilo", "ochenta" };

        /// <summary>La edad del sello "llegó a los 80" (la esperanza de vida al nacer en Chile es de unos 81 años, INE).</summary>
        public const int LongLifeAge = 80;

        /// <summary>El expediente cerrado de la vida que acaba de terminar (o de la de ahora, si sigue viva).</summary>
        public ClosedFileView ClosedFile()
        {
            World world = Session.World;
            Character player = world.Player;
            GameDate end = player.DeathDate ?? world.Date;
            int age = player.AgeInYears(end);
            bool female = player.Gender == Gender.Female;
            List<Character> children = world.ChildrenOf(player.Id).ToList();
            var done = new Dictionary<string, bool>
            {
                ["pareja"] = player.PartnerId.HasValue || player.LatePartnerId.HasValue,
                ["hijos"] = children.Count > 0,
                ["nietos"] = children.Any(c => world.ChildrenOf(c.Id).Count > 0),
                ["titulo"] = player.Degrees.Count > 0,
                ["casa"] = player.Home != null,
                ["sin_deudas"] = player.Debts.All(d => d.Balance <= 0),
                ["jubilo"] = (player.Pension ?? 0) > 0 || player.ReceivesUniversalPension,
                ["ochenta"] = age >= LongLifeAge,
            };

            List<(string, string, bool)> seals = SealIds
                .Select(id => (id, SealLabel(id, female), done[id]))
                .OrderBy(s => s.Item3 ? 0 : 1)
                .ToList();
            int count = seals.Count(s => s.Item3);
            return new ClosedFileView(
                Text("ui.sellos.cerrado", player.BirthDate.Year, end.Year),
                FullName(player),
                Text("ui.sellos.vivio", age),
                seals,
                Text("ui.sellos.cuenta", count, seals.Count),
                T("ui.sellos.no_logrado"));
        }

        private string SealLabel(string id, bool female) =>
            HasText("ui.sello." + id + (female ? "_f" : string.Empty)) ? T("ui.sello." + id + (female ? "_f" : string.Empty)) : T("ui.sello." + id);
    }
}
