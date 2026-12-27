using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Cuando cuesta tener un hijo (D8-5b): los exámenes de los dos con su médica, los caminos con su precio por
    /// intento y cada intento, que resulta o no según la edad de quien se embaraza. Nada pasa solo: van a la
    /// médica porque lo eligieron (después de un año buscando) y cada intento lo pagan al decidirlo.
    /// </summary>
    public static class FertilityTreatmentRules
    {
        /// <summary>La marca de que ya se hicieron los exámenes.</summary>
        public const string ExaminedFlag = "fertilidad.examinada";

        /// <summary>La marca de que pidieron hora para los exámenes (el momento de los exámenes la espera).</summary>
        public const string ConsultFlag = "fertilidad.consultar";

        /// <summary>Diario: pidieron la hora para los exámenes.</summary>
        public const string ConsultJournal = "diario.fertilidad.consultar";

        /// <summary>En qué se fue el tiempo libre al pedir la hora desde Salud.</summary>
        public const string ConsultKey = "accion.salud.examenes_fertilidad";

        /// <summary>La marca de que decidieron no hacer tratamiento por ahora.</summary>
        public const string NoTreatmentFlag = "fertilidad.sin_tratamiento";

        /// <summary>Lo que encuentra la médica en los exámenes.</summary>
        public const string NormalFinding = "normal";
        public const string EggFinding = "ovulos";
        public const string SpermFinding = "semen";
        public const string BothFinding = "los_dos";
        public const string UnexplainedFinding = "sin_causa";

        /// <summary>Los hallazgos, en el orden de sus probabilidades en <see cref="FindingChances"/>.</summary>
        public static readonly string[] Findings = { EggFinding, SpermFinding, BothFinding, UnexplainedFinding };

        /// <summary>
        /// Cómo se reparte la causa en las parejas con dificultad: un tercio en quien se embaraza, un tercio en su
        /// pareja y el resto en los dos o sin causa clara (OMS; el reparto exacto es estimación).
        /// </summary>
        public static readonly double[] FindingChances = { 0.35, 0.30, 0.20, 0.15 };

        /// <summary>Técnicas de tratamiento.</summary>
        public const string Insemination = "inseminacion";
        public const string InVitro = "in_vitro";

        /// <summary>Los pasos del tratamiento que son momentos con <c>"fecha": "tratamiento"</c>.</summary>
        public const string FailedStep = "negativo";

        /// <summary>Movimiento de la cuenta al pagar un intento.</summary>
        public const string PayMovement = "movimiento.fertilidad";

        /// <summary>Diario: el hallazgo, empezar, un intento que no resultó y dejar el tratamiento.</summary>
        public const string StartJournal = "diario.fertilidad.tratamiento";
        public const string FailedJournal = "diario.fertilidad.intento_negativo";
        public const string StopJournal = "diario.fertilidad.dejar_tratamiento";

        /// <summary>La marca de los óvulos congelados, con la edad a la que se congelaron (D8-5b-2): "fertilidad.ovulos_congelados.34".</summary>
        public const string FrozenFlagPrefix = "fertilidad.ovulos_congelados.";

        public const string FrozenJournal = "diario.fertilidad.ovulos_congelados";

        /// <summary>
        /// A qué edad congeló sus óvulos, si todavía los tiene: la marca y la cuota de mantención al día (si la canceló,
        /// la clínica los descarta). Null si no tiene.
        /// </summary>
        public static int? FrozenAge(ContentDatabase content, Character person)
        {
            string? flag = person.Flags.FirstOrDefault(f => f.StartsWith(FrozenFlagPrefix, StringComparison.Ordinal));
            if (flag == null || !int.TryParse(flag.Substring(FrozenFlagPrefix.Length), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int age))
            {
                return null;
            }

            string? upkeep = RulesFor(content, person)?.FrozenUpkeep;
            return upkeep == null || person.Services.Values.Contains(upkeep) ? age : (int?)null;
        }

        /// <summary>
        /// Congela sus óvulos en una clínica (boceto F): paga el procedimiento y queda con la cuota de mantención
        /// mensual. Después, un in vitro con sus óvulos resulta según la edad a la que los congeló.
        /// </summary>
        public static void FreezeEggs(World world, ContentDatabase content, Character player)
        {
            FertilityCareDefinition rules = RulesFor(content, player) ?? throw new InvalidOperationException("Su país no trae tratamientos de fertilidad.");
            if (player.Sex != Sex.Female || rules.FreezeEggsPrice <= 0)
            {
                throw new InvalidOperationException("Congelar óvulos es para una mujer, en un país que lo ofrece.");
            }

            double index = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            player.Move(world.Date, PayMovement, -PayrollCalculator.ToToday(rules.FreezeEggsPrice, index), "fertilidad.congelar_ovulos");
            foreach (string old in player.Flags.Where(f => f.StartsWith(FrozenFlagPrefix, StringComparison.Ordinal)).ToList())
            {
                player.ClearFlag(old);
            }

            player.SetFlag(FrozenFlagPrefix + player.AgeInYears(world.Date).ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (rules.FrozenUpkeep != null)
            {
                ServiceRules.Contract(content, player, rules.FrozenUpkeep);
            }

            world.WriteJournal(player.Id, FrozenJournal);
        }

        public static string FindingFlag(string finding) => "fertilidad.hallazgo." + finding;

        public static string FindingJournal(string finding) => "diario.fertilidad.hallazgo." + finding;

        /// <summary>Las claves de texto que usa el núcleo.</summary>
        public static IEnumerable<string> TextKeys =>
            new[] { ConsultKey, PayMovement, StartJournal, FailedJournal, StopJournal, FrozenJournal, "fertilidad.congelar_ovulos", FindingJournal(NormalFinding) }.Concat(Findings.Select(FindingJournal));

        /// <summary>Los tratamientos del país donde vive, o null.</summary>
        public static FertilityCareDefinition? RulesFor(ContentDatabase content, Character character) =>
            character.Residence == null ? null : content.FertilityCare(character.Residence.CountryId);

        /// <summary>Lo que dijeron los exámenes (<c>normal</c>, <c>ovulos</c>, <c>semen</c>, <c>los_dos</c>, <c>sin_causa</c>), o null si no se los hicieron.</summary>
        public static string? Finding(Character player)
        {
            if (!player.HasFlag(ExaminedFlag))
            {
                return null;
            }

            return Findings.FirstOrDefault(f => player.HasFlag(FindingFlag(f))) ?? NormalFinding;
        }

        /// <summary>
        /// Los exámenes de los dos: si la pareja tiene dificultad (marca <c>fertilidad.dificil</c>), la médica
        /// nombra dónde está, con el azar de la partida; si no, todo sale normal (fue mala suerte o la edad).
        /// </summary>
        public static string Examine(World world, ContentDatabase content, Character player)
        {
            player.SetFlag(ExaminedFlag);
            if (RulesFor(content, player)?.ExamPlace is string place)
            {
                // La médica que pide los exámenes es una persona de ese lugar: la conocen ahí y queda la
                // consulta anotada, así es ella quien les da los resultados.
                IReadOnlyList<Character> doctors = HealthPlaceRules.Enter(world, content, player, place);
                if (doctors.Count > 0)
                {
                    player.MedicalVisits.Add(new MedicalVisit(world.Date, place, doctors[0].Id));
                }
            }

            string finding = NormalFinding;
            if (player.HasFlag(FertilityRules.HardFlag))
            {
                double roll = world.Random.Fork("fertilidad.examenes." + player.Id).NextDouble();
                double sum = 0;
                finding = UnexplainedFinding;
                for (int i = 0; i < Findings.Length; i++)
                {
                    sum += FindingChances[i];
                    if (roll < sum)
                    {
                        finding = Findings[i];
                        break;
                    }
                }

                player.SetFlag(FindingFlag(finding));
            }

            world.WriteJournal(player.Id, FindingJournal(finding));
            return finding;
        }

        /// <summary>
        /// Si pueden pedir hora para los exámenes desde Salud (D8-5c): llevan un año buscando, no se los han hecho y
        /// no la han pedido. Dos mamás van directo a la clínica con donante; dos papás, a la adopción.
        /// </summary>
        public static bool CanAskExams(World world, ContentDatabase content, Character player)
        {
            FertilityDefinition? rules = FertilityRules.Rules(content);
            return rules != null && RulesFor(content, player) != null && player.Pregnancy == null
                && player.HasFlag(FertilityRules.TryingFlag) && FertilityRules.Carrier(world, player) != null
                && FertilityRules.MonthsTrying(world, player) >= rules.WarningMonths
                && !player.HasFlag(ExaminedFlag) && !player.HasFlag(ConsultFlag);
        }

        /// <summary>Piden hora para los exámenes desde Salud: gasta un tiempo libre y la médica los ve en el momento de los exámenes.</summary>
        public static void AskExams(World world, ContentDatabase content, Character player)
        {
            if (!CanAskExams(world, content, player))
            {
                throw new InvalidOperationException("Todavía no toca pedir los exámenes de fertilidad (hace falta un año buscando, y no haberlos pedido).");
            }

            if (Life.FreeTimeRules.Left(world, content, player) < 1)
            {
                throw new InvalidOperationException("No le queda tiempo libre este mes para pedir hora.");
            }

            Life.FreeTimeRules.Spend(world, player, 1, ConsultKey);
            player.SetFlag(FertilityRules.WarnedFlag);
            player.SetFlag(ConsultFlag);
            world.WriteJournal(player.Id, ConsultJournal);
        }

        /// <summary>
        /// Los caminos que existen para esa pareja en su país, los pueda usar o no: con donante si son dos mamás, los
        /// demás si son hombre y mujer. Los que hoy sí puede: <see cref="Paths"/>.
        /// </summary>
        public static IReadOnlyList<FertilityPathDefinition> AllPaths(World world, ContentDatabase content, Character player)
        {
            bool donor = FertilityRules.TwoMothers(world, player);
            return RulesFor(content, player)?.Paths.Where(p => p.Donor == donor).ToList() ?? new List<FertilityPathDefinition>();
        }

        /// <summary>Si ya pueden elegir un camino: con los exámenes hechos, o dos mamás que ya eligieron quién lo lleva; sin tratamiento ni embarazo en curso.</summary>
        public static bool CanChoosePath(World world, Character player) =>
            player.Pregnancy == null && player.FertilityTreatment == null && player.HasFlag(FertilityRules.TryingFlag)
            && FertilityRules.TreatmentCarrier(world, player) != null
            && (player.HasFlag(ExaminedFlag) || FertilityRules.TwoMothers(world, player));

        /// <summary>Los caminos que puede elegir hoy (según su previsión).</summary>
        public static IReadOnlyList<FertilityPathDefinition> Paths(World world, ContentDatabase content, Character player)
        {
            FertilityCareDefinition? rules = RulesFor(content, player);
            if (rules == null)
            {
                return Array.Empty<FertilityPathDefinition>();
            }

            var scope = new EventScope(world, content, player, null, readOnly: true);
            return AllPaths(world, content, player).Where(p => p.CompiledWhen == null || p.CompiledWhen.Evaluate(scope).AsBool(p.Id)).ToList();
        }

        /// <summary>Lo que cuesta un intento de ese camino, a precios de hoy.</summary>
        public static decimal AttemptCost(World world, Character player, FertilityPathDefinition path)
        {
            CountryEconomy? economy = player.Residence == null ? null : world.EconomyOf(player.Residence.CountryId);
            return economy == null ? path.Price : Math.Round(PayrollCalculator.ToToday(path.Price, economy.PriceIndex));
        }

        /// <summary>Cuánto resulta un intento de ese camino para quien se embaraza, por su edad.</summary>
        public static double SuccessChance(World world, ContentDatabase content, Character player, FertilityPathDefinition path)
        {
            FertilityCareDefinition? rules = RulesFor(content, player);
            Character? carrier = FertilityRules.TreatmentCarrier(world, player);
            if (rules == null || carrier == null)
            {
                return 0;
            }

            List<FertilityAgeRate> table = path.Technique == Insemination ? rules.InseminationSuccess : rules.InVitroSuccess;
            int age = carrier.AgeInYears(world.Date);
            if (path.Technique == InVitro && FrozenAge(content, carrier) is int frozen && frozen < age)
            {
                // In vitro con sus óvulos congelados: cuenta la edad que tenía al congelarlos (no la del útero).
                age = frozen;
            }

            return FertilityDefinition.ForAge(table, age);
        }

        /// <summary>El camino del tratamiento en curso, o null.</summary>
        public static FertilityPathDefinition? CurrentPath(ContentDatabase content, Character player)
        {
            FertilityTreatment? treatment = player.FertilityTreatment;
            return treatment == null ? null : RulesFor(content, player)?.Paths.FirstOrDefault(p => p.Id == treatment.PathId);
        }

        /// <summary>
        /// Empiezan un tratamiento por ese camino: pagan el primer intento al decidirlo y el intento llega
        /// después de la espera del camino. Siguen buscando mientras tanto.
        /// </summary>
        public static FertilityTreatment Start(World world, ContentDatabase content, Character player, string pathId)
        {
            FertilityPathDefinition path = Paths(world, content, player).FirstOrDefault(p => p.Id == pathId)
                ?? throw new InvalidOperationException($"No puede empezar el camino {pathId} (¿existe en su país y es para su previsión?).");
            if (FertilityRules.TreatmentCarrier(world, player) == null)
            {
                throw new InvalidOperationException("El tratamiento necesita alguien que se pueda embarazar (con dos mamás, primero eligen quién lo lleva).");
            }

            if (!player.HasFlag(FertilityRules.TryingFlag))
            {
                FertilityRules.StartTrying(world, content, player);
            }

            var treatment = new FertilityTreatment(path.Id, world.Date);
            player.FertilityTreatment = treatment;
            player.ClearFlag(NoTreatmentFlag);
            Pay(world, player, path, treatment);
            world.WriteJournal(player.Id, StartJournal);
            return treatment;
        }

        /// <summary>Después de un intento que no resultó: pagan otro y esperan de nuevo.</summary>
        public static void Retry(World world, ContentDatabase content, Character player)
        {
            FertilityTreatment treatment = player.FertilityTreatment ?? throw new InvalidOperationException("No hay ningún tratamiento.");
            FertilityPathDefinition path = CurrentPath(content, player) ?? throw new InvalidOperationException($"El camino {treatment.PathId} ya no existe.");
            treatment.Failed = false;
            Pay(world, player, path, treatment);
        }

        /// <summary>Dejan el tratamiento (siguen buscando si quieren; eso es aparte).</summary>
        public static void Stop(World world, Character player)
        {
            if (player.FertilityTreatment == null)
            {
                return;
            }

            player.FertilityTreatment = null;
            world.WriteJournal(player.Id, StopJournal);
        }

        /// <summary>
        /// El mes del tratamiento: si llegó la fecha del intento, se hace. Resulta según la edad de quien se
        /// embaraza (empieza el embarazo buscado) o no (queda esperando que decidan si intentan otra vez).
        /// </summary>
        public static void Month(World world, ContentDatabase content, Character player)
        {
            FertilityTreatment? treatment = player.FertilityTreatment;
            FertilityPathDefinition? path = CurrentPath(content, player);
            if (treatment == null || path == null || treatment.NextAttempt == null || world.Date.TotalWeeks < treatment.NextAttempt.Value.TotalWeeks)
            {
                return;
            }

            Character? carrier = FertilityRules.TreatmentCarrier(world, player);
            if (carrier == null || player.Pregnancy != null)
            {
                // Sin pareja que se embarace (terminaron) o ya hay embarazo: el tratamiento se acaba.
                player.FertilityTreatment = null;
                return;
            }

            treatment.Attempts++;
            treatment.NextAttempt = null;
            var random = world.Random.Fork("fertilidad.intento." + player.Id + "." + treatment.Attempts);
            if (random.Chance(SuccessChance(world, content, player, path)))
            {
                player.FertilityTreatment = null;
                FertilityRules.Conceive(world, content, player, carrier, random);
                return;
            }

            treatment.Failed = true;
            world.WriteJournal(player.Id, FailedJournal);
        }

        /// <summary>El paso del tratamiento que es momento esta semana: <c>negativo</c> o vacío.</summary>
        public static string Step(Character player) =>
            player.FertilityTreatment?.Failed == true ? FailedStep : string.Empty;

        private static void Pay(World world, Character player, FertilityPathDefinition path, FertilityTreatment treatment)
        {
            decimal cost = AttemptCost(world, player, path);
            if (cost > 0)
            {
                player.Move(world.Date, PayMovement, -cost, path.Id);
            }

            treatment.NextAttempt = world.Date.AddWeeks((path.WaitMonths * GameDate.WeeksPerYear) / 12);
        }
    }
}
