using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// Los estados del jugador con su causa (D15-5, idea 11 aprobada por Isaias el 05-12-2026):
    /// lo que hoy le mueve las barras, uno por uno, sacado de las mismas reglas que las mueven.
    /// <list type="bullet">
    /// <item>La energía: la pega, los estudios, los hijos chicos y la enfermedad (<see cref="EnergyRules"/>).</item>
    /// <item>El horario: cada actividad que suma o resta, por las veces que está en la semana (<see cref="RoutineRules"/>).</item>
    /// <item>El presupuesto: cada gasto elegido que da o quita algo este mes (<see cref="HouseholdChoiceRules"/>).</item>
    /// <item>Estar en rojo, que baja el ánimo cada mes (<see cref="ExpenseSystem"/>), y el duelo, que le pone techo al ánimo y a la energía (<see cref="GriefRules"/>).</item>
    /// </list>
    /// El tiempo se cuenta en meses (regla de Isaias del 05-12-2026): desde cuándo lo tiene lo
    /// anota <see cref="StatusSystem"/> cada mes.
    /// </summary>
    public static class StatusRules
    {
        /// <summary>Los tipos de estado.</summary>
        public static readonly string[] Kinds = { "trabajo", "estudios", "hijos_chicos", "enfermedad", "cansancio", "horario", "gasto", "en_rojo", "duelo" };

        /// <summary>
        /// Estados que se agravan (idea 33, aprobada por Isaias el 06-12-2026): si el cansancio sigue,
        /// a los 2 meses ya estás "cansado" y a los 6 "agotado", y conviene ver a un médico.
        /// </summary>
        public const int TiredMonths = 2;

        /// <summary>Desde cuántos meses seguidos de cansancio estás agotado (idea 33).</summary>
        public const int ExhaustedMonths = 6;

        /// <summary>
        /// La etapa del cansancio según los meses que lleva: 0 recién empieza (poca energía), 1 cansado,
        /// 2 agotado. Se cuenta en meses del calendario, nunca en días.
        /// </summary>
        public static int TiredStage(int months) => months >= ExhaustedMonths ? 2 : months >= TiredMonths ? 1 : 0;

        /// <summary>Las barras que se mueven con puntos contados (las demás, de a un punto al mes).</summary>
        public static readonly string[] Counted = { "felicidad", "inteligencia", "energia" };

        /// <summary>Cómo se llama en las barras lo que el horario y los gastos llaman "animo", "mente"...</summary>
        private static readonly (string Key, string Bar, int Factor)[] Contributions =
        {
            ("energia", "energia", 1),
            ("animo", "felicidad", 2),
            ("mente", "inteligencia", 2),
            ("salud", "salud", 1),
            ("apariencia", "apariencia", 1),
        };

        /// <summary>Los estados de hoy, del que más pesa al que menos.</summary>
        public static IReadOnlyList<LifeStatus> Current(World world, ContentDatabase content, Character character)
        {
            var statuses = new List<LifeStatus>();
            if (!character.IsAlive)
            {
                return statuses;
            }

            GameDate today = world.Date;
            if (character.Job != null)
            {
                Add(statuses, character, "trabajo", "trabajo", null, null, today.AddWeeks(-MonthsToWeeks(character.Job.MonthsInJob)),
                    new StatusEffect("energia", -EnergyRules.Work));
            }

            if (character.Studies != null)
            {
                Add(statuses, character, "estudios", "estudios", character.Studies.CareerId, null, null,
                    new StatusEffect("energia", -EnergyRules.Studies));
            }

            List<Character> small = CustodyRules.MinorChildren(world, character)
                .Where(c => CustodyRules.LivesWith(world, c, character) && c.AgeInYears(today) < EnergyRules.SmallChildAge)
                .OrderByDescending(c => c.BirthDate.TotalWeeks).ThenBy(c => c.Id).ToList();
            if (small.Count > 0)
            {
                // El estado se cuenta desde que llegó el mayor de los chicos y dura hasta que el menor cumpla 6.
                int points = EnergyRules.FirstSmallChild + ((small.Count - 1) * EnergyRules.OtherSmallChild);
                Add(statuses, character, "hijos_chicos", "hijos_chicos", null, small[0].Id, small[small.Count - 1].BirthDate,
                    new StatusEffect("energia", -points));
            }

            if (character.Stats.Health < EnergyRules.SickBelow)
            {
                Add(statuses, character, "enfermedad", "enfermedad", null, null, null,
                    new StatusEffect("energia", -((EnergyRules.SickBelow - character.Stats.Health) / 2)));
            }

            if (character.Stats.Energy < EnergyRules.TiredBelow)
            {
                // El cansancio (idea 33): con poca energía rindes menos en el estudio y la pega (EnergyRules.TiredPenalty).
                Add(statuses, character, "cansancio", "cansancio", null, null, null,
                    new StatusEffect("inteligencia", -Math.Max(1, EnergyRules.TiredPenalty(character))));
            }

            Routine? routine = character.Routine;
            if (routine != null)
            {
                foreach (string id in routine.Slots.Where(s => s != null).Select(s => s!).Distinct().OrderBy(s => s, StringComparer.Ordinal))
                {
                    ActivityDefinition? activity = content.Activity(id);
                    if (activity == null || !RoutineRules.IsAvailable(world, content, character, activity))
                    {
                        continue;
                    }

                    int times = routine.Count(id);
                    List<StatusEffect> effects = Contributions
                        .Select(c => new StatusEffect(c.Bar, activity.Contribution(c.Key) * times * c.Factor))
                        .Where(e => e.Points != 0).ToList();
                    Add(statuses, character, "horario." + id, "horario", id, null, null, effects.ToArray());
                }
            }

            int month = today.Month;
            foreach (ActiveChoice choice in HouseholdChoiceRules.Active(world, content, character))
            {
                List<StatusEffect> effects = Contributions
                    .Select(c => new StatusEffect(c.Bar, choice.Choice.Contribution(c.Key, month) * c.Factor))
                    .Where(e => e.Points != 0).ToList();
                GameDate? since = character.BudgetSince.TryGetValue(choice.ItemId, out int week) ? new GameDate(week) : (GameDate?)null;
                Add(statuses, character, "gasto." + choice.OptionId, "gasto", choice.OptionId, null, since, effects.ToArray());
            }

            if (character.Money < 0 && character.MonthsInRed > 0 && character.Residence != null)
            {
                int happiness = content.GetCountry(character.Residence.CountryId).Economy?.Expenses?.HappinessInRed ?? 0;
                if (happiness > 0)
                {
                    Add(statuses, character, "en_rojo", "en_rojo", null, null, today.AddWeeks(-MonthsToWeeks(character.MonthsInRed - 1)),
                        new StatusEffect("felicidad", -happiness));
                }
            }

            foreach (Grief grief in character.Griefs.OrderByDescending(g => g.Since.TotalWeeks).ThenBy(g => g.PersonId))
            {
                int pain = GriefRules.Pain(grief, today);
                if (pain <= 0)
                {
                    continue;
                }

                Add(statuses, character, "duelo." + grief.PersonId, "duelo", grief.Relation, grief.PersonId, grief.Since,
                    new StatusEffect("felicidad", -(int)(pain * GriefRules.HappinessPerPain)),
                    new StatusEffect("energia", -(int)(pain * GriefRules.EnergyPerPain)));
            }

            // OrderByDescending es estable: con el mismo peso, queda el orden de arriba.
            return statuses.OrderByDescending(s => s.Weight).ToList();
        }

        /// <summary>Cuándo se le pasa el duelo si nada lo acorta más.</summary>
        public static GameDate GriefEnds(Grief grief) =>
            grief.Since.AddWeeks(Math.Max(1, GriefRules.DurationWeeks(grief.Weight) - grief.ReliefWeeks));

        /// <summary>Meses enteros entre dos fechas (por el mes del calendario, no por semanas).</summary>
        public static int MonthsBetween(GameDate from, GameDate to) =>
            Math.Max(0, ((to.Year - from.Year) * 12) + to.Month - from.Month);

        private static int MonthsToWeeks(int months) => (int)Math.Round(Math.Max(0, months) * GameDate.WeeksPerYear / 12.0, MidpointRounding.AwayFromZero);

        private static void Add(List<LifeStatus> statuses, Character character, string id, string kind, string? subject, int? personId, GameDate? since, params StatusEffect[] effects)
        {
            if (effects.Length == 0)
            {
                return;
            }

            // Si la regla no sabe desde cuándo, vale lo que anotó StatusSystem.
            if (since == null && character.StatusSince.TryGetValue(id, out int week))
            {
                since = new GameDate(week);
            }

            List<StatusEffect> ordered = effects.OrderByDescending(e => Math.Abs(e.Points)).ToList();
            statuses.Add(new LifeStatus(id, kind, subject, personId, since, ordered));
        }
    }
}
