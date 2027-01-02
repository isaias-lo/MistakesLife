using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Events;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Scripting;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Lo que se deja pasar no se olvida (B3, aprobado por Isaias el 27-12-2026): si el jugador aguanta una enfermedad
    /// en vez de ir al médico, cada mes puede pasarse sola, seguir y bajarle la salud, o complicarse hasta urgencia. Nunca
    /// tranca el juego: el aviso queda puesto y él decide cuándo ir.
    /// </summary>
    public static class UntreatedRules
    {
        /// <summary>Con esta salud o menos, una enfermedad sin tratar termina en urgencia aunque no se complique sola.</summary>
        public const int EmergencyHealth = 15;

        /// <summary>El texto de lo que se siente con una enfermedad, sin nombrarla (<c>diagnostico.resfrio.sintoma</c>).</summary>
        public const string SymptomSuffix = ".sintoma";

        /// <summary>Lo que se anota el primer mes que sigue mal: tu gente lo nota.</summary>
        public const string StillSickJournal = "diario.salud.sigues_mal";

        /// <summary>Deja pasar esa enfermedad. Si ya arrastraba otra, se queda con la que tiene hace más tiempo.</summary>
        public static void Ignore(World world, ContentDatabase content, Character character, string diagnosisId)
        {
            if (content.Diagnosis(diagnosisId)?.Untreated == null)
            {
                throw new ScriptException($"jugador.dejar_pasar('{diagnosisId}'): ese diagnóstico no existe o no dice qué pasa sin tratarlo (sin_tratar).");
            }

            character.Untreated ??= new UntreatedIllness(diagnosisId, world.Date);
        }

        /// <summary>Se atiende: un médico le pone nombre, queda en su ficha con sus causas y deja de empeorar.</summary>
        public static void Treat(World world, ContentDatabase content, Character character, Character? doctor, string? placeId)
        {
            UntreatedIllness? illness = character.Untreated;
            if (illness == null)
            {
                return;
            }

            MedicalRecordRules.Note(world, content, character, illness.DiagnosisId, MedicalEntry.Treated, doctor, placeId);
            character.Untreated = null;
        }

        /// <summary>Lo que pasa al empezar cada mes con una enfermedad sin tratar.</summary>
        public static void Month(World world, ContentDatabase content, Character character)
        {
            UntreatedIllness? illness = character.Untreated;
            UntreatedDefinition? rules = illness == null ? null : content.Diagnosis(illness.DiagnosisId)?.Untreated;
            if (illness == null || rules == null)
            {
                character.Untreated = null;
                return;
            }

            if (illness.Serious)
            {
                return;
            }

            GameRandom random = world.Random.Fork("sin_tratar." + character.Id + "." + world.Date.TotalWeeks);
            if (random.Chance(rules.ComplicationAt(character.AgeInYears(world.Date))))
            {
                illness.Serious = true;
                return;
            }

            if (random.Chance(rules.Heals))
            {
                character.Untreated = null;
                return;
            }

            illness.Months++;
            using (character.Because(StatCause.Untreated))
            {
                character.Stats.Health -= rules.HealthPerMonth;
            }

            illness.Serious = character.Stats.Health <= EmergencyHealth;
            if (illness.Months == 1)
            {
                world.WriteJournal(character.Id, StillSickJournal);
            }
        }
    }
}
