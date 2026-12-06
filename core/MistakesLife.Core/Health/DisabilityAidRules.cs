using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Health
{
    /// <summary>
    /// Las ayudas técnicas de la invalidez (D8-3b parte 3, bocetos aprobados por Isaias el
    /// 05-12-2026, ideas 15 a 17). Con la invalidez aprobada, tu secuela trae ayudas que sirven: una
    /// silla de ruedas, un bastón, una barra de apoyo, una lupa con luz. Adaptar tu pieza es una
    /// decisión tuya: pagar ahora (nueva o usada, a precio de tienda) o postular a la ayuda del
    /// Estado, que es gratis pero pide requisitos, se postula una vez al año y la respuesta llega
    /// meses después. Cada ayuda cambia algo: sin la silla casi no sales de la casa, sin la lupa
    /// rindes menos en la pega, con la barra te caes menos.
    /// </summary>
    public static class DisabilityAidRules
    {
        public const string BoughtJournal = "diario.invalidez.ayuda.compro";
        public const string AppliedJournal = "diario.invalidez.ayuda.postulo";
        public const string ApprovedJournal = "diario.invalidez.ayuda.aprobada";
        public const string RejectedJournal = "diario.invalidez.ayuda.rechazada";

        /// <summary>El movimiento de la cartola al comprarla.</summary>
        public const string BuyMovement = "movimiento.ayuda_tecnica";

        /// <summary>Los motivos de un rechazo de la ayuda del Estado.</summary>
        public const string NoDisabilityReason = "motivo.ayuda.sin_registro";
        public const string IncomeReason = "motivo.ayuda.ingresos";
        public const string QuotaReason = "motivo.ayuda.cupos";

        /// <summary>Las claves de texto que estas reglas usan desde el código.</summary>
        public static readonly string[] TextKeys =
        {
            BoughtJournal, AppliedJournal, ApprovedJournal, RejectedJournal, BuyMovement, NoDisabilityReason, IncomeReason, QuotaReason,
        };

        private static DisabilityRulesDefinition? RulesOf(ContentDatabase content, Character character) =>
            character.Residence == null ? null : content.DisabilityRules(character.Residence.CountryId);

        /// <summary>Si tiene esa ayuda (la compró o se la dio el Estado).</summary>
        public static bool Has(Character character, string aidId) =>
            character.Disability?.Aids.Any(a => a.AidId == aidId && a.Status == DisabilityAidStatus.Have) ?? false;

        /// <summary>Lo que lleva con esa ayuda, o null.</summary>
        public static DisabilityAid? Find(Character character, string aidId) =>
            character.Disability?.Aids.FirstOrDefault(a => a.AidId == aidId);

        /// <summary>La secuela con la que vive: la de su invalidez aprobada, o null.</summary>
        public static DisabilitySequelDefinition? Sequel(ContentDatabase content, Character character)
        {
            if (DisabilityRules.DegreeOf(character) == DisabilityDegree.None)
            {
                return null;
            }

            return RulesOf(content, character)?.Sequels.FirstOrDefault(s => s.Id == character.Disability!.SequelId);
        }

        /// <summary>Las ayudas que sirven para su secuela y su grado (vacío sin invalidez aprobada).</summary>
        public static IReadOnlyList<DisabilityAidDefinition> Options(ContentDatabase content, Character character)
        {
            DisabilityDegree degree = DisabilityRules.DegreeOf(character);
            DisabilityRulesDefinition? rules = RulesOf(content, character);
            if (degree == DisabilityDegree.None || rules == null)
            {
                return Array.Empty<DisabilityAidDefinition>();
            }

            string degreeId = degree == DisabilityDegree.Total ? "total" : "parcial";
            string sequel = character.Disability!.SequelId;
            return rules.Aids.Where(a => a.SequelIds.Contains(sequel) && (a.Degree.Length == 0 || a.Degree == degreeId)).ToList();
        }

        /// <summary>La ayuda del Estado de su país, o null.</summary>
        public static StateAidProgramDefinition? StateAid(ContentDatabase content, Character character) => RulesOf(content, character)?.StateAid;

        /// <summary>El precio de hoy de la ayuda, nueva o usada (0 si no se vende usada).</summary>
        public static decimal PriceToday(World world, Character character, DisabilityAidDefinition aid, bool used)
        {
            decimal price = used ? aid.UsedPrice : aid.Price;
            CountryEconomy? economy = character.Residence == null ? null : world.EconomyOf(character.Residence.CountryId);
            return price <= 0 || economy == null ? price : PayrollCalculator.ToToday(price, economy.PriceIndex);
        }

        private static DisabilityAidDefinition Require(ContentDatabase content, Character character, string aidId) =>
            Options(content, character).FirstOrDefault(a => a.Id == aidId)
            ?? throw new InvalidOperationException($"La ayuda {aidId} no sirve para su secuela.");

        /// <summary>Si la puede comprar ahora: le sirve, no la tiene, no está esperando la respuesta y le alcanza.</summary>
        public static bool CanBuy(World world, ContentDatabase content, Character character, string aidId, bool used)
        {
            DisabilityAidDefinition? aid = Options(content, character).FirstOrDefault(a => a.Id == aidId);
            DisabilityAid? current = Find(character, aidId);
            return aid != null && (!used || aid.UsedPrice > 0)
                && (current == null || current.Status == DisabilityAidStatus.Rejected || current.Status == DisabilityAidStatus.WaitingCall)
                && character.Money >= PriceToday(world, character, aid, used);
        }

        /// <summary>Compra la ayuda, nueva o usada: la paga hoy y la tiene esta semana.</summary>
        public static void Buy(World world, ContentDatabase content, Character character, string aidId, bool used)
        {
            DisabilityAidDefinition aid = Require(content, character, aidId);
            if (!CanBuy(world, content, character, aidId, used))
            {
                throw new InvalidOperationException($"No puede comprar {aidId} ahora.");
            }

            character.Move(world.Date, BuyMovement, -PriceToday(world, character, aid, used), aid.Id);
            DisabilityAid entry = Find(character, aidId) ?? Add(character, aidId, world);
            entry.Way = used ? DisabilityAid.Used : DisabilityAid.New;
            entry.Requested = world.Date;
            entry.Status = DisabilityAidStatus.Have;
            entry.Got = world.Date;
            entry.RejectionReason = string.Empty;
            world.WriteJournal(character.Id, BoughtJournal);
        }

        private static DisabilityAid Add(Character character, string aidId, World world)
        {
            var entry = new DisabilityAid(aidId, DisabilityAid.New, world.Date, DisabilityAidStatus.WaitingCall);
            character.Disability!.Aids.Add(entry);
            return entry;
        }

        /// <summary>Si puede postular la ayuda al Estado: la financia, no la tiene y no está ya postulando.</summary>
        public static bool CanApply(ContentDatabase content, Character character, string aidId)
        {
            DisabilityAidDefinition? aid = Options(content, character).FirstOrDefault(a => a.Id == aidId);
            DisabilityAid? current = Find(character, aidId);
            return aid != null && aid.StateFunded && StateAid(content, character) != null
                && (current == null || current.Status == DisabilityAidStatus.Rejected);
        }

        /// <summary>Si la convocatoria de la ayuda del Estado está abierta este mes.</summary>
        public static bool CallOpen(World world, StateAidProgramDefinition program) => program.ApplicationMonths.Contains(world.Date.Month);

        /// <summary>
        /// Pide la ayuda del Estado: si la convocatoria está abierta postula hoy; si no, queda esperando
        /// que abra (en Chile, en marzo).
        /// </summary>
        public static void Apply(World world, ContentDatabase content, Character character, string aidId)
        {
            Require(content, character, aidId);
            StateAidProgramDefinition program = StateAid(content, character) ?? throw new InvalidOperationException("Su país no tiene ayuda del Estado.");
            if (!CanApply(content, character, aidId))
            {
                throw new InvalidOperationException($"No puede postular {aidId}.");
            }

            DisabilityAid entry = Find(character, aidId) ?? Add(character, aidId, world);
            entry.Way = DisabilityAid.State;
            entry.Requested = world.Date;
            entry.Status = DisabilityAidStatus.WaitingCall;
            entry.Applied = null;
            entry.RejectionReason = string.Empty;
            if (CallOpen(world, program))
            {
                Submit(world, character, entry);
            }
        }

        private static void Submit(World world, Character character, DisabilityAid entry)
        {
            entry.Status = DisabilityAidStatus.Applied;
            entry.Applied = world.Date;
            world.WriteJournal(character.Id, AppliedJournal);
        }

        /// <summary>
        /// La semana de las ayudas: al abrir la convocatoria postulan las que esperaban, y en el mes de
        /// la respuesta llega lo que decidió el Estado.
        /// </summary>
        public static void Advance(World world, ContentDatabase content, Character character)
        {
            Disability? disability = character.Disability;
            StateAidProgramDefinition? program = StateAid(content, character);
            if (disability == null || program == null || disability.Aids.Count == 0)
            {
                return;
            }

            foreach (DisabilityAid entry in disability.Aids)
            {
                if (entry.Status == DisabilityAidStatus.WaitingCall && entry.Way == DisabilityAid.State && CallOpen(world, program))
                {
                    Submit(world, character, entry);
                }
                else if (entry.Status == DisabilityAidStatus.Applied && world.Date.Month == program.AnswerMonth && world.Date.IsFirstWeekOfMonth
                    && entry.Applied.HasValue && entry.Applied.Value.Year == world.Date.Year)
                {
                    Decide(world, content, character, program, entry);
                }
            }
        }

        /// <summary>
        /// La parte de los que trabajan en el país que gana menos que su ingreso al mes (sueldo y
        /// pensión): con eso se estima su tramo del Registro Social de Hogares. 0 si el país no tiene
        /// los tramos de ingresos.
        /// </summary>
        public static double IncomeShare(ContentDatabase content, Character character)
        {
            string? countryId = character.Residence?.CountryId;
            IncomeDistributionDefinition? incomes = countryId == null ? null : content.GetCountry(countryId).Economy?.IncomeDistribution;
            if (incomes == null)
            {
                return 0;
            }

            decimal income = (character.Job?.BaseSalary ?? 0) + (character.Disability?.Status == DisabilityStatus.Approved ? character.Disability.Pension : 0);
            return IncomeRankRules.ShareBelow(incomes, income);
        }

        private static void Decide(World world, ContentDatabase content, Character character, StateAidProgramDefinition program, DisabilityAid entry)
        {
            string reason = string.Empty;
            if (DisabilityRules.DegreeOf(character) == DisabilityDegree.None)
            {
                reason = NoDisabilityReason;
            }
            else if (IncomeShare(content, character) > program.IncomeShare)
            {
                reason = IncomeReason;
            }
            else
            {
                GameRandom random = world.Random.Fork($"invalidez.ayuda.{character.Id}.{entry.AidId}.{entry.Applied!.Value.TotalWeeks}");
                if (!random.Chance(program.Approval))
                {
                    reason = QuotaReason;
                }
            }

            if (reason.Length > 0)
            {
                entry.Status = DisabilityAidStatus.Rejected;
                entry.RejectionReason = reason;
                world.WriteJournal(character.Id, RejectedJournal);
                return;
            }

            entry.Status = DisabilityAidStatus.Have;
            entry.Got = world.Date;
            world.WriteJournal(character.Id, ApprovedJournal);
        }

        /// <summary>
        /// Si un momento no pasa porque le falta una ayuda: sin la silla (o el bastón) casi no sale de
        /// la casa, así que los momentos de la plaza, la micro o el carrete no le tocan.
        /// </summary>
        public static bool Holds(ContentDatabase content, Character character, EventDefinition ev)
        {
            if (ev.Place == null || character.Disability == null)
            {
                return false;
            }

            foreach (DisabilityAidDefinition aid in Options(content, character))
            {
                if (aid.HeldPlaces.Contains(ev.Place) && !Has(character, aid.Id))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Cuánto rinde menos en la pega cada mes por las ayudas que le faltan.</summary>
        public static int WorkPenalty(ContentDatabase content, Character character) =>
            character.Disability == null ? 0 : Options(content, character).Where(a => !Has(character, a.Id)).Sum(a => a.WorkPenalty);

        /// <summary>
        /// El riesgo de caerse en la casa este año, de 0 a 1: el de su secuela, bajado por las ayudas
        /// que tiene (la barra de apoyo). 0 sin invalidez aprobada.
        /// </summary>
        public static double HomeFallRisk(ContentDatabase content, Character character)
        {
            DisabilitySequelDefinition? sequel = Sequel(content, character);
            if (sequel == null)
            {
                return 0;
            }

            double risk = sequel.YearlyFallRisk;
            foreach (DisabilityAidDefinition aid in Options(content, character))
            {
                if (aid.FallReduction > 0 && Has(character, aid.Id))
                {
                    risk *= 1 - aid.FallReduction;
                }
            }

            return risk;
        }

        /// <summary>Las fichas de lo que vuelve a poder gracias a las ayudas que tiene.</summary>
        public static IReadOnlyList<string> Restored(ContentDatabase content, Character character) =>
            Options(content, character).Where(a => a.Restores.Length > 0 && Has(character, a.Id)).Select(a => a.Restores).Distinct().ToList();
    }
}
