using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Economy
{
    /// <summary>
    /// Las llaves y la mudanza (D7b-2a-3, bocetos D7b-2 aprobados por Isaias el 05-12-2026), después del
    /// INSCRITO (<see cref="SigningRules"/>):
    /// <list type="number">
    /// <item>El crédito hipotecario: el banco paga a los dueños el día de la firma y desde el mes
    /// siguiente se paga el dividendo, en UF, con sus seguros (una deuda de "economia.deudas").</item>
    /// <item>Las llaves: unas semanas después del INSCRITO, el corredor te las entrega en tu casa vacía
    /// (un momento con <c>"fecha": "tramite_casa"</c>). Desde ahí la casa es tuya
    /// (<see cref="Character.Home"/>) y pagas sus gastos comunes, vivas ahí o no.</item>
    /// <item>El arriendo: si arriendas, el contrato pide avisar con unos meses. Si avisaste a tiempo te
    /// mudas sin pagar de más; si no, eliges entre mudarte ya pagando los meses de aviso que faltan o
    /// esperar a que se cumpla el aviso (pagando el arriendo y el dividendo a la vez).</item>
    /// </list>
    /// </summary>
    public static class HomeKeysRules
    {
        /// <summary>La decisión de los papeles el día de las llaves.</summary>
        public const string KeysStep = "llaves";

        /// <summary>Lo que se paga del arriendo cuando te vas sin cumplir el aviso.</summary>
        public const string NoticeMovement = "movimiento.aviso_arriendo";

        public const string KeysJournal = "diario.casa.llaves";
        public const string MovedJournal = "diario.casa.mudanza";
        public const string NoticeJournal = "diario.casa.aviso_arriendo";
        public const string NoticeReminderJournal = "diario.casa.avisar_arriendo";

        /// <summary>Las líneas del diario de las llaves y la mudanza (para revisar que tengan texto y quien las escuche).</summary>
        public static readonly string[] Journals = { KeysJournal, MovedJournal, NoticeJournal, NoticeReminderJournal, CommonFeesDebtJournal, DampJournal, NoiseJournal };

        /// <summary>Lo que la casa escondía, cuando aparece (D7b-2a-4).</summary>
        public const string CommonFeesDebtJournal = "diario.casa.deuda_gastos_comunes";
        public const string DampJournal = "diario.casa.humedad";
        public const string NoiseJournal = "diario.casa.ruido";
        public const string CommonFeesDebtMovement = "movimiento.deuda_gastos_comunes";
        public const string DampMovement = "movimiento.arreglo_humedad";

        /// <summary>La multa por dejar el alquiler antes de que termine el contrato (Argentina, D7b-2b).</summary>
        public const string BreakMovement = "movimiento.rescision_alquiler";

        /// <summary>Los textos de las llaves, la mudanza y el arriendo en "Mis trámites" (para revisar que existan).</summary>
        public static readonly string[] TextKeys =
        {
            NoticeMovement, CommonFeesDebtMovement, DampMovement, BreakMovement, "ui.tramites.arriendo.multa", "ui.tramites.llaves", "ui.tramites.llaves.detalle", "ui.tramites.llaves.dia", "ui.tramites.llaves.hoy", "ui.tramites.llaves.tienes",
            "ui.tramites.mudanza", "ui.tramites.mudanza.detalle", "ui.tramites.mudanza.dia", "ui.tramites.mudanza.vives", "ui.tramites.arriendo",
            "ui.tramites.arriendo.pide", "ui.tramites.arriendo.avisaste", "ui.tramites.arriendo.cumplido", "ui.tramites.arriendo.pagarias",
            "ui.tramites.arriendo.avisar", "ui.tramites.dividendo", "ui.tramites.dividendo.desde", "ui.tramites.nota.tuya", "ui.mitecho.estado.tuya",
            "ui.mitecho.estado.te_mudas", "ui.mitecho.ya_tienes_casa", "ui.ficha.casa_propia",
        };

        /// <summary>Las semanas de un mes, para contar los meses de aviso.</summary>
        private const double WeeksPerMonth = GameDate.WeeksPerYear / 12.0;

        /// <summary>La casa que es suya, o null.</summary>
        public static OwnedHome? HomeOf(Character player) => player.Home;

        /// <summary>Si vive en su casa propia.</summary>
        public static bool LivesInOwnHome(Character player) => player.Home?.LivesThere == true;

        /// <summary>
        /// Con el INSCRITO, el corredor fija el día de las llaves: unas semanas después, cuando el banco
        /// ya pagó a los dueños. Lo llama <see cref="SigningRules"/> al llegar la inscripción.
        /// </summary>
        public static void Schedule(World world, ContentDatabase content, Character player)
        {
            HomePaperwork paperwork = PaperworkRules.Of(player) ?? throw new InvalidOperationException("No está haciendo los papeles de ninguna casa.");
            PaperworkDefinition definition = PaperworkRules.Definition(content, player)!;
            GameRandom random = world.Random.Fork($"casa.llaves.{player.Id}.{player.HomePurchase!.ListingId}");
            paperwork.KeysDate = world.Date.AddWeeks(Between(random, definition.KeysWeeks));
            paperwork.Pending = KeysStep;
            paperwork.PendingSince = paperwork.KeysDate;
        }

        /// <summary>
        /// Al firmar la escritura con crédito, el banco presta y empieza el dividendo: una deuda en UF
        /// (reajustable) con la tasa que le dio su banco y los años que eligió. Sin crédito no hace nada.
        /// </summary>
        public static void StartMortgage(World world, ContentDatabase content, Character player)
        {
            HomePurchase purchase = player.HomePurchase ?? throw new InvalidOperationException("No está comprando ninguna casa.");
            string? debtId = PaperworkRules.Definition(content, player)?.MortgageDebt;
            DebtTypeDefinition? type = debtId == null ? null : content.GetCountry(player.Residence!.CountryId).Economy?.Debts?.Type(debtId);
            decimal units = purchase.Paperwork?.LoanUnits ?? 0;
            if (type == null || !PaperworkRules.WithLoan(player) || units <= 0 || player.Debts.Any(d => d.TypeId == type.Id))
            {
                return;
            }

            MortgageBankDefinition? bank = MortgageRules.Banks(content, player).FirstOrDefault(b => b.BankId == purchase.PaidWith);
            double rate = bank == null ? PurchaseRules.Terms(content, player)!.AnnualRate : MortgageRules.RateOf(player, bank);
            int years = purchase.Years ?? PurchaseRules.Terms(content, player)!.ListingTermYears;
            decimal balance = Math.Round(units * PurchaseRules.UnitValue(world, content, player), MidpointRounding.AwayFromZero);
            double priceIndex = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            player.AddDebt(new Debt(type.Id, balance, years * 12, priceIndex) { AnnualRate = rate });
        }

        /// <summary>El crédito hipotecario de su casa, o null si la pagó al contado o ya lo terminó de pagar.</summary>
        public static Debt? Mortgage(ContentDatabase content, Character player)
        {
            string? debtId = PaperworkRules.Definition(content, player)?.MortgageDebt;
            return debtId == null ? null : player.Debts.FirstOrDefault(d => d.TypeId == debtId && d.Balance > 0);
        }

        /// <summary>Lo que paga al mes de dividendo, con sus seguros, a precios de hoy (0 sin crédito).</summary>
        public static decimal Dividend(World world, ContentDatabase content, Character player)
        {
            Debt? debt = Mortgage(content, player);
            DebtTypeDefinition? type = debt == null ? null : content.GetCountry(player.Residence!.CountryId).Economy?.Debts?.Type(debt.TypeId);
            if (debt == null || type == null)
            {
                return 0;
            }

            // La cuota del mes que viene: la deuda suma su reajuste y su interés antes de cobrarla.
            double priceIndex = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            var next = new Debt(debt.TypeId, Math.Round(debt.Balance * (1 + (decimal)DebtSystem.MonthlyRateOf(debt, type)), MidpointRounding.AwayFromZero),
                debt.RemainingInstallments, priceIndex) { AnnualRate = debt.AnnualRate };
            return DebtSystem.PaymentOf(next, type, priceIndex);
        }

        /// <summary>Si el contrato de su país pide meses de aviso (Chile); en Argentina no hay aviso, hay multa por irse antes.</summary>
        public static bool HasNoticeMonths(ContentDatabase content, Character player) =>
            (PaperworkRules.Definition(content, player)?.LeaseNoticeMonths ?? 0) > 0;

        /// <summary>Con cuántas semanas hay que avisarle al arrendador (los meses del contrato).</summary>
        public static int NoticeWeeks(ContentDatabase content, Character player) =>
            (int)Math.Ceiling((PaperworkRules.Definition(content, player)?.LeaseNoticeMonths ?? 0) * WeeksPerMonth);

        /// <summary>Si puede avisarle al arrendador que se va: arrienda, no ha avisado y ya firmó la promesa (o ya tiene las llaves).</summary>
        public static bool CanGiveNotice(Character player) =>
            player.Lease != null && player.Lease.NoticeGivenOn == null
            && (player.HomePurchase?.Paperwork?.PromiseSigned == true || (player.Home != null && !player.Home.LivesThere));

        /// <summary>Le avisa al arrendador que se va: desde hoy corren los meses de aviso del contrato.</summary>
        public static void GiveNotice(World world, ContentDatabase content, Character player)
        {
            if (!CanGiveNotice(player))
            {
                throw new InvalidOperationException("No arrienda, ya avisó o todavía no firma la promesa de su casa.");
            }

            player.Lease!.NoticeGivenOn = world.Date;
            world.WriteJournal(player.Id, NoticeJournal);
        }

        /// <summary>La semana en que se cumple el aviso que dio, o null si no ha avisado.</summary>
        public static GameDate? NoticeEnds(ContentDatabase content, Character player) =>
            player.Lease?.NoticeGivenOn is GameDate given ? given.AddWeeks(NoticeWeeks(content, player)) : (GameDate?)null;

        /// <summary>Cuántos meses de arriendo tendría que pagar si se va hoy: los del aviso que faltan por cumplirse.</summary>
        public static int MonthsToPay(World world, ContentDatabase content, Character player)
        {
            if (player.Lease == null)
            {
                return 0;
            }

            int months = PaperworkRules.Definition(content, player)?.LeaseNoticeMonths ?? 0;
            if (NoticeEnds(content, player) is GameDate ends)
            {
                int weeksLeft = ends.WeeksSince(world.Date);
                return weeksLeft <= 0 ? 0 : Math.Min(months, (int)Math.Ceiling(weeksLeft / WeeksPerMonth));
            }

            return months;
        }

        /// <summary>Lo que pagaría de arriendo si se va hoy, a precios de hoy (su parte, si lo comparte).</summary>
        public static decimal NoticeCost(World world, ContentDatabase content, Character player)
        {
            double priceIndex = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            double breakShare = PaperworkRules.Definition(content, player)?.LeaseBreakShare ?? 0;
            if (breakShare > 0 && player.Lease != null)
            {
                // Argentina (art. 1221): te puedes ir cuando quieras pagando una parte de lo que falta del contrato.
                return Math.Round((decimal)breakShare * player.Lease.MonthsLeft * ExpenseSystem.RentShare(world, content, player, priceIndex), 0, MidpointRounding.AwayFromZero);
            }

            int months = MonthsToPay(world, content, player);
            if (months == 0)
            {
                return 0;
            }

            return months * ExpenseSystem.RentShare(world, content, player, priceIndex);
        }

        /// <summary>Si el día de las llaves puede esperar a que se cumpla el aviso (arrienda y todavía le faltan meses).</summary>
        public static bool CanWaitForNotice(World world, ContentDatabase content, Character player) =>
            player.Lease != null && MonthsToPay(world, content, player) > 0;

        /// <summary>
        /// Recibe las llaves: la casa pasa a ser suya. Si <paramref name="moveNow"/>, se muda hoy; si no, se
        /// muda cuando se cumpla el aviso de su arriendo (y le avisa al arrendador hoy si no lo había hecho).
        /// </summary>
        public static void TakeKeys(World world, ContentDatabase content, Character player, bool moveNow)
        {
            HomePurchase purchase = player.HomePurchase ?? throw new InvalidOperationException("No está comprando ninguna casa.");
            HomePaperwork paperwork = purchase.Paperwork ?? throw new InvalidOperationException("Su casa no tiene papeles.");
            if (!paperwork.Registered)
            {
                throw new InvalidOperationException("Las llaves se entregan después del INSCRITO.");
            }

            paperwork.Pending = null;
            paperwork.PendingSince = null;
            player.Home = new OwnedHome(purchase, world.Date);
            player.HomePurchase = null;
            world.WriteJournal(player.Id, KeysJournal);
            PayCommonFeesDebt(world, content, player);
            if (moveNow || !CanWaitForNotice(world, content, player))
            {
                MoveIn(world, content, player);
                return;
            }

            if (player.Lease!.NoticeGivenOn == null)
            {
                GiveNotice(world, content, player);
            }

            player.Home.MoveDate = NoticeEnds(content, player);
        }

        /// <summary>Si tiene su casa y todavía no vive ahí (puede mudarse cuando quiera, salvo que la tenga arrendada, D7b-3b).</summary>
        public static bool CanMoveIn(Character player) => player.Home != null && !player.Home.LivesThere && !HomeRentalRules.IsRented(player);

        /// <summary>
        /// Se muda a su casa: deja el arriendo (paga los meses de aviso que falten y le devuelven la
        /// garantía), se cambia de comuna con su pareja y sus hijos, y conoce a sus vecinos nuevos.
        /// </summary>
        public static void MoveIn(World world, ContentDatabase content, Character player)
        {
            OwnedHome home = player.Home ?? throw new InvalidOperationException("No tiene casa propia.");
            if (home.LivesThere || HomeRentalRules.IsRented(player))
            {
                return;
            }

            // Si la tenía publicada para arrendarla, saca el aviso (D7b-3b).
            HomeRentalRules.Unlist(player);
            if (player.Lease != null)
            {
                decimal cost = NoticeCost(world, content, player);
                if (cost > 0)
                {
                    player.Move(world.Date, HasNoticeMonths(content, player) ? NoticeMovement : BreakMovement, -cost, player.Lease.TypeId);
                }

                player.Lease.ClearRoommates();
                HousingRules.Leave(world.Date, player);
            }

            ListingRules.MoveTo(world, content, player, home.CommuneId);
            player.SetFlag(HousingRules.LivesOnOwnFlag);
            home.LivesThere = true;
            home.MoveDate = null;
            home.MovedOn = world.Date;
            NeighborRules.MoveIn(world, content, player);
            world.WriteJournal(player.Id, MovedJournal);
            FindSecret(world, content, player);
        }

        /// <summary>
        /// La deuda de gastos comunes que dejaron los dueños (D7b-2a-4): en Chile la deuda sigue a la
        /// vivienda (Ley 21.442, art. 6), así que la administración se la cobra al dueño nuevo el día de las
        /// llaves. Si le preguntó al vecino antes de la promesa, el corredor hizo que los dueños se pusieran al día.
        /// </summary>
        public static decimal CommonFeesDebt(World world, ContentDatabase content, Character player)
        {
            OwnedHome? home = player.Home;
            PaperworkDefinition? definition = PaperworkRules.Definition(content, player);
            if (home == null || definition == null || home.Purchase.Secret != HomeVisitRules.CommonFeesDebt || home.Purchase.NeighborAsked
                || home.Purchase.BaseCommonFees <= 0)
            {
                return 0;
            }

            GameRandom random = world.Random.Fork($"casa.deuda_gc.{player.Id}.{home.Purchase.ListingId}");
            int months = Between(random, definition.CommonFeesDebtMonths);
            double priceIndex = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
            return months * PayrollCalculator.ToToday(home.Purchase.BaseCommonFees, priceIndex);
        }

        private static void PayCommonFeesDebt(World world, ContentDatabase content, Character player)
        {
            decimal debt = CommonFeesDebt(world, content, player);
            if (debt > 0)
            {
                player.Move(world.Date, CommonFeesDebtMovement, -debt);
                world.WriteJournal(player.Id, CommonFeesDebtJournal);
            }
        }

        /// <summary>
        /// Al vivir ahí aparece lo que la casa escondía (D7b-2a-4): la humedad hay que arreglarla (se paga
        /// el día que te mudas) y el ruido de los vecinos te quita algo de alegría. Saberlo antes por el
        /// vecino no lo arregla: solo te dejó decidir sabiéndolo.
        /// </summary>
        private static void FindSecret(World world, ContentDatabase content, Character player)
        {
            OwnedHome home = player.Home!;
            PaperworkDefinition? definition = PaperworkRules.Definition(content, player);
            if (definition == null)
            {
                return;
            }

            if (home.Purchase.Secret == HomeVisitRules.Damp && definition.DampRepairUnits > 0)
            {
                decimal repair = Math.Round(definition.DampRepairUnits * PurchaseRules.UnitValue(world, content, player), 0, MidpointRounding.AwayFromZero);
                player.Move(world.Date, DampMovement, -repair);
                world.WriteJournal(player.Id, DampJournal);
            }
            else if (home.Purchase.Secret == HomeVisitRules.Noise)
            {
                using (player.Because(StatCause.Home))
                {
                    player.Stats.Happiness -= definition.NoiseHappiness;
                }
                world.WriteJournal(player.Id, NoiseJournal);
            }
        }

        /// <summary>
        /// Lo que pasa solo cada semana con su casa: se muda el día que se cumple el aviso, y una escritura
        /// firmada en un guardado viejo (versión 79) recibe su crédito hipotecario.
        /// </summary>
        public static void Advance(World world, ContentDatabase content, Character player)
        {
            if (player.HomePurchase?.Paperwork is HomePaperwork papers && papers.Signed)
            {
                StartMortgage(world, content, player);
                if (papers.Registered && papers.KeysDate == null && papers.Pending == null)
                {
                    // INSCRITO de un guardado de antes de las llaves: el corredor fija el día ahora.
                    Schedule(world, content, player);
                }
            }

            if (player.Home is OwnedHome home && !home.LivesThere && home.MoveDate is GameDate move && move.TotalWeeks <= world.Date.TotalWeeks)
            {
                MoveIn(world, content, player);
            }
        }

        /// <summary>Lo que cualquiera haría si no alcanza a decidir el día de las llaves: esperar el aviso si arrienda, si no mudarse.</summary>
        public static void DecideAlone(World world, ContentDatabase content, Character player) =>
            TakeKeys(world, content, player, moveNow: !CanWaitForNotice(world, content, player));

        private static int Between(GameRandom random, IReadOnlyList<int> range) =>
            range.Count == 0 ? 1 : range.Count == 1 ? range[0] : random.NextInt(range[0], range[range.Count - 1] + 1);
    }
}
