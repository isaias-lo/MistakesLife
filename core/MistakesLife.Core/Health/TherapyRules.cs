using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// La terapia con psicóloga (D8-4a, bocetos aprobados por Isaias el 21-12-2026). Tu médica te deriva
    /// (marca <see cref="ReferredFlag"/>) cuando te dice un diagnóstico de salud mental; tú eliges la forma
    /// (GES, bono o particular), cada una con una psicóloga que es una persona. Cada mes vas a tus sesiones
    /// y pagas; cada sesión avanza, menos si las causas siguen en tu vida y más si le contaste a alguien.
    /// Con 100 es el alta. Si la dejas a medias, queda la marca <see cref="QuitFlag"/>: la depresión puede
    /// volver (idea 75, causa en la ficha). Nada pasa solo: empezar y dejar son decisiones del jugador.
    /// </summary>
    public static class TherapyRules
    {
        /// <summary>Tu médica te derivó a psicóloga y todavía no eliges.</summary>
        public const string ReferredFlag = "terapia.derivado";

        /// <summary>Dejaste una terapia a medias (la depresión puede volver).</summary>
        public const string QuitFlag = "terapia.dejo";

        /// <summary>Terminaste una terapia con el alta.</summary>
        public const string DoneFlag = "terapia.alta";

        /// <summary>Le contaste a alguien de tu gente que vas a la psicóloga: la terapia avanza más.</summary>
        public const string SupportFlag = "terapia.conto";

        /// <summary>
        /// Lo que aprendiste en una terapia (idea 74): marcas <c>terapia.aprendio.&lt;algo&gt;</c> que dejan
        /// las respuestas de las sesiones. Quedan para siempre; su texto es la misma clave.
        /// </summary>
        public const string LearnedPrefix = "terapia.aprendio.";

        /// <summary>El lugar de las sesiones (D8-4b): la consulta de tu psicóloga, con su escena propia.</summary>
        public const string Place = "lugar.salud.psicologa";

        /// <summary>La forma de su escena: el modelo de Blender "salida.psicologa".</summary>
        public const string Shape = "psicologa";

        /// <summary>El "con" y el remitente de Mensajito de tu psicóloga.</summary>
        public const string Sender = "psicologa";

        public const string PayMovement = "movimiento.terapia";

        public const string StartJournal = "diario.terapia.empieza";

        public const string DoneJournal = "diario.terapia.alta";

        public const string QuitJournal = "diario.terapia.dejo";

        public const string NoMoneyJournal = "diario.terapia.sin_plata";

        /// <summary>Cuánto sube la felicidad con el alta.</summary>
        public const int DoneHappiness = 10;

        public static readonly string[] TextKeys = { PayMovement, StartJournal, DoneJournal, QuitJournal, NoMoneyJournal, Place };

        /// <summary>Las reglas de terapia del país donde vive, o null.</summary>
        public static TherapyRulesDefinition? RulesFor(ContentDatabase content, Character character) =>
            character.Residence == null ? null : content.TherapyRules(character.Residence.CountryId);

        /// <summary>La terapia que tiene ahora, o null.</summary>
        public static Therapy? Current(Character character) => character.Therapies.LastOrDefault(t => t.Active);

        /// <summary>Si su médica lo derivó y todavía no empieza una terapia.</summary>
        public static bool Referred(Character character) => character.HasFlag(ReferredFlag) && Current(character) == null;

        /// <summary>Las formas que puede usar hoy (según su previsión), en el orden del paquete.</summary>
        public static IReadOnlyList<TherapyFormDefinition> Forms(World world, ContentDatabase content, Character character)
        {
            TherapyRulesDefinition? rules = RulesFor(content, character);
            if (rules == null)
            {
                return Array.Empty<TherapyFormDefinition>();
            }

            var scope = new EventScope(world, content, character, null, readOnly: true);
            return rules.Forms.Where(f => f.CompiledWhen == null || f.CompiledWhen.Evaluate(scope).AsBool(f.Id)).ToList();
        }

        /// <summary>Lo que cuesta un mes de esa forma, a precios de hoy.</summary>
        public static decimal MonthCost(World world, Character character, TherapyFormDefinition form)
        {
            decimal price = form.MonthPrice + (form.SessionPrice * form.SessionsPerMonth);
            CountryEconomy? economy = character.Residence == null ? null : world.EconomyOf(character.Residence.CountryId);
            return economy == null ? price : Math.Round(PayrollCalculator.ToToday(price, economy.PriceIndex));
        }

        /// <summary>La psicóloga de esa forma: la misma persona siempre; nace la primera vez que se pregunta por ella.</summary>
        public static Character TherapistFor(World world, ContentDatabase content, Character player, string formId)
        {
            string flag = $"psicologa_de.{player.Id}.{formId}";
            Character? known = world.Characters.FirstOrDefault(c => c.IsAlive && c.HasFlag(flag));
            if (known != null)
            {
                return known;
            }

            TherapyRulesDefinition rules = RulesFor(content, player)
                ?? throw new InvalidOperationException("Su país no tiene reglas de terapia.");
            Character therapist = FamilyFactory.CreateOfficial(world, content, player, "psicologa." + formId, rules.TherapistAges);
            therapist.SetFlag(flag);
            return therapist;
        }

        /// <summary>La psicóloga de su terapia de ahora (para los momentos y Mensajito), o null.</summary>
        public static Character? Therapist(World world, Character character)
        {
            Therapy? therapy = Current(character) ?? character.Therapies.LastOrDefault();
            return therapy != null && world.TryGetCharacter(therapy.TherapistId, out Character? therapist) && therapist.IsAlive ? therapist : null;
        }

        /// <summary>Si puede empezar una terapia de esa forma ahora.</summary>
        public static bool CanStart(World world, ContentDatabase content, Character character, string formId) =>
            Referred(character) && Forms(world, content, character).Any(f => f.Id == formId);

        /// <summary>Empieza la terapia de esa forma con su psicóloga. La primera sesión se paga al empezar el mes.</summary>
        public static Therapy Start(World world, ContentDatabase content, Character player, string formId)
        {
            if (!CanStart(world, content, player, formId))
            {
                throw new InvalidOperationException($"No puede empezar la terapia {formId} ahora (¿lo derivaron y esa forma es para su previsión?).");
            }

            TherapyRulesDefinition rules = RulesFor(content, player)!;
            // El diagnóstico más reciente de los que derivan (la depresión que le dijo su médica).
            string diagnosis = rules.Diagnoses
                .Select(d => (Id: d, Entry: MedicalRecordRules.Latest(player, d, world.Date)))
                .Where(p => p.Entry != null)
                .OrderByDescending(p => p.Entry!.Date.TotalWeeks)
                .Select(p => p.Id)
                .FirstOrDefault() ?? rules.Diagnoses[0];
            Character therapist = TherapistFor(world, content, player, formId);
            var therapy = new Therapy(formId, therapist.Id, diagnosis, world.Date);
            player.Therapies.Add(therapy);
            player.ClearFlag(ReferredFlag);
            world.WriteJournal(player.Id, StartJournal);
            return therapy;
        }

        /// <summary>
        /// El mes de terapia: paga y va a sus sesiones. Sin plata para el mes, no va (y queda en el diario).
        /// Cada sesión avanza <c>avance_por_sesion</c>, menos <c>freno_por_causa</c> por cada causa del
        /// diagnóstico que sigue en su vida, más <c>apoyo</c> si le contó a alguien; al menos 1.
        /// </summary>
        public static void Month(World world, ContentDatabase content, Character player)
        {
            Therapy? therapy = Current(player);
            TherapyRulesDefinition? rules = RulesFor(content, player);
            TherapyFormDefinition? form = rules?.Forms.FirstOrDefault(f => therapy != null && f.Id == therapy.FormId);
            if (therapy == null || rules == null || form == null)
            {
                return;
            }

            decimal cost = MonthCost(world, player, form);
            if (player.Money < cost)
            {
                world.WriteJournal(player.Id, NoMoneyJournal);
                therapy.Months.Add(new TherapyMonth(world.Date, 0, player.Stats.Happiness));
                return;
            }

            if (cost > 0)
            {
                player.Move(world.Date, PayMovement, -cost, form.Id);
            }

            therapy.Sessions += form.SessionsPerMonth;
            therapy.Months.Add(new TherapyMonth(world.Date, form.SessionsPerMonth, player.Stats.Happiness));
            Advance(world, player, therapy, form.SessionsPerMonth * PerSession(world, content, player, therapy, rules));
        }

        /// <summary>
        /// Las causas del diagnóstico de esa terapia que hoy le pesan (las que suben el riesgo); las que
        /// protegen (por menos de 1, como lo que aprendiste) no frenan.
        /// </summary>
        public static IReadOnlyList<DiagnosisCauseDefinition> Brakes(World world, ContentDatabase content, Character player, Therapy therapy)
        {
            DiagnosisDefinition? diagnosis = content.Diagnosis(therapy.DiagnosisId);
            return diagnosis == null
                ? (IReadOnlyList<DiagnosisCauseDefinition>)Array.Empty<DiagnosisCauseDefinition>()
                : MedicalRecordRules.ActiveCauses(world, content, player, diagnosis).Where(c => c.Factor > 1).ToList();
        }

        /// <summary>Lo que aprendió en sus terapias (idea 74), en el orden en que lo aprendió.</summary>
        public static IReadOnlyList<string> Learned(Character player) =>
            player.Flags.Where(f => f.StartsWith(LearnedPrefix, StringComparison.Ordinal)).OrderBy(f => f, StringComparer.Ordinal).ToList();

        /// <summary>Si puede cambiarse a la psicóloga de esa forma (idea 76): tiene una terapia de otra forma y esa forma es para su previsión.</summary>
        public static bool CanChange(World world, ContentDatabase content, Character player, string formId)
        {
            Therapy? therapy = Current(player);
            return therapy != null && therapy.FormId != formId && Forms(world, content, player).Any(f => f.Id == formId);
        }

        /// <summary>
        /// Se cambia de psicóloga (idea 76, "si no hay química, te cambias"): la terapia de ahora termina
        /// sin la marca de dejarla y empieza otra de esa forma con lo que ya avanzó y sus meses.
        /// </summary>
        public static Therapy Change(World world, ContentDatabase content, Character player, string formId)
        {
            if (!CanChange(world, content, player, formId))
            {
                throw new InvalidOperationException($"No puede cambiarse a la terapia {formId} ahora.");
            }

            Therapy old = Current(player)!;
            old.End = world.Date;
            old.EndReason = Therapy.Changed;
            Character therapist = TherapistFor(world, content, player, formId);
            var therapy = new Therapy(formId, therapist.Id, old.DiagnosisId, world.Date) { Progress = old.Progress };
            therapy.Months.AddRange(old.Months);
            player.Therapies.Add(therapy);
            return therapy;
        }

        /// <summary>Cuánto avanza hoy cada sesión de esa terapia.</summary>
        public static int PerSession(World world, ContentDatabase content, Character player, Therapy therapy, TherapyRulesDefinition rules)
        {
            int causes = Brakes(world, content, player, therapy).Count;
            int support = player.HasFlag(SupportFlag) ? rules.Support : 0;
            return Math.Max(1, rules.ProgressPerSession - (rules.BrakePerCause * causes) + support);
        }

        /// <summary>Suma (o resta) avance a la terapia; con 100 es el alta.</summary>
        public static void Advance(World world, Character player, Therapy therapy, int amount)
        {
            if (!therapy.Active)
            {
                return;
            }

            therapy.Progress = Math.Max(0, Math.Min(100, therapy.Progress + amount));
            if (therapy.Progress >= 100)
            {
                therapy.End = world.Date;
                therapy.EndReason = Therapy.Discharged;
                player.SetFlag(DoneFlag);
                player.ClearFlag(QuitFlag);
                using (player.Because(StatCause.Therapy))
                {
                    player.Stats.Happiness += DoneHappiness;
                }
                world.WriteJournal(player.Id, DoneJournal);
            }
        }

        /// <summary>Deja la terapia a medias: la depresión puede volver (marca <see cref="QuitFlag"/>).</summary>
        public static void Quit(World world, Character player)
        {
            Therapy therapy = Current(player) ?? throw new InvalidOperationException("No tiene una terapia que dejar.");
            therapy.End = world.Date;
            therapy.EndReason = Therapy.Quit;
            player.SetFlag(QuitFlag);
            world.WriteJournal(player.Id, QuitJournal);
        }
    }
}
