using System;
using System.Collections.Generic;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>
    /// Lo que se ve si dejas de pagar tu casa (D7b-3d, bocetos aprobados por Isaias el 12-12-2026): tu dividendo
    /// atrasado con el camino al remate, ponerte al día, y la liquidación del remate. Las reglas están en
    /// <see cref="HomeForeclosureRules"/>.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Tu dividendo atrasado y el juicio, o null si estás al día (o no tienes crédito).</summary>
        public HomeForeclosureView? HomeForeclosure()
        {
            World world = Session.World;
            Character player = world.Player;
            OwnedHome? home = player.Home;
            HomeForeclosureDefinition? definition = HomeForeclosureRules.Definition(Session.Content, player);
            if (home == null || definition == null)
            {
                return null;
            }

            Debt? mortgage = HomeKeysRules.Mortgage(Session.Content, player);
            HomeForeclosure? lawsuit = home.Foreclosure;
            int late = mortgage?.MonthsLate ?? 0;
            if (lawsuit == null && late <= 0)
            {
                return null;
            }

            bool sued = lawsuit?.Sued == true;
            bool notice = lawsuit?.NoticeSent == true;
            bool auctioned = lawsuit?.Auctioned == true;
            int stage = auctioned ? 5 : notice ? 3 : sued ? 2 : lawsuit?.CollectorId != null ? 1 : 0;
            string stampKey = auctioned ? "rematada" : notice ? "remate_fijado" : sued ? "en_juicio" : "atrasado";
            int months = sued ? lawsuit!.MonthsOwed : late;
            var view = new HomeForeclosureView
            {
                Stamp = T("ui.remate.timbre." + stampKey),
                DoorFact = auctioned ? T("ui.remate.puerta.rematada")
                    : Text(months == 1 ? "ui.remate.puerta.uno" : "ui.remate.puerta.varios", months) + (stage >= 2 ? " · " + T("ui.remate.etapa." + stampKey) : string.Empty),
                ReceiptTitle = T("ui.remate.recibo"),
                ReceiptMonth = T("ui.mes." + world.Date.Month),
                ReceiptFrom = home.Purchase.PaidWith != null && HasText(home.Purchase.PaidWith) ? T(home.Purchase.PaidWith) : T("ui.remate.tu_banco"),
                ReceiptAmount = MoneyLabel(HomeForeclosureRules.Installment(Session.Content, player)),
                OlderReceipts = Math.Max(0, Math.Min(5, months - 1)),
                Auctioned = auctioned,
            };

            decimal toCatchUp = HomeForeclosureRules.ToCatchUp(Session.Content, player);
            if (!auctioned)
            {
                view.OwedTitle = T(sued && definition.ClaimsAll ? "ui.remate.salvar_casa" : "ui.remate.ponerte_al_dia");
                view.Owed = MoneyLabel(toCatchUp);
                view.OwedNote = sued && definition.ClaimsAll && lawsuit!.Penalty == 0
                    ? Text("ui.remate.debes_todo_inicio", MoneyLabel(toCatchUp - lawsuit.Costs), MoneyLabel(lawsuit.Costs))
                    : sued && definition.ClaimsAll
                    ? Text("ui.remate.debes_todo", MoneyLabel(toCatchUp - lawsuit!.Penalty - lawsuit.Costs), MoneyLabel(lawsuit.Penalty), MoneyLabel(lawsuit.Costs))
                    : sued
                    ? Text("ui.remate.debes_juicio", lawsuit!.MonthsOwed, MoneyLabel(lawsuit.Owed), MoneyLabel(lawsuit.Penalty), MoneyLabel(lawsuit.Costs))
                    : Text(late == 1 ? "ui.remate.debes_uno" : "ui.remate.debes_varios", late);
                view.CanCatchUp = toCatchUp > 0 && player.Money >= toCatchUp;
                view.CatchUpLabel = Text(sued ? "ui.remate.boton.pagar_todo" : "ui.remate.boton.pagar_atrasados", MoneyLabel(toCatchUp));
                view.CatchUpNote = view.CanCatchUp ? T(sued ? (definition.ClaimsAll ? "ui.remate.pagar_nota.todo" : "ui.remate.pagar_nota.juicio") : "ui.remate.pagar_nota.atraso") : Text("ui.remate.no_alcanza", MoneyLabel(player.Money));
            }

            if (sued && definition.Law != null)
            {
                view.Law = T(definition.Law);
            }

            // Idea 1: lo que falta, en meses.
            if (!sued)
            {
                int left = Math.Max(0, definition.LawsuitMonths - late);
                view.Countdown = left <= 1 ? T("ui.remate.cuenta.demanda_ya") : Text("ui.remate.cuenta.demanda", left);
                view.CountdownTitle = T("ui.remate.cuenta.demanda_titulo");
                view.CountdownNote = Text("ui.remate.cuenta.demanda_nota", definition.LawsuitMonths);
            }
            else if (!auctioned && HomeForeclosureRules.MonthsToAuction(world, player) is int toAuction)
            {
                view.Countdown = toAuction <= 1 ? T("ui.remate.cuenta.remate_ya") : Text("ui.remate.cuenta.remate", toAuction);
                view.CountdownTitle = T("ui.remate.cuenta.remate_titulo");
                view.CountdownNote = T("ui.remate.cuenta.remate_nota");
            }

            Character? person = sued ? HomeForeclosureRules.Receptor(world, player) : HomeForeclosureRules.Collector(world, player);
            if (person != null)
            {
                view.PersonId = person.Id;
                view.PersonName = person.FirstName + " " + person.LastName.Split(' ')[0];
                view.PersonLine = T(sued ? "ui.remate.persona.receptor" : "ui.remate.persona.cobranza");
            }

            view.Steps = ForeclosureSteps(world, definition, lawsuit, stage);
            return view;
        }

        /// <summary>
        /// El camino como un envío que sigues: los dividendos sin pagar, la llamada de cobranza, la demanda, el
        /// aviso y el remate; cada uno con su mes (el que viene con "¿?" si se sabe).
        /// </summary>
        private List<RentStepView> ForeclosureSteps(World world, HomeForeclosureDefinition definition, HomeForeclosure? lawsuit, int stage)
        {
            string State(int step) => step < stage ? "hecho" : step == stage ? "ahora" : "falta";
            string Month(int? week) => week is int w ? T("ui.mes." + new GameDate(w).Month) : string.Empty;
            string Expected(int? week) => week is int w ? Text("ui.arrendar.paso.mes_esperado", T("ui.mes." + new GameDate(w).Month)) : string.Empty;
            int? auction = lawsuit?.AuctionWeek;
            int? noticeWeek = auction is int a ? a - HomeRentalRules.Weeks(definition.NoticeMonths) : (int?)null;
            var steps = new List<RentStepView>
            {
                new RentStepView(T("ui.remate.paso.atraso"), T("ui.remate.paso.atraso_nota"), string.Empty, State(0)),
                new RentStepView(T("ui.remate.paso.cobranza"), T("ui.remate.paso.cobranza_nota"), string.Empty, State(1)),
                new RentStepView(T("ui.remate.paso.demanda"), T("ui.remate.paso.demanda_nota"), Month(lawsuit?.SuedWeek), State(2)),
                new RentStepView(T("ui.remate.paso.aviso"), T("ui.remate.paso.aviso_nota"), stage >= 3 ? Month(noticeWeek) : Expected(noticeWeek), State(3)),
                new RentStepView(T("ui.remate.paso.remate"), T("ui.remate.paso.remate_nota"), stage >= 4 ? Month(auction) : Expected(auction), State(4)),
            };
            if (definition.ShowsSalaryShare)
            {
                // El camino argentino aprobado termina en la entrega de la casa.
                steps.Add(new RentStepView(T("ui.remate.paso.entrega"), T("ui.remate.paso.entrega_nota"), Expected(lawsuit?.HandoverWeek), State(5)));
            }

            return steps;
        }

        /// <summary>Pagas lo atrasado (antes de la demanda) o todo lo que cobra el juicio (idea 5).</summary>
        public HousingAnswerView CatchUpHome()
        {
            World world = Session.World;
            Character player = world.Player;
            bool sued = player.Home?.Foreclosure?.Sued == true;
            if (!HomeForeclosureRules.CatchUp(world, Session.Content, player))
            {
                return new HousingAnswerView(false, T("ui.remate.respuesta.no"), T("ui.remate.respuesta.no_nota"));
            }

            return new HousingAnswerView(true, T(sued ? "ui.remate.respuesta.salvada" : "ui.remate.respuesta.al_dia"),
                T(sued ? "ui.remate.respuesta.salvada_nota" : "ui.remate.respuesta.al_dia_nota"));
        }

        /// <summary>La liquidación del remate de tu casa, o null si nunca te remataron una.</summary>
        public AuctionedHomeView? AuctionedHome()
        {
            World world = Session.World;
            Character player = world.Player;
            HomeForeclosureRecord? record = player.ForeclosedHome;
            if (record == null)
            {
                return null;
            }

            var lines = new List<SellLineView> { new SellLineView(T(record.ToBank ? "ui.remate.liquidacion.precio_banco" : "ui.remate.liquidacion.precio"), MoneyLabel(record.Price), false) };
            if (record.Mortgage > 0)
            {
                lines.Add(new SellLineView(T("ui.remate.liquidacion.credito"), "−" + MoneyLabel(record.Mortgage), true));
            }

            if (record.Penalty > 0)
            {
                lines.Add(new SellLineView(T("ui.remate.liquidacion.mora"), "−" + MoneyLabel(record.Penalty), true));
            }

            if (record.Costs > 0)
            {
                lines.Add(new SellLineView(T("ui.remate.liquidacion.costas"), "−" + MoneyLabel(record.Costs), true));
            }

            string month = T("ui.mes." + record.AuctionedOn.Month);
            bool left = record.Leftover > 0;
            var view = new AuctionedHomeView
            {
                Title = T("ui.remate.liquidacion.titulo"),
                Heading = (month + " · " + TypeTitle(record.TypeId) + " · " + T(record.CommuneId)).ToUpperInvariant(),
                Stamp = T(record.ToBank ? "ui.remate.timbre.para_el_banco" : "ui.remate.timbre.rematada"),
                Lines = lines,
                NetTitle = T(left ? "ui.remate.liquidacion.saldo" : "ui.remate.liquidacion.sobrante"),
                Net = MoneyLabel(left ? record.Leftover : record.Surplus),
                NetGood = !left,
                ValueTitle = T("ui.remate.liquidacion.valia"),
                Value = MoneyLabel(record.Value),
                ValueNote = T(record.ToBank ? "ui.remate.liquidacion.valia_banco" : "ui.remate.liquidacion.valia_nota"),
                LastTitle = Text("ui.remate.ultima_vez", month.ToLowerInvariant()),
                TypeId = record.TypeId,
                FormId = record.CountryId.Length == 0 ? string.Empty : HousingRules.FormOf(Session.Content, player, record.TypeId) ?? string.Empty,
                Class = record.CountryId.Length == 0 ? string.Empty : HousingClass(player, record.TypeId),
                Recent = world.Date.WeeksSince(record.AuctionedOn) < GameDate.WeeksPerYear,
            };
            if (player.Home?.Foreclosure?.HandoverWeek is int handover)
            {
                view.Handover = Text("ui.remate.entregas", T("ui.mes." + new GameDate(handover).Month));
            }

            return view;
        }

        /// <summary>
        /// Las salidas de tu dividendo (D7b-3d-3): repactar (si estás atrasado), el seguro de cesantía del crédito y
        /// pedirle plata a tu gente (si estás atrasado). Null si no tienes crédito o tu país no tiene remate.
        /// </summary>
        public HomeExitsView? HomeExits()
        {
            World world = Session.World;
            Character player = world.Player;
            HomeForeclosureDefinition? definition = HomeForeclosureRules.Definition(Session.Content, player);
            if (definition == null || HomeKeysRules.Mortgage(Session.Content, player) == null || player.Home?.Foreclosure?.Auctioned == true)
            {
                return null;
            }

            var view = new HomeExitsView();
            if (definition.Reschedule != null && MortgageRescheduleRules.Applies(Session.Content, player))
            {
                view.ShowReschedule = true;
                view.RescheduleTitle = T("ui.remate.repactar.titulo");
                view.RescheduleNote = T("ui.remate.repactar.nota");
                view.InstallmentTitle = T("ui.remate.repactar.cuota");
                MortgageRescheduleRules.Refusal why = MortgageRescheduleRules.WhyNot(world, Session.Content, player);
                view.RescheduleBlocked = why == MortgageRescheduleRules.Refusal.None ? string.Empty : T("ui.remate.repactar.no." + RefusalKey(why));
                decimal today = HomeForeclosureRules.Installment(Session.Content, player);
                view.RescheduleOptions = MortgageRescheduleRules.Options(world, Session.Content, player)
                    .Select(years => MortgageRescheduleRules.Quote(Session.Content, player, years))
                    .Where(q => q != null)
                    .Select(q => new HomeRescheduleOptionView(
                        q!.Years,
                        q.Years == 0 ? T("ui.remate.repactar.mismo_plazo") : Text("ui.remate.repactar.anos", q.Years),
                        MoneyLabel(q.Installment),
                        q.Installment == today
                            ? T("ui.remate.repactar.igual")
                            : Text(q.Installment < today ? "ui.remate.repactar.baja" : "ui.remate.repactar.sube", MoneyLabel(System.Math.Abs(today - q.Installment))),
                        q.Installment <= today,
                        q.ExtraTotal > 0 ? Text("ui.remate.repactar.mas_total", MoneyLabel(q.ExtraTotal)) : T("ui.remate.repactar.sin_mas"),
                        q.Years == 0 ? T("ui.remate.repactar.boton_mismo") : Text("ui.remate.repactar.boton", q.Years)))
                    .ToList();
            }

            if (definition.Insurance is MortgageInsuranceDefinition insurance)
            {
                view.ShowInsurance = true;
                view.InsuranceTitle = T("ui.remate.seguro.titulo");
                view.InsuranceDividends = insurance.Dividends;
                string premium = MoneyLabel(MortgageInsuranceRules.Premium(Session.Content, player));
                if (MortgageInsuranceRules.Covers(world, Session.Content, player))
                {
                    int left = MortgageInsuranceRules.DividendsLeft(world, Session.Content, player);
                    view.InsurancePaying = true;
                    view.InsurancePaid = insurance.Dividends - left;
                    view.InsuranceLine = Text("ui.remate.seguro.pagando", left);
                }
                else if (MortgageInsuranceRules.IsInsured(player))
                {
                    int waiting = MortgageInsuranceRules.WaitingMonthsLeft(world, Session.Content, player);
                    view.InsuranceLine = waiting > 0
                        ? Text("ui.remate.seguro.carencia", premium, waiting)
                        : Text("ui.remate.seguro.tienes", premium, insurance.Dividends, insurance.MonthsInJob);
                    view.CanCancel = true;
                    view.CancelLabel = T("ui.remate.seguro.boton_dejar");
                }
                else
                {
                    view.CanContract = MortgageInsuranceRules.CanContract(Session.Content, player);
                    view.InsuranceLine = view.CanContract
                        ? Text("ui.remate.seguro.ofrece", insurance.Dividends, insurance.MonthsInJob, insurance.WaitingMonths)
                        : T("ui.remate.seguro.no_tienes");
                    view.ContractLabel = Text("ui.remate.seguro.boton_contratar", premium);
                }
            }

            // En juicio ya no sirve pagar la cuota entre dos: el banco cobra todo.
            if (player.Home?.Foreclosure?.Sued != true && HomePartnerPayRules.Partner(world, Session.Content, player) is Character partner && !HomePartnerPayRules.Pays(world, Session.Content, player))
            {
                decimal quota = HomeKeysRules.Dividend(world, Session.Content, player);
                decimal share = HomePartnerPayRules.Share(world, Session.Content, player, quota);
                view.ShowPartner = true;
                view.PartnerTitle = T("ui.remate.pareja.titulo");
                view.PartnerId = partner.Id;
                view.PartnerName = partner.FirstName + " " + partner.LastName.Split(' ')[0];
                view.PartnerLine = Text("ui.remate.pareja.gana", MoneyLabel(RoommateRules.Income(world, Session.Content, partner)));
                view.PartnerGain = Text("ui.remate.pareja.bueno", MoneyLabel(quota - share), MoneyLabel(quota));
                view.PartnerLoss = T("ui.remate.pareja.malo");
                view.PartnerBlocked = HomePartnerPayRules.WhyNot(world, Session.Content, player) == HomePartnerPayRules.Refusal.AskedRecently ? Text("ui.remate.pareja.hace_poco", partner.FirstName) : string.Empty;
                view.PartnerButton = Text("ui.remate.pareja.boton", partner.FirstName);
            }

            if (definition.ShowsSalaryShare && player.Home != null && (HomeForeclosureRules.ToCatchUp(Session.Content, player) > 0 || HomeQuota()?.Over == true)
                && HomeSaleRules.Definition(Session.Content, player) != null)
            {
                decimal units = HomeValueRules.Units(world, Session.Content, player) ?? player.Home.Purchase.AgreedUnitPrice;
                decimal net = HomeSaleRules.Settlement(world, Session.Content, player, units, byBroker: true).Net;
                view.ShowSell = true;
                view.SellTitle = T("ui.remate.vender.titulo");
                view.SellNote = T("ui.remate.vender.nota");
                view.SellNetTitle = T(net >= 0 ? "ui.remate.vender.te_queda" : "ui.remate.vender.te_falta");
                view.SellNet = MoneyLabel(Math.Abs(net));
                view.SellNetGood = net >= 0;
                view.SellButton = T(player.Home.Sale != null ? "ui.remate.vender.boton_venta" : "ui.remate.vender.boton");
            }

            if (definition.AskPeople is HomeLoanAskDefinition ask && HomeForeclosureRules.ToCatchUp(Session.Content, player) > 0)
            {
                view.ShowPeople = true;
                view.PeopleTitle = T("ui.remate.gente.titulo");
                view.PeopleNote = Text("ui.remate.gente.nota", MoneyLabel(HomeForeclosureRules.ToCatchUp(Session.Content, player)));
                view.People = HomeLoanRules.Candidates(world, Session.Content, player)
                    .Take(3)
                    .Select(p => new HomeLenderView(p.Id, p.FirstName + " " + p.LastName.Split(' ')[0], LenderRole(player, p, ask), Text("ui.remate.gente.boton", p.FirstName)))
                    .ToList();
                view.PeopleEmpty = player.HomeLoan != null
                    ? Text("ui.remate.gente.ya_debes", HomeLoanRules.Lender(world, player)?.FirstName ?? string.Empty)
                    : T("ui.remate.gente.nadie");
            }

            return view;
        }

        /// <summary>Qué es tuyo quien te podría prestar ("Mamá", "Pareja", "Amistad").</summary>
        private string LenderRole(Character player, Character person, HomeLoanAskDefinition ask)
        {
            foreach (string role in ask.Roles)
            {
                if (Devices.ChatSystem.PeopleAs(Session.World, player, role, 0).Any(p => p.Id == person.Id))
                {
                    return T("ui.relacion." + (role == "amigo" ? "amistad" : role));
                }
            }

            return string.Empty;
        }

        private static string RefusalKey(MortgageRescheduleRules.Refusal why) => why switch
        {
            MortgageRescheduleRules.Refusal.NoJob => "sin_trabajo",
            MortgageRescheduleRules.Refusal.AskedThisMonth => "este_mes",
            MortgageRescheduleRules.Refusal.RecentlyRescheduled => "reciente",
            MortgageRescheduleRules.Refusal.TooOld => "edad",
            _ => "al_dia",
        };

        /// <summary>Le pides al banco repactar alargando el crédito esos años (idea 2).</summary>
        public HousingAnswerView AskReschedule(int years)
        {
            bool sued = Session.World.Player.Home?.Foreclosure?.Sued == true;
            if (MortgageRescheduleRules.Ask(Session.World, Session.Content, Session.World.Player, years))
            {
                MortgageRescheduleQuote? quote = MortgageRescheduleRules.Quote(Session.Content, Session.World.Player, 0);
                return new HousingAnswerView(true, T("ui.remate.repactar.si"),
                    Text(sued ? "ui.remate.repactar.si_nota_juicio" : "ui.remate.repactar.si_nota", MoneyLabel(quote?.Installment ?? 0)));
            }

            return new HousingAnswerView(false, T("ui.remate.repactar.no"), T("ui.remate.repactar.no_nota"));
        }

        /// <summary>Le pides plata a esa persona para ponerte al día (idea 7).</summary>
        public HousingAnswerView AskHomeLoan(int personId)
        {
            World world = Session.World;
            if (!world.TryGetCharacter(personId, out Character? person))
            {
                return new HousingAnswerView(false, T("ui.remate.gente.respuesta.no"), string.Empty);
            }

            string name = person!.FirstName;
            return HomeLoanRules.Ask(world, Session.Content, world.Player, person) switch
            {
                HomeLoanRules.Answer.Lent => new HousingAnswerView(true, Text("ui.remate.gente.respuesta.si", name), Text("ui.remate.gente.respuesta.si_nota", name)),
                HomeLoanRules.Answer.CannotAfford => new HousingAnswerView(false, Text("ui.remate.gente.respuesta.no_alcanza", name), Text("ui.remate.gente.respuesta.no_alcanza_nota", name)),
                HomeLoanRules.Answer.NoTrust => new HousingAnswerView(false, Text("ui.remate.gente.respuesta.no_confia", name), Text("ui.remate.gente.respuesta.no_confia_nota", name)),
                _ => new HousingAnswerView(false, T("ui.remate.gente.respuesta.no"), string.Empty),
            };
        }

        /// <summary>
        /// Tu cuota de este mes y qué parte de lo que ganas se lleva (Argentina), o null si el país no lo mide o
        /// no tienes crédito.
        /// </summary>
        public HomeQuotaView? HomeQuota()
        {
            World world = Session.World;
            Character player = world.Player;
            HomeForeclosureDefinition? definition = HomeForeclosureRules.Definition(Session.Content, player);
            decimal quota = HomeKeysRules.Dividend(world, Session.Content, player);
            if (definition == null || !definition.ShowsSalaryShare || quota <= 0 || player.Home?.Foreclosure?.Auctioned == true)
            {
                return null;
            }

            bool shared = HomePartnerPayRules.Pays(world, Session.Content, player);
            decimal partnerPart = shared ? HomePartnerPayRules.Share(world, Session.Content, player, quota) : 0;
            decimal earns = HomeLoanRules.Earns(world, Session.Content, player);
            double limit = PurchaseRules.Terms(Session.Content, player)!.MaxPaymentShare;
            double? share = earns > 0 ? (double)((quota - partnerPart) / earns) : (double?)null;
            var view = new HomeQuotaView
            {
                Title = T("ui.remate.cuota.titulo"),
                Amount = MoneyLabel(quota),
                Note = T("ui.remate.cuota.nota"),
                Share = share,
                Limit = limit,
                Scale = Math.Max(2 * limit, share ?? 0),
                ShareTitle = T(shared ? "ui.remate.cuota.tu_parte" : "ui.remate.cuota.de_tu_sueldo"),
                ShareLabel = Text("ui.remate.cuota.porcentaje", Percent(Math.Round(share ?? 0, 2))),
                LowLabel = Text("ui.remate.cuota.porcentaje", 0),
                LimitLabel = Text("ui.remate.cuota.porcentaje", Percent(limit)),
                Over = share == null || share > limit,
            };
            view.DoorFact = share == null ? view.Amount : Text("ui.remate.cuota.puerta", view.Amount, view.ShareLabel);
            view.ShareNote = share == null
                ? T("ui.remate.cuota.sin_sueldo")
                : Text(view.Over ? "ui.remate.cuota.pasa" : "ui.remate.cuota.dentro", Percent(limit));
            if (shared && world.TryGetCharacter(player.Home!.PartnerPaysId!.Value, out Character? partner))
            {
                view.PartnerId = partner!.Id;
                view.PartnerName = partner.FirstName + " " + partner.LastName.Split(' ')[0];
                view.PartnerLine = Text("ui.remate.pareja.paga", MoneyLabel(partnerPart), MoneyLabel(quota - partnerPart));
            }

            return view;
        }

        /// <summary>Le pides a tu pareja que pague la cuota contigo (D7b-3d-4).</summary>
        public HousingAnswerView AskPartnerPay()
        {
            World world = Session.World;
            string name = HomePartnerPayRules.Partner(world, Session.Content, world.Player)?.FirstName ?? string.Empty;
            return HomePartnerPayRules.Ask(world, Session.Content, world.Player)
                ? new HousingAnswerView(true, Text("ui.remate.pareja.si", name), T("ui.remate.pareja.si_nota"))
                : new HousingAnswerView(false, Text("ui.remate.pareja.no", name), T("ui.remate.pareja.no_nota"));
        }

        /// <summary>Contratas el seguro de cesantía del crédito (idea 3).</summary>
        public HousingAnswerView ContractHomeInsurance() =>
            MortgageInsuranceRules.Contract(Session.World, Session.Content, Session.World.Player)
                ? new HousingAnswerView(true, T("ui.remate.seguro.respuesta.si"), Text("ui.remate.seguro.respuesta.si_nota", MortgageInsuranceDefinitionOf()?.WaitingMonths ?? 0))
                : new HousingAnswerView(false, T("ui.remate.seguro.respuesta.no"), T("ui.remate.seguro.no_tienes"));

        /// <summary>Dejas el seguro de cesantía del crédito.</summary>
        public HousingAnswerView CancelHomeInsurance()
        {
            MortgageInsuranceRules.Cancel(Session.World.Player);
            return new HousingAnswerView(true, T("ui.remate.seguro.respuesta.dejado"), T("ui.remate.seguro.respuesta.dejado_nota"));
        }

        private MortgageInsuranceDefinition? MortgageInsuranceDefinitionOf() =>
            MortgageInsuranceRules.Definition(Session.Content, Session.World.Player);

        /// <summary>La puerta "Tu dividendo" del banco: el dato de hoy (al día o atrasado), o null sin crédito hipotecario.</summary>
        private BankDoorView? DividendDoor(Character player)
        {
            if (HomeForeclosure() is HomeForeclosureView late)
            {
                return new BankDoorView(BankDoorView.Dividend, T("ui.banco.puerta.dividendo"), late.DoorFact, true);
            }

            Debt? mortgage = HomeKeysRules.Mortgage(Session.Content, player);
            return mortgage == null ? null
                : new BankDoorView(BankDoorView.Dividend, T("ui.banco.puerta.dividendo"),
                    Text("ui.banco.puerta.dividendo_al_dia", MoneyLabel(HomeKeysRules.Dividend(Session.World, Session.Content, player))), false);
        }
    }
}
