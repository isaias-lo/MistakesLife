using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Work
{
    /// <summary>
    /// Los contratos a plazo fijo (paso 1b de "el jugador decide, la máquina no"): al entrar a un
    /// trabajo con contrato se decide si es indefinido o a plazo fijo, con las proporciones del país
    /// (<see cref="FixedTermContractsDefinition"/>). Al vencer, te renuevan o no según tu desempeño
    /// y cómo anda la economía; la renovación que la ley ya no permite a plazo fijo lo vuelve
    /// indefinido. Lo que pasa después lo cuentan los momentos, con estas marcas:
    /// <see cref="RenewedFlag"/>, <see cref="PermanentFlag"/> y <see cref="NotRenewedFlag"/>.
    /// </summary>
    public static class ContractRules
    {
        /// <summary>Te renovaron el plazo fijo (el momento lo cuenta y la borra).</summary>
        public const string RenewedFlag = "contrato.renovado";

        /// <summary>Tu contrato pasó a indefinido por la renovación que la ley ya no deja a plazo fijo.</summary>
        public const string PermanentFlag = "contrato.indefinido";

        /// <summary>No te renovaron: el momento que la lee te deja sin trabajo.</summary>
        public const string NotRenewedFlag = "contrato.no_renovado";

        /// <summary>Las reglas de contratos del país donde vive, o null si ahí todo contrato es indefinido.</summary>
        public static FixedTermContractsDefinition? Rules(ContentDatabase content, Character character) =>
            character.Residence == null ? null : content.GetCountry(character.Residence.CountryId).Economy?.Contracts;

        /// <summary>
        /// Decide el contrato de un trabajo nuevo con contrato (una sola vez por trabajo; los trabajos
        /// de partidas guardadas antes del paso 1b ya vienen decididos, indefinidos).
        /// </summary>
        public static void Decide(World world, ContentDatabase content, Character character) =>
            Decide(world, content, Rules(content, character), character);

        /// <summary>Lo mismo, con esas reglas (las pruebas usan reglas propias).</summary>
        public static void Decide(World world, ContentDatabase content, FixedTermContractsDefinition? rules, Character character)
        {
            Job? job = character.Job;
            if (job == null || job.ContractSet)
            {
                return;
            }

            job.ContractSet = true;
            if (rules == null || job.Kind != JobKind.Employee || ByWork(content, job))
            {
                return;
            }

            GameRandom random = world.Random.Fork("contrato." + character.Id + "." + world.Date.TotalWeeks);
            double share = character.AgeInYears(world.Date) < rules.YoungAge ? rules.YoungShare : rules.Share;
            if (random.NextDouble() < share)
            {
                job.ContractEndMonth = job.MonthsInJob + random.Pick(rules.MonthsFor(character.AgeInYears(world.Date)));
            }
        }

        /// <summary>
        /// Si su plazo fijo venció este mes: le renuevan (otro plazo, o indefinido si la ley ya no deja
        /// renovarlo a plazo fijo) o no, y deja la marca para el momento que lo cuenta.
        /// </summary>
        public static void CheckEnd(World world, ContentDatabase content, Character character) =>
            CheckEnd(world, content, Rules(content, character), character);

        /// <summary>Lo mismo, con esas reglas (las pruebas usan reglas propias).</summary>
        public static void CheckEnd(World world, ContentDatabase content, FixedTermContractsDefinition? rules, Character character)
        {
            Job? job = character.Job;
            if (job == null || job.ContractEndMonth is not int end || job.MonthsInJob < end || rules == null)
            {
                return;
            }

            GameRandom random = world.Random.Fork("contrato.vence." + character.Id + "." + world.Date.TotalWeeks);
            if (random.NextDouble() >= RenewalChance(world, content, rules, character, job))
            {
                job.ContractEndMonth = null;
                character.SetFlag(NotRenewedFlag);
                return;
            }

            if (job.ContractRenewals >= rules.MaxRenewals)
            {
                job.ContractEndMonth = null;
                character.SetFlag(PermanentFlag);
                return;
            }

            job.ContractRenewals++;
            job.ContractEndMonth = job.MonthsInJob + random.Pick(rules.MonthsFor(character.AgeInYears(world.Date)));
            character.SetFlag(RenewedFlag);
        }

        /// <summary>La probabilidad de que le renueven: el tramo de su desempeño, por cómo anda la economía.</summary>
        public static double RenewalChance(World world, ContentDatabase content, FixedTermContractsDefinition rules, Character character, Job job)
        {
            double chance = rules.Renewal[rules.Renewal.Count - 1].Probability;
            foreach (RenewalBandDefinition band in rules.Renewal)
            {
                if (band.PerformanceBelow == null || job.Performance < band.PerformanceBelow.Value)
                {
                    chance = band.Probability;
                    break;
                }
            }

            string? countryId = character.Residence?.CountryId;
            string? phaseId = countryId == null ? null : world.EconomyOf(countryId)?.PhaseId;
            chance *= (phaseId == null ? null : content.GetCountry(countryId!).Economy?.Cycle?.Phase(phaseId))?.RenewalFactor ?? 1;

            return Math.Min(1, Math.Max(0, chance));
        }

        /// <summary>Meses que le quedan a su plazo fijo (0 si vence este mes), o null si no tiene plazo fijo.</summary>
        public static int? MonthsLeft(Job? job) =>
            job?.ContractEndMonth is int end ? Math.Max(0, end - job.MonthsInJob) : (int?)null;

        private static bool ByWork(ContentDatabase content, Job job)
        {
            string? areaId = job.Position?.AreaId;
            return areaId != null && content.TryGetCareerArea(areaId, out CareerAreaDefinition? area)
                && content.GetCareer(area!.CareerId).ContractByWork;
        }
    }
}
