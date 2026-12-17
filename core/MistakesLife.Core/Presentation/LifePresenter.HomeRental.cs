using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MistakesLife.Core.Characters;
using MistakesLife.Core.Content;
using MistakesLife.Core.Economy;
using MistakesLife.Core.Life;
using MistakesLife.Core.Randomness;
using MistakesLife.Core.Time;
using MistakesLife.Core.Worlds;

namespace MistakesLife.Core.Presentation
{
    /// <summary>Arrendar tu casa (D7b-3b): ver <see cref="HomeRentalRules"/>.</summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Arrendar tu casa, o null si no tienes casa o tu país todavía no lo tiene.</summary>
        public HomeRentalView? HomeRental()
        {
            HomeRentalView? view = HomeRentalBody();
            Character player = Session.World.Player;
            if (view != null && player.Home != null)
            {
                decimal market = HomeRentalRules.Today(Session.World, player, HomeRentalRules.MarketRentBase(Session.Content, player) ?? 0);
                view.MarketTitle = market > 0 ? Text("ui.arrendar.mercado_titulo", T(player.Home.CommuneId)) : string.Empty;
                view.MarketAmount = market > 0 ? Text("ui.arrendar.al_mes", MoneyLabel(market)) : string.Empty;
            }

            if (view != null && player.Home != null)
            {
                Decorate(view, player);
                DecorateExtras(view, player);
            }

            return view;
        }

        private HomeRentalView? HomeRentalBody()
        {
            World world = Session.World;
            Character player = world.Player;
            OwnedHome? home = player.Home;
            HomeRentalDefinition? definition = HomeRentalRules.Definition(Session.Content, player);
            if (home == null || definition == null)
            {
                return null;
            }

            HomeRental? rental = home.Rental;
            decimal market = HomeRentalRules.Today(world, player, HomeRentalRules.MarketRentBase(Session.Content, player) ?? 0);
            decimal rent = rental?.TenantId != null ? rental.MonthlyRent : market;
            decimal dividend = HomeKeysRules.Dividend(world, Session.Content, player);
            decimal value = HomeValueRules.Money(world, Session.Content, player);
            string marketLabel = market > 0 ? Text("ui.arrendar.mercado", T(home.CommuneId), MoneyLabel(market)) : string.Empty;
            string yieldLabel = value > 0 && rent > 0 ? Text("ui.arrendar.rentabilidad", Percent((double)(rent * 12 / value))) : string.Empty;
            string dividendLabel = dividend > 0 ? Text("ui.arrendar.dividendo", MoneyLabel(dividend)) : string.Empty;
            decimal balance = rent - dividend;
            string balanceLabel = dividend <= 0 ? T("ui.arrendar.sin_dividendo")
                : balance >= 0 ? Text("ui.arrendar.sobra", MoneyLabel(balance))
                : Text("ui.arrendar.falta", MoneyLabel(-balance));
            string taxLabel = HomeRentalRules.RentTaxExempt(Session.Content, player) ? Text("ui.arrendar.dfl2", definition.RentTaxExemptArea) : string.Empty;
            var noPrices = new List<HomeRentalOptionView>();
            var noApplicants = new List<TenantApplicantView>();
            var noRows = new List<ProfileRowView>();
            bool canMoveIn = HomeKeysRules.CanMoveIn(player) && home.MoveDate == null;

            if (rental?.TenantId != null)
            {
                Character? tenant = HomeRentalRules.Tenant(world, player);
                return new HomeRentalView("arrendada", string.Empty, marketLabel, yieldLabel, dividendLabel, balanceLabel, balance >= 0 || dividend <= 0, taxLabel,
                    noPrices, noPrices, string.Empty, noApplicants,
                    tenant == null ? string.Empty : Text("ui.arrendar.arrendatario", FullName(tenant)),
                    TenantRows(world, player, definition, rental), rental.EndsOn == null, false);
            }

            HomeRentalRules.Refusal why = HomeRentalRules.WhyNotList(Session.Content, player);
            if (why != HomeRentalRules.Refusal.None && rental == null)
            {
                return new HomeRentalView("no_puede", T("ui.arrendar.rechazo." + RefusalKey(why)), marketLabel, yieldLabel, dividendLabel, balanceLabel,
                    balance >= 0 || dividend <= 0, taxLabel, noPrices, noPrices, string.Empty, noApplicants, string.Empty, noRows, false, canMoveIn);
            }

            if (rental != null && rental.ListedWeek != null)
            {
                return new HomeRentalView("esperando", Text("ui.arrendar.esperando", MoneyLabel(rental.MonthlyRent)), marketLabel, yieldLabel, dividendLabel, balanceLabel,
                    balance >= 0 || dividend <= 0, taxLabel, noPrices, noPrices, string.Empty, noApplicants, string.Empty, noRows, false, canMoveIn);
            }

            IReadOnlyList<Character> applicants = HomeRentalRules.Applicants(world, player);
            if (rental != null && applicants.Count > 0)
            {
                decimal asked = rental.MonthlyRent;
                return new HomeRentalView("postulantes", Text("ui.arrendar.postulantes", applicants.Count, MoneyLabel(asked)), marketLabel, yieldLabel, dividendLabel, balanceLabel,
                    asked >= dividend || dividend <= 0, taxLabel, noPrices, noPrices, string.Empty,
                    applicants.Select(a => Applicant(world, player, a, asked)).ToList(), string.Empty, noRows, false, canMoveIn);
            }

            var prices = new List<HomeRentalOptionView>();
            for (int i = 0; i < definition.PriceSteps.Count; i++)
            {
                double step = definition.PriceSteps[i];
                string kind = step < 0 ? "bajo" : step > 0 ? "alto" : "mercado";
                prices.Add(new HomeRentalOptionView(i, MoneyLabel(HomeRentalRules.Today(world, player, HomeRentalRules.AskedBase(Session.Content, player, i))), T("ui.arrendar.precio." + kind)));
            }

            var deposits = definition.DepositMonths
                .Select(m => new HomeRentalOptionView(m, Text(m == 1 ? "ui.arrendar.garantia_mes" : "ui.arrendar.garantia_meses", m), T("ui.arrendar.garantia.nota")))
                .ToList();
            string broker = Text("ui.arrendar.corredor", MoneyLabel(HomeRentalRules.BrokerFee(world, Session.Content, player, market)), definition.BrokerApplicantWeeks);
            string note = rental != null ? T("ui.arrendar.sin_postulantes") : T("ui.arrendar.publicar_nota");
            return new HomeRentalView("publicar", note, marketLabel, yieldLabel, dividendLabel, balanceLabel, balance >= 0 || dividend <= 0, taxLabel,
                prices, deposits, broker, noApplicants, string.Empty, noRows, false, canMoveIn);
        }

