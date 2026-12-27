using System;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Pagar la cuota de tu casa entre los dos (D7b-3d-4, salida "Sumar el sueldo de tu pareja" de los bocetos
    /// aprobados por Isaias el 12-12-2026). Tu pareja, si viven juntos y tiene un ingreso, pone su parte cada mes
    /// justo antes de que el banco cobre. Acepta con lo mismo que pide el país para firmar el crédito contigo
    /// (<see cref="PartnerLoanRules"/>): cuánto te quiere y cuánto confía en ti. Nunca pone más de la parte de su
    /// sueldo que el banco permite para una cuota. Si dejan de vivir juntos o se queda sin ingreso, vuelves a
    /// pagarla completa y el banco te avisa.
    /// </summary>
    public static class HomePartnerPayRules
    {
        /// <summary>Lo que anota el diario cuando tu pareja acepta pagar contigo (te escribe por Mensajito).</summary>
        public const string PaysJournal = "diario.remate.pareja_paga";

        /// <summary>Lo que anota el diario cuando tu pareja deja de pagar su parte (correo del banco).</summary>
        public const string StopsJournal = "diario.remate.pareja_deja";

        public const string PaysMovement = "movimiento.pareja_paga_cuota";

        /// <summary>Si puedes pedirle a tu pareja que pague contigo, y si no, por qué.</summary>
        public enum Refusal
        {
            None,

            /// <summary>El país no lo tiene, no hay crédito o no vives con una pareja que gane plata.</summary>
            NotPossible,

            /// <summary>Ya paga contigo.</summary>
            AlreadyPays,

            /// <summary>Te dijo que no hace poco.</summary>
            AskedRecently,
        }

        /// <summary>La pareja que podría pagar contigo, o null.</summary>
        public static Character? Partner(World world, ContentDatabase content, Character player) =>
            (HomeForeclosureRules.Definition(content, player)?.PartnerShare ?? 0) > 0
                && player.Home != null && player.Home.Foreclosure?.Auctioned != true && HomeKeysRules.Mortgage(content, player) != null
                ? PartnerLoanRules.Partner(world, content, player)
                : null;

        /// <summary>Si tu pareja está pagando la cuota contigo.</summary>
        public static bool Pays(World world, ContentDatabase content, Character player) =>
            player.Home?.PartnerPaysId is int id && Partner(world, content, player)?.Id == id;

        /// <summary>Lo que pondría tu pareja de una cuota: su parte, sin pasar del tope de su sueldo.</summary>
        public static decimal Share(World world, ContentDatabase content, Character player, decimal installment)
        {
            Character? partner = Partner(world, content, player);
            if (partner == null)
            {
                return 0;
            }

            decimal half = installment * (decimal)HomeForeclosureRules.Definition(content, player)!.PartnerShare;
            decimal cap = RoommateRules.Income(world, content, partner) * (decimal)PurchaseRules.Terms(content, player)!.MaxPaymentShare;
            return Math.Round(Math.Min(half, cap), 0, MidpointRounding.AwayFromZero);
        }

        /// <summary>Por qué no le puedes pedir hoy (None si puedes).</summary>
        public static Refusal WhyNot(World world, ContentDatabase content, Character player)
        {
            if (Partner(world, content, player) == null)
            {
                return Refusal.NotPossible;
            }

            if (Pays(world, content, player))
            {
                return Refusal.AlreadyPays;
            }

            return player.Home!.PartnerRefusedWeek is int week && world.Date.TotalWeeks - week < PartnerLoanRules.Definition(content, player)!.RetryWeeks
                ? Refusal.AskedRecently
                : Refusal.None;
        }

        /// <summary>Le pides que pague la cuota contigo. Devuelve si aceptó.</summary>
        public static bool Ask(World world, ContentDatabase content, Character player)
        {
            if (WhyNot(world, content, player) != Refusal.None)
            {
                return false;
            }

            OwnedHome home = player.Home!;
            Character partner = Partner(world, content, player)!;
            if (!PartnerLoanRules.Agrees(world, content, player, partner))
            {
                home.PartnerRefusedWeek = world.Date.TotalWeeks;
                return false;
            }

            home.PartnerRefusedWeek = null;
            home.PartnerPaysId = partner.Id;
            world.WriteJournal(player.Id, PaysJournal);
            return true;
        }

        /// <summary>
        /// El mes de la cuota, justo antes de cobrarla: tu pareja deposita su parte si con ella alcanza para
        /// pagarla (si no alcanza, no se cobra nada y no pone nada). Si ya no viven juntos o no gana, se termina.
        /// </summary>
        public static void BeforeDividend(World world, ContentDatabase content, Character player, Debt debt, decimal dividend)
        {
            OwnedHome? home = player.Home;
            if (home?.PartnerPaysId == null || HomeKeysRules.Mortgage(content, player) != debt)
            {
                return;
            }

            if (!Pays(world, content, player))
            {
                home.PartnerPaysId = null;
                world.WriteJournal(player.Id, StopsJournal);
                return;
            }

            decimal share = Share(world, content, player, dividend);
            if (share > 0 && player.Money + share >= dividend)
            {
                player.Move(world.Date, PaysMovement, share, world.GetCharacter(home.PartnerPaysId.Value).FirstName);
            }
        }
    }
}
