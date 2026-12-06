using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// La hoja del calendario (D15-5e, idea 12 aprobada por Isaias el 05-12-2026): al empezar un
    /// mes, su hoja con lo que trae. Todo sale de tu vida: los cumpleaños de tu gente cercana,
    /// tu propio cumpleaños, las cuotas que te quedan (y las atrasadas), el arriendo que termina
    /// y tu último mes en una pega. Solo mes y año, nunca un día.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas cosas anota la hoja (regla de forma: listas cortas).</summary>
        public const int MonthSheetItems = 4;

        /// <summary>La hoja del mes de ahora.</summary>
        public MonthSheetView MonthSheet()
        {
            World world = Session.World;
            Character player = world.Player;
            GameDate today = world.Date;
            int month = today.Month;
            var bad = new List<(string, string, bool)>();
            var ends = new List<(string, string, bool)>();
            var birthdays = new List<(string, string, bool)>();
            var installments = new List<(string, string, bool)>();

            // Lo atrasado primero: es lo que más pesa.
            foreach (Debt debt in player.Debts.Where(d => d.MonthsLate > 0))
            {
                bad.Add(("cuota", Text("ui.hoja.cuota_atrasada", T(debt.TypeId)), true));
            }

            if (player.Lease != null && player.Lease.MonthsLeft == 1)
            {
                ends.Add(("termina", T("ui.hoja.termina_arriendo"), false));
            }

            if (player.Job?.LeavingWeek is int leaving && new GameDate(leaving).Month == month && new GameDate(leaving).Year == today.Year)
            {
                ends.Add(("termina", T("ui.hoja.termina_trabajo"), false));
            }

            if (player.BirthDate.Month == month && today.Year > player.BirthDate.Year)
            {
                birthdays.Add(("cumple", Text("ui.hoja.tu_cumple", today.Year - player.BirthDate.Year), false));
            }

            foreach (PersonRowView row in People().Close.Where(r => r.IsAlive))
            {
                // Rivales y ex no van en tu calendario.
                RelationshipBond bond = player.Relationships.FirstOrDefault(r => r.OtherId == row.Id)?.Bond ?? RelationshipBond.None;
                if (bond == RelationshipBond.Rival || bond == RelationshipBond.Ex)
                {
                    continue;
                }

                if (world.TryGetCharacter(row.Id, out Character? person) && person.BirthDate.Month == month && today.Year > person.BirthDate.Year)
                {
                    birthdays.Add(("cumple", Text("ui.hoja.cumple", person.FirstName, today.Year - person.BirthDate.Year, row.Relation), false));
                }
            }

            foreach (Debt debt in player.Debts.Where(d => d.MonthsLate == 0 && d.RemainingInstallments > 0))
            {
                installments.Add(("cuota", debt.RemainingInstallments == 1
                    ? Text("ui.hoja.ultima_cuota", T(debt.TypeId))
                    : Text("ui.hoja.cuota", T(debt.TypeId), debt.RemainingInstallments), false));
            }

            List<(string, string, bool)> items = bad.Concat(ends).Concat(birthdays).Concat(installments).Take(MonthSheetItems).ToList();
            int age = player.AgeInYears(today);
            return new MonthSheetView(today.Year.ToString(CultureInfo.InvariantCulture) + "-" + month.ToString(CultureInfo.InvariantCulture),
                UpperFirst(T("ui.mes." + month)), Text("ui.hoja.ano", today.Year, age), T("ui.hoja.este_mes"), items, T("ui.hoja.nada"));
        }

        /// <summary>Un texto que empieza con mayúscula ("Abril").</summary>
        private static string UpperFirst(string text) =>
            text.Length == 0 ? text : char.ToUpper(text[0], CultureInfo.InvariantCulture) + text.Substring(1);
    }
}
