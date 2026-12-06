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

        /// <summary>Eliges a quien te arrienda la casa.</summary>
        public HousingAnswerView AcceptTenant(int personId)
        {
            World world = Session.World;
            Character player = world.Player;
            if (!world.TryGetCharacter(personId, out Character? person))
            {
                return new HousingAnswerView(false, T("ui.arrendar.respuesta.no"), T("ui.arrendar.rechazo.postulante"));
            }

            HomeRentalRules.Refusal why = HomeRentalRules.Accept(world, Session.Content, player, person);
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
            return new TenantApplicantView(applicant.Id, FullName(applicant) + " · " + Text("ui.edad.anos", applicant.AgeInYears(world.Date)),
                work.Length == 0 ? T("ui.arrendar.sin_trabajo") : work, incomeLabel, income <= 0, debts, knows && applicant.Delinquent,
                T("ui.arrendar.referencia." + referenceKey), reference != HomeRentalRules.Reference.Good);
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
                default:
                    return "no_se_puede";
            }
        }
    }
}
