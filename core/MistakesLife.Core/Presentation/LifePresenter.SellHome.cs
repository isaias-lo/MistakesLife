using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Vender tu casa (D7b-3c): ver <see cref="HomeSaleRules"/>.</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Cuántas frases distintas puede decir un comprador en su carta.</summary>
        private const int BuyerQuotes = 4;

        /// <summary>Venderla, o null si no tienes casa o tu país todavía no lo tiene.</summary>
        public SellHomeView? SellHome()
        {
            World world = Session.World;
            Character player = world.Player;
            OwnedHome? home = player.Home;
            HomeSaleDefinition? definition = HomeSaleRules.Definition(Session.Content, player);
            PurchaseTermsDefinition? terms = PurchaseRules.Terms(Session.Content, player);
            if (home == null || definition == null || terms == null || HomeValueRules.Definition(Session.Content, player) == null)
            {
                return null;
            }

            HomeSale? sale = home.Sale;
            var view = new SellHomeView
            {
                Brand = terms.Brand,
                Sign = T("ui.vender.letrero"),
                SeenAs = T("ui.arrendar.asi_te_ven"),
                ListingLine = TypeTitle(home.TypeId) + " · " + T(home.CommuneId),
                PriceTitle = T("ui.vender.precio_titulo"),
                BrokerTitle = T("ui.arrendar.corredor_titulo"),
                WithBroker = T("ui.arrendar.con_corredor"),
                WithoutBroker = T("ui.arrendar.sin_corredor"),
                ListLabel = T("ui.vender.boton.publicar"),
                UnlistLabel = T("ui.vender.boton.sacar"),
                PassLabel = T("ui.arrendar.boton.pasar"),
                UnitNote = terms.ShowInPesos ? Text("ui.vender.unidad_nota", T(terms.Unit + ".nombre"), MoneyLabel(PurchaseRules.UnitValue(world, Session.Content, player))) : string.Empty,
                MarketIndex = definition.PriceSteps.IndexOf(0) < 0 ? definition.PriceSteps.Count / 2 : definition.PriceSteps.IndexOf(0),
            };

            HistoryAndNearby(view, world, player, terms);
            if (sale == null)
            {
                HomeSaleRules.Refusal why = HomeSaleRules.WhyNotList(Session.Content, player);
                if (why != HomeSaleRules.Refusal.None)
                {
                    view.Stage = "no_puede";
                    view.Note = T("ui.vender.rechazo." + SaleRefusalKey(why));
                    return view;
                }

                view.Stage = "publicar";
                view.SignModel = "letrero." + view.Brand;
                view.Prices = SellPrices(world, player, definition, terms, true);
                view.PricesWithoutBroker = SellPrices(world, player, definition, terms, false);
                SellPrice(view, world, player, terms, HomeSaleRules.AskedUnits(world, Session.Content, player, view.MarketIndex));
                decimal fee = Math.Round(HomeValueRules.Money(world, Session.Content, player) * (decimal)(definition.BrokerFee * (1 + definition.BrokerFeeTax)), 0, MidpointRounding.AwayFromZero);
                view.BrokerNote = Text("ui.vender.corredor_nota", Percent(definition.BrokerFee), MoneyLabel(fee), definition.MonthsWithoutBroker);
                view.Note = T("ui.vender.publicar_nota");
                return view;
            }

            SellPrice(view, world, player, terms, sale.AskedUnits);
            if (sale.Lowered)
            {
                view.Lowered = Text("ui.vender.bajo_precio", PricePair(world, player, terms, sale.FirstAskedUnits).Big);
            }

            if (sale.HasBuyer)
            {
                SaleTrack(view, world, player, definition, terms, sale);
                return view;
            }

            view.SignModel = sale.Unsolicited ? string.Empty : "letrero." + view.Brand;
            IReadOnlyList<Character> offers = HomeSaleRules.Offers(world, player);
            if (offers.Count > 0)
            {
                view.Stage = sale.Unsolicited ? "sin_publicar" : "ofertas";
                view.Offers = offers.Select(o => Offer(world, player, terms, o)).ToList();
                view.Note = sale.Unsolicited ? T("ui.vender.sin_publicar_nota") : Text("ui.vender.ofertas", offers.Count);
            }
            else
            {
                view.Stage = "esperando";
                int weeks = Math.Max(1, HomeSaleRules.OfferWeeks(Session.Content, player) - (world.Date.TotalWeeks - (sale.ListedWeek ?? world.Date.TotalWeeks)));
                view.Note = sale.ListedWeek == null ? T("ui.vender.sin_ofertas") : Text("ui.vender.esperando", Months(weeks));
                int visits = HomeSaleRules.VisitsThisMonth(world, Session.Content, player);
                view.Visits = Text(visits == 1 ? "ui.vender.visitas_una" : "ui.vender.visitas", visits);
                view.VisitsNote = T(sale.PriceStep > view.MarketIndex ? "ui.vender.visitas_nota.alto" : sale.PriceStep < view.MarketIndex ? "ui.vender.visitas_nota.bajo" : "ui.vender.visitas_nota.mercado");
            }

            if (HomeSaleRules.SuggestsLowering(world, Session.Content, player))
            {
                view.SuggestLower = true;
                view.LowerNote = T("ui.vender.bajar_nota");
                view.LowerLabel = Text("ui.vender.boton.bajar", PricePair(world, player, terms, HomeSaleRules.AskedUnits(world, Session.Content, player, sale.PriceStep - 1)).Big);
            }

            return view;
        }

        /// <summary>La liquidación de la última casa que vendiste, o null si nunca vendiste una.</summary>
        public SoldHomeView? SoldHome()
        {
            World world = Session.World;
            Character player = world.Player;
            HomeSaleRecord? record = player.SoldHome;
            if (record == null)
            {
                return null;
            }

            CountryDefinition? country = record.CountryId.Length == 0 ? null : Session.Content.GetCountry(record.CountryId);
            PurchaseTermsDefinition? terms = country?.Economy?.Housing?.Purchase;
            HomeSaleDefinition? definition = terms?.Sale;
            var lines = new List<SellLineView> { new SellLineView(T("ui.vender.liquidacion.precio"), MoneyLabel(record.Price), false, terms == null ? string.Empty : UnitLabel(terms, record.Units)) };
            if (record.Mortgage > 0)
            {
                lines.Add(new SellLineView(T("ui.vender.liquidacion.alzamiento"), "−" + MoneyLabel(record.Mortgage), true));
            }

            if (record.Prepayment > 0)
            {
                lines.Add(new SellLineView(Text("ui.vender.liquidacion.prepago", Decimal1(definition?.PrepaymentInterestMonths ?? 0)), "−" + MoneyLabel(record.Prepayment), true));
            }

            if (record.Broker > 0)
            {
                lines.Add(new SellLineView(Text("ui.vender.liquidacion.corredor", Percent(definition?.BrokerFee ?? 0)), "−" + MoneyLabel(record.Broker), true));
            }

            if (record.Costs > 0)
            {
                lines.Add(new SellLineView(T("ui.vender.liquidacion.gastos"), "−" + MoneyLabel(record.Costs), true));
            }

            if (record.Tax > 0)
            {
                lines.Add(new SellLineView(T("ui.vender.liquidacion.impuesto"), "−" + MoneyLabel(record.Tax), true));
            }

            decimal gain = record.GainUnits;
            string sign = gain < 0 ? "−" : string.Empty;
            (string gainBig, string gainSmall) = terms == null ? (string.Empty, string.Empty) : PricePair(world, player, terms, Math.Abs(gain));
            string gainLabel = gainBig.Length == 0 ? string.Empty : sign + gainBig;
            string gainNote = gain <= 0 ? T("ui.vender.ganancia.perdiste")
                : definition != null && definition.ExemptGain > 0 && terms != null
                    ? Text(record.Tax > 0 ? "ui.vender.ganancia.paga" : "ui.vender.ganancia.exenta", UnitLabel(terms, definition.ExemptGain), Percent(definition.GainTax))
                    : T("ui.vender.ganancia.sin_impuesto");
            if (gainSmall.Length > 0)
            {
                gainNote = sign + gainSmall + ". " + gainNote;
            }

            string month = T("ui.mes." + record.SoldOn.Month);
            string heading = (month + " · " + TypeTitle(record.TypeId) + " · " + T(record.CommuneId)).ToUpperInvariant();
            return new SoldHomeView(T("ui.vender.liquidacion.titulo"), heading, T("ui.vender.timbre.vendida"), lines, T("ui.vender.liquidacion.a_tu_cuenta"),
                (record.Net < 0 ? "−" : string.Empty) + MoneyLabel(Math.Abs(record.Net)), record.Net >= 0,
                T(gain >= 0 ? "ui.vender.ganancia.titulo" : "ui.vender.ganancia.titulo_perdida"), gainLabel, gainNote,
                Text("ui.vender.ultima_vez", month.ToLowerInvariant()), record.TypeId,
                country == null ? string.Empty : HousingRules.FormOf(Session.Content, player, record.TypeId) ?? string.Empty,
                country == null ? string.Empty : HousingClass(player, record.TypeId), terms?.Brand ?? "mitecho")
            {
                Recent = world.Date.WeeksSince(record.SoldOn) < GameDate.WeeksPerYear,
            };
        }

        /// <summary>Publicas tu casa a la venta con ese precio (su posición), con corredor o sin él.</summary>
        public HousingAnswerView ListHomeForSale(int priceStep, bool byBroker)
        {
            HomeSaleRules.Refusal why = HomeSaleRules.List(Session.World, Session.Content, Session.World.Player, priceStep, byBroker);
            return why == HomeSaleRules.Refusal.None
                ? new HousingAnswerView(true, T("ui.vender.respuesta.publicada"), T(byBroker ? "ui.vender.respuesta.publicada_corredor" : "ui.vender.respuesta.publicada_nota"))
                : new HousingAnswerView(false, T("ui.vender.respuesta.no"), T("ui.vender.rechazo." + SaleRefusalKey(why)));
        }

        /// <summary>Sacas el aviso de venta, o rechazas la oferta que te llegó sin publicar.</summary>
        public void UnlistHomeForSale() => HomeSaleRules.Unlist(Session.World.Player);

        /// <summary>Aceptas lo que ofrece ese comprador, o le contraofertas al medio ("medio") y puede irse.</summary>
        public HousingAnswerView AcceptHomeOffer(int personId, string deal = "suyo")
        {
            World world = Session.World;
            Character player = world.Player;
            if (!world.TryGetCharacter(personId, out Character? buyer))
            {
                return new HousingAnswerView(false, T("ui.vender.respuesta.no"), T("ui.vender.rechazo.no_oferta"));
            }

            HomeSaleRules.Refusal why = HomeSaleRules.Accept(world, Session.Content, player, buyer, deal == "medio" ? HomeRentalRules.Deal.Middle : HomeRentalRules.Deal.Theirs);
            if (why == HomeSaleRules.Refusal.Declined)
            {
                return new HousingAnswerView(false, Text("ui.arrendar.respuesta.no_acepto", buyer.FirstName), T("ui.vender.rechazo.no_acepto"));
            }

            if (why != HomeSaleRules.Refusal.None)
            {
                return new HousingAnswerView(false, T("ui.vender.respuesta.no"), T("ui.vender.rechazo." + SaleRefusalKey(why)));
            }

            PurchaseTermsDefinition terms = PurchaseRules.Terms(Session.Content, player)!;
            HomeSaleStepDefinition? step = HomeSaleRules.CurrentStep(Session.Content, player);
            return new HousingAnswerView(true, Text("ui.vender.respuesta.trato", buyer.FirstName, PricePair(world, player, terms, player.Home!.Sale!.AgreedUnits).Big),
                step == null ? string.Empty : Text("ui.vender.respuesta.trato_nota", T("ui.vender.paso." + step.Id)));
        }

        /// <summary>Te arrepientes de vender: pagas la multa o devuelves la seña doble si ya firmaste.</summary>
        public HousingAnswerView BackOutOfSale()
        {
            World world = Session.World;
            Character player = world.Player;
            decimal cost = HomeSaleRules.BackOutCost(world, Session.Content, player);
            HomeSaleRules.Refusal why = HomeSaleRules.BackOut(world, Session.Content, player);
            return why == HomeSaleRules.Refusal.None
                ? new HousingAnswerView(true, T("ui.vender.respuesta.arrepentida"), cost > 0 ? Text("ui.vender.respuesta.arrepentida_multa", MoneyLabel(cost)) : T("ui.vender.respuesta.arrepentida_nota"))
                : new HousingAnswerView(false, T("ui.vender.respuesta.no"), T("ui.vender.rechazo." + SaleRefusalKey(why)));
        }

        /// <summary>Bajas el precio del aviso un paso (idea 4).</summary>
        public HousingAnswerView LowerHomePrice()
        {
            World world = Session.World;
            Character player = world.Player;
            HomeSaleRules.Refusal why = HomeSaleRules.LowerPrice(world, Session.Content, player);
            return why == HomeSaleRules.Refusal.None
                ? new HousingAnswerView(true, T("ui.vender.respuesta.bajado"), Text("ui.vender.respuesta.bajado_nota", PricePair(world, player, PurchaseRules.Terms(Session.Content, player)!, player.Home!.Sale!.AskedUnits).Big))
                : new HousingAnswerView(false, T("ui.vender.respuesta.no"), T("ui.vender.rechazo." + SaleRefusalKey(why)));
        }

        /// <summary>Un precio de casa en la moneda grande y la chica (Chile: pesos y UF; Argentina: dólares y pesos).</summary>
        private (string Big, string Small) PricePair(World world, Character player, PurchaseTermsDefinition terms, decimal units)
        {
            string pesos = MoneyLabel(HomeSaleRules.Money(world, Session.Content, player, units));
            string unit = UnitLabel(terms, units);
            return terms.ShowInPesos ? (pesos, unit) : (unit, pesos);
        }

        private void SellPrice(SellHomeView view, World world, Character player, PurchaseTermsDefinition terms, decimal units)
        {
            (string big, string small) = PricePair(world, player, terms, units);
            view.Price = big;
            view.PriceSmall = small;
        }

        private List<SellPriceView> SellPrices(World world, Character player, HomeSaleDefinition definition, PurchaseTermsDefinition terms, bool byBroker)
        {
            var prices = new List<SellPriceView>();
            for (int i = 0; i < definition.PriceSteps.Count; i++)
            {
                double step = definition.PriceSteps[i];
                decimal units = HomeSaleRules.AskedUnits(world, Session.Content, player, i);
                (string big, string small) = PricePair(world, player, terms, units);
                HomeSaleRecord record = HomeSaleRules.Settlement(world, Session.Content, player, units, byBroker);
                int months = (i < definition.OfferMonths.Count ? definition.OfferMonths[i] : 3) + (byBroker ? 0 : definition.MonthsWithoutBroker);
                string tag = step == 0 ? T("ui.vender.precio.tasacion") : (step > 0 ? "+" : "−") + Percent(Math.Abs(step)) + " %";
                prices.Add(new SellPriceView(i, tag, Months(HomeRentalRules.Weeks(months)), big, small, SettlementLines(record, definition), T("ui.vender.te_queda"),
                    (record.Net < 0 ? "−" : string.Empty) + MoneyLabel(Math.Abs(record.Net)), record.Net >= 0));
            }

            return prices;
        }

        private List<SellLineView> SettlementLines(HomeSaleRecord record, HomeSaleDefinition definition)
        {
            var lines = new List<SellLineView> { new SellLineView(T("ui.vender.te_pagan"), MoneyLabel(record.Price), false) };
            if (record.Mortgage > 0)
            {
                lines.Add(new SellLineView(T("ui.vender.le_debes"), "−" + MoneyLabel(record.Mortgage), true));
            }

            if (record.Prepayment > 0)
            {
                lines.Add(new SellLineView(Text("ui.vender.liquidacion.prepago", Decimal1(definition.PrepaymentInterestMonths)), "−" + MoneyLabel(record.Prepayment), true));
            }

            if (record.Broker > 0)
            {
                lines.Add(new SellLineView(Text("ui.vender.liquidacion.corredor", Percent(definition.BrokerFee)), "−" + MoneyLabel(record.Broker), true));
            }

            foreach (HomeSaleCostDefinition cost in definition.Costs)
            {
                lines.Add(new SellLineView(T("ui.vender.gasto." + cost.Id), "−" + MoneyLabel(Math.Round(record.Price * (decimal)cost.PriceShare, 0, MidpointRounding.AwayFromZero)), true));
            }

            if (record.Tax > 0)
            {
                lines.Add(new SellLineView(T("ui.vender.liquidacion.impuesto"), "−" + MoneyLabel(record.Tax), true));
            }

            return lines;
        }

        private BuyerOfferView Offer(World world, Character player, PurchaseTermsDefinition terms, Character buyer)
        {
            HomeSale sale = player.Home!.Sale!;
            decimal offer = HomeSaleRules.OfferUnits(world, Session.Content, player, buyer);
            (string big, string small) = PricePair(world, player, terms, offer);
            bool preapproved = HomeSaleRules.Preapproved(world, Session.Content, player, buyer);
            decimal less = sale.AskedUnits - offer;
            string lessStamp = !sale.Unsolicited && less > 0 ? T("ui.vender.timbre.menos") : string.Empty;
            string lessLine = lessStamp.Length > 0 ? Text("ui.vender.quiere_bajar", PricePair(world, player, terms, less).Big) : string.Empty;
            string middle = lessStamp.Length > 0 ? Text("ui.vender.boton.medio", PricePair(world, player, terms, HomeSaleRules.MiddleUnits(world, Session.Content, player, buyer)).Big) : string.Empty;
            string work = WorkLine(buyer);
            string kind = sale.Unsolicited ? "sin_publicar" : lessStamp.Length > 0 ? "menos" : "precio";
            int quote = 1 + (int)((uint)GameRandom.StableHash("cita_venta." + buyer.Id.ToString(CultureInfo.InvariantCulture)) % BuyerQuotes);
            return new BuyerOfferView(buyer.Id, FullName(buyer), Text("ui.edad.anos", buyer.AgeInYears(world.Date)), work.Length == 0 ? T("ui.arrendar.sin_trabajo") : work,
                big, small, preapproved, T(preapproved ? "ui.vender.timbre.preaprobado" : "ui.vender.timbre.sin_preaprobado"),
                T(preapproved ? "ui.vender.credito.preaprobado" : "ui.vender.credito.sin_preaprobado"), lessStamp, lessLine,
                T("ui.vender.cita." + kind + "." + quote), Text("ui.vender.boton.aceptar", big), middle);
        }

        private void SaleTrack(SellHomeView view, World world, Character player, HomeSaleDefinition definition, PurchaseTermsDefinition terms, HomeSale sale)
        {
            view.Stage = "venta";
            Character? buyer = HomeSaleRules.Buyer(world, player);
            view.BuyerId = buyer?.Id ?? 0;
            view.Agreed = PricePair(world, player, terms, sale.AgreedUnits).Big;
            view.BuyerLine = buyer == null ? string.Empty : Text("ui.vender.trato_con", buyer.FirstName, view.Agreed);
            view.TrackTitle = T("ui.vender.seguimiento");
            GameDate agreed = sale.AgreedOn ?? world.Date;
            var steps = new List<RentStepView> { new RentStepView(T("ui.vender.paso.aceptada"), view.BuyerLine, T("ui.mes." + agreed.Month), "hecho") };
            GameDate end = agreed;
            for (int i = 0; i < definition.Steps.Count; i++)
            {
                HomeSaleStepDefinition step = definition.Steps[i];
                end = end.AddWeeks(HomeRentalRules.Weeks(step.Months));
                string state = i < sale.Step ? "hecho" : i == sale.Step ? "ahora" : "falta";
                string when = state == "hecho" ? T("ui.mes." + end.Month) : Text("ui.arrendar.paso.mes_esperado", T("ui.mes." + end.Month));
                steps.Add(new RentStepView(T("ui.vender.paso." + step.Id), T("ui.vender.paso." + step.Id + "_nota"), when, state));
            }

            steps.Add(new RentStepView(T("ui.vender.paso.entrega"), T("ui.vender.paso.entrega_nota"), Text("ui.arrendar.paso.mes_esperado", T("ui.mes." + end.Month)), "falta"));
            view.Steps = steps;
            if (player.Home!.LivesThere)
            {
                view.MoveNote = Text(player.Lease == null ? "ui.vender.te_mudas" : "ui.vender.te_mudas_arriendas", T("ui.mes." + end.Month).ToLowerInvariant());
            }

            if (buyer != null)
            {
                Devices.Chat? chat = player.Chats?.Chats.FirstOrDefault(c => c.OtherId == buyer.Id);
                Devices.ChatMessage? message = chat?.Messages.LastOrDefault(m => !m.FromPlayer);
                if (message != null)
                {
                    view.BuyerMessage = ChatText(player, buyer.Id, message);
                    view.BuyerMessageWhen = WhenLabel(world.Date.WeeksSince(message.Date));
                }
            }

            decimal cost = HomeSaleRules.BackOutCost(world, Session.Content, player);
            view.BackOutLabel = T("ui.vender.boton.arrepentirse");
            view.BackOutNote = cost > 0 ? Text(definition.DepositUpFront ? "ui.vender.arrepentirse.sena" : "ui.vender.arrepentirse.multa", MoneyLabel(cost)) : T("ui.vender.arrepentirse.gratis");
        }

        private void HistoryAndNearby(SellHomeView view, World world, Character player, PurchaseTermsDefinition terms)
        {
            IReadOnlyList<(int Year, decimal Units)> history = HomeSaleRules.History(world, Session.Content, player);
            if (history.Count >= 2)
            {
                view.HistoryTitle = T("ui.vender.historial");
                double low = history.Min(h => (double)h.Units), high = history.Max(h => (double)h.Units);
                view.History = history.Select(h => high - low < 1e-9 ? 0.5 : 0.15 + (0.85 * ((double)h.Units - low) / (high - low))).ToList();
                view.HistoryFirst = Text("ui.vender.historial.desde", history[0].Year, PricePair(world, player, terms, history[0].Units).Big);
                view.HistoryLast = PricePair(world, player, terms, history[history.Count - 1].Units).Big;
                decimal change = history[0].Units <= 0 ? 0 : (history[history.Count - 1].Units / history[0].Units) - 1;
                view.HistoryNote = Text(change >= 0 ? "ui.vender.historial.subio" : "ui.vender.historial.bajo", Percent(Math.Abs((double)change)));
            }

            IReadOnlyList<(decimal Units, int MonthsAgo)> nearby = HomeSaleRules.NearbySales(world, Session.Content, player);
            if (nearby.Count > 0)
            {
                OwnedHome home = player.Home!;
                view.NearbyTitle = Text("ui.vender.vendidas_cerca", T(home.CommuneId));
                view.Nearby = nearby.Select(n =>
                {
                    (string big, string small) = PricePair(world, player, terms, n.Units);
                    return new SellLineView(TypeTitle(home.TypeId) + " · " + Text(n.MonthsAgo == 1 ? "ui.vender.hace_mes" : "ui.vender.hace_meses", n.MonthsAgo), big, false, small);
                }).ToList();
            }
        }

        /// <summary>Nombre de la vivienda ("Casa pareada de 2 pisos"), no el del arriendo.</summary>
        private string TypeTitle(string typeId) => T(HasText(typeId + ".titulo") ? typeId + ".titulo" : typeId);

        /// <summary>"un mes" o "unos 3 meses", desde semanas.</summary>
        private string Months(int weeks)
        {
            int months = Math.Max(1, (int)Math.Round(weeks * 12.0 / GameDate.WeeksPerYear, MidpointRounding.AwayFromZero));
            return months == 1 ? T("ui.vender.un_mes") : Text("ui.vender.meses", months);
        }

        private string Decimal1(double value) =>
            value.ToString(value % 1 == 0 ? "0" : "0.0", CultureInfo.InvariantCulture).Replace(".", T("ui.separador_decimal"));

        private static string SaleRefusalKey(HomeSaleRules.Refusal why)
        {
            switch (why)
            {
                case HomeSaleRules.Refusal.MovingIn:
                    return "mudanza";
                case HomeSaleRules.Refusal.Rented:
                    return "arrendada";
                case HomeSaleRules.Refusal.Selling:
                    return "vendiendo";
                case HomeSaleRules.Refusal.NotOffered:
                    return "no_oferta";
                case HomeSaleRules.Refusal.Lowest:
                    return "mas_bajo";
                case HomeSaleRules.Refusal.Declined:
                    return "no_acepto";
                case HomeSaleRules.Refusal.Auctioned:
                    return "rematada";
                default:
                    return "no_se_puede";
            }
        }
    }
}
