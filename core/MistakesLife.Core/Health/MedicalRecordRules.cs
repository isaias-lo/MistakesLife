using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// La ficha médica (D8-1): lo que los médicos le dijeron al personaje y los riesgos de sus
    /// hábitos. Los diagnósticos los anota un evento (<c>jugador.anotar_ficha</c>) cuando un médico
    /// los dice; los riesgos se calculan con lo que el jugador ya decidió (salud/ en los paquetes).
    /// Nada se inventa: una ficha vacía dice "sin diagnósticos".
    /// </summary>
    public static class MedicalRecordRules
    {
        /// <summary>Riesgo alto: un hábito que le hace mal.</summary>
        public const string High = "alto";

        /// <summary>Riesgo bajo: el hábito no le hace mal.</summary>
        public const string Low = "bajo";

        /// <summary>
        /// Anota un diagnóstico en su ficha, con quien lo dijo y dónde. Si la última línea de ese
        /// diagnóstico ya dice lo mismo, no repite (la ficha cuenta cambios, no cada visita).
        /// </summary>
        public static void Note(World world, ContentDatabase content, Character character, string diagnosisId, string state, Character? doctor, string? placeId)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (content.Diagnosis(diagnosisId) == null)
            {
                throw new ScriptException($"jugador.anotar_ficha('{diagnosisId}'): ese diagnóstico no existe (packs/*/salud/).");
            }

            if (Array.IndexOf(MedicalEntry.States, state) < 0)
            {
                throw new ScriptException($"jugador.anotar_ficha('{diagnosisId}', '{state}'): ese estado no existe (usa {string.Join(", ", MedicalEntry.States)}).");
            }

            DiagnosisDefinition definition = content.Diagnosis(diagnosisId)!;
            MedicalEntry? last = Latest(character, diagnosisId, world.Date);
            bool again = definition.Acute && last != null && last.Date.TotalWeeks < world.Date.TotalWeeks;
            if (last != null && last.State == state && !again)
            {
                return;
            }

            character.MedicalRecord.Add(new MedicalEntry(diagnosisId, world.Date, state, doctor?.Id, placeId,
                ActiveCauses(world, content, character, definition).Select(c => c.Id).ToList()));
        }

        /// <summary>Las causas de ese diagnóstico que tiene hoy, en el orden del paquete.</summary>
        public static IReadOnlyList<DiagnosisCauseDefinition> ActiveCauses(World world, ContentDatabase content, Character character, DiagnosisDefinition diagnosis)
        {
            if (diagnosis.Causes.Count == 0)
            {
                return Array.Empty<DiagnosisCauseDefinition>();
            }

            var scope = new EventScope(world, content, character, null, readOnly: true);
            return diagnosis.Causes
                .Where(c => c.CompiledWhen != null && c.CompiledWhen.Evaluate(scope).AsBool(c.Id))
                .ToList();
        }

        /// <summary>
        /// Por cuánto se multiplica hoy su riesgo de enfermarse de eso: el producto de las causas que
        /// tiene (1 si no tiene ninguna). Los eventos lo usan con <c>probabilidad_por</c>.
        /// </summary>
        public static double RiskFactor(World world, ContentDatabase content, Character character, string diagnosisId)
        {
            DiagnosisDefinition? diagnosis = content.Diagnosis(diagnosisId);
            if (diagnosis == null)
            {
                throw new ScriptException($"jugador.riesgo_enfermedad('{diagnosisId}'): ese diagnóstico no existe (packs/*/salud/).");
            }

            return ActiveCauses(world, content, character, diagnosis).Aggregate(1.0, (factor, cause) => factor * cause.Factor);
        }

        /// <summary>Cuántas semanas pasaron desde la última vez que le dijeron ese diagnóstico, o null si nunca.</summary>
        public static int? WeeksSince(Character character, string diagnosisId, GameDate now)
        {
            MedicalEntry? last = Latest(character, diagnosisId, now);
            return last == null ? (int?)null : now.WeeksSince(last.Date);
        }

        /// <summary>La última línea de ese diagnóstico hasta esa fecha, o null.</summary>
        public static MedicalEntry? Latest(Character character, string diagnosisId, GameDate until) =>
            character.MedicalRecord.LastOrDefault(e => e.DiagnosisId == diagnosisId && e.Date.TotalWeeks <= until.TotalWeeks);

        /// <summary>
        /// Los diagnósticos que tenía hasta esa fecha, con su última línea, del más antiguo al más
        /// nuevo. Las vidas que tenían un diagnóstico (su marca) antes de existir la ficha lo
        /// muestran primero, sin línea: no se sabe cuándo fue.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<DiagnosisDefinition, MedicalEntry?>> Diagnoses(ContentDatabase content, Character character, GameDate until)
        {
            var list = new List<KeyValuePair<DiagnosisDefinition, MedicalEntry?>>();
            foreach (DiagnosisDefinition diagnosis in content.Diagnoses)
            {
                MedicalEntry? latest = Latest(character, diagnosis.Id, until);
                if (latest != null || (character.HasFlag(diagnosis.Flag) && !character.MedicalRecord.Any(e => e.DiagnosisId == diagnosis.Id)))
                {
                    list.Add(new KeyValuePair<DiagnosisDefinition, MedicalEntry?>(diagnosis, latest));
                }
            }

            return list
                .OrderBy(p => p.Value == null ? -1 : character.MedicalRecord.First(e => e.DiagnosisId == p.Key.Id).Date.TotalWeeks)
                .ThenBy(p => p.Key.Id, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>Cuándo le dieron ese diagnóstico por primera vez, o null si no se sabe.</summary>
        public static GameDate? Since(Character character, string diagnosisId) =>
            character.MedicalRecord.FirstOrDefault(e => e.DiagnosisId == diagnosisId)?.Date;

        /// <summary>
        /// Sus riesgos por hábitos de hoy (id del riesgo → <see cref="High"/> o <see cref="Low"/>),
        /// en el orden de los paquetes: solo los que se miran a su edad.
        /// </summary>
        public static IReadOnlyList<KeyValuePair<HealthRiskDefinition, string>> Risks(World world, ContentDatabase content, Character character)
        {
            var list = new List<KeyValuePair<HealthRiskDefinition, string>>();
            int age = character.AgeInYears(world.Date);
            var scope = new EventScope(world, content, character, null, readOnly: true);
            foreach (HealthRiskDefinition risk in content.HealthRisks)
            {
                if (age < risk.MinAge || risk.CompiledHigh == null)
                {
                    continue;
                }

                bool high = risk.CompiledHigh.Evaluate(scope).AsBool(risk.Id);
                list.Add(new KeyValuePair<HealthRiskDefinition, string>(risk, high ? High : Low));
            }

            return list;
        }
    }
}
