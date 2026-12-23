using System;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// El seguro de cesantía del crédito hipotecario (D7b-3d-3, idea 3 aprobada por Isaias el 12-12-2026). Lo
    /// contratas con tu crédito al día y pagas una prima cada mes junto con el dividendo. Si te despiden sin culpa
    /// tuya de una pega con contrato (no si renuncias), pasada la carencia y con unos meses en esa pega, la
    /// aseguradora paga tus dividendos hasta un tope por cada vez que quedas sin pega. Si no te alcanza para la
    /// prima, el seguro se cae. Lo llama <see cref="DebtSystem"/> justo antes de cobrar el dividendo, con el monto ya calculado.
    /// </summary>
    public static class MortgageInsuranceRules
    {
        /// <summary>Lo que anota el diario cuando contratas el seguro (correo de la aseguradora).</summary>
        public const string ContractedJournal = "diario.remate.seguro_contratado";

        /// <summary>Lo que anota el diario cuando el seguro empieza a pagar tus dividendos (correo de la aseguradora).</summary>
        public const string PaysJournal = "diario.remate.seguro_paga";

        /// <summary>Lo que anota el diario cuando el seguro se cae por no pagar la prima (correo de la aseguradora).</summary>
        public const string LapsedJournal = "diario.remate.seguro_caido";

        public const string PremiumMovement = "movimiento.prima_seguro_cesantia";
        public const string PaysMovement = "movimiento.seguro_cesantia_dividendo";

        public static MortgageInsuranceDefinition? Definition(ContentDatabase content, Character player) =>
            HomeForeclosureRules.Definition(content, player)?.Insurance;

        /// <summary>Si tiene el seguro contratado.</summary>
        public static bool IsInsured(Character player) => player.Home?.InsuredSince != null;

        /// <summary>La prima de cada mes en pesos de hoy (0 sin crédito o sin seguro en el país).</summary>
        public static decimal Premium(ContentDatabase content, Character player)
        {
            MortgageInsuranceDefinition? definition = Definition(content, player);
            return definition == null ? 0 : Math.Round(HomeForeclosureRules.Installment(content, player) * (decimal)definition.Premium, MidpointRounding.AwayFromZero);
        }

        /// <summary>Si lo puede contratar hoy: hay seguro en su país, tiene crédito, está al día y no lo tiene.</summary>
        public static bool CanContract(ContentDatabase content, Character player)
        {
            Debt? debt = HomeKeysRules.Mortgage(content, player);
            return Definition(content, player) != null && debt != null && debt.MonthsLate == 0 && player.Home?.Foreclosure == null && !IsInsured(player);
        }

        /// <summary>Contrata el seguro (empieza a cubrir pasada la carencia).</summary>
        public static bool Contract(World world, ContentDatabase content, Character player)
        {
            if (!CanContract(content, player))
            {
                return false;
            }

            player.Home!.InsuredSince = world.Date.TotalWeeks;
            player.Home.InsuranceClaimWeek = null;
            player.Home.InsurancePaid = 0;
            world.WriteJournal(player.Id, ContractedJournal);
            return true;
        }

        /// <summary>Lo deja de pagar (se termina al tiro).</summary>
        public static void Cancel(Character player)
        {
            if (player.Home != null)
            {
                player.Home.InsuredSince = null;
            }
        }

        /// <summary>Los meses que le quedan de carencia (0 si ya cubre o no lo tiene).</summary>
        public static int WaitingMonthsLeft(World world, ContentDatabase content, Character player)
        {
            MortgageInsuranceDefinition? definition = Definition(content, player);
            if (definition == null || player.Home?.InsuredSince is not int since)
            {
                return 0;
            }

            int months = (world.Date.TotalWeeks - since) * 12 / GameDate.WeeksPerYear;
            return Math.Max(0, definition.WaitingMonths - months);
        }

        /// <summary>
        /// Si este mes el seguro paga el dividendo: lo tiene, pasó la carencia, está sin pega desde un despido sin
        /// culpa suya de una pega con contrato en la que llevaba los meses pedidos, y no se gastó el tope de esta cesantía.
        /// </summary>
        public static bool Covers(World world, ContentDatabase content, Character player)
        {
            MortgageInsuranceDefinition? definition = Definition(content, player);
            OwnedHome? home = player.Home;
            Job? last = player.LastJob;
            UnemploymentClaim? claim = player.UnemploymentClaim;
            if (definition == null || home?.InsuredSince is not int since || player.Job != null || last == null || claim == null
                || last.Kind != JobKind.Employee || last.MonthsInJob < definition.MonthsInJob || !definition.Flags.Any(player.HasFlag))
            {
                return false;
            }

            // La cesantía tiene que empezar después de la carencia.
            int waitingWeeks = definition.WaitingMonths * GameDate.WeeksPerYear / 12;
            if (claim.Start.TotalWeeks < since + waitingWeeks)
            {
                return false;
            }

            int paid = home.InsuranceClaimWeek == claim.Start.TotalWeeks ? home.InsurancePaid : 0;
            return paid < definition.Dividends;
        }

        /// <summary>Cuántos dividendos le quedan por pagar al seguro en esta cesantía (0 si no cubre).</summary>
        public static int DividendsLeft(World world, ContentDatabase content, Character player)
        {
            MortgageInsuranceDefinition? definition = Definition(content, player);
            OwnedHome? home = player.Home;
            if (definition == null || home == null || !Covers(world, content, player))
            {
                return 0;
            }

            int paid = home.InsuranceClaimWeek == player.UnemploymentClaim!.Start.TotalWeeks ? home.InsurancePaid : 0;
            return definition.Dividends - paid;
        }

        /// <summary>
        /// El mes del seguro, justo antes de cobrar el dividendo: si cubre, la aseguradora deposita el dividendo (con
        /// sus seguros) para que se pague; si no, cobra la prima, y si no le alcanza el seguro se cae.
        /// </summary>
        public static void BeforeDividend(World world, ContentDatabase content, Character player, Debt debt, decimal dividend)
        {
            OwnedHome? home = player.Home;
            if (home?.InsuredSince == null || HomeKeysRules.Mortgage(content, player) != debt)
            {
                return;
            }

            if (Covers(world, content, player))
            {
                int start = player.UnemploymentClaim!.Start.TotalWeeks;
                if (home.InsuranceClaimWeek != start)
                {
                    home.InsuranceClaimWeek = start;
                    home.InsurancePaid = 0;
                    world.WriteJournal(player.Id, PaysJournal);
                }

                home.InsurancePaid++;
                player.Move(world.Date, PaysMovement, dividend, debt.TypeId);
                return;
            }

            decimal premium = Premium(content, player);
            if (player.Money < premium)
            {
                home.InsuredSince = null;
                world.WriteJournal(player.Id, LapsedJournal);
                return;
            }

            player.Move(world.Date, PremiumMovement, -premium, debt.TypeId);
        }
    }
}
