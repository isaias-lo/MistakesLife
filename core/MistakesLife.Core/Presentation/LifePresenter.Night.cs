using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Events;
using MistakesLife.Core.Night;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Las pantallas de la noche (D8-E2c, bocetos aprobados por Isaias el 09-12-2026): la vuelta
    /// como cajas que se comparan, el robo con sus pasos, el recibo del seguro, lo que hicieron con
    /// tu celular dentro de la app de tu banco, tu reclamo y tus escudos.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>
        /// El momento de la noche que hay que mostrar con su pantalla propia, o null si el momento
        /// pendiente no es de la noche (o no tiene una).
        /// </summary>
        public NightCardView? NightCard()
        {
            PendingEvent? pending = Session.Pending;
            Character player = Session.World.Player;
            if (pending == null || !Session.Content.TryGetEvent(pending.EventId, out EventDefinition? definition)
                || definition!.Date != EventDefinition.NightDate)
            {
                return null;
            }

            IReadOnlyList<EventOptionDefinition> options = pending.AvailableOptions.Select(i => definition.Options[i]).ToList();
            switch (player.NightStep)
            {
                case NightRules.RideStep:
                    return RideCard(player, options);
                case NightRules.Theft:
                case NightRules.Robbery:
                    return TheftCard(player, options, definition.Place);
                case FraudRules.InsuranceStep:
                    return InsuranceCard(player);
                case FraudRules.FraudStep:
                    return player.Fraud == null ? null : FraudCard(player);
                default:
                    return null;
            }
        }

        private NightCardView? RideCard(Character player, IReadOnlyList<EventOptionDefinition> options)
        {
            NightDefinition? night = NightRules.Of(Session.Content, player);
            if (night == null)
            {
                return null;
            }

            var rides = new List<NightRideView>();
            for (int i = 0; i < options.Count; i++)
            {
                NightRideDefinition? ride = night.Rides.FirstOrDefault(r => options[i].Effects.Any(e => e.Contains("'" + r.Id + "'")));
                if (ride == null)
                {
                    continue;
                }

                rides.Add(new NightRideView(
                    i,
                    T(ride.Id),
                    ride.Icon ?? string.Empty,
                    MoneyLabel(NightRules.PriceToday(Session.World, player, ride)),
                    ride.Pros.Select(T).ToList(),
                    ride.Cons.Select(T).ToList()));
            }

            return new NightCardView
            {
                Kind = NightCardKind.Ride,
                Chip = Text("ui.noche.este_mes", NightRules.NightsInMonth(player, Session.World.Date)),
                Rides = rides,
            };
        }

        private NightCardView TheftCard(Character player, IReadOnlyList<EventOptionDefinition> options, string? place)
        {
            var choices = new List<NightTheftOptionView>();
            for (int i = 0; i < options.Count; i++)
            {
                List<string> effects = options[i].Effects;
                bool blocks = effects.Any(e => e.Contains("marcar('" + FraudRules.BlockedInTimeFlag + "')") && !e.Contains("desmarcar"));
                bool reports = effects.Any(e => e.Contains("jugador.denunciar("));
                choices.Add(new NightTheftOptionView(i, T(options[i].TextKey), new List<CareChipView>
                {
                    new CareChipView(Text("ui.noche.robo.bloquear"), blocks),
                    new CareChipView(Text("ui.noche.robo.denunciar"), reports),
                }));
            }

            var notes = new List<string> { Text("ui.noche.robo.apagado") };
            if (place != null)
            {
                // Idea 68 (Encontrar mi dispositivo): dónde se vio tu celular por última vez, para la denuncia.
                // El lugar va dentro de la frase: "aquí (en el paradero)", no "aquí (En el paradero)".
                string where = T(place);
                notes.Add(Text("ui.noche.robo.donde_esta", where.Length == 0 ? where : char.ToLowerInvariant(where[0]) + where.Substring(1)));
            }
            if (FraudRules.HasPhoneInsurance(Session.Content, player))
            {
                notes.Add(Text("ui.noche.robo.seguro_pide_denuncia"));
            }

            return new NightCardView { Kind = NightCardKind.Theft, TheftOptions = choices, TheftNotes = notes };
        }

        private NightCardView? InsuranceCard(Character player)
        {
            FraudDefinition? fraud = FraudRules.Of(Session.Content, player);
            if (fraud == null)
            {
                return null;
            }

            bool covered = FraudRules.InsuranceCovers(Session.World, Session.Content, player);
            return new NightCardView
            {
                Kind = NightCardKind.Insurance,
                Covered = covered,
                Amount = MoneyLabel(covered ? FraudRules.Today(Session.World, player, fraud.PhoneDeductible) : 0),
                Reason = Text(covered ? "ui.noche.seguro.cubre" : "ui.noche.seguro.sin_denuncia"),
            };
        }

        private NightCardView FraudCard(Character player)
        {
            FraudCase fraud = player.Fraud!;
            FraudDefinition? definition = FraudRules.Of(Session.Content, player);
            string bank = player.Account?.BankId ?? string.Empty;
            var lines = new List<FraudLineView>();
            if (fraud.Transfer > 0)
            {
                lines.Add(new FraudLineView(bank, Text("ui.noche.fraude.transferencia"), Text("ui.noche.fraude.transferencia.detalle"), MoneyText(-fraud.Transfer)));
            }

            if (fraud.Loan > 0)
            {
                lines.Add(new FraudLineView(bank, Text("ui.noche.fraude.credito"), Text("ui.noche.fraude.credito.detalle", definition?.LoanMonths ?? 0), MoneyText(-fraud.Loan)));
            }

            if (fraud.Stocks > 0)
            {
                lines.Add(new FraudLineView(MercadoLogo, Text("ui.noche.fraude.acciones"), Text("ui.noche.fraude.acciones.detalle"), MoneyText(-fraud.Stocks)));
            }

            if (fraud.Family > 0)
            {
                string who = fraud.FamilyId.HasValue && Session.World.TryGetCharacter(fraud.FamilyId.Value, out Character? relative)
                    ? relative!.FirstName
                    : Text("ui.noche.fraude.tu_familia");
                lines.Add(new FraudLineView(MensajitoLogo, Text("ui.noche.fraude.familia", who), Text("ui.noche.fraude.familia.detalle"), MoneyText(-fraud.Family)));
            }

            return new NightCardView
            {
                Kind = NightCardKind.Fraud,
                BankLogoId = bank,
                Lines = lines,
                Total = MoneyText(-fraud.Total),
                LoanNote = fraud.LoanDebt > 0 ? Text("ui.noche.fraude.debes", MoneyLabel(fraud.LoanDebt)) : null,
                LawNote = definition == null ? string.Empty : Text(FraudRules.LawNoteKey, MoneyLabel(FraudRules.ThresholdToday(Session.World, Session.Content, player))),
                Cares = BankCares(player),
            };
        }

        /// <summary>
        /// Tu último reclamo por fraude, para su página en la app de tu banco; null si nunca te
        /// vaciaron la cuenta o todavía no reclamas.
        /// </summary>
        public FraudClaimView? FraudClaim()
        {
            Character player = Session.World.Player;
            FraudCase? fraud = player.Fraud;
            if (fraud == null || fraud.Bank <= 0 || (!fraud.Claimed && fraud.Outcome.Length == 0))
            {
                return null;
            }

            var view = new FraudClaimView
            {
                Law = Text(FraudRules.ClaimTitleKey),
                BankLogoId = player.Account?.BankId ?? string.Empty,
                Cares = BankCares(player),
            };

            if (fraud.Outcome == "sin_reclamo")
            {
                view.Refunded = MoneyLabel(0);
                view.RefundedLabel = Text("ui.noche.reclamo.no_reclamaste");
                view.RefundedStamp = Text("ui.noche.reclamo.timbre.sin_reclamo");
                view.Unclaimed = true;
                return view;
            }

            decimal rest = fraud.Bank - fraud.Refunded;
            bool all = rest <= 0;
            view.Refunded = MoneyLabel(fraud.Refunded);
            view.RefundedLabel = Text(all ? "ui.noche.reclamo.todo" : "ui.noche.reclamo.al_tiro");
            view.RefundedStamp = Text("ui.noche.reclamo.timbre.devuelto");
            if (fraud.Outcome == "ganado")
            {
                // Ganaste el juicio: el banco devolvió el resto y anuló el crédito.
                view.Rest = MoneyLabel(fraud.Bank - fraud.Refunded > 0 ? fraud.Bank - fraud.Refunded : 0);
                view.RestReason = Text("ui.noche.reclamo.ganado");
                view.RestStamp = Text("ui.noche.reclamo.timbre.ganado");
                view.RestGood = true;
                return view;
            }

            if (all)
            {
                return view;
            }

            view.Rest = MoneyLabel(rest);
            switch (fraud.Outcome)
            {
                case "perdido":
                    view.RestReason = Text("ui.noche.reclamo.perdido");
                    view.RestStamp = Text("ui.noche.reclamo.timbre.perdido");
                    break;
                case "aceptado":
                    view.RestReason = Text("ui.noche.reclamo.aceptado");
                    view.RestStamp = Text("ui.noche.reclamo.timbre.aceptado");
                    break;
                default:
                    view.RestReason = Text("ui.noche.reclamo.culpa_grave");
                    view.RestStamp = Text("ui.noche.reclamo.timbre.suspendido");
                    view.Next = Text("ui.noche.reclamo.juzgado");
                    break;
            }

            return view;
        }

        /// <summary>
        /// Tus escudos contra el robo (en Tu dinero): los dos seguros de tu país con su precio al
        /// mes, tus cuidados y el recibo del año. Null si tu país no tiene esta parte de la noche.
        /// </summary>
        public ShieldsView? Shields()
        {
            Character player = Session.World.Player;
            FraudDefinition? fraud = FraudRules.Of(Session.Content, player);
            if (fraud == null)
            {
                return null;
            }

            var shields = new List<ShieldView>();
            decimal yearCost = 0;
            foreach ((string? serviceId, string detail) in new[] { (fraud.PhoneInsurance, "ui.noche.escudos.celular"), (fraud.BankInsurance, "ui.noche.escudos.banco") })
            {
                ServiceDefinition? service = serviceId == null ? null : ServiceRules.ServicesFor(Session.Content, player).FirstOrDefault(s => s.Id == serviceId);
                if (service == null || service.Options.Count == 0)
                {
                    continue;
                }

                bool active = player.Services.TryGetValue(service.Id, out string? option);
                decimal monthly = FraudRules.Today(Session.World, player, service.Option(option ?? service.Options[0].Id)!.Price);
                if (active)
                {
                    yearCost += monthly * 12;
                }

                string extra = serviceId == fraud.PhoneInsurance ? MoneyLabel(FraudRules.Today(Session.World, player, fraud.PhoneDeductible)) : string.Empty;
                shields.Add(new ShieldView(service.Icon ?? string.Empty, T(service.Id), Text(detail, extra), MoneyLabel(monthly), active));
            }

            List<CareChipView> cares = Cares(player);
            shields.Add(new ShieldView("🔐", Text("ui.noche.escudos.cuidados"), Text("ui.noche.escudos.cuidados.detalle"), Text("ui.noche.escudos.gratis"), cares.All(c => c.Done)));

            int year = Session.World.Date.Year;
            IEnumerable<BankMovement> thisYear = player.Account?.Movements.Where(m => m.Date.Year == year) ?? Enumerable.Empty<BankMovement>();
            List<BankMovement> uses = thisYear.Where(m => m.Id == FraudRules.BankInsuranceMovement || m.Id == FraudRules.DeductibleMovement).ToList();
            decimal saved = uses.Where(m => m.Id == FraudRules.BankInsuranceMovement).Sum(m => m.Amount);
            bool newPhone = uses.Any(m => m.Id == FraudRules.DeductibleMovement);
            bool insured = shields.Take(shields.Count - 1).Any(s => s.Active);

            var view = new ShieldsView
            {
                Shields = shields,
                Cares = cares,
                Year = year.ToString(System.Globalization.CultureInfo.InvariantCulture),
                YearCost = MoneyLabel(yearCost),
                Saved = newPhone ? (saved > 0 ? Text("ui.noche.escudos.salvo_y_celular", MoneyLabel(saved)) : Text("ui.noche.escudos.otro_celular")) : MoneyLabel(saved),
            };
            if (insured)
            {
                view.StampGood = uses.Count > 0;
                view.Stamp = Text(uses.Count > 0 ? "ui.noche.escudos.timbre.usaste" : "ui.noche.escudos.timbre.no_usaste");
            }

            return view;
        }

        /// <summary>El comprobante que viene como foto con un mensaje (idea 56), o null si ese mensaje no trae.</summary>
        private ChatReceiptView? ChatReceipt(Character player, Devices.ChatMessage message)
        {
            ChatDefinition? chat = Session.Content.Chat(message.TextKey);
            if (chat?.CompiledReceipt == null)
            {
                return null;
            }

            double amount = chat.CompiledReceipt.Evaluate(new EventScope(Session.World, Session.Content, player, null, true)).AsNumber(chat.Id + " comprobante");
            return amount > 0 ? new ChatReceiptView(MoneyLabel((decimal)amount), T(chat.Id + ".comprobante")) : null;
        }

        /// <summary>Los cuidados que mira el banco para decir "culpa grave" (bloqueo y claves).</summary>
        private List<CareChipView> BankCares(Character player) => new List<CareChipView>
        {
            new CareChipView(Text("ui.noche.cuidado.bloqueo"), player.HasFlag(FraudRules.LockFlag)),
            new CareChipView(Text("ui.noche.cuidado.claves"), player.HasFlag(FraudRules.KeysFlag)),
        };

        /// <summary>Todos tus cuidados: los del banco y, si tienes acciones, la segunda clave en Mercado.</summary>
        private List<CareChipView> Cares(Character player)
        {
            List<CareChipView> cares = BankCares(player);
            if (player.Portfolio != null && player.Portfolio.Holdings.Any())
            {
                cares.Add(new CareChipView(Text("ui.noche.cuidado.segunda_clave"), player.HasFlag(FraudRules.SecondKeyFlag)));
            }

            return cares;
        }

        /// <summary>El logo de Mercado (la app de la bolsa) en la línea del fraude.</summary>
        private const string MercadoLogo = "mercado";

        /// <summary>El logo de Mensajito en la línea del fraude.</summary>
        private const string MensajitoLogo = "mensajito";
    }
}
