using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Life;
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
        /// <summary>Los sellos que puede tener una vida, en orden (ver <see cref="SealRules"/>).</summary>
        public static readonly string[] SealIds = SealRules.SealIds;

        /// <summary>La edad del sello "llegó a los 80".</summary>
        public const int LongLifeAge = SealRules.LongLifeAge;

        /// <summary>El expediente cerrado de la vida que acaba de terminar (o de la de ahora, si sigue viva).</summary>
        public ClosedFileView ClosedFile()
        {
            World world = Session.World;
            Character player = world.Player;
            GameDate end = player.DeathDate ?? world.Date;
            int age = player.AgeInYears(end);
            bool female = player.Gender == Gender.Female;
            Dictionary<string, bool> done = SealRules.Achieved(world);
            SealOddsDefinition? odds = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId).SealOdds;

            List<(string, string, bool)> seals = SealIds
                .Select(id => (id, SealLabel(id, female), done[id]))
                .OrderBy(s => s.Item3 ? 0 : 1)
                .ToList();
            List<string> shares = seals.Select(s => OddsLabel(odds, s.Item1)).ToList();
            int count = seals.Count(s => s.Item3);
            return new ClosedFileView(
                Text("ui.sellos.cerrado", player.BirthDate.Year, end.Year),
                FullName(player),
                Text("ui.sellos.vivio", age),
                seals,
                Text("ui.sellos.cuenta", count, seals.Count),
                T("ui.sellos.no_logrado"),
                shares,
                odds == null ? string.Empty : Text("ui.sellos.fuente", odds.Lives));
        }

        /// <summary>
        /// Cuántas vidas logran un sello (D15-6f, idea 30, de los porcentajes de logros de Steam),
        /// medido con el simulador del juego: "Lo logran 8 de cada 10 vidas" si es común,
        /// "Lo logra 1 de cada 12 vidas" si es raro. Vacío si el país no tiene la medición.
        /// </summary>
        public string OddsLabel(SealOddsDefinition? odds, string sealId)
        {
            if (odds == null || !odds.Shares.TryGetValue(sealId, out double share))
            {
                return string.Empty;
            }

            if (share <= 0)
            {
                return T("ui.sellos.logran.ninguna");
            }

            if (share >= SealOddsDefinition.AlmostAll)
            {
                return T("ui.sellos.logran.casi_todas");
            }

            if (share >= SealOddsDefinition.TenthsFrom)
            {
                return Text("ui.sellos.logran.de_10", (int)System.Math.Max(1, System.Math.Round(share * 10)));
            }

            return Text("ui.sellos.logra.uno_de", (int)System.Math.Round(1 / share));
        }

        private string SealLabel(string id, bool female) =>
            HasText("ui.sello." + id + (female ? "_f" : string.Empty)) ? T("ui.sello." + id + (female ? "_f" : string.Empty)) : T("ui.sello." + id);
    }
}
