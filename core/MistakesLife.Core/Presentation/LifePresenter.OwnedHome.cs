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
    /// La sección Casa de Dónde vives (D7b-3a): aparece solo cuando tienes una casa inscrita a tu nombre.
    /// Ver <see cref="HomeValueRules"/> y <see cref="PropertyTaxRules"/>.
    /// </summary>
    public sealed partial class LifePresenter
    {
        /// <summary>Tu casa propia, o null si no tienes.</summary>
        public OwnedHomeView? OwnedHome()
        {
            World world = Session.World;
            Character player = world.Player;
            OwnedHome? home = player.Home;
            PurchaseTermsDefinition? terms = PurchaseRules.Terms(Session.Content, player);
            if (home == null || terms == null)
            {
                return null;
            }

            decimal units = HomeValueRules.Units(world, Session.Content, player) ?? home.Purchase.AgreedUnitPrice;
            (decimal low, decimal high) = HomeValueRules.Range(world, Session.Content, player);
            decimal value = HomeValueRules.Money(world, Session.Content, player);
            decimal owed = HomeValueRules.Owed(Session.Content, player);
            decimal mine = value - owed;
            double share = HomeValueRules.EquityShare(world, Session.Content, player);
            // Chile: pesos grandes y la UF chica (decisión de Isaias del 10-12-2026); Argentina: dólares y pesos.
            (string valueBig, string valueSmall) = PricePair(world, player, terms, units);
            string range = Text("ui.casa.rango", PricePair(world, player, terms, low).Big, PricePair(world, player, terms, high).Big, PricePair(world, player, terms, home.Purchase.AgreedUnitPrice).Big);
            string mineLabel = Text("ui.casa.tuyo", MoneyLabel(Math.Max(0, mine)), Percent(share));
            string bankLabel = owed > 0 ? Text("ui.casa.del_banco", MoneyLabel(owed)) : T("ui.casa.sin_deuda");
            string lives = home.LivesThere ? T("ui.casa.vives_aqui")
                : home.MoveDate is GameDate move ? Text("ui.casa.te_mudas", DateLabel(move))
                : T("ui.casa.no_vives_aqui");

            var view = new OwnedHomeView(
                T(HasText(home.TypeId + ".titulo") ? home.TypeId + ".titulo" : home.TypeId) + " · " + T(home.CommuneId),
                home.TypeId,
                HousingRules.FormOf(Session.Content, player, home.TypeId),
                HousingClass(player, home.TypeId),
                valueBig,
                range,
                (float)share,
                mineLabel,
                bankLabel,
                lives,
                OwnedHomeRows(world, player, terms),
                NeighborRules.Neighbors(world, player).Select(n => new ProfileRowView(
                    n.Id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    n.FirstName + " " + n.LastName.Split(' ')[0],
                    Text("ui.edad.anos", n.AgeInYears(world.Date)),
                    T(world.EventHistory.Any(r => r.CharacterId == player.Id && r.PersonId == n.Id) ? "ui.vivienda.vecino.se_conocen" : "ui.vivienda.vecino.no_se_conocen"))).ToList());
            view.ValueSmall = valueSmall;
            view.UnitNote = terms.ShowInPesos ? Text("ui.vender.unidad_nota", T(terms.Unit + ".nombre"), MoneyLabel(PurchaseRules.UnitValue(world, Session.Content, player))) : string.Empty;
            OwnedHomeDoors(view, world, player);
            return view;
        }

        /// <summary>
        /// Tu casa con vida (D7b-3c): la tira de dividendos del año y las dos puertas, Arrendarla y Venderla,
        /// cada una con su dato.
        /// </summary>
        private void OwnedHomeDoors(OwnedHomeView view, World world, Character player)
        {
            Debt? mortgage = HomeKeysRules.Mortgage(Session.Content, player);
            if (mortgage != null)
            {
                var months = new List<RentMonthView>();
                for (int month = 1; month <= 12; month++)
                {
                    bool paid = player.Account?.Movements.Any(m => m.Id == "movimiento.pago_deuda" && m.Detail == mortgage.TypeId && m.Date.Year == world.Date.Year && m.Date.Month == month) == true;
                    bool late = !paid && month < world.Date.Month && mortgage.MonthsLate > 0 && month >= world.Date.Month - mortgage.MonthsLate;
                    string initial = T("ui.mes." + month);
                    months.Add(new RentMonthView(paid ? "✓" : late ? "!" : initial.Substring(0, 1).ToUpperInvariant(), paid) { Late = late });
                }

                view.Dividends = months;
                view.DividendsTitle = T("ui.casa.dividendos_ano");
            }

            if (HomeRental() is HomeRentalView rental)
            {
                view.RentDoor = T("ui.vender.puerta.arrendar");
                view.RentDoorFact = rental.TenantName.Length > 0 ? rental.TenantName : rental.Note.Length > 0 ? rental.Note : rental.MarketLabel;
            }

            if (SellHome() is SellHomeView sale)
            {
                view.SellDoor = T("ui.vender.puerta.vender");
                switch (sale.Stage)
                {
                    case "esperando":
                        view.SellDoorFact = T("ui.vender.puerta.esperando");
                        break;
                    case "ofertas":
                        view.SellDoorFact = T("ui.vender.puerta.ofertas");
                        view.SellDoorAlert = true;
                        break;
                    case "sin_publicar":
                        view.SellDoorFact = T("ui.vender.puerta.sin_publicar");
                        view.SellDoorAlert = true;
                        break;
                    case "venta":
                        view.SellDoorFact = Text("ui.vender.puerta.venta", sale.Steps.FirstOrDefault(s => s.State == "ahora")?.Title ?? string.Empty);
                        break;
                    case "no_puede":
                        view.SellDoorFact = sale.Note;
                        break;
                    default:
                        view.SellDoorFact = T("ui.vender.puerta.publicar");
                        break;
                }
            }
        }

        /// <summary>Las filas de Tu casa: dividendo, años que quedan, impuesto de la casa, avalúo y cómo le fue al mercado el año pasado.</summary>
        private List<ProfileRowView> OwnedHomeRows(World world, Character player, PurchaseTermsDefinition terms)
        {
            var rows = new List<ProfileRowView>();
            Debt? mortgage = HomeKeysRules.Mortgage(Session.Content, player);
            if (mortgage != null)
            {
                int years = mortgage.RemainingInstallments / 12;
                int months = mortgage.RemainingInstallments % 12;
                string left = months == 0 ? Text("ui.casa.quedan_anos", years) : Text("ui.casa.quedan_anos_meses", years, months);
                string late = mortgage.MonthsLate > 0 ? Text("ui.casa.dividendo_atrasado", mortgage.MonthsLate) : T("ui.casa.dividendo_al_dia");
                rows.Add(new ProfileRowView("dividendo", T("ui.tramites.dividendo"), MoneyLabel(HomeKeysRules.Dividend(world, Session.Content, player)), left + " · " + late));
            }

            PropertyTaxDefinition? tax = PropertyTaxRules.Definition(Session.Content, player);
            if (tax != null)
            {
                PropertyTaxRules.Exemption exemption = PropertyTaxRules.ExemptionOf(world, Session.Content, player, tax);
                string value;
                string detail;
                switch (exemption)
                {
                    case PropertyTaxRules.Exemption.BelowExempt:
                        value = T("ui.casa.impuesto.exenta");
                        detail = Text("ui.casa.impuesto.bajo_tope", MoneyLabel(PropertyTaxRules.ExemptToday(world, player, tax)));
                        break;
                    case PropertyTaxRules.Exemption.Age:
                        value = T("ui.casa.impuesto.exenta");
                        detail = Text("ui.casa.impuesto.por_edad", tax.ExemptFromAge ?? 0);
                        break;
                    case PropertyTaxRules.Exemption.Retired:
                        value = T("ui.casa.impuesto.exenta");
                        detail = T("ui.casa.impuesto.jubilado");
                        break;
                    default:
                        int? next = PropertyTaxRules.NextMonth(world.Date, tax);
                        value = MoneyLabel(PropertyTaxRules.Installment(world, Session.Content, player, tax));
                        detail = tax.Months.Count >= 12
                            ? Text("ui.casa.impuesto.al_mes", MoneyLabel(PropertyTaxRules.Yearly(world, Session.Content, player, tax)))
                            : Text("ui.casa.impuesto.cuotas", tax.Months.Count, T("ui.mes." + (next ?? tax.Months[0])), MoneyLabel(PropertyTaxRules.Yearly(world, Session.Content, player, tax)));
                        break;
                }

                rows.Add(new ProfileRowView("impuesto", T(tax.Id), value, detail));
                if (tax.AppraisalShare < 1)
                {
                    rows.Add(new ProfileRowView("avaluo", T("ui.casa.avaluo." + player.Residence!.CountryId.Replace("pais.", string.Empty)),
                        MoneyLabel(PropertyTaxRules.Appraisal(world, Session.Content, player, tax)), T("ui.casa.avaluo.nota")));
                }
            }

            HomeValueDefinition? definition = HomeValueRules.Definition(Session.Content, player);
            if (definition != null && player.Home!.KeysDate.Year < world.Date.Year)
            {
                double change = HomeValueRules.YearChange(world, player.Residence!.CountryId, definition, world.Date.Year - 1);
                rows.Add(new ProfileRowView("mercado", T("ui.casa.mercado"),
                    (change >= 0 ? "+" : "−") + Percent(Math.Abs(change)) + " %",
                    T(change >= 0 ? "ui.casa.mercado.subio" : "ui.casa.mercado.bajo")));
            }

            return rows;
        }
    }
}
