using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Life
{
    /// <summary>
    /// El tiempo libre del mes (acordado con Isaias el 12-12-2026; antes "tardes libres", D3):
    /// cuántas cosas para ti puede hacer el jugador este mes. Sale de su vida, no de un horario:
    /// el país dice cuánto tiene un mes sin nada encima (<see cref="FreeTimeDefinition.Base"/>) y
    /// cuánto se lleva cada cosa (la pega, el colegio, el viaje, los hijos chicos, la casa). Lo
    /// que paga cada mes para ganar tiempo (súper a domicilio, ayuda en la casa, jardín) se lo
    /// devuelve (<c>"aporta": {"tiempo_libre": n}</c> en los servicios). Queda entre el mínimo y el
    /// tope del país. El tiempo dice cuántas cosas haces; la energía, qué tan bien te salen.
    /// </summary>
    public static class FreeTimeRules
    {
        /// <summary>Lo más que un país puede poner de tope (un tiempo libre es una salida, una tarde para ti).</summary>
        public const int MaxPerMonth = 12;

        /// <summary>La clave con que un servicio devuelve tiempo libre ("aporta").</summary>
        public const string GainKey = "tiempo_libre";

        /// <summary>El mes de una fecha, como un solo número (año y mes).</summary>
        public static int MonthKey(GameDate date) => (date.Year * 12) + date.Month;

        /// <summary>Los tiempos libres de este mes (0 si todavía no tiene horario, antes del colegio).</summary>
        public static int Total(World world, ContentDatabase content, Character character) =>
            Breakdown(world, content, character).Total;

        /// <summary>De dónde salen sus tiempos libres este mes: la base, lo que se lleva y lo que devuelve.</summary>
        public static FreeTimeBreakdown Breakdown(World world, ContentDatabase content, Character character)
        {
            FreeTimeDefinition? rules = character.Residence == null ? null : content.GetCountry(character.Residence.CountryId).FreeTime;
            if (character.Routine == null || rules == null)
            {
                return FreeTimeBreakdown.None;
            }

            var scope = new EventScope(world, content, character, null, readOnly: true);
            var takes = new List<FreeTimeLine>();
            var gives = new List<FreeTimeLine>();
            foreach (FreeTimeCauseDefinition cause in rules.Causes)
            {
                if (cause.CompiledAmount == null || (cause.CompiledConditions != null && !cause.CompiledConditions.IsTrue(scope)))
                {
                    continue;
                }

                int amount = (int)Math.Round(cause.CompiledAmount.Evaluate(scope).AsNumber("cuanto de " + cause.Id));
                if (amount > 0)
                {
                    takes.Add(new FreeTimeLine(cause.Id, cause.Icon, -amount));
                }
                else if (amount < 0)
                {
                    // Una causa con cuanto negativo devuelve tiempo (dejar las redes, Vitrina parte 3).
                    gives.Add(new FreeTimeLine(cause.Id, cause.Icon, -amount));
                }
            }

            int month = world.Date.Month;
            foreach (ActiveChoice choice in HouseholdChoiceRules.Active(world, content, character))
            {
                int amount = choice.Choice.Contribution(GainKey, month);
                if (amount != 0)
                {
                    string icon = ServiceRules.ServicesFor(content, character).FirstOrDefault(s => s.Id == choice.ItemId)?.Icon ?? string.Empty;
                    gives.Add(new FreeTimeLine(choice.OptionId, icon, amount, choice.ItemId));
                }
            }

            return new FreeTimeBreakdown(rules.Base, rules.Min, rules.Max,
                takes.OrderBy(t => t.Amount).ToList(), gives.OrderByDescending(g => g.Amount).ToList());
        }

        /// <summary>Lo que ya usó este mes (nada si lo último que usó fue de otro mes).</summary>
        public static FreeTime? ThisMonth(World world, Character character) =>
            character.FreeTime != null && character.FreeTime.MonthKey == MonthKey(world.Date) ? character.FreeTime : null;

        /// <summary>Los tiempos libres que le quedan este mes.</summary>
        public static int Left(World world, ContentDatabase content, Character character) =>
            Math.Max(0, Total(world, content, character) - (ThisMonth(world, character)?.Used ?? 0));

        /// <summary>Gasta tiempo libre de este mes en lo que hizo (<paramref name="doneKey"/>).</summary>
        public static void Spend(World world, Character character, int afternoons, string doneKey)
        {
            FreeTime month = ThisMonth(world, character) ?? new FreeTime(MonthKey(world.Date));
            character.FreeTime = month;
            month.Used += afternoons;
            month.Done.Add(doneKey);
        }
    }
}
