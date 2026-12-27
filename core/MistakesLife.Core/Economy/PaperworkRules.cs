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
    /// Los papeles de la casa (D7b-2, bocetos aprobados por Isaias el 05-12-2026), entre que decides
    /// cómo la pagas y la firma de la escritura:
    /// <list type="number">
    /// <item>La promesa en la notaría, con el corredor: dejas una garantía y te comprometes a firmar
    /// antes de una fecha. Puedes pedir cláusulas que te protegen ("si el banco no presta me devuelven
    /// la garantía", o más plazo); los dueños contestan días después por el corredor.</item>
    /// <item>La tasación del banco: puede salir bajo el precio, y el banco presta sobre el menor valor.
    /// Pides a los dueños que bajen, pones la diferencia o te echas atrás.</item>
    /// <item>El estudio de títulos: en una casa usada puede aparecer una ampliación sin recepción
    /// final o una herencia sin posesión efectiva. Esperas que lo arreglen, sigues igual o te echas atrás.</item>
    /// </list>
    /// Cada decisión detiene el tiempo (momentos con <c>"fecha": "tramite_casa"</c>). Lo que sigue
    /// (la plata para la firma, la notaría, el INSCRITO) está en <see cref="SigningRules"/>.
    /// </summary>
    public static class PaperworkRules
    {
        public const string Promise = "promesa";
        public const string ClauseRefusedStep = "clausula_no";
        public const string LowAppraisalStep = "tasacion_baja";
        public const string TitlesStep = "titulos";

        /// <summary>Las cláusulas que se pueden pedir en la promesa.</summary>
        public const string RefundClause = "devolucion";
        public const string LongTermClause = "plazo";

        /// <summary>Los problemas que puede encontrar el estudio de títulos.</summary>
        public const string ExtensionProblem = "ampliacion";
        public const string InheritanceProblem = "posesion_efectiva";

        /// <summary>El vendedor está inhibido (D7b-2b, Argentina): no puede vender hasta levantar la inhibición.</summary>
        public const string InhibitionProblem = "inhibicion";

        /// <summary>El lugar de la promesa: la notaría.</summary>
        public const string NotaryPlace = "lugar.notaria";

        /// <summary>La forma de la escena de la notaría (el modelo de Blender "salida.notaria").</summary>
        public const string NotaryShape = "notaria";

        /// <summary>Cuántas semanas espera una decisión antes de tomarse sola (lo que haría cualquiera).</summary>
        public const int MissedWeeks = 3;

        public const string DepositMovement = "movimiento.garantia_promesa";
        public const string DepositBackMovement = "movimiento.garantia_devuelta";

        public const string PromiseSignedJournal = "diario.casa.promesa_firmada";
        public const string ClauseYesJournal = "diario.casa.clausula_si";
        public const string ClauseNoJournal = "diario.casa.clausula_no";
        public const string DiscountYesJournal = "diario.casa.rebaja_si";
        public const string DiscountNoJournal = "diario.casa.rebaja_no";
        public const string TitlesOkJournal = "diario.casa.titulos.ok";
        public const string TitlesFixedJournal = "diario.casa.titulos.arreglados";
        public const string DesistedJournal = "diario.casa.desisti";
        public const string DesistedLostJournal = "diario.casa.desisti_sin_garantia";

        /// <summary>El certificado de dominio vigente (D7b-2a-4, idea 9): lo pagas en el Conservador y llega la semana siguiente.</summary>
        public const string DeedMovement = "movimiento.certificado_dominio";
        public const string DeedAsked = "pedido";
        public const string DeedOk = "ok";
        public const string DeedMismatch = "no_calza";

        /// <summary>Lo que anota el diario si denuncias al falso dueño antes de firmar, y si la estafa aparece en el estudio de títulos.</summary>
        public const string ReportedJournal = "diario.casa.denuncia_falso_dueno";
        public const string ScammedJournal = "diario.casa.falso_dueno";

        /// <summary>Cuánta felicidad se pierde al saber que la garantía se la llevó un estafador (estimación).</summary>
        public const int ScamHappiness = 8;

        /// <summary>Todas las líneas del diario de los papeles (para revisar que tengan texto y quien las escuche).</summary>
        public static IEnumerable<string> Journals(IEnumerable<string> bankIds)
        {
            foreach (string key in new[] { PromiseSignedJournal, ClauseYesJournal, ClauseNoJournal, DiscountYesJournal, DiscountNoJournal,
                TitlesOkJournal, TitlesFixedJournal, DesistedJournal, DesistedLostJournal, TitlesJournal(ExtensionProblem), TitlesJournal(InheritanceProblem), TitlesJournal(InhibitionProblem),
                ReportedJournal, ScammedJournal })
            {
                yield return key;
            }

            foreach (string bankId in bankIds)
            {
                yield return AppraisalJournal(bankId, true);
                yield return AppraisalJournal(bankId, false);
            }
        }

        /// <summary>Los textos de "Mis trámites" y de la escena de la notaría (para revisar que existan).</summary>
        public static readonly string[] TextKeys =
        {
            NotaryPlace, DepositMovement, DepositBackMovement, "ui.mitecho.estado.papeles", "ui.mitecho.estado.listos",
            "ui.tramites.titulo", "ui.tramites.ver", "ui.tramites.paso", "ui.tramites.plazos", "ui.tramites.preaprobacion", "ui.tramites.preaprobacion.vale",
            "ui.tramites.promesa", "ui.tramites.promesa.agendada", "ui.tramites.promesa.hoy", "ui.tramites.promesa.firmada", "ui.tramites.promesa.con_devolucion",
            "ui.tramites.promesa.pediste." + RefundClause, "ui.tramites.promesa.pediste." + LongTermClause, "ui.tramites.promesa.no_aceptaron",
            "ui.tramites.tasacion", "ui.tramites.tasacion.despues", "ui.tramites.tasacion.viene", "ui.tramites.tasacion.ok", "ui.tramites.tasacion.baja",
            "ui.tramites.tasacion.pediste_rebaja", "ui.tramites.titulos", "ui.tramites.titulos.banco", "ui.tramites.titulos.abogado", "ui.tramites.titulos.termina",
            "ui.tramites.titulos.limpios", "ui.tramites.titulos.con", "ui.tramites.titulos.encontro", "ui.tramites.titulos.arreglando",
            "ui.tramites.problema." + ExtensionProblem, "ui.tramites.problema." + InheritanceProblem, "ui.tramites.problema." + InhibitionProblem, "ui.tramites.plata", "ui.tramites.plata.detalle",
            "ui.tramites.firma", "ui.tramites.firma.detalle", "ui.tramites.inscripcion", "ui.tramites.inscripcion.detalle", "ui.tramites.plazo.preaprobacion",
            "ui.tramites.plazo.firma", DeedMovement, "ui.tramites.dominio", "ui.tramites.dominio." + DeedAsked, "ui.tramites.dominio." + DeedOk,
            "ui.tramites.dominio." + DeedMismatch, "ui.tramites.vecino", "ui.tramites.vecino.nada", "ui.tramites.vecino." + HomeVisitRules.Damp,
            "ui.tramites.vecino." + HomeVisitRules.Noise, "ui.tramites.vecino." + HomeVisitRules.CommonFeesDebt, "ui.tramites.nota.credito", "ui.tramites.nota.contado", "ui.tramites.echarse_atras", "ui.tramites.echarse_atras.pierdes",
        };

        /// <summary>Lo que el banco escribe de la tasación: "diario.casa.tasacion.nacional.baja" o ".ok".</summary>
        public static string AppraisalJournal(string bankId, bool low) =>
            "diario.casa.tasacion." + Short(bankId) + (low ? ".baja" : ".ok");

        /// <summary>Lo que cuenta el corredor del estudio de títulos: "diario.casa.titulos.ampliacion".</summary>
        public static string TitlesJournal(string problem) => "diario.casa.titulos." + problem;

        /// <summary>Los papeles del país, o null si todavía no los tiene.</summary>
        public static PaperworkDefinition? Definition(ContentDatabase content, Character player) =>
            PurchaseRules.Terms(content, player)?.Paperwork;

        /// <summary>
        /// Empiezan los papeles: el corredor agenda la promesa en la notaría y, si la paga con crédito,
        /// corre la vigencia de la preaprobación. Lo llama <see cref="MortgageRules"/> al decidir cómo la paga.
        /// </summary>
        public static void Start(World world, ContentDatabase content, Character player)
        {
            HomePurchase purchase = player.HomePurchase ?? throw new InvalidOperationException("No está viendo ninguna casa.");
            PaperworkDefinition? definition = Definition(content, player);
            if (definition == null)
            {
                return;
            }

            GameRandom random = world.Random.Fork($"casa.promesa.{player.Id}.{purchase.ListingId}");
            var paperwork = new HomePaperwork(world.Date.AddWeeks(Between(random, definition.PromiseWeeks)));
            MortgageRequest? approval = purchase.Requests.FirstOrDefault(r => r.BankId == purchase.PaidWith);
            if (approval != null)
            {
                paperwork.ApprovalExpires = approval.AnswerDate.AddWeeks(definition.ApprovalWeeks);
            }

            paperwork.Pending = Promise;
            paperwork.PendingSince = paperwork.PromiseDate;
            paperwork.FakeSeller = world.Random.Fork($"casa.dominio.{player.Id}.{purchase.ListingId}").Chance(definition.FakeSeller);
            purchase.Paperwork = paperwork;
        }

        /// <summary>Los papeles de la casa que está comprando, o null.</summary>
        public static HomePaperwork? Of(Character player) => player.HomePurchase?.Paperwork;

        /// <summary>Si la paga con crédito (el banco tasa y revisa los títulos).</summary>
        public static bool WithLoan(Character player) =>
            player.HomePurchase?.PaidWith is string paid && paid != MortgageRules.Cash;

        /// <summary>La decisión que lo espera ahora (detiene el tiempo), o null.</summary>
        public static string? Due(World world, Character player)
        {
            HomePaperwork? paperwork = Of(player);
            return paperwork?.Pending != null && paperwork.PendingSince is GameDate since && since.TotalWeeks <= world.Date.TotalWeeks
                ? paperwork.Pending
                : null;
        }

        /// <summary>Si esta semana tiene una decisión de los papeles (momentos con "fecha": "tramite_casa").</summary>
        public static bool IsDue(World world, Character player) => Due(world, player) != null;

        /// <summary>La garantía de la promesa en pesos de hoy: una parte del precio acordado.</summary>
        public static decimal DepositAmount(World world, ContentDatabase content, Character player)
        {
            HomePurchase purchase = player.HomePurchase ?? throw new InvalidOperationException("No está viendo ninguna casa.");
            Definition(content, player);
            return Math.Round(DepositUnits(content, player) * PurchaseRules.UnitValue(world, content, player), 0, MidpointRounding.AwayFromZero);
        }

        /// <summary>La garantía en la unidad del país (UF), para mostrarla.</summary>
        public static decimal DepositUnits(ContentDatabase content, Character player)
        {
            PaperworkDefinition definition = Definition(content, player) ?? throw new InvalidOperationException("Su país no tiene papeles de compra.");
            return definition.DepositUnits > 0
                ? definition.DepositUnits
                : Math.Round(player.HomePurchase!.AgreedUnitPrice * (decimal)definition.Deposit, 0, MidpointRounding.AwayFromZero);
        }

        /// <summary>Si puede firmar la promesa ahora: la espera esa decisión y tiene la garantía en la cuenta.</summary>
        public static bool CanSignPromise(World world, ContentDatabase content, Character player)
        {
            string? due = Due(world, player);
            return (due == Promise || due == ClauseRefusedStep) && player.Money >= DepositAmount(world, content, player);
        }

        /// <summary>Si todavía puede pedir una cláusula (en la primera conversación de la promesa).</summary>
        public static bool CanAskClause(World world, ContentDatabase content, Character player) =>
            Due(world, player) == Promise && !Of(player)!.ClauseRefused && CanSignPromise(world, content, player);

        /// <summary>Firma la promesa tal cual: deja la garantía y empieza a correr el plazo para firmar la escritura.</summary>
        public static void SignPromise(World world, ContentDatabase content, Character player) =>
            Sign(world, content, player, refund: false, longTerm: false);

        /// <summary>
        /// Pide una cláusula ("devolucion" o "plazo"): los dueños contestan por el corredor en unos días.
        /// Si aceptan, la promesa se firma con ella; si no, vuelve a decidir si firma igual.
        /// </summary>
        public static void AskClause(World world, ContentDatabase content, Character player, string clause)
        {
            if (clause != RefundClause && clause != LongTermClause)
            {
                throw new ArgumentException($"La cláusula es '{RefundClause}' o '{LongTermClause}'.", nameof(clause));
            }

            if (!CanAskClause(world, content, player))
            {
                throw new InvalidOperationException("Ahora no puede pedir una cláusula en la promesa.");
            }

            HomePaperwork paperwork = Of(player)!;
            paperwork.AskedClause = clause;
            paperwork.AnswerDate = world.Date.AddWeeks(Definition(content, player)!.AnswerWeeks);
            Clear(paperwork);
        }

        /// <summary>Lo que cuesta hoy el certificado de dominio vigente.</summary>
        public static decimal DeedCost(World world, ContentDatabase content, Character player)
        {
            PaperworkDefinition definition = Definition(content, player) ?? throw new InvalidOperationException("Su país no tiene papeles de compra.");
            return Math.Round(definition.DeedCertificateUnits * PurchaseRules.UnitValue(world, content, player), 0, MidpointRounding.AwayFromZero);
        }

        /// <summary>Si puede pedir el certificado de dominio: lo espera la promesa, no lo pidió antes y tiene con qué pagarlo.</summary>
        public static bool CanCheckDeed(World world, ContentDatabase content, Character player)
        {
            return Due(world, player) == Promise && !Of(player)!.DeedChecked
                && Definition(content, player)!.DeedCertificateUnits > 0 && player.Money >= DeedCost(world, content, player);
        }

        /// <summary>
        /// Pide el certificado de dominio vigente al Conservador antes de firmar (D7b-2a-4, idea 9): lo paga
        /// hoy y llega la semana siguiente; ahí vuelve a la notaría a decidir, sabiendo a nombre de quién
        /// está inscrita la casa.
        /// </summary>
        public static void CheckDeed(World world, ContentDatabase content, Character player)
        {
            if (!CanCheckDeed(world, content, player))
            {
                throw new InvalidOperationException("Ahora no puede pedir el certificado de dominio.");
            }

            HomePaperwork paperwork = Of(player)!;
            player.Move(world.Date, DeedMovement, -DeedCost(world, content, player));
            paperwork.DeedChecked = true;
            paperwork.PendingSince = world.Date.AddWeeks(1);
        }

        /// <summary>
        /// Lo que dice el certificado: "" si no lo pidió, "pedido" si todavía no llega, "ok" si quien vende
        /// es el dueño inscrito y "no_calza" si la casa está inscrita a nombre de otra persona.
        /// </summary>
        public static string DeedResult(World world, Character player)
        {
            HomePaperwork? paperwork = Of(player);
            if (paperwork == null || !paperwork.DeedChecked)
            {
                return "";
            }

            if (paperwork.PendingSince is GameDate since && since.TotalWeeks > world.Date.TotalWeeks)
            {
                return DeedAsked;
            }

            return paperwork.FakeSeller ? DeedMismatch : DeedOk;
        }

        /// <summary>
        /// El certificado no calza y lo denuncia a la PDI antes de firmar: no deja ninguna garantía, el
        /// corredor lo acompaña y la casa se deja.
        /// </summary>
        public static void ReportFakeSeller(World world, ContentDatabase content, Character player)
        {
            if (DeedResult(world, player) != DeedMismatch || Of(player)!.PromiseSigned)
            {
                throw new InvalidOperationException("No hay un certificado que no calce antes de la promesa.");
            }

            // Todavía no firma la promesa: no dejó garantía, así que no hay nada que devolver.
            world.WriteJournal(player.Id, ReportedJournal);
            player.HomePurchase = null;
            if (player.Lease != null && player.Home == null)
            {
                player.Lease.NoticeGivenOn = null;
            }
        }

        /// <summary>Si ya hay una tasación baja esperando su decisión y todavía puede pedir que bajen el precio.</summary>
        public static bool CanAskDiscount(World world, Character player) =>
            Due(world, player) == LowAppraisalStep && !Of(player)!.DiscountRefused;

        /// <summary>Pide a los dueños que bajen el precio a lo que dio la tasación; contestan por el corredor.</summary>
        public static void AskDiscount(World world, ContentDatabase content, Character player)
        {
            if (!CanAskDiscount(world, player))
            {
                throw new InvalidOperationException("No hay una tasación baja por la que pedir rebaja (o ya se la negaron).");
            }

            HomePaperwork paperwork = Of(player)!;
            paperwork.DiscountAsked = true;
            paperwork.AnswerDate = world.Date.AddWeeks(Definition(content, player)!.AnswerWeeks);
            Clear(paperwork);
        }

        /// <summary>Sigue con la tasación baja: el banco presta menos y pondrá la diferencia al firmar.</summary>
        public static void AcceptAppraisal(World world, ContentDatabase content, Character player)
        {
            Require(world, player, LowAppraisalStep);
            HomePaperwork paperwork = Of(player)!;
            Clear(paperwork);
            StartTitles(world, content, player);
        }

        /// <summary>Si el problema de los títulos deja seguir igual: una ampliación (el banco la tasa sin ella), o pagando al contado.</summary>
        public static bool CanGoOnAnyway(World world, Character player) =>
            Due(world, player) == TitlesStep
            && (Of(player)!.TitleProblem == ExtensionProblem || (!WithLoan(player) && Of(player)!.TitleProblem != InhibitionProblem));

        /// <summary>Espera que los dueños arreglen los títulos: la fecha para firmar se corre lo que se demoren.</summary>
        public static void WaitForTitles(World world, ContentDatabase content, Character player)
        {
            Require(world, player, TitlesStep);
            PaperworkDefinition definition = Definition(content, player)!;
            HomePaperwork paperwork = Of(player)!;
            GameRandom random = world.Random.Fork($"casa.titulos.arreglo.{player.Id}.{world.Date.TotalWeeks}");
            paperwork.WaitingFix = true;
            paperwork.TitlesDate = world.Date.AddWeeks(Between(random, definition.FixWeeks));
            GameDate after = paperwork.TitlesDate.Value.AddWeeks(2);
            if (paperwork.SigningDeadline == null || paperwork.SigningDeadline.Value.TotalWeeks < after.TotalWeeks)
            {
                // El atraso es de los dueños: la promesa se alarga, como se acuerda en la vida real.
                paperwork.SigningDeadline = after;
            }

            Clear(paperwork);
        }

        /// <summary>
        /// Sigue igual con el problema de los títulos: con una ampliación sin recepción, el banco tasa la
        /// casa sin ella y presta menos; al contado, la compra con el problema.
        /// </summary>
        public static void GoOnAnyway(World world, ContentDatabase content, Character player)
        {
            if (!CanGoOnAnyway(world, player))
            {
                throw new InvalidOperationException("Con ese problema en los títulos no se puede seguir igual.");
            }

            HomePaperwork paperwork = Of(player)!;
            if (WithLoan(player))
            {
                decimal value = Math.Min(paperwork.AppraisalUnit ?? player.HomePurchase!.AgreedUnitPrice, player.HomePurchase!.AgreedUnitPrice);
                paperwork.AppraisalUnit = Math.Round(value * (decimal)Definition(content, player)!.ValueWithoutExtension, 0, MidpointRounding.AwayFromZero);
            }

            Clear(paperwork);
            Ready(world, content, player);
        }

        /// <summary>
        /// Se echa atrás: deja la casa. Le devuelven la garantía si no firmó la promesa, si la promesa
        /// tiene la cláusula de devolución y fue el banco el que prestó menos, o si el problema fue de los
        /// títulos (es culpa de los dueños). Si no, la pierde.
        /// </summary>
        public static void Desist(World world, ContentDatabase content, Character player)
        {
            HomePaperwork paperwork = Of(player) ?? throw new InvalidOperationException("No está haciendo los papeles de ninguna casa.");
            if (paperwork.Signed)
            {
                throw new InvalidOperationException("Ya firmó la escritura: la casa es suya, no se puede echar atrás.");
            }

            bool back = !paperwork.PromiseSigned
                || paperwork.WaitingFix
                || (paperwork.TitleProblem != null && !paperwork.TitlesDone)
                || (paperwork.RefundClause && paperwork.Pending == LowAppraisalStep);
            if (paperwork.PromiseSigned && back)
            {
                player.Move(world.Date, DepositBackMovement, paperwork.Deposit);
            }

            world.WriteJournal(player.Id, back ? DesistedJournal : DesistedLostJournal);
            player.HomePurchase = null;
            if (player.Lease != null && player.Home == null)
            {
                // Si ya le había avisado al arrendador, conversan y se queda: el aviso no sigue corriendo.
                player.Lease.NoticeGivenOn = null;
            }
        }

        /// <summary>
        /// Lo que pasa solo cada semana: los dueños contestan lo que pediste, llega la tasación, termina el
        /// estudio de títulos o el arreglo, y la decisión que no tomaste a tiempo se toma sola.
        /// </summary>
        public static void Advance(World world, ContentDatabase content, Character player)
        {
            HomePurchase? purchase = player.HomePurchase;
            HomePaperwork? paperwork = purchase?.Paperwork;
            PaperworkDefinition? definition = Definition(content, player);
            if (purchase == null || paperwork == null || definition == null)
            {
                return;
            }

            int now = world.Date.TotalWeeks;
            if (paperwork.AskedClause != null && paperwork.AnswerDate?.TotalWeeks <= now)
            {
                AnswerClause(world, content, player, definition);
            }
            else if (paperwork.DiscountAsked && paperwork.AnswerDate?.TotalWeeks <= now)
            {
                AnswerDiscount(world, content, player, definition);
            }
            else if (paperwork.PromiseSigned && paperwork.AppraisalDate?.TotalWeeks <= now && paperwork.AppraisalUnit == null)
            {
                Appraise(world, content, player, definition);
            }
            else if (paperwork.PromiseSigned && !paperwork.TitlesDone && paperwork.Pending == null && paperwork.TitlesDate?.TotalWeeks <= now)
            {
                StudyTitles(world, content, player, definition);
            }

            if (player.HomePurchase?.Paperwork is HomePaperwork still && still.Pending != null && still.PendingSince is GameDate since
                && world.Date.WeeksSince(since) > MissedWeeks)
            {
                DecideAlone(world, content, player);
            }

            // La firma, el aviso de la promesa por vencer y el INSCRITO (D7b-2a-2).
            SigningRules.Advance(world, content, player);
        }

        private static void AnswerClause(World world, ContentDatabase content, Character player, PaperworkDefinition definition)
        {
            HomePaperwork paperwork = Of(player)!;
            string clause = paperwork.AskedClause!;
            paperwork.AskedClause = null;
            paperwork.AnswerDate = null;
            GameRandom random = world.Random.Fork($"casa.clausula.{player.Id}.{world.Date.TotalWeeks}");
            if (random.Chance(definition.ClauseAcceptance) && player.Money >= DepositAmount(world, content, player))
            {
                world.WriteJournal(player.Id, ClauseYesJournal);
                Sign(world, content, player, refund: clause == RefundClause, longTerm: clause == LongTermClause);
                return;
            }

            paperwork.ClauseRefused = true;
            world.WriteJournal(player.Id, ClauseNoJournal);
            Ask(world, paperwork, ClauseRefusedStep);
        }

        private static void AnswerDiscount(World world, ContentDatabase content, Character player, PaperworkDefinition definition)
        {
            HomePaperwork paperwork = Of(player)!;
            paperwork.DiscountAsked = false;
            paperwork.AnswerDate = null;
            GameRandom random = world.Random.Fork($"casa.rebaja.{player.Id}.{world.Date.TotalWeeks}");
            if (random.Chance(definition.DiscountAcceptance))
            {
                player.HomePurchase!.AgreedUnitPrice = paperwork.AppraisalUnit!.Value;
                world.WriteJournal(player.Id, DiscountYesJournal);
                StartTitles(world, content, player);
                return;
            }

            paperwork.DiscountRefused = true;
            world.WriteJournal(player.Id, DiscountNoJournal);
            Ask(world, paperwork, LowAppraisalStep);
        }

        private static void Appraise(World world, ContentDatabase content, Character player, PaperworkDefinition definition)
        {
            HomePurchase purchase = player.HomePurchase!;
            HomePaperwork paperwork = purchase.Paperwork!;
            GameRandom random = world.Random.Fork($"casa.tasacion.{player.Id}.{purchase.ListingId}");
            double chance = purchase.AgreedUnitPrice < purchase.UnitPrice ? definition.LowAppraisalNegotiated : definition.LowAppraisal;
            bool low = random.Chance(chance);
            double drop = low ? definition.LowMin + random.NextDouble() * (definition.LowMax - definition.LowMin) : 0;
            paperwork.AppraisalUnit = Math.Round(purchase.AgreedUnitPrice * (decimal)(1 - drop), 0, MidpointRounding.AwayFromZero);
            low = paperwork.AppraisalUnit < purchase.AgreedUnitPrice;
            world.WriteJournal(player.Id, AppraisalJournal(purchase.PaidWith!, low));
            if (low)
            {
                Ask(world, paperwork, LowAppraisalStep);
            }
            else
            {
                StartTitles(world, content, player);
            }
        }

        private static void StudyTitles(World world, ContentDatabase content, Character player, PaperworkDefinition definition)
        {
            HomePurchase purchase = player.HomePurchase!;
            HomePaperwork paperwork = purchase.Paperwork!;
            if (paperwork.WaitingFix)
            {
                paperwork.WaitingFix = false;
                world.WriteJournal(player.Id, TitlesFixedJournal);
                Ready(world, content, player);
                return;
            }

            if (paperwork.FakeSeller)
            {
                Scammed(world, player);
                return;
            }

            GameRandom random = world.Random.Fork($"casa.titulos.{player.Id}.{purchase.ListingId}");
            bool house = HousingRules.FormOf(content, player, purchase.TypeId) == "vivienda.casa";
            IReadOnlyList<string> problems = definition.TitleProblemTypes.Count > 0 ? definition.TitleProblemTypes : new[] { ExtensionProblem, InheritanceProblem };
            if ((house || !definition.TitleProblemsHousesOnly) && random.Chance(definition.TitleProblem))
            {
                paperwork.TitleProblem = problems.Count == 2 ? (random.Chance(0.5) ? problems[0] : problems[1]) : problems[random.NextInt(0, problems.Count)];
                world.WriteJournal(player.Id, TitlesJournal(paperwork.TitleProblem));
                Ask(world, paperwork, TitlesStep);
                return;
            }

            world.WriteJournal(player.Id, TitlesOkJournal);
            Ready(world, content, player);
        }

        /// <summary>
        /// El estudio de títulos descubre que quien firmó la promesa no es el dueño inscrito (una estafa con
        /// carnet falso): la garantía se la llevó el estafador y la casa no se puede comprar.
        /// </summary>
        private static void Scammed(World world, Character player)
        {
            world.WriteJournal(player.Id, ScammedJournal);
            using (player.Because(StatCause.Home))
            {
                player.Stats.Happiness -= ScamHappiness;
            }
            player.HomePurchase = null;
            if (player.Lease != null && player.Home == null)
            {
                player.Lease.NoticeGivenOn = null;
            }
        }

        /// <summary>Lo que cualquiera haría si no alcanza a decidir: firmar si puede, seguir con la tasación, esperar los títulos.</summary>
        private static void DecideAlone(World world, ContentDatabase content, Character player)
        {
            switch (Of(player)!.Pending)
            {
                case Promise:
                case ClauseRefusedStep:
                    if (player.Money >= DepositAmount(world, content, player))
                    {
                        Sign(world, content, player, refund: false, longTerm: false);
                    }
                    else
                    {
                        Desist(world, content, player);
                    }

                    break;
                case LowAppraisalStep:
                    AcceptAppraisal(world, content, player);
                    break;
                case TitlesStep:
                    WaitForTitles(world, content, player);
                    break;
                case SigningRules.SigningStep:
                    SigningRules.DecideAlone(world, content, player);
                    break;
                case HomeKeysRules.KeysStep:
                    HomeKeysRules.DecideAlone(world, content, player);
                    break;
            }
        }

        private static void Sign(World world, ContentDatabase content, Character player, bool refund, bool longTerm)
        {
            HomePaperwork paperwork = Of(player) ?? throw new InvalidOperationException("No está haciendo los papeles de ninguna casa.");
            if (paperwork.PromiseSigned)
            {
                throw new InvalidOperationException("Ya firmó la promesa.");
            }

            decimal deposit = DepositAmount(world, content, player);
            if (player.Money < deposit)
            {
                throw new InvalidOperationException("No tiene la garantía en la cuenta.");
            }

            PaperworkDefinition definition = Definition(content, player)!;
            player.Move(world.Date, DepositMovement, -deposit);
            paperwork.Deposit = deposit;
            paperwork.PromiseSigned = true;
            paperwork.RefundClause = refund;
            paperwork.SigningDeadline = world.Date.AddWeeks(longTerm ? definition.LongSigningWeeks : definition.SigningWeeks);
            Clear(paperwork);
            world.WriteJournal(player.Id, PromiseSignedJournal);
            GameRandom random = world.Random.Fork($"casa.tasador.{player.Id}.{world.Date.TotalWeeks}");
            if (WithLoan(player))
            {
                paperwork.AppraisalDate = world.Date.AddWeeks(Between(random, definition.AppraisalWeeks));
            }
            else
            {
                paperwork.TitlesDate = world.Date.AddWeeks(Between(random, definition.TitleWeeks));
            }
        }

        private static void StartTitles(World world, ContentDatabase content, Character player)
        {
            GameRandom random = world.Random.Fork($"casa.estudio.{player.Id}.{world.Date.TotalWeeks}");
            Of(player)!.TitlesDate = world.Date.AddWeeks(Between(random, Definition(content, player)!.TitleWeeks));
        }

        private static void Ready(World world, ContentDatabase content, Character player)
        {
            HomePaperwork paperwork = Of(player)!;
            paperwork.TitlesDone = true;
            player.HomePurchase!.Stage = HomePurchaseStage.ReadyToSign;
            SigningRules.Schedule(world, content, player);
        }

        private static void Ask(World world, HomePaperwork paperwork, string step)
        {
            paperwork.Pending = step;
            paperwork.PendingSince = world.Date;
        }

        private static void Clear(HomePaperwork paperwork)
        {
            paperwork.Pending = null;
            paperwork.PendingSince = null;
        }

        private static void Require(World world, Character player, string step)
        {
            if (Due(world, player) != step)
            {
                throw new InvalidOperationException($"No hay una decisión de '{step}' esperando.");
            }
        }

        private static int Between(GameRandom random, IReadOnlyList<int> range) =>
            range.Count == 0 ? 1 : range.Count == 1 ? range[0] : random.NextInt(range[0], range[range.Count - 1] + 1);

        private static string Short(string bankId)
        {
            int dot = bankId.LastIndexOf('.');
            return dot < 0 ? bankId : bankId.Substring(dot + 1);
        }
    }
}
