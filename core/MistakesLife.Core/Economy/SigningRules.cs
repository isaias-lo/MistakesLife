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
    /// La firma de la casa (D7b-2a-2, bocetos D7b-2 aprobados por Isaias el 05-12-2026), después de la
    /// promesa, la tasación y los títulos (<see cref="PaperworkRules"/>):
    /// <list type="number">
    /// <item>La plata para la firma: el pie (menos la garantía que ya dejaste) y cada gasto por su
    /// nombre (tasación, estudio de títulos, impuesto de timbres, notaría, Conservador), en vez de un
    /// porcentaje único. Si no llegas con la plata, la notaría corre la firma, pero la promesa sigue
    /// corriendo: si se pasa su fecha por tu culpa, pierdes la garantía.</item>
    /// <item>La firma de la escritura en la notaría: un momento con <c>"fecha": "tramite_casa"</c>.</item>
    /// <item>El INSCRITO del Conservador, semanas después, por correo: recién ahí la casa es tuya.</item>
    /// </list>
    /// Lo que sigue (las llaves, la mudanza, el dividendo) está en <see cref="HomeKeysRules"/>.
    /// </summary>
    public static class SigningRules
    {
        /// <summary>La decisión de los papeles el día de la firma.</summary>
        public const string SigningStep = "firma";

        public const string DownPaymentMovement = "movimiento.pie_casa";
        public const string CostMovement = "movimiento.gasto_casa";

        public const string SignedJournal = "diario.casa.escritura_firmada";
        public const string PostponedJournal = "diario.casa.firma_corrida";
        public const string WarningJournal = "diario.casa.promesa_por_vencer";
        public const string RegisteredJournal = "diario.casa.inscrita";

        /// <summary>Las líneas del diario de la firma (para revisar que tengan texto y quien las escuche).</summary>
        public static readonly string[] Journals = { SignedJournal, PostponedJournal, WarningJournal, RegisteredJournal };

        /// <summary>Los textos de la plata, la firma y "Tus papeles" (para revisar que existan).</summary>
        public static readonly string[] TextKeys =
        {
            DownPaymentMovement, CostMovement, "ui.tramites.plata.pie", "ui.tramites.plata.pie_contado", "ui.tramites.plata.necesitas", "ui.tramites.plata.tienes",
            "ui.tramites.plata.faltan", "ui.tramites.plata.alcanza", "ui.tramites.plata.pagado", "ui.tramites.firma.dia", "ui.tramites.firma.firmada",
            "ui.tramites.firma.lees", "ui.tramites.firma.precio", "ui.tramites.firma.credito", "ui.tramites.firma.seguros", "ui.tramites.firma.contado",
            "ui.tramites.inscripcion.llega", "ui.tramites.inscripcion.inscrita", "ui.tramites.papeles", "ui.tramites.papel.promesa", "ui.tramites.papel.escritura",
            "ui.tramites.papel.inscripcion", "ui.tramites.siguiente.llaves", "ui.mitecho.estado.firmada", "ui.mitecho.estado.inscrita",
        };

        /// <summary>El texto de un gasto: "ui.tramites.gasto.timbres".</summary>
        public static string CostText(string costId) => "ui.tramites.gasto." + costId;

        /// <summary>
        /// Con los papeles listos, la notaría da el día de la firma: en unas semanas, sin pasarse de la
        /// fecha de la promesa. Lo llama <see cref="PaperworkRules"/> cuando los títulos quedan listos.
        /// </summary>
        public static void Schedule(World world, ContentDatabase content, Character player)
        {
            HomePaperwork paperwork = PaperworkRules.Of(player) ?? throw new InvalidOperationException("No está haciendo los papeles de ninguna casa.");
            PaperworkDefinition definition = PaperworkRules.Definition(content, player)!;
            GameRandom random = world.Random.Fork($"casa.firma.{player.Id}.{world.Date.TotalWeeks}");
            GameDate day = world.Date.AddWeeks(Between(random, definition.SigningDayWeeks));
            if (paperwork.SigningDeadline is GameDate deadline && deadline.TotalWeeks < day.TotalWeeks)
            {
                if (deadline.TotalWeeks >= world.Date.TotalWeeks)
                {
                    // Se firma a más tardar el último día de la promesa.
                    day = deadline;
                }
                else
                {
                    // Los papeles se atrasaron sin culpa del comprador: las partes alargan la promesa hasta la firma.
                    paperwork.SigningDeadline = day;
                }
            }

            paperwork.SigningDate = day;
            paperwork.Pending = SigningStep;
            paperwork.PendingSince = day;
        }

        /// <summary>El crédito que da el banco, en la unidad del país: sobre el menor valor entre el precio y la tasación.</summary>
        public static decimal LoanUnits(Character player)
        {
            HomePurchase purchase = player.HomePurchase ?? throw new InvalidOperationException("No está viendo ninguna casa.");
            if (!PaperworkRules.WithLoan(player))
            {
                return 0;
            }

            decimal value = Math.Min(purchase.AgreedUnitPrice, purchase.Paperwork?.AppraisalUnit ?? purchase.AgreedUnitPrice);
            return Math.Round(value * (decimal)(1 - (purchase.DownShare ?? 1)), 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>El pie en la unidad del país: el precio menos el crédito (todo el precio al contado).</summary>
        public static decimal DownUnits(Character player) => player.HomePurchase!.AgreedUnitPrice - LoanUnits(player);

        /// <summary>Cada gasto de la firma, con su id y lo que cuesta en pesos de hoy.</summary>
        public static IReadOnlyList<KeyValuePair<string, decimal>> Costs(World world, ContentDatabase content, Character player)
        {
            PaperworkDefinition? definition = PaperworkRules.Definition(content, player);
            HomePurchase? purchase = player.HomePurchase;
            if (definition == null || purchase == null)
            {
                return Array.Empty<KeyValuePair<string, decimal>>();
            }

            bool loan = PaperworkRules.WithLoan(player);
            decimal unit = PurchaseRules.UnitValue(world, content, player);
            decimal loanUnits = LoanUnits(player);
            var costs = new List<KeyValuePair<string, decimal>>();
            foreach (ClosingCostDefinition cost in definition.Costs)
            {
                if ((cost.LoanOnly && !loan) || (cost.Communes.Count > 0 && !cost.Communes.Contains(purchase.CommuneId)))
                {
                    continue;
                }

                decimal priceUnits = purchase.AgreedUnitPrice;
                if (cost.ExemptUpTo > 0 && unit > 0)
                {
                    // Exenta hasta un precio: se cobra solo por lo que lo pasa.
                    double priceIndex = world.EconomyOf(player.Residence!.CountryId)?.PriceIndex ?? 1;
                    priceUnits = Math.Max(0, purchase.AgreedUnitPrice - (PayrollCalculator.ToToday(cost.ExemptUpTo, priceIndex) / unit));
                }

                decimal units = cost.Units + (priceUnits * (decimal)cost.PriceShare) + (loanUnits * (decimal)cost.LoanShare);
                decimal pesos = Math.Round(units * unit, 0, MidpointRounding.AwayFromZero);
                if (cost.Cap > 0)
                {
                    pesos = Math.Min(pesos, cost.Cap);
                }

                if (pesos > 0)
                {
                    costs.Add(new KeyValuePair<string, decimal>(cost.Id, pesos));
                }
            }

            return costs;
        }

        /// <summary>El pie que falta pagar el día de la firma, en pesos de hoy: el pie menos la garantía que ya dejó.</summary>
        public static decimal DownToPay(World world, ContentDatabase content, Character player)
        {
            decimal down = Math.Round(DownUnits(player) * PurchaseRules.UnitValue(world, content, player), 0, MidpointRounding.AwayFromZero);
            return Math.Max(0, down - (PaperworkRules.Of(player)?.Deposit ?? 0));
        }

        /// <summary>Toda la plata que necesita el día de la firma: el pie que falta y los gastos.</summary>
        public static decimal Needed(World world, ContentDatabase content, Character player) =>
            DownToPay(world, content, player) + Costs(world, content, player).Sum(c => c.Value);

        /// <summary>
        /// La plata que tiene para la firma: la de la cuenta y lo que juntó en la meta del pie (si se puede
        /// sacar ya; un depósito a plazo que no ha vencido no se puede).
        /// </summary>
        public static decimal Available(World world, ContentDatabase content, Character player) =>
            Math.Max(0, player.Money) + DownGoals(world, content, player).Sum(g => g.Balance);

        /// <summary>Si hoy firma la escritura y le alcanza la plata.</summary>
        public static bool CanSign(World world, ContentDatabase content, Character player) =>
            PaperworkRules.Due(world, player) == SigningStep && Available(world, content, player) >= Needed(world, content, player);

        /// <summary>Si puede pedir que corran la firma sin pasarse de la fecha de la promesa.</summary>
        public static bool CanPostpone(World world, ContentDatabase content, Character player)
        {
            HomePaperwork? paperwork = PaperworkRules.Of(player);
            PaperworkDefinition? definition = PaperworkRules.Definition(content, player);
            return PaperworkRules.Due(world, player) == SigningStep && paperwork != null && definition != null
                && (paperwork.SigningDeadline == null || world.Date.AddWeeks(definition.PostponeWeeks).TotalWeeks <= paperwork.SigningDeadline.Value.TotalWeeks);
        }

        /// <summary>
        /// Firma la escritura: saca la plata de la meta del pie si hace falta, paga el pie y cada gasto
        /// (cada uno queda en la cartola con su nombre), y el Conservador inscribe en unas semanas.
        /// </summary>
        public static void Sign(World world, ContentDatabase content, Character player)
        {
            if (!CanSign(world, content, player))
            {
                throw new InvalidOperationException("Hoy no firma la escritura, o no le alcanza la plata.");
            }

            HomePaperwork paperwork = PaperworkRules.Of(player)!;
            PaperworkDefinition definition = PaperworkRules.Definition(content, player)!;
            decimal down = DownToPay(world, content, player);
            IReadOnlyList<KeyValuePair<string, decimal>> costs = Costs(world, content, player);
            decimal needed = down + costs.Sum(c => c.Value);
            foreach (SavingsGoal goal in DownGoals(world, content, player))
            {
                if (player.Money >= needed)
                {
                    break;
                }

                SavingsRules.Withdraw(world, content, player, goal.Id, needed - Math.Max(0, player.Money));
            }

            player.Move(world.Date, DownPaymentMovement, -down);
            foreach (KeyValuePair<string, decimal> cost in costs)
            {
                player.Move(world.Date, CostMovement, -cost.Value, CostText(cost.Key));
            }

            paperwork.Signed = true;
            paperwork.LoanUnits = LoanUnits(player);
            paperwork.CostsPaid = costs.Sum(c => c.Value);
            paperwork.Pending = null;
            paperwork.PendingSince = null;
            GameRandom random = world.Random.Fork($"casa.inscripcion.{player.Id}.{world.Date.TotalWeeks}");
            paperwork.RegistryDate = world.Date.AddWeeks(Between(random, definition.RegistryWeeks));
            player.HomePurchase!.Stage = HomePurchaseStage.Signed;
            world.WriteJournal(player.Id, SignedJournal);

            // El banco le paga a los dueños: desde el mes que viene corre el dividendo (D7b-2a-3).
            HomeKeysRules.StartMortgage(world, content, player);
            if (HomeKeysRules.CanGiveNotice(player) && HomeKeysRules.HasNoticeMonths(content, player))
            {
                // Si arrienda y no ha avisado, el corredor le recuerda que el contrato pide unos meses de aviso.
                world.WriteJournal(player.Id, HomeKeysRules.NoticeReminderJournal);
            }
        }

        /// <summary>No llegó con la plata: la notaría corre la firma unas semanas. La promesa sigue corriendo.</summary>
        public static void Postpone(World world, ContentDatabase content, Character player)
        {
            if (!CanPostpone(world, content, player))
            {
                throw new InvalidOperationException("No se puede correr la firma más allá de la fecha de la promesa.");
            }

            HomePaperwork paperwork = PaperworkRules.Of(player)!;
            paperwork.Postponed++;
            paperwork.SigningDate = world.Date.AddWeeks(PaperworkRules.Definition(content, player)!.PostponeWeeks);
            paperwork.PendingSince = paperwork.SigningDate;
            world.WriteJournal(player.Id, PostponedJournal);
        }

        /// <summary>
        /// Lo que pasa solo cada semana: el corredor avisa una semana antes de que venza la promesa, la
        /// promesa vence si no firmó a tiempo (y pierde la garantía) y llega el INSCRITO.
        /// </summary>
        public static void Advance(World world, ContentDatabase content, Character player)
        {
            HomePaperwork? paperwork = PaperworkRules.Of(player);
            PaperworkDefinition? definition = PaperworkRules.Definition(content, player);
            if (paperwork == null || definition == null)
            {
                return;
            }

            int now = world.Date.TotalWeeks;
            if (paperwork.Signed)
            {
                if (!paperwork.Registered && paperwork.RegistryDate?.TotalWeeks <= now)
                {
                    Register(world, content, player, paperwork);
                }

                return;
            }

            if (paperwork.TitlesDone && paperwork.SigningDate == null && paperwork.Pending == null)
            {
                // Papeles listos de una partida guardada antes de la firma (versión 78): la notaría da el día ahora.
                Schedule(world, content, player);
            }

            if (!paperwork.PromiseSigned || paperwork.SigningDeadline is not GameDate deadline)
            {
                return;
            }

            if (!paperwork.DeadlineWarned && deadline.TotalWeeks - now <= definition.WarningWeeks && deadline.TotalWeeks >= now)
            {
                paperwork.DeadlineWarned = true;
                world.WriteJournal(player.Id, WarningJournal);
            }

            // Con los papeles listos, se pasó la fecha de la promesa sin firmar: el atraso es del comprador y la garantía se pierde.
            if (now > deadline.TotalWeeks && paperwork.TitlesDone)
            {
                PaperworkRules.Desist(world, content, player);
            }
        }

        /// <summary>Lo que cualquiera haría si no alcanza a decidir el día de la firma: firmar si puede, si no correrla.</summary>
        public static void DecideAlone(World world, ContentDatabase content, Character player)
        {
            if (CanSign(world, content, player))
            {
                Sign(world, content, player);
            }
            else if (CanPostpone(world, content, player))
            {
                Postpone(world, content, player);
            }
            else
            {
                PaperworkRules.Desist(world, content, player);
            }
        }

        private static void Register(World world, ContentDatabase content, Character player, HomePaperwork paperwork)
        {
            GameRandom random = world.Random.Fork($"casa.inscrita.{player.Id}.{player.HomePurchase!.ListingId}");
            paperwork.Registered = true;
            paperwork.Folio = random.NextInt(10000, 90000);
            paperwork.Number = random.NextInt(10000, 90000);
            player.HomePurchase.Stage = HomePurchaseStage.Registered;
            world.WriteJournal(player.Id, RegisteredJournal);
            HomeKeysRules.Schedule(world, content, player);
        }

        /// <summary>La meta del pie, si se puede sacar ya (de la cuenta o del fondo, o un depósito que ya venció).</summary>
        private static IEnumerable<SavingsGoal> DownGoals(World world, ContentDatabase content, Character player)
        {
            string? goalKind = DownPaymentHelpRules.Definition(content, player)?.Goal;
            SavingsDefinition? savings = SavingsRules.For(content, player);
            if (string.IsNullOrEmpty(goalKind) || savings == null || player.Account == null)
            {
                return Array.Empty<SavingsGoal>();
            }

            return player.Account.Goals.Where(g => g.KindId == goalKind && g.Balance > 0
                && !(savings.Product(g.ProductId)?.Kind == SavingsProductDefinition.Deposit && g.Maturity.HasValue && g.Maturity.Value > world.Date)).ToList();
        }

        private static int Between(GameRandom random, IReadOnlyList<int> range) =>
            range.Count == 0 ? 1 : range.Count == 1 ? range[0] : random.NextInt(range[0], range[range.Count - 1] + 1);
    }
}
