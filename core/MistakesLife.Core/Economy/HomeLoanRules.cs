using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Devices;
using MistakesLife.Core.Life;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Pedirle plata a tu gente para salvar tu casa (D7b-3d-3, idea 7 aprobada por Isaias el 12-12-2026). Con el
    /// dividendo atrasado (o ya demandado) le pides a tu mamá, tu papá, tu pareja o un amigo lo que necesitas para
    /// ponerte al día. Presta quien te quiere y confía en ti, y solo si le alcanza con lo que gana; si te dice que
    /// no, no le vuelves a pedir en este atraso. Si presta, pagas al tiro y queda la deuda con esa persona: unos
    /// meses después te pide que le devuelvas (semilla <see cref="SeedId"/>), y si no lo haces la relación cambia.
    /// </summary>
    public static class HomeLoanRules
    {
        public const string SeedId = "semilla.te_prestaron_casa";

        /// <summary>Lo que anota el diario cuando alguien te presta (te escribe esa persona).</summary>
        public const string LentJournal = "diario.remate.prestamo";

        /// <summary>Quien te prestó plata para la casa (te escribe por Mensajito).</summary>
        public const string LenderSender = "prestamista";

        public const string LoanMovement = "movimiento.prestamo_casa";
        public const string RepayMovement = "movimiento.devolver_prestamo_casa";

        /// <summary>Lo que contesta quien le pediste.</summary>
        public enum Answer
        {
            Lent,
            NoTrust,
            CannotAfford,
            NotPossible,
        }

        public static HomeLoanAskDefinition? Definition(ContentDatabase content, Character player) =>
            HomeForeclosureRules.Definition(content, player)?.AskPeople;

        /// <summary>
        /// A quiénes les puedes pedir hoy: tu gente de los lugares del país, viva, adulta, que gana algo (sueldo o
        /// pensión) y a quien no le pediste ya en este atraso. Vacío si no debes nada o ya le debes a alguien.
        /// </summary>
        public static IReadOnlyList<Character> Candidates(World world, ContentDatabase content, Character player)
        {
            HomeLoanAskDefinition? definition = Definition(content, player);
            HomeForeclosure? lawsuit = player.Home?.Foreclosure;
            if (definition == null || player.HomeLoan != null || HomeForeclosureRules.ToCatchUp(content, player) <= 0)
            {
                return Array.Empty<Character>();
            }

            var people = new List<Character>();
            foreach (string role in definition.Roles)
            {
                foreach (Character person in ChatSystem.PeopleAs(world, player, role, definition.MinAge)
                    .Where(p => p.IsAlive && Earns(world, content, p) > 0 && lawsuit?.AskedIds.Contains(p.Id) != true)
                    .OrderByDescending(p => RelationshipRules.Feelings(world, p, player).Affection))
                {
                    if (!people.Any(p => p.Id == person.Id))
                    {
                        people.Add(person);
                    }
                }
            }

            return people;
        }

        /// <summary>
        /// Lo que gana esa persona al mes, en pesos de hoy. Igual que la ayuda para el pie (DownPaymentHelpRules):
        /// quien trabaja gana su sueldo, o el sueldo mediano de su país si trabaja sin una pega del juego; quien
        /// está jubilada, su pensión o, si el juego no la calculó, el sueldo mediano (estimación). Si no trabaja
        /// ni está jubilada, 0.
        /// </summary>
        public static decimal Earns(World world, ContentDatabase content, Character person)
        {
            if (person.WorkStatus == WorkStatus.Retired && person.Job == null)
            {
                if (person.Pension is decimal pension && pension > 0)
                {
                    return pension;
                }

                decimal median = person.Residence == null ? 0 : content.GetCountry(person.Residence.CountryId).Economy?.Housing?.Terms?.WorkerMedianIncome ?? 0;
                return ListingRules.Today(world, person, median);
            }

            return RoommateRules.Income(world, content, person);
        }

        /// <summary>Si es de tu familia cercana (madre, padre o pareja), que presta más meses de lo que gana.</summary>
        public static bool IsFamily(World world, Character player, Character person) =>
            new[] { "madre", "padre", "pareja" }.Any(role => ChatSystem.PeopleAs(world, player, role, 0).Any(p => p.Id == person.Id));

        /// <summary>Lo más que te prestaría esa persona, en pesos de hoy (meses de lo que gana).</summary>
        public static decimal MostLent(World world, ContentDatabase content, Character player, Character person)
        {
            HomeLoanAskDefinition? definition = Definition(content, player);
            if (definition == null)
            {
                return 0;
            }

            double months = IsFamily(world, player, person) ? definition.FamilyMonths : definition.FriendMonths;
            return Math.Round(Earns(world, content, person) * (decimal)months, MidpointRounding.AwayFromZero);
        }

        /// <summary>Qué te contestaría esa persona si le pides lo que necesitas hoy.</summary>
        public static Answer WouldAnswer(World world, ContentDatabase content, Character player, Character person)
        {
            HomeLoanAskDefinition? definition = Definition(content, player);
            decimal amount = HomeForeclosureRules.ToCatchUp(content, player);
            if (definition == null || amount <= 0 || !Candidates(world, content, player).Any(p => p.Id == person.Id))
            {
                return Answer.NotPossible;
            }

            Relationship feelings = RelationshipRules.Feelings(world, person, player);
            if (feelings.Affection < definition.Affection || feelings.Trust < definition.Trust)
            {
                return Answer.NoTrust;
            }

            return MostLent(world, content, player, person) < amount ? Answer.CannotAfford : Answer.Lent;
        }

        /// <summary>
        /// Le pides a esa persona. Si presta: te deposita lo que necesitas, pagas lo atrasado (o todo el juicio), queda
        /// la deuda con ella y se planta la semilla de devolverle. Si no, no le vuelves a pedir en este atraso.
        /// </summary>
        public static Answer Ask(World world, ContentDatabase content, Character player, Character person)
        {
            Answer answer = WouldAnswer(world, content, player, person);
            if (answer == Answer.NotPossible)
            {
                return answer;
            }

            if (answer != Answer.Lent)
            {
                player.Home!.Foreclosure ??= new HomeForeclosure();
                player.Home.Foreclosure.AskedIds.Add(person.Id);
                return answer;
            }

            decimal amount = HomeForeclosureRules.ToCatchUp(content, player);
            double priceIndex = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            player.Move(world.Date, LoanMovement, amount, person.FirstName);
            HomeForeclosureRules.CatchUp(world, content, player);
            player.HomeLoan = new HomeLoan(person.Id, Math.Round(amount / (decimal)priceIndex, 2), world.Date.TotalWeeks);
            world.Seeds.Plant(content.GetSeedType(SeedId).ToSeedDefinition(content), player.Id, world.Date, player.AgeInYears(world.Date), new[] { person.Id });
            world.WriteJournal(player.Id, LentJournal);
            return Answer.Lent;
        }

        /// <summary>Quien te prestó, o null.</summary>
        public static Character? Lender(World world, Character player) =>
            player.HomeLoan is HomeLoan loan && world.TryGetCharacter(loan.PersonId, out Character? person) ? person : null;

        /// <summary>Lo que le debes a quien te prestó, en pesos de hoy (0 si nada).</summary>
        public static decimal Owed(World world, Character player)
        {
            if (player.HomeLoan is not HomeLoan loan)
            {
                return 0;
            }

            double priceIndex = player.Residence == null ? 1 : world.EconomyOf(player.Residence.CountryId)?.PriceIndex ?? 1;
            return PayrollCalculator.ToToday(loan.Amount, priceIndex);
        }

        /// <summary>Le devuelves todo a quien te prestó, si te alcanza. Devuelve si pudo.</summary>
        public static bool Repay(World world, Character player)
        {
            decimal owed = Owed(world, player);
            Character? lender = Lender(world, player);
            if (owed <= 0 || player.Money < owed)
            {
                return false;
            }

            player.Move(world.Date, RepayMovement, -owed, lender?.FirstName ?? string.Empty);
            player.HomeLoan = null;
            return true;
        }

        /// <summary>Se olvida de la deuda (no se la devolviste, o te la perdonó): ya no queda nada que devolver.</summary>
        public static void Forget(Character player) => player.HomeLoan = null;
    }
}
