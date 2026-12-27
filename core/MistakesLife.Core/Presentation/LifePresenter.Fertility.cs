using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Health;
using MistakesLife.Core.Life;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// "Tu embarazo" y "Buscar un hijo" en Salud (D8-5c). Solo arma lo que se muestra: las reglas están en
    /// <see cref="FertilityRules"/> y <see cref="FertilityTreatmentRules"/>. Nunca adelanta lo que el jugador no
    /// sabe: ni un embarazo antes de la noticia, ni una pérdida, ni una dificultad antes de los exámenes.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Desde qué mes hay ecografía para mostrar.</summary>
        public const int FirstScanMonth = 2;

        /// <summary>Desde qué edad la edad de quien se embaraza se nombra como algo que pesa.</summary>
        private const int AgeWeighsFrom = 35;

        /// <summary>Lo que toca en cada mes del embarazo (los meses de ecografía siguen el control prenatal chileno).</summary>
        private static readonly (string Icon, string Word)[] PregnancyCalendar =
        {
            ("\U0001F930", "positivo"), ("\u2764", "latido"), ("\U0001F4F7", "ecografia"), ("\U0001FA7A", "control"), ("\U0001F4F7", "ecografia"),
            ("\U0001FA7A", "control"), ("\U0001FA7A", "control"), ("\U0001F4F7", "ecografia"), ("\U0001F476", "parto"),
        };

        /// <summary>La página de fertilidad que toca hoy, o null si no hay nada que mostrar.</summary>
        public FertilityView? Fertility()
        {
            World world = Session.World;
            Character player = world.Player;
            if (FertilityRules.Rules(Session.Content) == null || !player.IsAlive)
            {
                return null;
            }

            int month = FertilityRules.PregnancyMonth(world, Session.Content, player);
            int? frozen = FertilityTreatmentRules.FrozenAge(Session.Content, player);
            bool trying = player.HasFlag(FertilityRules.TryingFlag) && FertilityRules.Partner(world, player) != null;
            if (month == 0 && !trying && frozen == null)
            {
                return null;
            }

            FertilityView view = month > 0 ? PregnancyPage(world, player, month) : SearchPage(world, player, trying);
            if (frozen.HasValue)
            {
                view.Frozen = Text("ui.fertilidad.congelados.linea", frozen.Value);
                if (!trying && month == 0)
                {
                    view.Title = T("ui.fertilidad.congelados");
                    view.Summary = view.Frozen;
                }
            }

            return view;
        }

        /// <summary>Piden hora para los exámenes de fertilidad (gasta un tiempo libre).</summary>
        public void AskFertilityExams() => Session.AskFertilityExams();

        /// <summary>Empiezan ese camino: se paga el primer intento.</summary>
        public void StartFertilityTreatment(string pathId) => Session.StartFertilityTreatment(pathId);

        /// <summary>Dejan el tratamiento.</summary>
        public void StopFertilityTreatment() => Session.StopFertilityTreatment();

        private FertilityView PregnancyPage(World world, Character player, int month)
        {
            Pregnancy pregnancy = player.Pregnancy!;
            bool adoption = pregnancy.Decision == FertilityRules.AdoptionDecision;
            var couple = new List<FertilityPersonView>();
            foreach (int? id in new[] { pregnancy.CarrierId, pregnancy.OtherParentId })
            {
                if (id.HasValue && world.TryGetCharacter(id.Value, out Character? person) && person.IsAlive)
                {
                    string role = id.Value == pregnancy.CarrierId ? " · " + T("ui.fertilidad.lleva") : string.Empty;
                    couple.Add(new FertilityPersonView(person.Id, FullName(person), AgeLabel(person, world.Date) + role, Array.Empty<ConsultCauseView>()));
                }
            }

            var months = new List<PregnancyMonthView>();
            for (int i = 1; i <= PregnancyCalendar.Length; i++)
            {
                (string icon, string word) = PregnancyCalendar[i - 1];
                months.Add(new PregnancyMonthView(i, icon, Text("ui.fertilidad.mes", i), T("ui.fertilidad.mes." + word), i < month, i == month));
            }

            bool scan = month >= FirstScanMonth && !adoption;
            int room = month <= 3 ? 1 : month <= 6 ? 2 : 3;
            return new FertilityView
            {
                Pregnant = true,
                Title = T("ui.fertilidad.embarazo"),
                Summary = Text("ui.fertilidad.embarazo.fila", month),
                Month = month,
                Couple = couple,
                Months = months,
                Scan = scan ? "Ecografias/mes_" + month.ToString(CultureInfo.InvariantCulture) : string.Empty,
                ScanCaption = scan ? Text("ui.fertilidad.ecografia", month) : string.Empty,
                RoomModel = adoption ? string.Empty : "salida.pieza_bebe_" + room.ToString(CultureInfo.InvariantCulture),
                RoomCaption = adoption ? string.Empty : T("ui.fertilidad.pieza." + room.ToString(CultureInfo.InvariantCulture)),
                NoteTitle = Text("ui.fertilidad.matrona", month),
                Note = T(adoption ? "ui.fertilidad.matrona.adopcion" : "ui.fertilidad.matrona." + month.ToString(CultureInfo.InvariantCulture)),
            };
        }

        private FertilityView SearchPage(World world, Character player, bool trying)
        {
            var view = new FertilityView { Title = T("ui.fertilidad.buscar") };
            if (!trying)
            {
                return view;
            }

            int searching = FertilityRules.MonthsTrying(world, player);
            view.Summary = searching < 1 ? T("ui.fertilidad.buscar.recien") : searching == 1 ? T("ui.fertilidad.buscar.un_mes") : Text("ui.fertilidad.buscar.meses", searching);
            Character partner = FertilityRules.Partner(world, player)!;
            Character? carrier = FertilityRules.TreatmentCarrier(world, player);
            string? finding = FertilityTreatmentRules.Finding(player);
            Character first = carrier ?? player;
            Character second = first.Id == player.Id ? partner : player;
            view.Couple = new[] { SearchPerson(world, first, carrier, finding), SearchPerson(world, second, carrier, finding) };

            if (finding != null)
            {
                view.NoteTitle = T("ui.fertilidad.dijo_medica");
                view.Note = T(FertilityTreatmentRules.FindingJournal(finding));
            }
            else if (FertilityRules.TwoFathers(world, player))
            {
                view.NoteTitle = T("ui.fertilidad.que_sigue");
                view.Note = T("ui.fertilidad.sigue.dos_papas");
            }
            else if (FertilityRules.TwoMothers(world, player))
            {
                view.NoteTitle = T("ui.fertilidad.que_sigue");
                view.Note = T(carrier == null ? "ui.fertilidad.sigue.quien_lleva" : "ui.fertilidad.sigue.donante");
            }
            else
            {
                view.NoteTitle = T("ui.fertilidad.que_sigue");
                view.CanAskExams = FertilityTreatmentRules.CanAskExams(world, Session.Content, player);
                bool asked = player.HasFlag(FertilityTreatmentRules.ConsultFlag);
                view.Note = T(view.CanAskExams ? "ui.fertilidad.sigue.examenes" : asked ? "ui.fertilidad.sigue.esperar_hora" : "ui.fertilidad.sigue.intentar");
                if (view.CanAskExams && FreeTimeRules.Left(world, Session.Content, player) < 1)
                {
                    view.CanAskExams = false;
                    view.AskExamsNote = T("ui.fertilidad.sin_tiempo");
                }
            }

            FertilityTreatment? treatment = player.FertilityTreatment;
            FertilityPathDefinition? current = FertilityTreatmentRules.CurrentPath(Session.Content, player);
            if (treatment != null && current != null)
            {
                view.TreatmentTitle = T(current.Id);
                view.TreatmentStamp = T("ui.fertilidad.en_curso");
                var lines = new List<string>
                {
                    treatment.Attempts == 0 ? T("ui.fertilidad.intentos.ninguno") : treatment.Attempts == 1 ? T("ui.fertilidad.intentos.uno") : Text("ui.fertilidad.intentos", treatment.Attempts),
                    Odds(FertilityTreatmentRules.SuccessChance(world, Session.Content, player, current)),
                };
                if (treatment.NextAttempt is GameDate next)
                {
                    lines.Insert(0, Text("ui.fertilidad.proximo", T("ui.mes." + next.Month)));
                }

                view.TreatmentLines = lines;
                view.Summary = T("ui.fertilidad.tratamiento.fila") + " · " + lines[0];
            }

            if (FertilityTreatmentRules.CanChoosePath(world, player))
            {
                view.Paths = PathChoices(world, player);
            }

            return view;
        }

        /// <summary>Lo de cada uno: la edad de quien se embaraza y, con los exámenes hechos, lo que encontró la médica en esa persona.</summary>
        private FertilityPersonView SearchPerson(World world, Character person, Character? carrier, string? finding)
        {
            var causes = new List<ConsultCauseView>();
            bool carries = carrier != null && carrier.Id == person.Id;
            if (finding != null)
            {
                bool found = finding == FertilityTreatmentRules.BothFinding || finding == (carries ? FertilityTreatmentRules.EggFinding : FertilityTreatmentRules.SpermFinding);
                string part = carries ? "ovulos" : "semen";
                causes.Add(new ConsultCauseView(T("ui.fertilidad.ficha." + part + (found ? string.Empty : ".bien")), found));
            }

            if (carries)
            {
                bool weighs = person.AgeInYears(world.Date) >= AgeWeighsFrom;
                causes.Add(new ConsultCauseView(T(weighs ? "ui.fertilidad.ficha.edad" : "ui.fertilidad.ficha.edad.bien"), weighs));
            }

            string line = AgeLabel(person, world.Date) + (carries ? " · " + T("ui.fertilidad.llevaria") : string.Empty);
            return new FertilityPersonView(person.Id, FullName(person), line, causes.OrderByDescending(c => c.Active).ToList());
        }

        private IReadOnlyList<FertilityPathView> PathChoices(World world, Character player)
        {
            var available = new HashSet<string>(FertilityTreatmentRules.Paths(world, Session.Content, player).Select(p => p.Id));
            IReadOnlyList<FertilityPathDefinition> all = FertilityTreatmentRules.AllPaths(world, Session.Content, player);
            string? best = all.Where(p => available.Contains(p.Id) && FertilityTreatmentRules.AttemptCost(world, player, p) <= player.Money)
                .OrderByDescending(p => FertilityTreatmentRules.SuccessChance(world, Session.Content, player, p))
                .ThenBy(p => p.Price)
                .Select(p => p.Id)
                .FirstOrDefault();
            var choices = new List<FertilityPathView>();
            foreach (FertilityPathDefinition path in all)
            {
                decimal cost = FertilityTreatmentRules.AttemptCost(world, player, path);
                bool allowed = available.Contains(path.Id);
                bool pays = cost <= player.Money;
                string why = !allowed ? T(path.Id + ".pide") : pays ? string.Empty : Text("ui.fertilidad.falta", MoneyLabel(cost - player.Money));
                choices.Add(new FertilityPathView(path.Id, cost <= 0 ? "\U0001F3E5" : path.Technique == FertilityTreatmentRules.Insemination ? "\U0001F489" : allowed && path.When != null ? "\U0001F3AB" : "\u2728",
                    T(path.Id), T(path.Id + ".detalle"), cost <= 0 ? T("ui.fertilidad.gratis") : MoneyLabel(cost),
                    Odds(FertilityTreatmentRules.SuccessChance(world, Session.Content, player, path)),
                    path.WaitMonths == 1 ? T("ui.fertilidad.espera.un_mes") : Text("ui.fertilidad.espera", path.WaitMonths),
                    allowed && pays, why, path.Id == best, cost <= 0));
            }

            return choices;
        }

        /// <summary>Una probabilidad dicha como en la consulta: "Resultan 3 de cada 10 intentos"; si es chica, de cada 100.</summary>
        private string Odds(double chance)
        {
            if (chance <= 0)
            {
                return T("ui.fertilidad.resulta.nada");
            }

            return chance >= 0.1
                ? Text("ui.fertilidad.resulta", (int)Math.Round(chance * 10, MidpointRounding.AwayFromZero), 10)
                : Text("ui.fertilidad.resulta", Math.Max(1, (int)Math.Round(chance * 100, MidpointRounding.AwayFromZero)), 100);
        }
    }
}