        /// <summary>Publicas tu casa con ese precio (su posición), esa garantía y con corredor o sin él.</summary>
        public HousingAnswerView ListHome(int priceStep, int depositMonths, bool byBroker)
        {
            Character player = Session.World.Player;
            HomeRentalRules.Refusal why = HomeRentalRules.List(Session.World, Session.Content, player, priceStep, depositMonths, byBroker);
            return why == HomeRentalRules.Refusal.None
                ? new HousingAnswerView(true, T("ui.arrendar.respuesta.publicada"), T(byBroker ? "ui.arrendar.respuesta.publicada_corredor" : "ui.arrendar.respuesta.publicada_nota"))
                : new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.rechazo." + RefusalKey(why)));
        }

        /// <summary>Sacas el aviso de tu casa (si todavía no la arriendas).</summary>
        public void UnlistHome() => HomeRentalRules.Unlist(Session.World.Player);

        /// <summary>
        /// Eliges a quien te arrienda la casa. Si pidió rebaja (idea 3), <paramref name="deal"/> dice si le
        /// aceptas lo suyo ("suyo") o le ofreces quedarse al medio ("medio"), y puede irse.
        /// </summary>
        public HousingAnswerView AcceptTenant(int personId, string deal = "tuyo")
        {
            World world = Session.World;
            Character player = world.Player;
            if (!world.TryGetCharacter(personId, out Character? person))
            {
                return new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.rechazo.postulante"));
            }

            HomeRentalRules.Deal terms = deal == "suyo" ? HomeRentalRules.Deal.Theirs : deal == "medio" ? HomeRentalRules.Deal.Middle : HomeRentalRules.Deal.Asked;
            HomeRentalRules.Refusal why = HomeRentalRules.Accept(world, Session.Content, player, person, terms);
            if (why == HomeRentalRules.Refusal.Declined)
            {
                return new HousingAnswerView(false, Text("ui.arrendar.respuesta.no_acepto", person.FirstName), T("ui.arrendar.rechazo.no_acepto"));
            }

            return why == HomeRentalRules.Refusal.None
                ? new HousingAnswerView(true, Text("ui.arrendar.respuesta.elegido", person.FirstName), Text("ui.arrendar.respuesta.elegido_nota", MoneyLabel(player.Home!.Rental!.Deposit), MoneyLabel(player.Home.Rental.MonthlyRent)))
                : new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.rechazo." + RefusalKey(why)));
        }

