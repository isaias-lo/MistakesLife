using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// "¿Cómo la pagas?" (D7b-1c, camino aprobado por Isaias el 29-11-2026 y el 30-11-2026): recién
    /// cuando eligió la casa decide cómo pagarla. Al contado, si le alcanza con lo que tiene, o con
    /// crédito hipotecario: elige el pie y los años y pide la preaprobación a uno o más bancos. Cada
    /// banco contesta días después por correo, con el motivo si dice que no; si dice que sí, el tiempo
    /// se detiene (llega el correo a la casa) y puede seguir con ese banco. Los bancos y sus tasas
    /// salen de <c>economia.vivienda.comprar.bancos</c>.
    /// </summary>
    public static class MortgageRules
    {
        /// <summary>Lo que se guarda en <see cref="HomePurchase.PaidWith"/> si la paga al contado.</summary>
        public const string Cash = "contado";

        /// <summary>Lo que contesta el banco cuando sí presta.</summary>
        public const string Approved = "aprobado";

        /// <summary>Los motivos de rechazo, en el orden en que los revisa el banco.</summary>
        public static readonly string[] Refusals = { "deudas", "contrato", "antiguedad", "puntaje", "pie", "renta" };

        /// <summary>El lugar del momento en que llega la preaprobación: tu casa, leyendo el correo.</summary>
        public const string AnswerPlace = "lugar.casa";

        /// <summary>Cuántas semanas espera el momento de la preaprobación antes de darlo por visto.</summary>
        public const int MissedWeeks = 3;

        /// <summary>La línea del diario con lo que contestó un banco: "diario.casa.banco.pacifico.aprobado".</summary>
        public static string Journal(string bankId, string result) => "diario.casa.banco." + Short(bankId) + "." + result;

        /// <summary>Los bancos del país que dan créditos hipotecarios, en el orden del paquete.</summary>
        public static IReadOnlyList<MortgageBankDefinition> Banks(ContentDatabase content, Character player) =>
            PurchaseRules.Terms(content, player)?.Banks ?? new List<MortgageBankDefinition>();

        /// <summary>El aviso de la casa elegida, armado con el precio acordado (para cotizarla aunque el aviso ya no esté).</summary>
        public static SaleListing ListingOf(HomePurchase purchase) =>
            new SaleListing(purchase.ListingId, purchase.CommuneId, purchase.TypeId, purchase.AgreedUnitPrice, purchase.BaseCommonFees, purchase.Floor);

        /// <summary>Si puede decidir cómo pagarla: ya eligió la casa y no ha decidido.</summary>
        public static bool CanDecide(Character player) => player.HomePurchase?.Stage == HomePurchaseStage.Chosen;

        /// <summary>Lo que cuesta al contado: el precio acordado más los gastos de compra, en pesos de hoy.</summary>
        public static decimal CashPrice(World world, ContentDatabase content, Character player)
        {
            HomePurchase purchase = player.HomePurchase ?? throw new InvalidOperationException("No está viendo ninguna casa.");
            PurchaseTermsDefinition terms = PurchaseRules.Terms(content, player)!;
            PurchaseQuote quote = PurchaseRules.Quote(world, content, player, ListingOf(purchase), 1, terms.ListingTermYears);
            return quote.Price + quote.Costs;
        }

        /// <summary>Si le alcanza para pagarla al contado con la plata de la cuenta y sus ahorros.</summary>
        public static bool CanPayCash(World world, ContentDatabase content, Character player) =>
            CanDecide(player) && PurchaseRules.Savings(player) >= CashPrice(world, content, player);

        /// <summary>La paga al contado: queda decidido; la plata sale al firmar en la notaría (D7b-2).</summary>
        public static void PayCash(World world, ContentDatabase content, Character player)
        {
            if (!CanPayCash(world, content, player))
            {
                throw new InvalidOperationException("No le alcanza para pagarla al contado (o no ha elegido casa).");
            }

            player.HomePurchase!.PaidWith = Cash;
            player.HomePurchase.Stage = HomePurchaseStage.Financed;
        }

        /// <summary>El crédito con ese pie y esos años en ese banco: el dividendo con su tasa.</summary>
        public static PurchaseQuote Quote(World world, ContentDatabase content, Character player, MortgageBankDefinition bank, double downShare, int years) =>
            PurchaseRules.Quote(world, content, player, ListingOf(player.HomePurchase ?? throw new InvalidOperationException("No está viendo ninguna casa.")),
                downShare, years, RateOf(player, bank));

        /// <summary>La línea del diario cuando decide pedir el crédito entre los dos.</summary>
        public const string WithPartnerJournal = "diario.casa.suma_pareja";

        /// <summary>
        /// La pareja con la que podría pedir el crédito entre los dos (D7b-1d-4): el país lo permite
        /// (<c>suma_pareja</c>), viven juntos y ella o él tiene un ingreso. Null si no se puede.
        /// </summary>
        public static Character? PartnerToAdd(World world, ContentDatabase content, Character player)
        {
            if (PurchaseRules.Terms(content, player)?.AddsPartner != true || !Life.CoupleRules.LivesWithPartner(world, player))
            {
                return null;
            }

            Character partner = world.GetCharacter(player.PartnerId!.Value);
            return RoommateRules.Income(world, content, partner) > 0 ? partner : null;
        }

        /// <summary>Lo que suma el sueldo de su pareja al crédito de la casa que eligió: 0 si no lo sumó o ya no se puede.</summary>
        public static decimal PartnerIncome(World world, ContentDatabase content, Character player) =>
            player.HomePurchase?.WithPartner == true && PartnerToAdd(world, content, player) is Character partner
                ? RoommateRules.Income(world, content, partner)
                : 0;

        /// <summary>
        /// Suma (o deja de sumar) el sueldo de su pareja al crédito. No se puede cambiar mientras hay
        /// bancos revisando: lo que revisan es lo que se pidió.
        /// </summary>
        public static void SetWithPartner(World world, ContentDatabase content, Character player, bool withPartner)
        {
            if (!CanDecide(player))
            {
                throw new InvalidOperationException("Primero tiene que elegir una casa.");
            }

            HomePurchase purchase = player.HomePurchase!;
            if (purchase.Requests.Any(r => r.Result == null))
            {
                throw new InvalidOperationException("Ya hay bancos revisando: espera que contesten.");
            }

            if (withPartner && PartnerToAdd(world, content, player) == null)
            {
                throw new InvalidOperationException("No tiene una pareja con la que pedir el crédito.");
            }

            if (withPartner && !purchase.WithPartner)
            {
                world.WriteJournal(player.Id, WithPartnerJournal);
            }

            purchase.WithPartner = withPartner;
        }

        /// <summary>Si le pagan el sueldo en ese banco: trabaja con contrato y su cuenta está ahí.</summary>
        public static bool SalaryIn(Character player, MortgageBankDefinition bank) =>
            player.Job?.Kind == JobKind.Employee && player.Account?.BankId == bank.BankId;

        /// <summary>
        /// La tasa que ese banco le cobra a esta persona por la casa que eligió: la general, o la más
        /// baja de las rebajas que le tocan (sueldo en el banco, vivienda en las comunas del banco).
        /// </summary>
        public static double RateOf(Character player, MortgageBankDefinition bank)
        {
            double rate = bank.AnnualRate;
            if (bank.SalaryRate is double salary && SalaryIn(player, bank))
            {
                rate = Math.Min(rate, salary);
            }

            if (bank.LocalRate is double local && player.HomePurchase != null && bank.LocalCommunes.Contains(player.HomePurchase.CommuneId))
            {
                rate = Math.Min(rate, local);
            }

            return rate;
        }

        /// <summary>
        /// Cuánto sería esa cuota en pesos en unos años si los precios siguen subiendo como en los
        /// últimos 12 meses (el crédito se ajusta por inflación: la cuota en la unidad no cambia).
        /// </summary>
        public static decimal PaymentLater(World world, Character player, decimal payment, int years)
        {
            double inflation = Math.Max(0, world.EconomyOf(player.Residence!.CountryId)?.InflationLast12Months ?? 0);
            return Math.Round(payment * (decimal)Math.Pow(1 + inflation, years), 0, MidpointRounding.AwayFromZero);
        }

        /// <summary>Si ya le pidió la preaprobación a ese banco (para esta casa).</summary>
        public static MortgageRequest? RequestTo(Character player, string bankId) =>
            player.HomePurchase?.Requests.FirstOrDefault(r => r.BankId == bankId);

        /// <summary>
        /// Pide la preaprobación con ese pie y esos años a esos bancos (los que todavía no le contestan
        /// por esta casa). Cada uno contesta en 1 a sus semanas de respuesta. El pie y los años quedan
        /// para todas las preaprobaciones de esta casa.
        /// </summary>
        public static void Request(World world, ContentDatabase content, Character player, double downShare, int years, IReadOnlyList<string> bankIds)
        {
            if (!CanDecide(player))
            {
                throw new InvalidOperationException("Primero tiene que elegir una casa.");
            }

            PurchaseTermsDefinition terms = PurchaseRules.Terms(content, player)!;
            if (downShare < terms.MinDownPayment || downShare > 1 || !terms.TermsYears.Contains(years))
            {
                throw new ArgumentException($"El pie va desde {terms.MinDownPayment} y los años son {string.Join(", ", terms.TermsYears)}.");
            }

            if (bankIds.Count == 0)
            {
                throw new ArgumentException("Hay que elegir al menos un banco.", nameof(bankIds));
            }

            HomePurchase purchase = player.HomePurchase!;
            if (purchase.Requests.Any(r => r.Result == null) && (purchase.DownShare != downShare || purchase.Years != years))
            {
                throw new InvalidOperationException("Ya hay bancos revisando otro pie o plazo: espera que contesten.");
            }

            purchase.DownShare = downShare;
            purchase.Years = years;
            foreach (string bankId in bankIds)
            {
                MortgageBankDefinition bank = Banks(content, player).FirstOrDefault(b => b.BankId == bankId)
                    ?? throw new ArgumentException($"{bankId} no da créditos hipotecarios.", nameof(bankIds));
                MortgageRequest? before = RequestTo(player, bankId);
                if (before != null && (before.Result == null || before.Result == Approved))
                {
                    throw new InvalidOperationException($"{bankId} ya está revisando (o ya aprobó) el crédito de esta casa.");
                }

                if (before != null)
                {
                    // Volver a pedirle a un banco que dijo que no: con otro pie o más ahorros puede cambiar.
                    purchase.Requests.Remove(before);
                }

                GameRandom random = world.Random.Fork($"casa.banco.{player.Id}.{purchase.ListingId}.{bankId}.{world.Date.TotalWeeks}");
                purchase.Requests.Add(new MortgageRequest(bankId, world.Date.AddWeeks(random.NextInt(1, bank.AnswerWeeks + 1))));
            }
        }

        /// <summary>
        /// Lo que contestaría hoy ese banco: "aprobado", o el primer motivo de rechazo en el orden en
        /// que revisa (deudas atrasadas o en DICOM, contrato, meses en el trabajo, puntaje, pie, sueldo).
        /// </summary>
        public static string Evaluate(World world, ContentDatabase content, Character player, MortgageBankDefinition bank, double downShare, int years)
        {
            PurchaseQuote quote = Quote(world, content, player, bank, downShare, years);
            IReadOnlyList<KeyValuePair<PurchaseRules.Requirement, bool>> check = PurchaseRules.Check(content, player, quote);
            bool Met(PurchaseRules.Requirement requirement) => check.First(c => c.Key == requirement).Value;
            if (player.Delinquent || player.Debts.Any(d => d.MonthsLate > 0))
            {
                return "deudas";
            }

            if (player.Job == null || player.Job.Kind == JobKind.Informal || (bank.NeedsContract && player.Job.Kind != JobKind.Employee))
            {
                return "contrato";
            }

            if (!Met(PurchaseRules.Requirement.Seniority))
            {
                return "antiguedad";
            }

            if (ScoreOf(content, player) < bank.MinScore)
            {
                return "puntaje";
            }

            if (!Met(PurchaseRules.Requirement.DownPayment))
            {
                return "pie";
            }

            return Met(PurchaseRules.Requirement.Income) ? Approved : "renta";
        }

        /// <summary>
        /// La semana en que contestan los bancos: lo que dice cada uno se anota en el diario (y llega
        /// su correo). Devuelve cuántos contestaron.
        /// </summary>
        public static int Answer(World world, ContentDatabase content, Character player)
        {
            HomePurchase? purchase = player.HomePurchase;
            if (purchase == null || purchase.Stage != HomePurchaseStage.Chosen || purchase.DownShare == null || purchase.Years == null)
            {
                return 0;
            }

            int answered = 0;
            foreach (MortgageRequest request in purchase.Requests.Where(r => r.Result == null && r.AnswerDate.TotalWeeks <= world.Date.TotalWeeks).ToList())
            {
                MortgageBankDefinition? bank = Banks(content, player).FirstOrDefault(b => b.BankId == request.BankId);
                if (bank == null)
                {
                    purchase.Requests.Remove(request);
                    continue;
                }

                request.Result = Evaluate(world, content, player, bank, purchase.DownShare.Value, purchase.Years.Value);
                world.WriteJournal(player.Id, Journal(bank.BankId, request.Result));
                answered++;
            }

            // El momento de la preaprobación que no alcanzó a pasar se da por visto: el correo ya llegó.
            foreach (MortgageRequest late in purchase.Requests.Where(r => r.Result == Approved && !r.Seen && world.Date.WeeksSince(r.AnswerDate) > MissedWeeks))
            {
                late.Seen = true;
            }

            return answered;
        }

        /// <summary>Si esta semana tiene una preaprobación nueva que todavía no vio (detiene el tiempo).</summary>
        public static bool IsDue(Character player) =>
            player.HomePurchase?.Stage == HomePurchaseStage.Chosen
            && player.HomePurchase.Requests.Any(r => r.Result == Approved && !r.Seen);

        /// <summary>Los bancos que le aprobaron el crédito de esta casa, el de menor tasa primero.</summary>
        public static IReadOnlyList<MortgageBankDefinition> ApprovedBanks(ContentDatabase content, Character player) =>
            Banks(content, player)
                .Where(b => RequestTo(player, b.BankId)?.Result == Approved)
                .OrderBy(b => RateOf(player, b))
                .ToList();

        /// <summary>Ya leyó las preaprobaciones nuevas (el momento pasó): no vuelven a detener el tiempo.</summary>
        public static void MarkSeen(Character player)
        {
            foreach (MortgageRequest request in player.HomePurchase?.Requests ?? new List<MortgageRequest>())
            {
                if (request.Result != null)
                {
                    request.Seen = true;
                }
            }
        }

        /// <summary>
        /// Sigue con el crédito de ese banco (o, sin banco, con el de menor tasa de los que le aprobaron):
        /// queda decidido cómo la paga; lo que sigue son los papeles (D7b-2).
        /// </summary>
        public static void Accept(ContentDatabase content, Character player, string? bankId = null)
        {
            if (!CanDecide(player))
            {
                throw new InvalidOperationException("Primero tiene que elegir una casa.");
            }

            MortgageBankDefinition bank = (bankId == null
                    ? ApprovedBanks(content, player).FirstOrDefault()
                    : ApprovedBanks(content, player).FirstOrDefault(b => b.BankId == bankId))
                ?? throw new InvalidOperationException("Ningún banco le aprobó ese crédito.");
            MarkSeen(player);
            player.HomePurchase!.PaidWith = bank.BankId;
            player.HomePurchase.Stage = HomePurchaseStage.Financed;
        }

        /// <summary>Su puntaje de crédito (el inicial del país si todavía no tiene cuenta).</summary>
        public static int ScoreOf(ContentDatabase content, Character player)
        {
            BanksDefinition? banks = BankRules.BanksFor(content, player);
            return player.Account != null && player.Account.CreditScore > 0
                ? player.Account.CreditScore
                : banks?.Score?.Initial ?? CreditScoreRules.Max;
        }

        private static string Short(string bankId)
        {
            int dot = bankId.LastIndexOf('.');
            return dot < 0 ? bankId : bankId.Substring(dot + 1);
        }
    }
}