        /// <summary>Le pides la casa a tu arrendatario: se va cuando se cumplan el contrato y el aviso.</summary>
        public HousingAnswerView AskForHome()
        {
            World world = Session.World;
            Character player = world.Player;
            return HomeRentalRules.AskForHome(world, Session.Content, player) && player.Home?.Rental?.EndsOn is GameDate ends
                ? new HousingAnswerView(true, T("ui.arrendar.respuesta.pedida"), Text("ui.arrendar.respuesta.pedida_nota", DateLabel(ends)))
                : new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.rechazo.arrendada"));
        }

        /// <summary>Te mudas a tu casa (está libre y no vives ahí): dejas tu arriendo, con los meses de aviso que falten.</summary>
        public HousingAnswerView MoveIntoOwnHome()
        {
            World world = Session.World;
            Character player = world.Player;
            if (!HomeKeysRules.CanMoveIn(player) || player.Home!.MoveDate != null)
            {
                return new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T(HomeRentalRules.IsRented(player) ? "ui.arrendar.rechazo.arrendada" : "ui.arrendar.rechazo.vives"));
            }

            decimal cost = player.Lease == null ? 0 : HomeKeysRules.NoticeCost(world, Session.Content, player);
            HomeKeysRules.MoveIn(world, Session.Content, player);
            return new HousingAnswerView(true, T("ui.arrendar.respuesta.mudanza"), cost > 0 ? Text("ui.arrendar.respuesta.mudanza_aviso", MoneyLabel(cost)) : T("ui.arrendar.respuesta.mudanza_nota"));
        }

        private TenantApplicantView Applicant(World world, Character player, Character applicant, decimal asked)
        {
            (decimal income, bool household) = HomeRentalRules.ApplicantIncome(world, Session.Content, applicant);
            string work = WorkLine(applicant);
            string incomeLabel = income <= 0 ? T("ui.arrendar.sin_ingresos")
                : Text(household ? "ui.arrendar.hogar_gana" : "ui.arrendar.gana", MoneyLabel(income), Percent(asked <= 0 ? 0 : (double)(income / asked) / 100));
            bool knows = HomeRentalRules.KnowsDebts(player);
            string debts = !knows ? T("ui.arrendar.deudas.no_sabes") : T(applicant.Delinquent ? "ui.arrendar.deudas.si" : "ui.arrendar.deudas.no");
            HomeRentalRules.Reference reference = HomeRentalRules.ReferenceOf(world, Session.Content, player, applicant);
            string referenceKey = reference == HomeRentalRules.Reference.Good ? "buena" : reference == HomeRentalRules.Reference.Late ? "tarde" : "mala";
            var view = new TenantApplicantView(applicant.Id, FullName(applicant) + " · " + Text("ui.edad.anos", applicant.AgeInYears(world.Date)),
                work.Length == 0 ? T("ui.arrendar.sin_trabajo") : work, incomeLabel, income <= 0, debts, knows && applicant.Delinquent,
                T("ui.arrendar.referencia." + referenceKey), reference != HomeRentalRules.Reference.Good)
            {
                FullName = FullName(applicant),
                Age = Text("ui.edad.anos", applicant.AgeInYears(world.Date)),
                DebtsUnknown = !knows,
                IncomeStamp = T(income <= 0 ? "ui.arrendar.timbre.sin_ingresos" : "ui.arrendar.timbre.gana"),
                DebtsStamp = T(!knows ? "ui.arrendar.timbre.deudas_no_se" : applicant.Delinquent ? "ui.arrendar.timbre.deudas" : "ui.arrendar.timbre.sin_deudas"),
                ReferenceStamp = T("ui.arrendar.timbre." + referenceKey),
                Quote = T("ui.arrendar.cita." + referenceKey + "." + (1 + (int)((uint)GameRandom.StableHash("cita_arriendo." + applicant.Id.ToString(CultureInfo.InvariantCulture)) % QuotesPerKind))),
            };

            // Pide rebaja (idea 3): ofrece menos; puedes aceptar lo suyo o quedarse al medio.
            double discount = HomeRentalRules.DiscountOf(world, Session.Content, player, applicant);
            if (discount > 0)
            {
                view.OfferAmount = MoneyLabel(Rounded(asked * (decimal)(1 - discount)));
                view.Offer = Text("ui.arrendar.ofrece", view.OfferAmount, Percent(discount));
                view.Middle = Text("ui.arrendar.al_medio", MoneyLabel(Rounded(asked * (decimal)(1 - (discount / 2)))));
            }

            // Conoce a alguien de tu gente (idea 4).
            if (HomeRentalRules.CommonAcquaintance(world, player, applicant) is Character common)
            {
                string relation = ContactRelation(player, common);
                view.Knows = relation.Length > 0 ? Text("ui.arrendar.conoce_lazo", FullName(common), relation.ToLowerInvariant()) : Text("ui.arrendar.conoce", FullName(common));
                view.KnowsId = common.Id;
            }

            return view;
        }

        private List<ProfileRowView> TenantRows(World world, Character player, HomeRentalDefinition definition, HomeRental rental)
        {
            var rows = new List<ProfileRowView>();
            int every = HousingRules.RulesFor(Session.Content, player)?.AdjustEveryMonths ?? 12;
            string since = rental.StartedOn is GameDate started ? DateLabel(started) : string.Empty;
            rows.Add(new ProfileRowView("arriendo", T("ui.arrendar.fila.arriendo"), MoneyLabel(rental.MonthlyRent), Text("ui.arrendar.fila.arriendo_nota", since, every)));
            rows.Add(new ProfileRowView("garantia", T("ui.arrendar.fila.garantia"), MoneyLabel(rental.Deposit), T("ui.arrendar.garantia.nota")));
            if (rental.EndsOn is GameDate ends)
            {
                rows.Add(new ProfileRowView("se_va", T("ui.arrendar.fila.se_va"), DateLabel(ends), T("ui.arrendar.fila.se_va_nota")));
            }
            else if (HomeRentalRules.EndIfAskedToday(world, Session.Content, player) is GameDate ifAsked)
            {
                int notice = HomeRentalRules.NoticeMonths(world, Session.Content, player);
                rows.Add(new ProfileRowView("aviso", T("ui.arrendar.fila.aviso"), DateLabel(ifAsked),
                    notice > 0 ? Text("ui.arrendar.fila.aviso_ley", notice, definition.TermMonths) : Text("ui.arrendar.fila.aviso_contrato", definition.TermMonths)));
            }

            return rows;
        }

        /// <summary>Cuántas frases distintas hay de cada referencia (ui.arrendar.cita.buena.1 a .3).</summary>
        private const int QuotesPerKind = 3;

        private static decimal Rounded(decimal money) => Math.Round(money / 1000m, MidpointRounding.AwayFromZero) * 1000m;

        /// <summary>
        /// Lo que necesita la pantalla para vivirse dentro de Mi Techo o Mudate (rediseño de Arrendarla aprobado
        /// por Isaias el 07-12-2026, https://claude.ai/artifact/RQTe6JJ6kMrraWWJ9zbiYL): el aviso como lo ven los
        /// demás, las dos cajas (lo que entra y tu dividendo), la franja de tu comuna (idea 1), lo que rinde
        /// (idea 5), y ya arrendada: su cara, el último recibo (idea 2), la tira del año de contrato y su
        /// último mensaje (idea 7).
        /// </summary>
        private void Decorate(HomeRentalView view, Character player)
        {
            World world = Session.World;
            OwnedHome home = player.Home!;
            HomeRental? rental = home.Rental;
            CountryDefinition? country = player.Residence == null ? null : Session.Content.GetCountry(player.Residence.CountryId);
            view.Brand = country?.Economy?.Housing?.Purchase?.Brand ?? "mitecho";
            view.ListingLine = T(home.TypeId) + " · " + T(home.CommuneId);
            view.Sign = T("ui.arrendar.letrero");
            view.SignModel = rental?.TenantId == null ? "letrero." + view.Brand : string.Empty;
            view.PerMonth = T("ui.arrendar.al_mes_corto");

            decimal market = HomeRentalRules.Today(world, player, HomeRentalRules.MarketRentBase(Session.Content, player) ?? 0);
            bool rented = rental?.TenantId != null;
            decimal rent = rented ? rental!.MonthlyRent : rental != null && rental.BaseRent > 0 ? rental.MonthlyRent : market;
            decimal dividend = HomeKeysRules.Dividend(world, Session.Content, player);
            view.InTitle = T(rented ? "ui.arrendar.caja.te_paga" : "ui.arrendar.caja.te_pagarian");
            view.InAmount = rent > 0 ? MoneyLabel(rent) : string.Empty;
            if (rental != null)
            {
                view.DepositNote = Text("ui.arrendar.garantia_carta", Text(rental.DepositMonths == 1 ? "ui.arrendar.garantia_mes" : "ui.arrendar.garantia_meses", rental.DepositMonths));
            }

            if (dividend > 0 && rent > 0)
            {
                view.OutTitle = T("ui.arrendar.caja.dividendo");
                view.OutAmount = MoneyLabel(dividend);
                (view.BalanceTitle, view.BalanceAmount, _, view.InShare, view.OutShare) = Balance(rent, dividend);
            }

            // La franja de lo que se arrienda en tu comuna (idea 1): el arriendo típico ± el rango aprobado
            // (el mismo ±5 % del valor de tu casa, estimación), en una regla de −15 % a +15 %.
            if (market > 0)
            {
                view.BandTitle = Text("ui.arrendar.franja", T(home.CommuneId));
                view.BandLow = MoneyLabel(Rounded(market * (1 - (decimal)BandHalf)));
                view.BandHigh = MoneyLabel(Rounded(market * (1 + (decimal)BandHalf)));
                view.BandFrom = Ruler(1 - BandHalf);
                view.BandTo = Ruler(1 + BandHalf);
            }

            // Lo que te rinde al año (idea 5), junto al depósito a plazo de tu país (sobre la inflación).
            decimal value = HomeValueRules.Money(world, Session.Content, player);
            SavingsProductDefinition? deposit = country?.Economy?.Banks?.Savings?.Products
                .FirstOrDefault(p => p.Kind == SavingsProductDefinition.Deposit && p.NominalRate == null);
            if (deposit != null)
            {
                view.YieldCompare = Text("ui.arrendar.deposito_rinde", (deposit.RealRate < 0 ? "−" : string.Empty) + Percent(Math.Abs(deposit.RealRate)));
            }

            if (value > 0 && rent > 0)
            {
                double yield = (double)(rent * 12 / value);
                view.YieldBig = Percent(yield) + " %";
                view.YieldBetter = deposit == null || yield > deposit.RealRate;
            }

            HomeRentalDefinition? definition = HomeRentalRules.Definition(Session.Content, player);
            if (definition != null && view.Prices.Count == definition.PriceSteps.Count)
            {
                for (int i = 0; i < view.Prices.Count; i++)
                {
                    double step = definition.PriceSteps[i];
                    HomeRentalOptionView option = view.Prices[i];
                    option.Tag = step == 0 ? T("ui.arrendar.tag.mercado") : (step < 0 ? "−" : "+") + Percent(Math.Abs(step)) + " %";
                    int count = i < definition.ApplicantsByPrice.Count ? definition.ApplicantsByPrice[i] : 0;
                    option.Count = Text(count == 1 ? "ui.arrendar.postula" : "ui.arrendar.postulan", count);
                    option.Position = Ruler(1 + step);
                    decimal price = HomeRentalRules.Today(world, player, HomeRentalRules.AskedBase(Session.Content, player, i));
                    if (dividend > 0 && price > 0)
                    {
                        bool good;
                        (option.BalanceTitle, option.Balance, good, option.InShare, option.OutShare) = Balance(price, dividend);
                        option.BalanceGood = good;
                    }

                    if (value > 0 && price > 0)
                    {
                        double optionYield = (double)(price * 12 / value);
                        option.Yield = Percent(optionYield) + " %";
                        option.YieldBetter = deposit == null || optionYield > deposit.RealRate;
                    }
                }
            }


            if (!rented || rental == null || !world.TryGetCharacter(rental.TenantId!.Value, out Character? tenant))
            {
                return;
            }

            int term = definition?.TermMonths ?? 12;
            view.TenantId = tenant.Id;
            view.TenantShort = tenant.FirstName + " " + tenant.LastName.Split(' ')[0];
            view.HouseCaption = Text("ui.arrendar.vive", tenant.FirstName);
            GameDate started = rental.StartedOn ?? world.Date;
            view.TenantSince = Text("ui.arrendar.desde", MonthLabel(started), term);

            // El último recibo y la pila (idea 2): los arriendos que llegaron a tu cuenta.
            IReadOnlyList<BankMovement> payments = HomeRentalRules.Payments(player, started);
            if (payments.Count > 0)
            {
                BankMovement last = payments[payments.Count - 1];
                view.Receipt = new RentReceiptView(T("ui.arrendar.recibo.titulo"), MonthLabel(last.Date), MoneyLabel(last.Amount),
                    Text("ui.arrendar.recibo.de", tenant.FirstName), T("ui.arrendar.recibo.timbre"));
                view.OlderReceipts = Math.Min(2, payments.Count - 1);
            }

            // La tira del año de contrato que corre: los meses pagados con ✓ y los que vienen con su inicial.
            int monthsIn = Math.Max(0, ((world.Date.Year - started.Year) * 12) + world.Date.Month - started.Month);
            int yearStart = (monthsIn / 12) * 12;
            var months = new List<RentMonthView>();
            for (int i = 0; i < 12; i++)
            {
                int month = ((started.Month - 1 + yearStart + i) % 12) + 1;
                // Los últimos meses que te debe van con "!" (D7b-3b-2); los demás que pasaron, pagados.
                int index = yearStart + i;
                bool late = rental.MonthsOwed > 0 && index <= monthsIn && index > monthsIn - rental.MonthsOwed;
                bool paid = !late && (index < monthsIn || (index == monthsIn && payments.Any(m => m.Date.Year == world.Date.Year && m.Date.Month == world.Date.Month)));
                string initial = T("ui.mes." + month);
                months.Add(new RentMonthView(paid ? "✓" : late ? "!" : initial.Substring(0, 1).ToUpperInvariant(), paid) { Late = late });
            }

            view.Months = months;
            view.MonthsTitle = Text("ui.arrendar.meses_titulo", (yearStart / 12) + 1);
            int every = HousingRules.RulesFor(Session.Content, player)?.AdjustEveryMonths ?? 12;
            int left = Math.Max(1, every - rental.MonthsSinceAdjustment);
            view.NextAdjust = Text("ui.arrendar.reajuste", T("ui.mes." + ((((world.Date.Month - 1) + left) % 12) + 1)));

            // Su cara (idea 4 de D7b-3b-2): cambia con cómo va la relación, con la palabra al lado.
            if (PersonMood(tenant.Id) is PersonMoodView mood)
            {
                view.TenantExpression = mood.Expression;
                view.TenantMood = mood.Word;
            }

            view.Trouble = Trouble(world, player, definition, rental, tenant);
            if (view.Trouble != null && rental.MonthsOwed > 0 && rental.Trouble != RentTroubleStage.Installments)
            {
                // El recibo del mes que no llegó, con timbre rojo.
                view.Receipt = new RentReceiptView(T("ui.arrendar.recibo.titulo"), MonthLabel(world.Date), MoneyLabel(rental.MonthlyRent),
                    T("ui.arrendar.recibo.no_llego"), view.Trouble.Stamp) { Late = true };
            }

            // Su último mensaje por Mensajito (idea 7).
            Devices.Chat? chat = player.Chats?.Chats.FirstOrDefault(c => c.OtherId == tenant.Id);
            Devices.ChatMessage? message = chat?.Messages.LastOrDefault(m => !m.FromPlayer);
            if (message != null)
            {
                view.TenantMessage = ChatText(player, tenant.Id, message);
                view.TenantMessageWhen = WhenLabel(world.Date.WeeksSince(message.Date));
            }
        }

        /// <summary>
        /// El cobro si tu arrendatario no paga (D7b-3b-2): cuánto debe, lo que cubre la garantía (idea 2), los
        /// pasos con su mes (idea 1) y qué puedes hacer ahora; null si paga al día.
        /// </summary>
        private RentTroubleView? Trouble(World world, Character player, HomeRentalDefinition? definition, HomeRental rental, Character tenant)
        {
            if (rental.Trouble == RentTroubleStage.None || definition == null)
            {
                return null;
            }

            string stage = rental.Trouble == RentTroubleStage.Late ? "atrasado" : rental.Trouble == RentTroubleStage.Demanded ? "cobrado"
                : rental.Trouble == RentTroubleStage.Installments ? "cuotas" : "juicio";
            decimal lawyer = RentTroubleRules.LawyerFee(world, Session.Content, player);
            var view = new RentTroubleView
            {
                Stage = stage,
                Title = rental.MonthsOwed == 1 ? T("ui.arrendar.cobro.debe_uno") : Text("ui.arrendar.cobro.debe", rental.MonthsOwed),
                Stamp = T("ui.arrendar.cobro.timbre." + stage),
                OwedTitle = T("ui.arrendar.cobro.te_debe"),
                Owed = MoneyLabel(rental.Owed),
                CoversTitle = T("ui.arrendar.cobro.cubre"),
                MonthsCovered = RentTroubleRules.MonthsCovered(rental),
                MonthsOwed = rental.MonthsOwed,
                Law = string.IsNullOrEmpty(definition.CollectionLaw) ? string.Empty : T(definition.CollectionLaw!),
                CanDemand = rental.Trouble == RentTroubleStage.Late,
                CanOffer = RentTroubleRules.CanCollect(player) && !rental.InstallmentsOffered,
                CanSue = RentTroubleRules.CanCollect(player) && definition.LawsuitMonths.Count == 2,
                CanEarly = RentTroubleRules.CanAskEarlyRestitution(Session.Content, player),
                DemandLabel = T("ui.arrendar.cobro.boton.cobrar"),
                OfferLabel = Text("ui.arrendar.cobro.boton.cuotas", Math.Max(1, definition.Installments)),
                SueLabel = Text("ui.arrendar.cobro.boton.demandar", MoneyLabel(lawyer)),
                EarlyLabel = T("ui.arrendar.cobro.boton.anticipada"),
            };
            int covered = view.MonthsCovered;
            view.CoversLabel = covered == 1 ? T("ui.arrendar.cobro.cubre_uno") : Text("ui.arrendar.cobro.cubre_meses", covered);
            switch (rental.Trouble)
            {
                case RentTroubleStage.Installments:
                    view.CostTitle = T("ui.arrendar.cobro.cuota");
                    view.Cost = MoneyLabel(rental.Installment);
                    view.Note = Text("ui.arrendar.cobro.nota.cuotas", rental.InstallmentsLeft);
                    break;
                case RentTroubleStage.Lawsuit:
                    view.CostTitle = T("ui.arrendar.cobro.pierdes");
                    view.Cost = MoneyLabel(rental.MonthlyRent);
                    view.Note = T("ui.arrendar.cobro.nota.juicio");
                    break;
                default:
                    view.CostTitle = T("ui.arrendar.cobro.abogado");
                    view.Cost = MoneyLabel(lawyer);
                    view.Note = T(rental.Trouble == RentTroubleStage.Demanded ? "ui.arrendar.cobro.nota.cobrado" : "ui.arrendar.cobro.nota.atrasado");
                    break;
            }

            decimal cost = rental.Trouble == RentTroubleStage.Installments ? rental.Installment : rental.Trouble == RentTroubleStage.Lawsuit ? rental.MonthlyRent : lawyer;
            decimal top = Math.Max(Math.Max(rental.Owed, cost), 1);
            view.OwedShare = (double)(rental.Owed / top);
            view.CostShare = (double)(cost / top);
            view.Steps = Steps(world, player, definition, rental);
            return view;
        }

        /// <summary>
        /// Los pasos del cobro como un envío que sigues (idea 1): el primer mes impago, el cobro por escrito, la
        /// demanda, el lanzamiento y la casa de vuelta; cada uno con su mes, el que viene con "¿?".
        /// </summary>
        private List<RentStepView> Steps(World world, Character player, HomeRentalDefinition definition, HomeRental rental)
        {
            var steps = new List<RentStepView>();
            Paper? demand = player.Papers.LastOrDefault(p => p.Kind == PaperRules.RentDemand && p.Week >= (rental.StartedOn?.TotalWeeks ?? 0));
            bool sued = rental.Trouble == RentTroubleStage.Lawsuit;
            string country = player.Residence?.CountryId == "pais.argentina" ? "argentina" : "chile";
            steps.Add(new RentStepView(T("ui.arrendar.paso.no_pago"), T("ui.arrendar.paso.no_pago_nota"), string.Empty, "hecho"));
            steps.Add(new RentStepView(T("ui.arrendar.paso." + country + ".cobro"), T("ui.arrendar.paso." + country + ".cobro_nota"),
                demand?.Week is int w ? T("ui.mes." + new GameDate(w).Month) : string.Empty, demand != null ? "hecho" : sued ? "hecho" : "ahora"));
            string suedMonth = rental.SuedOn is GameDate on ? T("ui.mes." + on.Month) : string.Empty;
            steps.Add(new RentStepView(T("ui.arrendar.paso." + country + ".demanda"), T("ui.arrendar.paso." + country + ".demanda_nota"), suedMonth, sued ? "hecho" : demand != null ? "ahora" : "falta"));
            string eviction = rental.EvictionOn is GameDate end ? Text("ui.arrendar.paso.mes_esperado", T("ui.mes." + end.Month)) : string.Empty;
            steps.Add(new RentStepView(T("ui.arrendar.paso." + country + ".lanzamiento"), T("ui.arrendar.paso." + country + ".lanzamiento_nota"), eviction, sued ? "ahora" : "falta"));
            steps.Add(new RentStepView(T("ui.arrendar.paso.vuelve"), T("ui.arrendar.paso.vuelve_nota"), string.Empty, "falta"));
            return steps;
        }

        /// <summary>Le cobras por escrito, con tu firma (idea 5).</summary>
        public HousingAnswerView DemandRent()
        {
            World world = Session.World;
            Character player = world.Player;
            RentTroubleRules.Refusal why = RentTroubleRules.Demand(world, Session.Content, player);
            if (why != RentTroubleRules.Refusal.None)
            {
                return new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.cobro.rechazo." + TroubleKey(why)));
            }

            bool paid = player.Home?.Rental?.Trouble == RentTroubleStage.None;
            return new HousingAnswerView(true, T(paid ? "ui.arrendar.cobro.respuesta.pago" : "ui.arrendar.cobro.respuesta.cobrado"),
                T(paid ? "ui.arrendar.cobro.respuesta.pago_nota" : "ui.arrendar.cobro.respuesta.cobrado_nota"));
        }

        /// <summary>Le ofreces pagar lo que debe en cuotas (idea 3): acepta la mitad de las veces.</summary>
        public HousingAnswerView OfferRentInstallments()
        {
            World world = Session.World;
            Character player = world.Player;
            RentTroubleRules.Refusal why = RentTroubleRules.OfferInstallments(world, Session.Content, player);
            if (why == RentTroubleRules.Refusal.Declined)
            {
                return new HousingAnswerView(false, T("ui.arrendar.cobro.respuesta.no_cuotas"), T("ui.arrendar.cobro.respuesta.no_cuotas_nota"));
            }

            return why == RentTroubleRules.Refusal.None
                ? new HousingAnswerView(true, T("ui.arrendar.cobro.respuesta.cuotas"), Text("ui.arrendar.cobro.respuesta.cuotas_nota", player.Home!.Rental!.InstallmentsLeft, MoneyLabel(player.Home.Rental.Installment)))
                : new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.cobro.rechazo." + TroubleKey(why)));
        }

        /// <summary>Lo demandas: pagas al abogado y el juicio dura unos meses.</summary>
        public HousingAnswerView SueTenant()
        {
            World world = Session.World;
            Character player = world.Player;
            RentTroubleRules.Refusal why = RentTroubleRules.Sue(world, Session.Content, player);
            return why == RentTroubleRules.Refusal.None && player.Home?.Rental?.EvictionOn is GameDate end
                ? new HousingAnswerView(true, T("ui.arrendar.cobro.respuesta.demanda"), Text("ui.arrendar.cobro.respuesta.demanda_nota", MonthLabel(end)))
                : new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.cobro.rechazo." + TroubleKey(why)));
        }

        /// <summary>Pides la restitución anticipada (Chile): el juicio se acorta.</summary>
        public HousingAnswerView AskEarlyRestitution()
        {
            World world = Session.World;
            Character player = world.Player;
            return RentTroubleRules.AskEarlyRestitution(world, Session.Content, player) && player.Home?.Rental?.EvictionOn is GameDate end
                ? new HousingAnswerView(true, T("ui.arrendar.cobro.respuesta.anticipada"), Text("ui.arrendar.cobro.respuesta.anticipada_nota", MonthLabel(end)))
                : new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.cobro.rechazo.no_se_puede"));
        }

        private static string TroubleKey(RentTroubleRules.Refusal why)
        {
            switch (why)
            {
                case RentTroubleRules.Refusal.NotOwed:
                    return "no_debe";
                case RentTroubleRules.Refusal.AlreadySued:
                    return "demandado";
                case RentTroubleRules.Refusal.AlreadyOffered:
                    return "ofrecido";
                default:
                    return "no_se_puede";
            }
        }

        /// <summary>Las dos cajas: lo que entra y tu dividendo, cuánto te queda o falta y qué tan llena va cada barra.</summary>
        private (string Title, string Amount, bool Good, double InShare, double OutShare) Balance(decimal rent, decimal dividend)
        {
            decimal top = Math.Max(rent, dividend);
            decimal balance = rent - dividend;
            return (T(balance >= 0 ? "ui.arrendar.quedan" : "ui.arrendar.faltan"), (balance >= 0 ? "+" : "−") + MoneyLabel(Math.Abs(balance)), balance >= 0,
                (double)(rent / top), (double)(dividend / top));
        }

        /// <summary>La mitad del ancho de la franja de tu comuna (idea 1): el mismo ±5 % del valor de tu casa (estimación aprobada).</summary>
        private const double BandHalf = 0.05;

        /// <summary>Dónde cae un precio (1 = el típico) en la regla de la franja, que va de −15 % a +15 %.</summary>
        private static double Ruler(double share) => Math.Max(0, Math.Min(1, (share - 0.85) / 0.3));

        private static string RefusalKey(HomeRentalRules.Refusal why)
        {
            switch (why)
            {
                case HomeRentalRules.Refusal.LivesThere:
                    return "vives";
                case HomeRentalRules.Refusal.MovingIn:
                    return "mudanza";
                case HomeRentalRules.Refusal.Rented:
                    return "arrendada";
                case HomeRentalRules.Refusal.NotApplicant:
                    return "postulante";
                case HomeRentalRules.Refusal.BadOption:
                    return "opcion";
                case HomeRentalRules.Refusal.Declined:
                    return "no_acepto";
                case HomeRentalRules.Refusal.Auctioned:
                    return "rematada";
                default:
                    return "no_se_puede";
            }
        }
    }
}
